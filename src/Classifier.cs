using System;
using System.Collections.Generic;
using System.Windows.Media;

namespace GoCleaner
{
    internal enum Kind { Sistema, Programa, Temporal, Borrable, Revisar, Personal, Apps, Otro }

    internal struct Verdict
    {
        public Kind Kind;
        public string Advice;
        public string Group;   // grupo del asistente donde aparece (null = ninguno)

        public Verdict(Kind k, string advice) { Kind = k; Advice = advice; Group = null; }
        public Verdict(Kind k, string group, string advice) { Kind = k; Advice = advice; Group = group; }

        public string Tag { get { return Classifier.TagOf(Kind); } }
    }

    /// <summary>
    /// Decide qué es cada archivo o carpeta (Sistema, Programa, Borrable…) y en qué grupo del asistente aparece.
    /// Para agregar una regla nueva, este es el lugar.
    /// </summary>
    internal static class Classifier
    {
        // ---- Grupos de "Archivos que podés borrar" (se borran definitivamente) ----
        public const string GroupAppCache = "Cachés de aplicaciones";
        public const string GroupDevCache = "Cachés de programación";
        public const string GroupNodeModules = "Dependencias de proyectos (node_modules)";
        public const string GroupInstallers = "Instaladores descargados";
        public const string GroupDumps = "Volcados de errores";
        public const string GroupTempFiles = "Archivos temporales sueltos";
        public const string GroupThumbs = "Caché de miniaturas";
        public const string GroupGameCache = "Cachés de juegos";
        public const string GroupErrorReports = "Informes de errores";
        // ---- Especiales (tienen su propio botón en "Ajustes de Windows") ----
        public const string GroupRecycle = "Papelera de reciclaje";
        public const string GroupWindowsOld = "Instalación anterior de Windows";
        public const string GroupWindowsUpdate = "Restos de actualizaciones de Windows";
        // ---- Grupos de "Revisá antes de borrar" (van a la papelera) ----
        public const string GroupProgramTemp = "Carpetas temporales de programas";
        public const string GroupDownloads = "Descargas";
        public const string GroupLogs = "Registros (logs)";
        public const string GroupBackups = "Copias de respaldo";
        public const string GroupIso = "Imágenes de disco (ISO)";
        public const string GroupArchives = "Comprimidos descargados";
        public const string GroupVirtualDisks = "Discos virtuales";

        private static string win, pf, pf86, pd, users;
        private static readonly List<KeyValuePair<string, string>> auto = new List<KeyValuePair<string, string>>();

        public static string TagOf(Kind k)
        {
            switch (k)
            {
                case Kind.Sistema: return "Sistema";
                case Kind.Programa: return "Programa";
                case Kind.Temporal: return "Temporal";
                case Kind.Borrable: return "Borrable";
                case Kind.Revisar: return "Revisar";
                case Kind.Personal: return "Personal";
                case Kind.Apps: return "Datos de apps";
                default: return "Otro";
            }
        }

        public static Color ColorOf(Kind k)
        {
            switch (k)
            {
                case Kind.Sistema: return Color.FromRgb(244, 99, 99);
                case Kind.Programa: return Color.FromRgb(249, 140, 60);
                case Kind.Temporal: return Color.FromRgb(20, 184, 166);
                case Kind.Borrable: return Color.FromRgb(34, 197, 94);
                case Kind.Revisar: return Color.FromRgb(234, 170, 8);
                case Kind.Personal: return Color.FromRgb(59, 130, 246);
                case Kind.Apps: return Color.FromRgb(139, 92, 246);
                default: return Color.FromRgb(100, 116, 139);
            }
        }

        public static string GlyphOf(string group)
        {
            switch (group)
            {
                case GroupAppCache: return "\uE81E";
                case GroupDevCache: return "\uE943";
                case GroupNodeModules: return "\uE943";
                case GroupInstallers: return "\uE896";
                case GroupDumps: return "\uE7BA";
                case GroupTempFiles: return "\uE916";
                case GroupThumbs: return "\uEB9F";
                case GroupGameCache: return "\uE7FC";
                case GroupErrorReports: return "\uE7BA";
                case GroupProgramTemp: return "\uE916";
                case GroupDownloads: return "\uE896";
                case GroupLogs: return "\uE9F9";
                case GroupBackups: return "\uE777";
                case GroupIso: return "\uE958";
                case GroupArchives: return "\uF012";
                default: return "\uE8B7";
            }
        }

