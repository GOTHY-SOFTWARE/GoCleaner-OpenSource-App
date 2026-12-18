using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management;
using System.Reflection;
using System.Text;
using System.Windows.Media;
using Microsoft.Win32;

namespace GoCleaner
{
    /// <summary>
    /// Busca restos de programas que ya fueron desinstalados: carpetas huérfanas en Archivos de programa,
    /// ProgramData y AppData; claves del registro con el mismo nombre; accesos directos rotos y
    /// entradas "fantasma" en la lista de programas instalados.
    ///
    /// Reglas de seguridad (para no tocar nada que se siga usando):
    ///  - el nombre de la carpeta no coincide con ningún programa instalado, servicio, proceso en ejecución ni tarea de inicio;
    ///  - la carpeta NO contiene ningún .exe (si hay ejecutables, puede ser un programa portable);
    ///  - no se modificó en los últimos meses;
    ///  - no es una carpeta conocida de Windows / drivers / herramientas;
    ///  - antes de borrar claves del registro se exporta una copia (.reg) en %APPDATA%\Gothy Software\GoCleaner.
    /// </summary>
    internal static class Leftovers
    {
        private sealed class App { public string Name, Publisher; }

        private static readonly HashSet<string> tokens = new HashSet<string>();
        private static readonly List<string> longTokens = new List<string>();

        private static readonly HashSet<string> Stop = new HashSet<string>(
            ("software corporation corp inc ltd limited llc gmbh update updater runtime runtimes version edition tools tool driver drivers " +
             "service services program programs files the and for with x64 x86 64bit 32bit setup installer launcher client desktop " +
             "studio apps system platform package packages redistributable visual plus free home technologies technology games game " +
             "online media player manager center data cloud network security language pack microsoft windows components component " +
             "support helper agent framework library libraries user users intel nvidia audio video graphics driver").Split(' '));

        private static readonly string[] SafeNames =
        {
            "microsoft", "commonfiles", "internetexplorer", "modifiablewindowsapps", "windowsapps", "msbuild", "referenceassemblies",
            "dotnet", "packages", "temp", "tmp", "programs", "crashdumps", "d3dscache", "connecteddevicesplatform", "comms", "publishers",
            "peerdistrepub", "placeholdertilelogofolder", "virtualstore", "iconcache", "history", "applicationdata", "desktop", "documents",
            "startmenu", "templates", "usoshared", "usoprivate", "ssh", "packagecache", "softwaredistribution", "gothysoftware", "gocleaner",
            "nvidia", "nvidiacorporation", "intel", "amd", "ati", "realtek", "nuget", "npm", "npmcache", "pip", "pypa", "python", "yarn",
            "pnpm", "node", "nodegyp", "gradle", "docker", "wsl", "android", "chocolatey", "scoop", "winget", "ssl", "regid", "sun", "java",
            "mozilla", "google", "apple", "adobe", "dell", "hp", "lenovo", "asus", "acer", "msi", "samsung", "logitech", "realtekaudio",
            "cache", "caches", "logs", "log", "crashpad", "squirreltemp", "default", "defaultuser", "public", "allusers", "desktopini",
            "fontcache", "elevateddiagnostics", "diagnostics", "speech", "speechmobile", "inputpersonalization", "identities", "networkservice",
            "clicktorun", "office", "onedrive", "teams", "edge", "edgeupdate", "edgewebview", "vsixinstaller", "visualstudio", "code",
            "vscode", "github", "githubdesktop", "git", "claude", "anthropic", "anthropicclaude", "steam", "riotgames", "epicgames",
            "uninstallinformation", "installshieldinstallationinformation", "installer", "setup", "updates", "update", "downloadedinstallations"
        };

        private const int StaleDaysProgramFiles = 30, StaleDaysProgramData = 90, StaleDaysAppData = 120;

        // ================================================================
        // Inventario de lo instalado
        // ================================================================
        private static string Norm(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length);
            foreach (char c in s.ToLowerInvariant()) if (char.IsLetterOrDigit(c)) sb.Append(c);
            return sb.ToString();
        }

        private static void AddToken(string raw)
        {
            string n = Norm(raw);
            if (n.Length >= 3 && tokens.Add(n) && n.Length >= 4) longTokens.Add(n);
        }

