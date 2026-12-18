using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace GoCleaner
{
    internal enum ItemType { File, Dir, RegKey, Shortcut, UninstallEntry }

    internal enum DeleteMode { Permanent, RecycleBin }

    /// <summary>Algo concreto que se puede borrar (archivo, carpeta, clave del registro, acceso directo…).</summary>
    public sealed class CleanItem : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        private bool isChecked;

        public string Title { get; set; }
        public string Detail { get; set; }
        public long Size { get; set; }
        public string SizeText { get { return Size > 0 ? Fmt.Size(Size) : ""; } }
        public CleanGroup Group { get; set; }
        internal ItemType Type;
        internal string Path;          // ruta de archivo/carpeta, o clave del registro "HKCU\Software\X"
        internal DirNode Node;
        internal FileEntry FileNode;
        internal Microsoft.Win32.RegistryHive Hive;
        internal Microsoft.Win32.RegistryView View;
        internal string SubKey;

        public bool IsChecked
        {
            get { return isChecked; }
            set
            {
                if (isChecked == value) return;
                isChecked = value;
                Raise("IsChecked");
                if (Group != null) Group.ItemChanged();
            }
        }

        internal void SetSilently(bool v)
        {
            isChecked = v;
            Raise("IsChecked");
        }

        private void Raise(string p) { var h = PropertyChanged; if (h != null) h(this, new PropertyChangedEventArgs(p)); }
    }

    /// <summary>Un grupo de cosas parecidas que se borran juntas (ej. "Cachés de aplicaciones").</summary>
    public sealed class CleanGroup : INotifyPropertyChanged
    {
        public const int MaxShown = 250;
        public event PropertyChangedEventHandler PropertyChanged;
        private bool expanded;

        public string Title { get; set; }
        public string Description { get; set; }
        public string Glyph { get; set; }
        public Brush Color { get; set; }
        public Brush Back { get; set; }
        public List<CleanItem> Items { get; private set; }
        internal DeleteMode Mode;
        internal string Key;

        public CleanGroup() { Items = new List<CleanItem>(); }

        public IEnumerable<CleanItem> ShownItems { get { return Items.Take(MaxShown); } }

        public string MoreText
        {
            get { return Items.Count > MaxShown ? "… y " + Fmt.Count(Items.Count - MaxShown) + " más (también se incluyen)" : ""; }
        }

        public Visibility MoreVisibility { get { return expanded && Items.Count > MaxShown ? Visibility.Visible : Visibility.Collapsed; } }

        public long TotalSize { get { return Items.Sum(i => i.Size); } }
        public long SelectedSize { get { return Items.Where(i => i.IsChecked).Sum(i => i.Size); } }
        public int SelectedCount { get { return Items.Count(i => i.IsChecked); } }

        public string SizeText
        {
            get
            {
                long t = TotalSize;
                return t > 0 ? Fmt.Size(t) : Fmt.Count(Items.Count) + (Items.Count == 1 ? " elemento" : " elementos");
            }
        }

        public string CountText
        {
            get
            {
                int sel = SelectedCount;
                string n = Items.Count == 1 ? "1 elemento" : Fmt.Count(Items.Count) + " elementos";
                if (sel == Items.Count) return n + " · todos marcados";
                if (sel == 0) return n + " · ninguno marcado";
                return n + " · " + Fmt.Count(sel) + " marcados";
            }
        }

        public string ModeText
        {
            get { return Mode == DeleteMode.RecycleBin ? "Va a la papelera de reciclaje" : "Se borra definitivamente"; }
        }

        public bool? IsChecked
        {
            get
            {
                int sel = SelectedCount;
                if (sel == 0) return false;
                if (sel == Items.Count) return true;
                return null;
            }
            set
            {
                bool v = value ?? false;
                foreach (var i in Items) i.SetSilently(v);
                ItemChanged();
            }
        }

        public bool IsExpanded
        {
            get { return expanded; }
            set
            {
                expanded = value;
                Raise("IsExpanded");
                Raise("ItemsVisibility");
                Raise("MoreVisibility");
                Raise("ChevronGlyph");
            }
        }

        public Visibility ItemsVisibility { get { return expanded ? Visibility.Visible : Visibility.Collapsed; } }
        public string ChevronGlyph { get { return expanded ? "" : ""; } }

        internal event Action Changed;

        internal void ItemChanged()
        {
            Raise("IsChecked");
            Raise("CountText");
            var c = Changed;
            if (c != null) c();
        }

        internal void Refresh()
        {
            foreach (var p in new[] { "IsChecked", "CountText", "SizeText", "ShownItems", "MoreText", "MoreVisibility" }) Raise(p);
            var c = Changed;
            if (c != null) c();
        }

        private void Raise(string p) { var h = PropertyChanged; if (h != null) h(this, new PropertyChangedEventArgs(p)); }
    }

    /// <summary>Una acción de Windows con botón (vaciar papelera, desactivar hibernación…).</summary>
    public sealed class ActionItem : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        private bool done;
        private string buttonText;

        public string Glyph { get; set; }
        public string Title { get; set; }
        public string Detail { get; set; }
        public string SizeText { get; set; }
        public Brush Color { get; set; }
        public Brush Back { get; set; }
        public string ConfirmTitle { get; set; }
        public string ConfirmText { get; set; }
        public long Size { get; set; }
        internal Func<string> Run;   // devuelve null si salió bien, o un mensaje de error

        public string ButtonText
        {
            get { return done ? "Hecho" : buttonText; }
            set { buttonText = value; Raise("ButtonText"); }
        }

        public bool IsDone
        {
            get { return done; }
            set { done = value; Raise("IsDone"); Raise("CanRun"); Raise("ButtonText"); }
        }

        public bool CanRun { get { return !done; } }

        private void Raise(string p) { var h = PropertyChanged; if (h != null) h(this, new PropertyChangedEventArgs(p)); }
    }

    /// <summary>Arma los grupos de cada paso a partir del árbol analizado.</summary>
    internal static class PlanBuilder
    {
        private static readonly HashSet<string> SpecialGroups = new HashSet<string>
        {
            Classifier.GroupRecycle, Classifier.GroupWindowsOld, Classifier.GroupWindowsUpdate
        };

        public sealed class Result
        {
            public List<CleanGroup> Borrable = new List<CleanGroup>();
            public List<CleanGroup> Review = new List<CleanGroup>();
            public List<CleanGroup> Large = new List<CleanGroup>();
            public long RecycleBinSize;
            public long WindowsOldSize;
            public long HiberfilSize;
            public long WinSxSSize;
        }

        public static Result Build(List<DirNode> roots, Func<Kind, Brush> color, Func<Kind, Brush> back)
        {
            var r = new Result();
            var borrable = new Dictionary<string, CleanGroup>();
            var review = new Dictionary<string, CleanGroup>();
            var large = new List<CleanItem>();
            string winsxs = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "WinSxS");

            foreach (var root in roots)
            {
                foreach (var f in root.BigFiles)
                    if (f.Name.Equals("hiberfil.sys", StringComparison.OrdinalIgnoreCase)) r.HiberfilSize += f.Size;
                Walk(root, root.Name, r, borrable, review, large, winsxs);
            }

            var sxs = Leftovers.FindNode(roots, winsxs);
            if (sxs != null) r.WinSxSSize = sxs.Size;

            foreach (var g in borrable.Values) Finish(g, Kind.Borrable, DeleteMode.Permanent, true, color, back);
            foreach (var g in review.Values)
            {
                // Temporales de programas y logs: recomendados y se borran directo (pueden ser enormes para la papelera).
                // node_modules: se borra directo (miles de archivos), pero no viene marcado.
                bool recommended = g.Key == Classifier.GroupProgramTemp || g.Key == Classifier.GroupLogs;
                bool permanent = recommended || g.Key == Classifier.GroupNodeModules;
                Finish(g, Kind.Revisar, permanent ? DeleteMode.Permanent : DeleteMode.RecycleBin, recommended, color, back);
            }
            r.Borrable = borrable.Values.Where(g => g.Items.Count > 0).OrderByDescending(g => g.TotalSize).ToList();
            r.Review = review.Values.Where(g => g.Items.Count > 0).OrderByDescending(g => g.TotalSize).ToList();

            if (large.Count > 0)
            {
                var g = new CleanGroup
                {
                    Key = "large", Title = "Tus archivos más grandes", Glyph = "",
                    Description = "Videos, juegos guardados, copias de seguridad… Marcá solo lo que ya no necesites."
                };
                foreach (var it in large.OrderByDescending(x => x.Size).Take(60)) { it.Group = g; g.Items.Add(it); }
                Finish(g, Kind.Personal, DeleteMode.RecycleBin, false, color, back);
                r.Large.Add(g);
            }
            return r;
        }

        private static void Finish(CleanGroup g, Kind k, DeleteMode mode, bool check, Func<Kind, Brush> color, Func<Kind, Brush> back)
        {
            g.Mode = mode;
            g.Color = color(k);
            g.Back = back(k);
            if (g.Glyph == null) g.Glyph = Classifier.GlyphOf(g.Key);
            if (g.Description == null) g.Description = Classifier.GroupDescription(g.Key);
            g.Items.Sort((a, b) => b.Size.CompareTo(a.Size));
            foreach (var i in g.Items) i.SetSilently(check);
        }

        private static CleanGroup GroupFor(Dictionary<string, CleanGroup> map, string key)
        {
            CleanGroup g;
            if (!map.TryGetValue(key, out g))
            {
                g = new CleanGroup { Key = key, Title = key };
                map[key] = g;
            }
            return g;
        }

        private static void Add(Dictionary<string, CleanGroup> map, string key, CleanItem it)
        {
            var g = GroupFor(map, key);
            it.Group = g;
            g.Items.Add(it);
        }

        private static CleanItem DirItem(DirNode d, string path)
        {
            return new CleanItem { Title = FriendlyName(path, d.Name), Detail = path, Size = d.Size, Type = ItemType.Dir, Path = path, Node = d };
        }

        /// <summary>"C:\Users\x\AppData\Roaming\discord\Cache" → "discord · Cache" (para que se entienda de qué app es).</summary>
        internal static string FriendlyName(string path, string name)
        {
            string[] parts = path.Split('\\');
            for (int i = 0; i < parts.Length - 1; i++)
            {
                if (!parts[i].Equals("AppData", StringComparison.OrdinalIgnoreCase) || i + 2 >= parts.Length) continue;
                int k = i + 2; // AppData\<Local|Roaming|LocalLow>\<app>
                if (k < parts.Length && (parts[k].Equals("Packages", StringComparison.OrdinalIgnoreCase) || parts[k].Equals("Programs", StringComparison.OrdinalIgnoreCase)) && k + 1 < parts.Length) k++;
                if (k >= parts.Length) break;
                string app = parts[k];
                int us = app.LastIndexOf('_');
                if (us > 0 && app.Length - us > 8) app = app.Substring(0, us);        // quita el sufijo de las apps de la Tienda
                int dot = app.IndexOf('.');
                if (dot > 0 && dot < app.Length - 1 && char.IsDigit(app[0])) app = app.Substring(dot + 1); // "5319275A.WhatsAppDesktop"
                return app.Equals(name, StringComparison.OrdinalIgnoreCase) || k == parts.Length - 1 ? app : app + " · " + name;
            }
            string parent = parts.Length >= 2 ? parts[parts.Length - 2] : "";
            return parent.Length > 0 && parent.Length > 3 ? parent + " · " + name : name;
        }

        private static CleanItem FileItem(FileEntry f, string path)
        {
            return new CleanItem { Title = f.Name, Detail = path, Size = f.Size, Type = ItemType.File, Path = path, FileNode = f };
        }

        private static void Walk(DirNode d, string path, Result r, Dictionary<string, CleanGroup> borrable,
            Dictionary<string, CleanGroup> review, List<CleanItem> large, string winsxs)
        {
            if (d.Reparse || Config.IsExcluded(path)) return;
            var v = Classifier.ForDir(path);

            if (path.Equals(winsxs, StringComparison.OrdinalIgnoreCase)) { r.WinSxSSize = d.Size; return; }

            if (v.Kind == Kind.Borrable && d.Parent != null)
            {
                if (v.Group == Classifier.GroupRecycle) { r.RecycleBinSize += d.Size; return; }
                if (v.Group == Classifier.GroupWindowsOld) { r.WindowsOldSize += d.Size; return; }
                if (SpecialGroups.Contains(v.Group)) return;
                if (d.Size > 0) Add(borrable, v.Group, DirItem(d, path));
                return;
            }
            if (v.Kind == Kind.Temporal || v.Kind == Kind.Sistema) return;

            if (v.Kind == Kind.Revisar && d.Parent != null)
            {
                if ((v.Group == Classifier.GroupProgramTemp || v.Group == Classifier.GroupNodeModules) && d.Size > 0)
                {
                    Add(review, v.Group, DirItem(d, path));
                    return;
                }
                if (v.Group == Classifier.GroupDownloads && IsDownloadsRoot(path))
                {
                    foreach (var f in d.BigFiles)
                    {
                        string fp = Native.Join(path, f.Name);
                        if (Config.IsExcluded(fp)) continue;
                        var fv = Classifier.ForFile(fp, f.Name);
                        if (fv.Kind == Kind.Borrable) Add(borrable, fv.Group, FileItem(f, fp));
                        else Add(review, Classifier.GroupDownloads, FileItem(f, fp));
                    }
                    foreach (var c in d.Children)
                    {
                        string cp = Native.Join(path, c.Name);
                        if (!c.Reparse && c.Size >= 10L * 1024 * 1024 && !Config.IsExcluded(cp))
                            Add(review, Classifier.GroupDownloads, DirItem(c, cp));
                    }
                    return;
                }
            }

            // Archivos sueltos de esta carpeta
            bool personalArea = v.Kind == Kind.Personal || v.Kind == Kind.Revisar;
            foreach (var f in d.BigFiles)
            {
                string fp = Native.Join(path, f.Name);
                var fv = Classifier.ForFile(fp, f.Name);
                if (fv.Kind == Kind.Borrable && fv.Group != null && !SpecialGroups.Contains(fv.Group))
                {
                    if (!Config.IsExcluded(fp)) Add(borrable, fv.Group, FileItem(f, fp));
                }
                else if (fv.Kind == Kind.Revisar && fv.Group != null && fv.Group != Classifier.GroupVirtualDisks)
                {
                    if (!Config.IsExcluded(fp) && f.Size >= 5L * 1024 * 1024) Add(review, fv.Group, FileItem(f, fp));
                }
                else if (personalArea && fv.Kind == Kind.Personal && f.Size >= 300L * 1024 * 1024)
                {
                    if (!Config.IsExcluded(fp)) large.Add(FileItem(f, fp));
                }
            }

            if (v.Kind == Kind.Programa) return; // dentro de programas/juegos no se busca más
            foreach (var c in d.Children) Walk(c, Native.Join(path, c.Name), r, borrable, review, large, winsxs);
        }

        private static bool IsDownloadsRoot(string path)
        {
            string name = System.IO.Path.GetFileName(path.TrimEnd('\\'));
            return name.Equals("Downloads", StringComparison.OrdinalIgnoreCase) || name.Equals("Descargas", StringComparison.OrdinalIgnoreCase);
        }
    }
}