        public static string GroupDescription(string group)
        {
            switch (group)
            {
                case GroupAppCache: return "Archivos que las apps guardan para cargar más rápido. Se vuelven a crear solos.";
                case GroupDevCache: return "Paquetes descargados por herramientas de programación (npm, NuGet, Gradle…). Se vuelven a bajar si hacen falta.";
                case GroupNodeModules: return "Dependencias de tus proyectos de Node.js. Se recuperan con «npm install». Marcá solo proyectos que no estés usando.";
                case GroupInstallers: return "Instaladores que ya descargaste. Si el programa ya está instalado, no hacen falta.";
                case GroupDumps: return "Volcados de memoria que dejan los programas cuando se cuelgan.";
                case GroupTempFiles: return "Archivos .tmp que quedaron olvidados fuera de las carpetas temporales.";
                case GroupThumbs: return "Miniaturas de fotos y videos del Explorador. Se regeneran solas.";
                case GroupGameCache: return "Cachés de sombreadores y descargas a medias de juegos.";
                case GroupErrorReports: return "Informes de errores que Windows guarda y ya no se usan.";
                case GroupProgramTemp: return "Carpetas temporales o de descarga de programas (por ejemplo, actualizaciones a medio bajar).";
                case GroupDownloads: return "Lo que bajaste de internet. Revisá qué ya no necesitás.";
                case GroupLogs: return "Archivos de registro de programas. Casi nunca hacen falta.";
                case GroupBackups: return "Copias de respaldo (.bak, .old). Revisá si todavía las necesitás.";
                case GroupIso: return "Imágenes de disco. Si ya las usaste, se pueden borrar.";
                case GroupArchives: return "Archivos comprimidos descargados. Si ya los descomprimiste, sobran.";
                default: return "";
            }
        }