        private static void AddWords(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            AddToken(text);
            foreach (string w in text.Split(new[] { ' ', '-', '_', '.', '(', ')', ',', '/', '\\', '&', '+' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string n = Norm(w);
                if (n.Length >= 4 && !Stop.Contains(n) && !IsNumber(n)) AddToken(n);
            }
        }

        private static bool IsNumber(string s) { foreach (char c in s) if (!char.IsDigit(c)) return false; return true; }

        private static void AddPath(string raw)
        {
            string p = ExtractPath(raw);
            if (p == null) return;
            try
            {
                string dir = p;
                if (Path.HasExtension(p)) dir = Path.GetDirectoryName(p);
                for (int i = 0; i < 2 && !string.IsNullOrEmpty(dir); i++)
                {
                    string name = Path.GetFileName(dir.TrimEnd('\\'));
                    if (string.IsNullOrEmpty(name)) break;
                    string n = Norm(name);
                    if (n != "programfiles" && n != "programfilesx86" && n != "programdata" && n != "bin" && n != "appdata" && n != "local" && n != "roaming" && n != "users")
                        AddToken(name);
                    dir = Path.GetDirectoryName(dir.TrimEnd('\\'));
                }
            }
            catch { }
        }

        /// <summary>Saca la ruta de un texto tipo "\"C:\X\y.exe\" /args" o "C:\X\y.exe,0".</summary>
        private static string ExtractPath(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            string s = Environment.ExpandEnvironmentVariables(raw.Trim());
            if (s.StartsWith("\""))
            {
                int end = s.IndexOf('"', 1);
                s = end > 1 ? s.Substring(1, end - 1) : s.Trim('"');
            }
            else
            {
                int exe = s.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
                if (exe > 0) s = s.Substring(0, exe + 4);
                int comma = s.LastIndexOf(',');
                if (comma > 2) s = s.Substring(0, comma);
            }
            if (s.Length < 3 || s[1] != ':') return null;
            return s;
        }

        private static IEnumerable<RegistryKey> UninstallRoots()
        {
            const string sub = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";
            var list = new List<RegistryKey>();
            foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                try { var k = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view).OpenSubKey(sub); if (k != null) list.Add(k); } catch { }
            }
            try { var k = Registry.CurrentUser.OpenSubKey(sub); if (k != null) list.Add(k); } catch { }
            return list;
        }

