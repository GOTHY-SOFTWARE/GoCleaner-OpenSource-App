using System;
using System.Collections.Generic;
using System.IO;

namespace GoCleaner
{
    /// <summary>Una ubicación que siempre se puede vaciar sin riesgo.</summary>
    internal sealed class CleanTarget
    {
        public string Label;
        public string Path;
        public double MinAgeHours;   // sólo se borra lo que no se tocó en estas horas
        public bool IsFile;
    }

    internal sealed class CleanResult
    {
        public string Label;
        public string Path;
        public long Bytes;
        public int Deleted;
        public int Skipped;   // en uso / sin permiso
        public int Recent;    // demasiado nuevo, se deja por seguridad
    }

    internal static class Cleaner
    {
        public const string RecycleLabel = "Papelera de reciclaje";

        public static volatile string Status = "";
        public static volatile bool Cancel;

        private static readonly string[][] PerUser =
        {
            new[] { "Temporales de usuario", @"AppData\Local\Temp", "24" },
            new[] { "Caché de Internet de Windows", @"AppData\Local\Microsoft\Windows\INetCache", "0" },
            new[] { "Volcados de errores de aplicaciones", @"AppData\Local\CrashDumps", "0" },
            new[] { "Informes de errores (usuario)", @"AppData\Local\Microsoft\Windows\WER", "0" },
            new[] { "Caché de sombreadores DirectX", @"AppData\Local\D3DSCache", "0" },
            new[] { "Caché de sombreadores NVIDIA", @"AppData\Local\NVIDIA\DXCache", "0" },
            new[] { "Caché de sombreadores NVIDIA", @"AppData\Local\NVIDIA\GLCache", "0" },
            new[] { "Caché de sombreadores AMD", @"AppData\Local\AMD\DxCache", "0" },
            new[] { "Caché de sombreadores AMD", @"AppData\Local\AMD\DxcCache", "0" },
            new[] { "Caché de sombreadores AMD", @"AppData\Local\AMD\GLCache", "0" },
        };

        // Navegadores basados en Chromium: carpeta "User Data" relativa a AppData\Local
        private static readonly string[][] Chromium =
        {
            new[] { "Google Chrome", @"Google\Chrome\User Data" },
            new[] { "Microsoft Edge", @"Microsoft\Edge\User Data" },
            new[] { "Brave", @"BraveSoftware\Brave-Browser\User Data" },
            new[] { "Vivaldi", @"Vivaldi\User Data" },
            new[] { "Opera", @"Opera Software\Opera Stable" },
            new[] { "Opera GX", @"Opera Software\Opera GX Stable" },
        };

        private static readonly string[] ChromiumCacheDirs = { "Cache", "Code Cache", "GPUCache", "DawnGraphiteCache", "DawnWebGPUCache" };

        public static List<CleanTarget> GetTargets()
        {
            var list = new List<CleanTarget>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string pd = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);

            AddDir(list, seen, "Temporales de Windows", System.IO.Path.Combine(win, "Temp"), 24);
            AddDir(list, seen, "Descargas viejas de Windows Update", System.IO.Path.Combine(win, @"SoftwareDistribution\Download"), 24);
            AddDir(list, seen, "Caché de Optimización de distribución", System.IO.Path.Combine(win, @"ServiceProfiles\NetworkService\AppData\Local\Microsoft\Windows\DeliveryOptimization\Cache"), 0);
            AddDir(list, seen, "Informes de errores de Windows", System.IO.Path.Combine(pd, @"Microsoft\Windows\WER\ReportArchive"), 0);
            AddDir(list, seen, "Informes de errores de Windows", System.IO.Path.Combine(pd, @"Microsoft\Windows\WER\ReportQueue"), 0);
            AddDir(list, seen, "Informes de errores de Windows", System.IO.Path.Combine(pd, @"Microsoft\Windows\WER\Temp"), 0);
            AddDir(list, seen, "Minivolcados de pantallazos azules", System.IO.Path.Combine(win, "Minidump"), 0);
            AddFile(list, seen, "Volcado de memoria completo", System.IO.Path.Combine(win, "MEMORY.DMP"));

            foreach (string profile in UserProfiles())
            {
                foreach (var t in PerUser)
                    AddDir(list, seen, t[0], System.IO.Path.Combine(profile, t[1]), double.Parse(t[2]));

                string local = System.IO.Path.Combine(profile, @"AppData\Local");
                foreach (var b in Chromium)
                {
                    string userData = System.IO.Path.Combine(local, b[1]);
                    if (!Directory.Exists(userData)) continue;
                    AddDir(list, seen, "Caché de " + b[0], System.IO.Path.Combine(userData, "ShaderCache"), 0);
                    AddDir(list, seen, "Caché de " + b[0], System.IO.Path.Combine(userData, "GrShaderCache"), 0);
                    var profileDirs = new List<string> { userData };
                    try { profileDirs.AddRange(Directory.GetDirectories(userData)); } catch { }
                    foreach (string prof in profileDirs)
                        foreach (string c in ChromiumCacheDirs)
                            AddDir(list, seen, "Caché de " + b[0], System.IO.Path.Combine(prof, c), 0);
                }

                string ff = System.IO.Path.Combine(local, @"Mozilla\Firefox\Profiles");
                if (Directory.Exists(ff))
                {
                    try
                    {
                        foreach (string prof in Directory.GetDirectories(ff))
                        {
                            AddDir(list, seen, "Caché de Firefox", System.IO.Path.Combine(prof, "cache2"), 0);
                            AddDir(list, seen, "Caché de Firefox", System.IO.Path.Combine(prof, "startupCache"), 0);
                        }
                    }
                    catch { }
                }
            }