        public static void Init(IEnumerable<CleanTarget> targets)
        {
            win = L(Environment.GetFolderPath(Environment.SpecialFolder.Windows));
            pf = L(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles));
            pf86 = L(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86));
            pd = L(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData));
            users = L(System.IO.Path.GetDirectoryName(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)) ?? @"C:\Users");
            auto.Clear();
            foreach (var t in targets) auto.Add(new KeyValuePair<string, string>(L(t.Path), t.Label));
        }

        private static string L(string p) { return (p ?? "").TrimEnd('\\').ToLowerInvariant(); }

        private static bool Under(string p, string root)
        {
            if (string.IsNullOrEmpty(root)) return false;
            return p == root || (p.Length > root.Length && p.StartsWith(root, StringComparison.Ordinal) && p[root.Length] == '\\');
        }

        private static bool HasSegment(string p, string seg)
        {
            return p.Contains("\\" + seg + "\\") || p.EndsWith("\\" + seg, StringComparison.Ordinal);
        }

        private static bool RootChild(string p, string name)
        {
            return p.Length > 3 && p[1] == ':' && p.Substring(3) == name;
        }

        private static bool UnderRootChild(string p, string name)
        {
            if (p.Length <= 3 || p[1] != ':') return false;
            string rest = p.Substring(3);
            return rest == name || rest.StartsWith(name + "\\", StringComparison.Ordinal);
        }

        public static Verdict ForDir(string fullPath)
        {
            return Common(L(fullPath));
        }

        public static Verdict ForFile(string fullPath, string name)
        {
            string p = L(fullPath);
            string n = name.ToLowerInvariant();

            if (p.Length > 3 && p[1] == ':' && p.IndexOf('\\', 3) < 0)
            {
                if (n == "pagefile.sys") return new Verdict(Kind.Sistema, "Memoria virtual de Windows. No se borra.");
                if (n == "hiberfil.sys") return new Verdict(Kind.Sistema, "Archivo de hibernación. Se quita desactivando la hibernación.");
                if (n == "swapfile.sys") return new Verdict(Kind.Sistema, "Archivo de intercambio de Windows. No se borra.");
                if (n.StartsWith("dumpstack.log", StringComparison.Ordinal)) return new Verdict(Kind.Sistema, "Registro de arranque de Windows.");
            }

            Verdict v = Common(p);
            if (v.Kind == Kind.Sistema || v.Kind == Kind.Programa || v.Kind == Kind.Temporal) return v;

            string ext = "";
            int dot = n.LastIndexOf('.');
            if (dot > 0) ext = n.Substring(dot);

            switch (ext)
            {
                case ".dmp": case ".hdmp": case ".mdmp":
                    return new Verdict(Kind.Borrable, GroupDumps, "Volcado de memoria de un error. Se puede borrar sin problema.");
                case ".tmp": case ".temp":
                    return new Verdict(Kind.Borrable, GroupTempFiles, "Archivo temporal. Se puede borrar.");
                case ".log": case ".etl":
                    return new Verdict(Kind.Revisar, GroupLogs, "Archivo de registro (log). Normalmente se puede borrar.");
                case ".bak": case ".old":
                    return new Verdict(Kind.Revisar, GroupBackups, "Copia de respaldo. Revisá si todavía la necesitás.");
            }

            bool inDownloads = p.StartsWith(users + "\\", StringComparison.Ordinal) && (HasSegment(p, "downloads") || HasSegment(p, "descargas"));
            if (inDownloads)
            {
                switch (ext)
                {
                    case ".exe": case ".msi": case ".msix": case ".msixbundle": case ".appx":
                        return new Verdict(Kind.Borrable, GroupInstallers, "Instalador descargado. Si ya instalaste el programa, se puede borrar.");
                    case ".zip": case ".rar": case ".7z":
                        return new Verdict(Kind.Revisar, GroupArchives, "Archivo comprimido descargado. Si ya lo descomprimiste, se puede borrar.");
                }
            }
            if ((ext == ".iso" || (ext == ".img" && inDownloads)) && v.Kind != Kind.Apps) return new Verdict(Kind.Revisar, GroupIso, "Imagen de disco (ISO). Si ya la usaste, se puede borrar.");
            if ((ext == ".vhd" || ext == ".vhdx" || ext == ".vmdk" || ext == ".vdi") && v.Kind != Kind.Personal)
                return new Verdict(Kind.Revisar, GroupVirtualDisks, "Disco virtual (WSL, Docker, máquina virtual). Borralo desde la propia herramienta.");
            return v;
        }

        private static Verdict Common(string p)
        {
            if (p.Length == 2 && p[1] == ':')
                return new Verdict(Kind.Personal, "Raíz del disco.");
            foreach (var t in auto)
                if (Under(p, t.Key))
                    return new Verdict(Kind.Temporal, "Temporal: se borra solo al analizar (" + t.Value + ").");

            if (UnderRootChild(p, "$recycle.bin"))
                return new Verdict(Kind.Borrable, GroupRecycle, "Papelera de reciclaje.");
            if (UnderRootChild(p, "system volume information"))
                return new Verdict(Kind.Sistema, "Puntos de restauración de Windows.");
            if (UnderRootChild(p, "windows.old"))
                return new Verdict(Kind.Borrable, GroupWindowsOld, "Instalación anterior de Windows.");
            if (UnderRootChild(p, "$windows.~bt") || UnderRootChild(p, "$windows.~ws") || UnderRootChild(p, "$winreagent") || UnderRootChild(p, "$getcurrent"))
                return new Verdict(Kind.Borrable, GroupWindowsUpdate, "Restos de una actualización de Windows.");
            if (UnderRootChild(p, "$sysreset") || UnderRootChild(p, "recovery") || UnderRootChild(p, "boot") || UnderRootChild(p, "efi"))
                return new Verdict(Kind.Sistema, "Arranque y recuperación de Windows.");
            if (RootChild(p, "msocache"))
                return new Verdict(Kind.Programa, "Caché de instalación de Office.");
            if (UnderRootChild(p, "config.msi") || UnderRootChild(p, "perflogs") || UnderRootChild(p, "documents and settings"))
                return new Verdict(Kind.Sistema, "Carpeta interna de Windows.");
            if (UnderRootChild(p, "inetpub"))
                return new Verdict(Kind.Programa, "Servidor web IIS de Windows.");
            if (UnderRootChild(p, "onedrivetemp"))
                return new Verdict(Kind.Borrable, GroupAppCache, "Temporales de OneDrive.");

            if (p.Contains("\\steamapps\\shadercache") || p.Contains("\\steamapps\\downloading") || p.Contains("\\steamapps\\temp"))
                return new Verdict(Kind.Borrable, GroupGameCache, "Caché o descarga a medias de Steam. Se puede borrar con Steam cerrado.");
            foreach (string g in GameRoots)
                if (UnderRootChild(p, g) || (HasSegment(p, g) && !Under(p, users)))
                    return new Verdict(Kind.Programa, "Juego instalado. Desinstalalo desde su launcher.");
            if (p.Contains("\\steamapps\\common\\") || p.EndsWith("\\steamapps\\common", StringComparison.Ordinal))
                return new Verdict(Kind.Programa, "Juego de Steam. Desinstalalo desde Steam.");

            if (Under(p, win))
                return new Verdict(Kind.Sistema, "Archivo de Windows. No se toca.");

            if (Under(p, pf) || Under(p, pf86))
                return new Verdict(Kind.Programa, "Programa instalado. Se desinstala desde Configuración › Aplicaciones.");

            if (Under(p, pd))
            {
                if (Under(p, pd + "\\package cache"))
                    return new Verdict(Kind.Programa, "Caché de instaladores de programas.");
                if (Under(p, pd + "\\microsoft\\windows\\wer"))
                    return new Verdict(Kind.Borrable, GroupErrorReports, "Informes de errores de Windows.");
                if (Under(p, pd + "\\microsoft"))
                    return new Verdict(Kind.Sistema, "Datos de Windows.");
                return new Verdict(Kind.Apps, "Datos compartidos de programas.");
            }

            // node_modules: solo los de TUS proyectos. Los que están dentro de programas instalados
            // (VS Code, Discord, extensiones…) son parte del programa y no se tocan.
            if (HasSegment(p, "node_modules") && Under(p, users) && !p.Contains("\\appdata\\")
                && !p.Contains("\\resources\\app") && !p.Contains("\\extensions\\") && !HasSegment(p, ".vscode") && !HasSegment(p, ".cursor"))
                return new Verdict(Kind.Revisar, GroupNodeModules, "Dependencias de un proyecto de Node.js. Se recuperan con «npm install».");

            if (Under(p, users))
            {
                string rest = p.Length > users.Length + 1 ? p.Substring(users.Length + 1) : "";
                int slash = rest.IndexOf('\\');
                string inProfile = slash < 0 ? "" : rest.Substring(slash + 1);
                if (inProfile == "") return new Verdict(Kind.Personal, "Carpeta de usuario.");

                if (inProfile.StartsWith("appdata", StringComparison.Ordinal))
                {
                    if (inProfile.StartsWith("appdata\\local\\microsoft\\windows\\explorer", StringComparison.Ordinal))
                        return new Verdict(Kind.Borrable, GroupThumbs, "Caché de miniaturas del Explorador.");
                    if (IsDevCache(inProfile))
                        return new Verdict(Kind.Borrable, GroupDevCache, "Caché de herramientas de programación.");
                    if (IsAppCache(inProfile))
                        return new Verdict(Kind.Borrable, GroupAppCache, "Caché de una app. Se vuelve a crear sola.");
                    // Ojo: "Packages\...\LocalCache" NO es caché: muchas apps de la Tienda guardan ahí sus datos reales.
                    if (inProfile.StartsWith("appdata\\local\\docker", StringComparison.Ordinal) || inProfile.StartsWith("appdata\\local\\packages\\canonicalgrouplimited", StringComparison.Ordinal))
                        return new Verdict(Kind.Apps, "Datos de Docker/WSL.");
                    return new Verdict(Kind.Apps, "Datos y configuración de aplicaciones.");
                }
                if (inProfile.StartsWith(".nuget\\packages", StringComparison.Ordinal) || inProfile.StartsWith(".gradle\\caches", StringComparison.Ordinal) || inProfile.StartsWith(".m2\\repository", StringComparison.Ordinal)
                    || inProfile.StartsWith(".cargo\\registry", StringComparison.Ordinal) || inProfile.StartsWith(".npm\\_cacache", StringComparison.Ordinal)
                    || inProfile.StartsWith("go\\pkg\\mod", StringComparison.Ordinal))
                    return new Verdict(Kind.Borrable, GroupDevCache, "Caché de programación. Se vuelve a bajar cuando haga falta.");
                if (inProfile.StartsWith("android\\", StringComparison.Ordinal) || inProfile == "android" || inProfile.StartsWith(".android", StringComparison.Ordinal)
                    || inProfile.StartsWith("anaconda3", StringComparison.Ordinal) || inProfile.StartsWith("miniconda3", StringComparison.Ordinal))
                    return new Verdict(Kind.Apps, "Herramientas de programación (SDK, emuladores, entornos).");
                if (LooksTemp(inProfile))
                    return new Verdict(Kind.Revisar, GroupProgramTemp, "Carpeta temporal o de descarga de un programa.");
                if (inProfile.StartsWith("downloads", StringComparison.Ordinal) || inProfile.StartsWith("descargas", StringComparison.Ordinal))
                    return new Verdict(Kind.Revisar, GroupDownloads, "Descargas.");
                if (inProfile.StartsWith(".", StringComparison.Ordinal))
                    return new Verdict(Kind.Apps, "Configuración de una herramienta.");
                return new Verdict(Kind.Personal, "Tus archivos personales.");
            }

            if (p.Length > 3 && p[1] == ':')
                return new Verdict(Kind.Personal, "Archivos propios.");
            return new Verdict(Kind.Otro, "");
        }

        private static readonly string[] GameRoots =
        {
            "riot games", "epic games", "xboxgames", "ea games", "steamlibrary", "gog games", "ubisoft game launcher\\games", "battle.net\\games"
        };

        private static bool LooksTemp(string inProfile)
        {
            foreach (string seg in inProfile.Split('\\'))
            {
                if (seg == "tmp" || seg == "temp" || seg == ".tmp" || seg == "downloading" || seg.EndsWith("_tmp", StringComparison.Ordinal) || seg.EndsWith("-tmp", StringComparison.Ordinal) || seg.EndsWith(".tmp", StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        private static readonly string[] DevCacheMarkers =
        {
            "\\npm-cache", "\\pip\\cache", "\\yarn\\cache", "\\nuget\\v3-cache", "\\nuget\\plugins-cache", "\\pnpm\\store",
            "\\ms-playwright", "\\cypress\\cache", "\\composer\\cache", "\\go-build", "\\electron\\cache", "\\node-gyp\\cache"
        };

        private static readonly string[] AppCacheMarkers =
        {
            "\\discord\\cache", "\\discord\\code cache", "\\spotify\\data", "\\microsoft\\teams\\cache", "\\slack\\cache",
            "\\code\\cache", "\\code\\cacheddata", "\\code\\cachedextensionvsixs", "\\steam\\htmlcache", "\\epicgameslauncher\\saved\\webcache"
        };

        private static bool IsDevCache(string inProfile)
        {
            string s = "\\" + inProfile + "\\";
            foreach (string m in DevCacheMarkers) if (s.Contains(m + "\\")) return true;
            return false;
        }

        private static bool IsAppCache(string inProfile)
        {
            string s = "\\" + inProfile + "\\";
            foreach (string m in AppCacheMarkers) if (s.Contains(m + "\\")) return true;
            return s.Contains("\\cache\\") || s.Contains("\\caches\\") || s.Contains("\\gpucache\\") || s.Contains("\\code cache\\") || s.Contains("\\cache_data\\");
        }
    }
}
