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

        public Verdict(Kind k, string advice) { Kind = k; Advice = advice; }

        public string Tag { get { return Classifier.TagOf(Kind); } }
    }

    internal static class Classifier
    {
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
                case Kind.Sistema: return Color.FromRgb(248, 113, 113);
                case Kind.Programa: return Color.FromRgb(251, 146, 60);
                case Kind.Temporal: return Color.FromRgb(45, 212, 191);
                case Kind.Borrable: return Color.FromRgb(74, 222, 128);
                case Kind.Revisar: return Color.FromRgb(251, 191, 36);
                case Kind.Personal: return Color.FromRgb(96, 165, 250);
                case Kind.Apps: return Color.FromRgb(167, 139, 250);
                default: return Color.FromRgb(100, 116, 139);
            }
        }

        public static string DescOf(Kind k)
        {
            switch (k)
            {
                case Kind.Sistema: return "Windows, memoria virtual e hibernación";
                case Kind.Programa: return "Programas y juegos instalados";
                case Kind.Temporal: return "Temporales que siguen en uso";
                case Kind.Borrable: return "Cachés, volcados e instaladores viejos";
                case Kind.Revisar: return "Descargas, logs y respaldos";
                case Kind.Personal: return "Tus documentos, fotos y videos";
                case Kind.Apps: return "Configuración y datos de aplicaciones";
                default: return "Otros archivos";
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

        /// <summary>Devuelve "c:\" si p es la raíz de un disco + nombre de primer nivel coincide.</summary>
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
                if (n == "pagefile.sys") return new Verdict(Kind.Sistema, "Memoria virtual de Windows. No se borra: se ajusta en Sistema > Configuración avanzada > Rendimiento > Memoria virtual.");
                if (n == "hiberfil.sys") return new Verdict(Kind.Sistema, "Archivo de hibernación. Si no usás hibernar ni el inicio rápido, se elimina ejecutando 'powercfg /h off' como administrador.");
                if (n == "swapfile.sys") return new Verdict(Kind.Sistema, "Archivo de intercambio de Windows. No se borra.");
                if (n.StartsWith("dumpstack.log", StringComparison.Ordinal)) return new Verdict(Kind.Sistema, "Registro de arranque de Windows. Es chico y se regenera.");
            }

            Verdict v = Common(p);
            if (v.Kind == Kind.Sistema || v.Kind == Kind.Programa || v.Kind == Kind.Temporal) return v;

            string ext = "";
            int dot = n.LastIndexOf('.');
            if (dot > 0) ext = n.Substring(dot);

            switch (ext)
            {
                case ".dmp": case ".hdmp": case ".mdmp":
                    return new Verdict(Kind.Borrable, "Volcado de memoria de un error. Se puede borrar sin problema.");
                case ".tmp": case ".temp":
                    return new Verdict(Kind.Borrable, "Archivo temporal. Se puede borrar si el programa que lo creó está cerrado.");
                case ".log": case ".etl":
                    return new Verdict(Kind.Revisar, "Archivo de registro (log). Normalmente se puede borrar.");
                case ".bak": case ".old":
                    return new Verdict(Kind.Revisar, "Copia de respaldo. Revisá si todavía la necesitás.");
            }

            bool inDownloads = p.StartsWith(users + "\\", StringComparison.Ordinal) && HasSegment(p, "downloads");
            if (inDownloads)
            {
                switch (ext)
                {
                    case ".exe": case ".msi": case ".msix": case ".iso": case ".img":
                        return new Verdict(Kind.Borrable, "Instalador descargado. Si ya instalaste el programa, se puede borrar.");
                    case ".zip": case ".rar": case ".7z":
                        return new Verdict(Kind.Revisar, "Archivo comprimido descargado. Si ya lo descomprimiste, se puede borrar.");
                }
            }
            if (ext == ".iso" && v.Kind != Kind.Apps) return new Verdict(Kind.Revisar, "Imagen de disco (ISO). Si ya la usaste, se puede borrar.");
            if ((ext == ".vhd" || ext == ".vhdx" || ext == ".vmdk" || ext == ".vdi") && v.Kind != Kind.Personal)
                return new Verdict(Kind.Revisar, "Disco virtual (WSL, Docker, máquina virtual). Borrarlo elimina esa máquina/distro: hacelo desde la propia herramienta.");
            return v;
        }

        private static Verdict Common(string p)
        {
            if (p.Length == 2 && p[1] == ':')
                return new Verdict(Kind.Personal, "Raíz del disco. Mirá abajo qué ocupa más espacio y qué se puede borrar.");
            foreach (var t in auto)
                if (Under(p, t.Key))
                    return new Verdict(Kind.Temporal, "Temporal: se elimina automáticamente al analizar (" + t.Value + "). Lo que queda está en uso o es muy reciente.");

            if (UnderRootChild(p, "$recycle.bin"))
                return new Verdict(Kind.Borrable, "Papelera de reciclaje. Se puede vaciar (activá 'Vaciar papelera' o hacelo desde el escritorio).");
            if (UnderRootChild(p, "system volume information"))
                return new Verdict(Kind.Sistema, "Puntos de restauración y datos internos de Windows. Se administran desde 'Protección del sistema'.");
            if (UnderRootChild(p, "windows.old"))
                return new Verdict(Kind.Borrable, "Instalación anterior de Windows. Se borra desde Configuración > Sistema > Almacenamiento > Archivos temporales > 'Instalaciones anteriores de Windows'.");
            if (UnderRootChild(p, "$windows.~bt") || UnderRootChild(p, "$windows.~ws") || UnderRootChild(p, "$winreagent") || UnderRootChild(p, "$getcurrent"))
                return new Verdict(Kind.Borrable, "Restos de una actualización de Windows. Se borran con el Liberador de espacio (cleanmgr) > Limpiar archivos del sistema.");
            if (UnderRootChild(p, "$sysreset") || UnderRootChild(p, "recovery") || UnderRootChild(p, "boot") || UnderRootChild(p, "efi"))
                return new Verdict(Kind.Sistema, "Archivos de arranque/recuperación de Windows. No borrar.");
            if (RootChild(p, "msocache"))
                return new Verdict(Kind.Programa, "Caché de instalación de Office. Borrarlo impide reparar Office sin el instalador.");
            if (UnderRootChild(p, "config.msi") || UnderRootChild(p, "perflogs") || UnderRootChild(p, "documents and settings"))
                return new Verdict(Kind.Sistema, "Carpeta interna de Windows. No borrar.");
            if (UnderRootChild(p, "inetpub"))
                return new Verdict(Kind.Programa, "Servidor web IIS de Windows. Se quita desde 'Características de Windows'.");
            if (UnderRootChild(p, "onedrivetemp"))
                return new Verdict(Kind.Borrable, "Temporales de OneDrive. Se pueden borrar con OneDrive cerrado.");

            foreach (string g in GameRoots)
                if (UnderRootChild(p, g) || (HasSegment(p, g) && !Under(p, users)))
                    return new Verdict(Kind.Programa, "Juego instalado. Para liberar espacio, desinstalalo desde su launcher (Steam, Riot, Epic, Xbox…), no borres la carpeta a mano.");
            if (p.Contains("\\steamapps\\common\\") || p.EndsWith("\\steamapps\\common", StringComparison.Ordinal))
                return new Verdict(Kind.Programa, "Juego de Steam. Desinstalalo desde Steam > Biblioteca para liberar el espacio.");
            if (p.Contains("\\steamapps\\shadercache") || p.Contains("\\steamapps\\downloading") || p.Contains("\\steamapps\\temp"))
                return new Verdict(Kind.Borrable, "Caché/descarga temporal de Steam. Se puede borrar con Steam cerrado.");

            if (Under(p, win))
            {
                if (Under(p, win + "\\winsxs"))
                    return new Verdict(Kind.Sistema, "Almacén de componentes de Windows (su tamaño real es menor: usa enlaces). NO borrar. Se reduce con: DISM /Online /Cleanup-Image /StartComponentCleanup");
                if (Under(p, win + "\\installer"))
                    return new Verdict(Kind.Sistema, "Caché de instaladores MSI. NO borrar a mano: rompe desinstalaciones y actualizaciones de programas.");
                if (Under(p, win + "\\logs"))
                    return new Verdict(Kind.Revisar, "Registros de Windows. Los viejos se pueden borrar con el Liberador de espacio.");
                if (Under(p, win + "\\softwaredistribution"))
                    return new Verdict(Kind.Sistema, "Windows Update. Las descargas viejas se limpian solas al analizar; el resto no se toca.");
                return new Verdict(Kind.Sistema, "Archivo de Windows. No borrar.");
            }

            if (Under(p, pf) || Under(p, pf86))
            {
                if (HasSegment(p, "windowsapps"))
                    return new Verdict(Kind.Programa, "App de Microsoft Store. Se desinstala desde Configuración > Aplicaciones.");
                return new Verdict(Kind.Programa, "Programa instalado. Para liberar espacio, desinstalalo desde Configuración > Aplicaciones (no borres la carpeta).");
            }

            if (Under(p, pd))
            {
                if (Under(p, pd + "\\package cache"))
                    return new Verdict(Kind.Programa, "Caché de instaladores de programas. Borrarlo puede romper reparaciones y desinstalaciones.");
                if (Under(p, pd + "\\microsoft\\windows\\wer"))
                    return new Verdict(Kind.Borrable, "Informes de errores de Windows. Se pueden borrar.");
                if (Under(p, pd + "\\microsoft"))
                    return new Verdict(Kind.Sistema, "Datos de Windows y de Microsoft. No borrar.");
                return new Verdict(Kind.Apps, "Datos compartidos de programas. Sólo borrar si desinstalaste el programa al que pertenecen.");
            }

            if (HasSegment(p, "node_modules"))
                return new Verdict(Kind.Borrable, "Dependencias de Node.js. Se regeneran con 'npm install': se pueden borrar en proyectos que no estés usando.");

            if (Under(p, users))
            {
                string rest = p.Length > users.Length + 1 ? p.Substring(users.Length + 1) : "";
                int slash = rest.IndexOf('\\');
                string inProfile = slash < 0 ? "" : rest.Substring(slash + 1);
                if (inProfile == "") return new Verdict(Kind.Personal, "Carpeta de usuario.");

                if (inProfile.StartsWith("appdata", StringComparison.Ordinal))
                {
                    if (IsDevOrAppCache(inProfile))
                        return new Verdict(Kind.Borrable, "Caché regenerable. Se puede borrar con el programa cerrado (se vuelve a crear sola).");
                    if (inProfile.StartsWith("appdata\\local\\packages", StringComparison.Ordinal) && HasSegment(p, "localcache"))
                        return new Verdict(Kind.Borrable, "Caché de una app de la Tienda. Se puede borrar con la app cerrada.");
                    if (inProfile.StartsWith("appdata\\local\\docker", StringComparison.Ordinal) || inProfile.StartsWith("appdata\\local\\packages\\canonicalgrouplimited", StringComparison.Ordinal))
                        return new Verdict(Kind.Revisar, "Datos de Docker/WSL. Liberá espacio desde la herramienta (p. ej. 'docker system prune').");
                    if (inProfile.StartsWith("appdata\\local\\microsoft\\windows\\explorer", StringComparison.Ordinal))
                        return new Verdict(Kind.Borrable, "Caché de miniaturas. Se puede limpiar con el Liberador de espacio.");
                    return new Verdict(Kind.Apps, "Datos y configuración de aplicaciones. No borrar salvo que sepas de qué programa es.");
                }
                if (inProfile.StartsWith(".nuget\\packages", StringComparison.Ordinal) || inProfile.StartsWith(".gradle\\caches", StringComparison.Ordinal) || inProfile.StartsWith(".m2\\repository", StringComparison.Ordinal)
                    || inProfile.StartsWith(".cargo\\registry", StringComparison.Ordinal) || inProfile.StartsWith(".cache", StringComparison.Ordinal) || inProfile.StartsWith(".npm", StringComparison.Ordinal)
                    || inProfile.StartsWith("go\\pkg\\mod", StringComparison.Ordinal))
                    return new Verdict(Kind.Borrable, "Caché de desarrollo. Se puede borrar: se vuelve a descargar cuando haga falta.");
                if (LooksTemp(inProfile))
                    return new Verdict(Kind.Revisar, "Parece una carpeta temporal o de descarga de un programa ('tmp', 'temp', 'downloading'). Probablemente se puede borrar si ese programa no está trabajando.");
                if (inProfile.StartsWith("downloads", StringComparison.Ordinal))
                    return new Verdict(Kind.Revisar, "Descargas. Revisá si todavía lo necesitás: suele haber instaladores y archivos olvidados.");
                if (inProfile.StartsWith(".", StringComparison.Ordinal) )
                    return new Verdict(Kind.Apps, "Configuración/datos de una herramienta.");
                return new Verdict(Kind.Personal, "Tus archivos personales. Vos decidís si se borran.");
            }

            if (p.Length > 3 && p[1] == ':')
                return new Verdict(Kind.Personal, "Archivos propios u otros datos. Vos decidís si se borran.");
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

        private static readonly string[] CacheMarkers =
        {
            "\\npm-cache", "\\pip\\cache", "\\yarn\\cache", "\\nuget\\v3-cache", "\\nuget\\plugins-cache", "\\pnpm\\store",
            "\\discord\\cache", "\\discord\\code cache", "\\spotify\\data", "\\microsoft\\teams\\cache",
            "\\slack\\cache", "\\code\\cache", "\\code\\cacheddata", "\\code\\cachedextensionvsixs",
            "\\steam\\htmlcache", "\\epicgameslauncher\\saved\\webcache", "\\electron\\cache", "\\ms-playwright",
            "\\cypress\\cache", "\\composer\\cache", "\\go-build", "\\temp\\"
        };

        private static bool IsDevOrAppCache(string inProfile)
        {
            string s = "\\" + inProfile + "\\";
            foreach (string m in CacheMarkers)
                if (s.Contains(m + "\\") || s.Contains(m)) return true;
            if (s.Contains("\\cache\\") || s.Contains("\\caches\\") || s.Contains("\\gpucache\\") || s.Contains("\\code cache\\"))
                return true;
            return false;
        }
    }
}