        private static void BuildInventory()
        {
            tokens.Clear();
            longTokens.Clear();
            foreach (var root in UninstallRoots())
            {
                using (root)
                {
                    foreach (string name in root.GetSubKeyNames())
                    {
                        try
                        {
                            using (var k = root.OpenSubKey(name))
                            {
                                if (k == null) continue;
                                AddWords(k.GetValue("DisplayName") as string);
                                AddWords(k.GetValue("Publisher") as string);
                                AddPath(k.GetValue("InstallLocation") as string);
                                AddPath(k.GetValue("DisplayIcon") as string);
                                AddPath(k.GetValue("UninstallString") as string);
                                if (!name.StartsWith("{")) AddWords(name);
                            }
                        }
                        catch { }
                    }
                }
            }
            // Servicios
            try
            {
                using (var svc = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services"))
                {
                    if (svc != null)
                        foreach (string name in svc.GetSubKeyNames())
                        {
                            try { using (var k = svc.OpenSubKey(name)) { if (k != null) AddPath(k.GetValue("ImagePath") as string); } } catch { }
                        }
                }
            }
            catch { }
            // Programas de inicio
            foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
            {
                try
                {
                    using (var run = hive.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run"))
                        if (run != null) foreach (string v in run.GetValueNames()) { AddWords(v); AddPath(run.GetValue(v) as string); }
                }
                catch { }
            }
            // Procesos en ejecución
            try
            {
                using (var q = new ManagementObjectSearcher("SELECT ExecutablePath FROM Win32_Process"))
                    foreach (ManagementObject o in q.Get())
                    {
                        AddPath(o["ExecutablePath"] as string);
                        o.Dispose();
                    }
            }
            catch { }
        }

        private static bool IsInstalled(string folderName)
        {
            string n = Norm(folderName);
            if (n.Length < 4) return true; // nombres muy cortos: ambiguos, no se tocan
            if (tokens.Contains(n)) return true;
            foreach (string t in longTokens)
                if (n.Contains(t) || t.Contains(n)) return true;
            return false;
        }

        private static bool IsSafeName(string folderName)
        {
            string n = Norm(folderName);
            if (n.StartsWith("windows") || n.StartsWith("microsoft") || n.StartsWith("regid") || n.StartsWith("{")) return true;
            foreach (string s in SafeNames) if (n == s) return true;
            return false;
        }

        // ================================================================
        // Búsqueda
        // ================================================================
        public sealed class Result
        {
            public List<CleanGroup> Groups = new List<CleanGroup>();
        }

        public static Result Find(List<DirNode> roots, Func<Kind, Brush> color, Func<Kind, Brush> back)
        {
            var res = new Result();
            BuildInventory();
            var byProgram = new Dictionary<string, CleanGroup>();

            var parents = new List<KeyValuePair<string, int>>();
            parents.Add(new KeyValuePair<string, int>(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), StaleDaysProgramFiles));
            parents.Add(new KeyValuePair<string, int>(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), StaleDaysProgramFiles));
            parents.Add(new KeyValuePair<string, int>(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), StaleDaysProgramData));
            // Solo el perfil actual: los programas de otros usuarios figuran en SU registro (que no está cargado)
            // y sus carpetas podrían parecer restos sin serlo.
            foreach (string prof in new[] { Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) })
            {
                parents.Add(new KeyValuePair<string, int>(Path.Combine(prof, @"AppData\Roaming"), StaleDaysAppData));
                parents.Add(new KeyValuePair<string, int>(Path.Combine(prof, @"AppData\Local"), StaleDaysAppData));
                parents.Add(new KeyValuePair<string, int>(Path.Combine(prof, @"AppData\LocalLow"), StaleDaysAppData));
                parents.Add(new KeyValuePair<string, int>(Path.Combine(prof, @"AppData\Local\Programs"), StaleDaysProgramFiles));
            }

            foreach (var kv in parents)
            {
                string parent = kv.Key;
                if (string.IsNullOrEmpty(parent) || !Directory.Exists(parent)) continue;
                DirNode pnode = FindNode(roots, parent);
                IEnumerable<KeyValuePair<string, DirNode>> children;
                if (pnode != null) children = pnode.Children.Select(c => new KeyValuePair<string, DirNode>(Native.Join(parent, c.Name), c));
                else children = SafeDirs(parent).Select(p => new KeyValuePair<string, DirNode>(p, null));

                foreach (var ch in children)
                {
                    string path = ch.Key;
                    string name = Path.GetFileName(path);
                    if (Config.IsExcluded(path) || IsSafeName(name) || IsInstalled(name)) continue;
                    DirNode d = ch.Value ?? new Scanner().ScanRoot(path);
                    if (d.Reparse || d.Denied || d.HasExe) continue;
                    if (AnyDenied(d)) continue;
                    DateTime newest = d.Newest > d.Modified ? d.Newest : d.Modified;
                    if (newest > DateTime.Now.AddDays(-kv.Value)) continue;
                    var cv = Classifier.ForDir(path);
                    if (cv.Kind == Kind.Borrable || cv.Kind == Kind.Temporal || cv.Kind == Kind.Sistema) continue;

                    var g = ProgramGroup(byProgram, name);
                    g.Items.Add(new CleanItem
                    {
                        Title = path, Detail = "Carpeta · sin usar desde " + (newest == DateTime.MinValue ? "hace mucho" : newest.ToString("MM/yyyy")),
                        Size = d.Size, Type = ItemType.Dir, Path = path, Node = ch.Value, Group = g
                    });
                }
            }

            // Claves del registro con el mismo nombre que una carpeta huérfana
            foreach (var g in byProgram.Values.ToList())
            {
                string n = g.Key;
                AddRegLeftovers(g, RegistryHive.CurrentUser, RegistryView.Default, "Software", n);
                AddRegLeftovers(g, RegistryHive.LocalMachine, RegistryView.Registry64, "SOFTWARE", n);
                AddRegLeftovers(g, RegistryHive.LocalMachine, RegistryView.Registry32, "SOFTWARE", n);
            }

            foreach (var g in byProgram.Values)
            {
                g.Mode = DeleteMode.Permanent;
                g.Color = color(Kind.Programa);
                g.Back = back(Kind.Programa);
                g.Glyph = "\uE74D";
                int dirs = g.Items.Count(i => i.Type == ItemType.Dir), keys = g.Items.Count(i => i.Type == ItemType.RegKey);
                g.Description = "Ya no está instalado. Quedaron " + Plural(dirs, "carpeta", "carpetas") + (keys > 0 ? " y " + Plural(keys, "clave del registro", "claves del registro") : "") + ".";
                foreach (var i in g.Items) i.SetSilently(true);
            }
            res.Groups.AddRange(byProgram.Values.OrderByDescending(g => g.TotalSize));

            var sc = BrokenShortcuts();
            if (sc.Items.Count > 0)
            {
                sc.Mode = DeleteMode.Permanent; sc.Color = color(Kind.Apps); sc.Back = back(Kind.Apps);
                foreach (var i in sc.Items) i.SetSilently(true);
                res.Groups.Add(sc);
            }
            var ghosts = GhostEntries();
            if (ghosts.Items.Count > 0)
            {
                ghosts.Mode = DeleteMode.Permanent; ghosts.Color = color(Kind.Apps); ghosts.Back = back(Kind.Apps);
                foreach (var i in ghosts.Items) i.SetSilently(true);
                res.Groups.Add(ghosts);
            }
            return res;
        }

        private static string Plural(int n, string one, string many) { return n + " " + (n == 1 ? one : many); }

        private static CleanGroup ProgramGroup(Dictionary<string, CleanGroup> map, string folderName)
        {
            string key = Norm(folderName);
            CleanGroup g;
            if (!map.TryGetValue(key, out g))
            {
                g = new CleanGroup { Key = key, Title = "Restos de «" + folderName + "»" };
                map[key] = g;
            }
            return g;
        }

        private static void AddRegLeftovers(CleanGroup g, RegistryHive hive, RegistryView view, string parent, string norm)
        {
            try
            {
                using (var b = RegistryKey.OpenBaseKey(hive, view))
                using (var p = b.OpenSubKey(parent))
                {
                    if (p == null) return;
                    foreach (string name in p.GetSubKeyNames())
                    {
                        if (Norm(name) != norm || IsSafeName(name)) continue;
                        string sub = parent + "\\" + name;
                        string display = (hive == RegistryHive.CurrentUser ? "HKEY_CURRENT_USER\\" : "HKEY_LOCAL_MACHINE\\") + sub + (view == RegistryView.Registry32 ? " (32 bits)" : "");
                        if (g.Items.Any(i => i.Type == ItemType.RegKey && i.Path == display)) continue;
                        if (Config.IsExcluded(display)) continue;
                        g.Items.Add(new CleanItem
                        {
                            Title = display, Detail = "Clave del registro · se guarda una copia antes de borrarla",
                            Type = ItemType.RegKey, Path = display, Hive = hive, View = view, SubKey = sub, Group = g
                        });
                    }
                }
            }
            catch { }
        }

        private static IEnumerable<string> SafeDirs(string parent)
        {
            try
            {
                return new DirectoryInfo(parent).GetDirectories()
                    .Where(d => (d.Attributes & FileAttributes.ReparsePoint) == 0)
                    .Select(d => d.FullName).ToList();
            }
            catch { return new string[0]; }
        }

        private static bool AnyDenied(DirNode d)
        {
            if (d.Denied) return true;
            foreach (var c in d.Children) if (AnyDenied(c)) return true;
            return false;
        }

        public static DirNode FindNode(List<DirNode> roots, string path)
        {
            foreach (var root in roots)
            {
                string rp = root.Name.TrimEnd('\\');
                if (path.Equals(rp, StringComparison.OrdinalIgnoreCase)) return root;
                if (!path.StartsWith(rp + "\\", StringComparison.OrdinalIgnoreCase)) continue;
                var n = root;
                foreach (string part in path.Substring(rp.Length + 1).Split('\\'))
                {
                    DirNode next = null;
                    foreach (var c in n.Children) if (c.Name.Equals(part, StringComparison.OrdinalIgnoreCase)) { next = c; break; }
                    n = next;
                    if (n == null) break;
                }
                if (n != null) return n;
            }
            return null;
        }

        // ================================================================
        // Accesos directos rotos
        // ================================================================
        private static CleanGroup BrokenShortcuts()
        {
            var g = new CleanGroup
            {
                Key = "shortcuts", Title = "Accesos directos rotos", Glyph = "\uE71B",
                Description = "Accesos directos del menú Inicio o del escritorio que apuntan a programas que ya no existen."
            };
            var places = new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),
                Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
            };
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            if (t == null) return g;
            object shell = Activator.CreateInstance(t);
            string installer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Installer");
            try
            {
                foreach (string place in places.Distinct())
                {
                    if (string.IsNullOrEmpty(place) || !Directory.Exists(place)) continue;
                    bool recursive = !place.EndsWith("Desktop", StringComparison.OrdinalIgnoreCase);
                    IEnumerable<string> files;
                    try { files = Directory.GetFiles(place, "*.lnk", recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly); }
                    catch { continue; }
                    foreach (string lnk in files)
                    {
                        if (Config.IsExcluded(lnk)) continue;
                        string target = null;
                        try
                        {
                            object sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
                            target = sc.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, sc, null) as string;
                            System.Runtime.InteropServices.Marshal.FinalReleaseComObject(sc);
                        }
                        catch { continue; }
                        if (string.IsNullOrWhiteSpace(target) || target.Length < 3 || target[1] != ':') continue;
                        if (target.StartsWith(installer, StringComparison.OrdinalIgnoreCase)) continue;
                        try
                        {
                            var drive = new DriveInfo(target.Substring(0, 1));
                            if (!drive.IsReady || drive.DriveType != DriveType.Fixed) continue; // pendrive desconectado, red…
                        }
                        catch { continue; }
                        if (File.Exists(target) || Directory.Exists(target)) continue;
                        g.Items.Add(new CleanItem
                        {
                            Title = Path.GetFileNameWithoutExtension(lnk), Detail = "Apunta a " + target + " (ya no existe)",
                            Size = SafeLength(lnk), Type = ItemType.Shortcut, Path = lnk, Group = g
                        });
                    }
                }
            }
            finally
            {
                System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell);
            }
            return g;
        }

        private static long SafeLength(string f) { try { return new FileInfo(f).Length; } catch { return 0; } }

        // ================================================================
        // Entradas "fantasma" en la lista de programas instalados
        // ================================================================
        private static CleanGroup GhostEntries()
        {
            var g = new CleanGroup
            {
                Key = "ghosts", Title = "Programas fantasma", Glyph = "\uE7BA",
                Description = "Figuran como instalados en Windows, pero sus archivos ya no existen. Se quitan de la lista (con copia del registro)."
            };
            const string sub = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";
            var hives = new[]
            {
                new KeyValuePair<RegistryHive, RegistryView>(RegistryHive.LocalMachine, RegistryView.Registry64),
                new KeyValuePair<RegistryHive, RegistryView>(RegistryHive.LocalMachine, RegistryView.Registry32),
                new KeyValuePair<RegistryHive, RegistryView>(RegistryHive.CurrentUser, RegistryView.Default)
            };
            foreach (var hv in hives)
            {
                try
                {
                    using (var b = RegistryKey.OpenBaseKey(hv.Key, hv.Value))
                    using (var root = b.OpenSubKey(sub))
                    {
                        if (root == null) continue;
                        foreach (string name in root.GetSubKeyNames())
                        {
                            using (var k = root.OpenSubKey(name))
                            {
                                if (k == null) continue;
                                string display = k.GetValue("DisplayName") as string;
                                string uninst = k.GetValue("UninstallString") as string;
                                if (string.IsNullOrEmpty(display) || string.IsNullOrEmpty(uninst)) continue;
                                if (uninst.IndexOf("msiexec", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                                object sys = k.GetValue("SystemComponent");
                                if (sys is int && (int)sys == 1) continue;
                                string exe = ExtractPath(uninst);
                                if (exe == null) continue;
                                try
                                {
                                    var drive = new DriveInfo(exe.Substring(0, 1));
                                    if (!drive.IsReady || drive.DriveType != DriveType.Fixed) continue;
                                }
                                catch { continue; }
                                if (File.Exists(exe)) continue;
                                string loc = k.GetValue("InstallLocation") as string;
                                if (!string.IsNullOrEmpty(loc) && Directory.Exists(Environment.ExpandEnvironmentVariables(loc))) continue;
                                string keyPath = sub + "\\" + name;
                                string shown = (hv.Key == RegistryHive.CurrentUser ? "HKEY_CURRENT_USER\\" : "HKEY_LOCAL_MACHINE\\") + keyPath + (hv.Value == RegistryView.Registry32 ? " (32 bits)" : "");
                                if (Config.IsExcluded(shown)) continue;
                                g.Items.Add(new CleanItem
                                {
                                    Title = display, Detail = "El desinstalador ya no existe: " + exe,
                                    Type = ItemType.UninstallEntry, Path = shown, Hive = hv.Key, View = hv.Value, SubKey = keyPath, Group = g
                                });
                            }
                        }
                    }
                }
                catch { }
            }
            return g;
        }
    }
}