            string myTemp = System.IO.Path.GetTempPath().TrimEnd('\\');
            AddDir(list, seen, "Temporales de usuario", myTemp, 24);
            return list;
        }

        public static IEnumerable<string> UserProfiles()
        {
            string users = System.IO.Path.GetDirectoryName(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
            var result = new List<string>();
            if (string.IsNullOrEmpty(users)) return result;
            try
            {
                foreach (var di in new DirectoryInfo(users).GetDirectories())
                {
                    if ((di.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                    string n = di.Name.ToLowerInvariant();
                    if (n == "default" || n == "default user" || n == "public" || n == "all users") continue;
                    if (Directory.Exists(System.IO.Path.Combine(di.FullName, @"AppData\Local"))) result.Add(di.FullName);
                }
            }
            catch
            {
                result.Add(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
            }
            return result;
        }

        private static void AddDir(List<CleanTarget> list, HashSet<string> seen, string label, string path, double age)
        {
            if (!seen.Add(path)) return;
            try
            {
                var di = new DirectoryInfo(path);
                if (!di.Exists) return;
                if ((di.Attributes & FileAttributes.ReparsePoint) != 0) return; // nunca seguir enlaces
            }
            catch { return; }
            list.Add(new CleanTarget { Label = label, Path = path, MinAgeHours = age });
        }

        private static void AddFile(List<CleanTarget> list, HashSet<string> seen, string label, string path)
        {
            if (!seen.Add(path) || !File.Exists(path)) return;
            list.Add(new CleanTarget { Label = label, Path = path, IsFile = true });
        }

        /// <summary>Limpia todas las ubicaciones. Con dryRun=true sólo calcula lo que se borraría.</summary>
        public static List<CleanResult> Run(List<CleanTarget> targets, bool emptyRecycleBin, bool dryRun)
        {
            Cancel = false;
            var results = new List<CleanResult>();
            foreach (var t in targets)
            {
                if (Cancel) break;
                Status = t.Label;
                var r = new CleanResult { Label = t.Label, Path = t.Path };
                DateTime cutoff = DateTime.Now.AddHours(-t.MinAgeHours);
                if (t.IsFile) CleanFile(t.Path, r, dryRun);
                else CleanDir(t.Path, cutoff, r, dryRun);
                if (r.Bytes > 0 || r.Deleted > 0 || r.Skipped > 0 || r.Recent > 0) results.Add(r);
            }
            if (emptyRecycleBin && !Cancel)
            {
                Status = RecycleLabel;
                var info = new SHQUERYRBINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(SHQUERYRBINFO)) };
                if (Native.SHQueryRecycleBinW(null, ref info) == 0 && info.i64NumItems > 0)
                {
                    var r = new CleanResult { Label = RecycleLabel, Path = "Todas las unidades" };
                    bool ok = dryRun || Native.SHEmptyRecycleBinW(IntPtr.Zero, null, 0x1 | 0x2 | 0x4) == 0;
                    if (ok) { r.Bytes = info.i64Size; r.Deleted = (int)info.i64NumItems; }
                    else r.Skipped = (int)info.i64NumItems;
                    results.Add(r);
                }
            }
            Status = "";
            return results;
        }

        private static void CleanFile(string path, CleanResult r, bool dryRun)
        {
            try
            {
                var fi = new FileInfo(path);
                if (!fi.Exists) return;
                long size = fi.Length;
                if (dryRun || TryDelete(path, (uint)fi.Attributes)) { r.Bytes += size; r.Deleted++; }
                else r.Skipped++;
            }
            catch { r.Skipped++; }
        }

        private static void CleanDir(string dir, DateTime cutoff, CleanResult r, bool dryRun)
        {
            if (Cancel) return;
            var subdirs = new List<string>();
            WIN32_FIND_DATA d;
            IntPtr h = Native.FindFirstFileExW(Native.LongPath(Native.Join(dir, "*")), 1, out d, 0, IntPtr.Zero, 2);
            if (h == Native.INVALID) return;
            try
            {
                do
                {
                    string name = d.cFileName;
                    if (name == "." || name == "..") continue;
                    string full = Native.Join(dir, name);
                    if ((d.dwFileAttributes & Native.ATTR_DIRECTORY) != 0)
                    {
                        // Los enlaces/junctions NO se siguen: podrían apuntar fuera de la carpeta temporal.
                        if ((d.dwFileAttributes & Native.ATTR_REPARSE) == 0) subdirs.Add(full);
                        continue;
                    }
                    DateTime created = Native.FileTime(d.ftCreationLow, d.ftCreationHigh);
                    DateTime written = Native.FileTime(d.ftWriteLow, d.ftWriteHigh);
                    DateTime newest = created > written ? created : written;
                    long size = Native.Size(ref d);
                    if (newest > cutoff) { r.Recent++; continue; }
                    if (dryRun || TryDelete(full, d.dwFileAttributes)) { r.Bytes += size; r.Deleted++; }
                    else r.Skipped++;
                } while (Native.FindNextFileW(h, out d));
            }
            finally
            {
                Native.FindClose(h);
            }

            foreach (string sub in subdirs)
            {
                CleanDir(sub, cutoff, r, dryRun);
                if (!dryRun) Native.RemoveDirectoryW(Native.LongPath(sub)); // sólo funciona si quedó vacía
            }
        }

        private static bool TryDelete(string path, uint attrs)
        {
            string lp = Native.LongPath(path);
            if ((attrs & Native.ATTR_READONLY) != 0) Native.SetFileAttributesW(lp, Native.ATTR_NORMAL);
            return Native.DeleteFileW(lp);
        }
    }
}
