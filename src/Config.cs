using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace GoCleaner
{
    /// <summary>
    /// Preferencias del usuario. Se guardan SOLO en esta PC (%APPDATA%\Gothy Software\GoCleaner\config.txt);
    /// no se envían a ningún lado.
    /// </summary>
    internal static class Config
    {
        public static string Theme = "auto";        // auto | light | dark
        public static bool AutoTemp = true;         // borrar temporales y cachés seguros al analizar
        public static bool AutoLeftovers = false;   // borrar restos de programas desinstalados sin preguntar
        public static bool AutoRecycle = false;     // vaciar la papelera al analizar
        public static readonly List<string> Exclusions = new List<string>();

        public static string Folder
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Gothy Software", "GoCleaner"); }
        }

        private static string FilePath { get { return Path.Combine(Folder, "config.txt"); } }

        public static string RegistryBackupFolder { get { return Path.Combine(Folder, "respaldos-del-registro"); } }

        public static void Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                Exclusions.Clear();
                foreach (string raw in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    int eq = raw.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = raw.Substring(0, eq).Trim(), v = raw.Substring(eq + 1).Trim();
                    switch (k)
                    {
                        case "theme": Theme = v; break;
                        case "autoTemp": AutoTemp = v == "1"; break;
                        case "autoLeftovers": AutoLeftovers = v == "1"; break;
                        case "autoRecycle": AutoRecycle = v == "1"; break;
                        case "exclude": if (v.Length > 0 && !Exclusions.Contains(v)) Exclusions.Add(v); break;
                    }
                }
            }
            catch { }
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Folder);
                var sb = new StringBuilder();
                sb.AppendLine("# Preferencias de GoCleaner (solo se usan en esta PC)");
                sb.AppendLine("theme=" + Theme);
                sb.AppendLine("autoTemp=" + (AutoTemp ? "1" : "0"));
                sb.AppendLine("autoLeftovers=" + (AutoLeftovers ? "1" : "0"));
                sb.AppendLine("autoRecycle=" + (AutoRecycle ? "1" : "0"));
                foreach (string e in Exclusions) sb.AppendLine("exclude=" + e);
                File.WriteAllText(FilePath, sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }

        public static bool IsExcluded(string path)
        {
            foreach (string e in Exclusions)
            {
                if (path.Equals(e, StringComparison.OrdinalIgnoreCase)) return true;
                if (path.Length > e.Length && path.StartsWith(e, StringComparison.OrdinalIgnoreCase) && (path[e.Length] == '\\' || e.EndsWith("\\"))) return true;
            }
            return false;
        }

        public static void AddExclusion(string path)
        {
            if (!Exclusions.Exists(x => x.Equals(path, StringComparison.OrdinalIgnoreCase))) Exclusions.Add(path);
            Save();
        }

        /// <summary>true si hay que usar el tema oscuro (respeta "auto" = lo que use Windows).</summary>
        public static bool IsDark()
        {
            if (Theme == "dark") return true;
            if (Theme == "light") return false;
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object v = k == null ? null : k.GetValue("AppsUseLightTheme");
                    return v is int && (int)v == 0;
                }
            }
            catch { return false; }
        }
    }
}
