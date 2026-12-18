using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace GoCleaner
{
    // ---------------- Modelos para la interfaz (públicos para el enlace de datos) ----------------
    public sealed class DriveItem
    {
        public string Path { get; set; }
        public string Glyph { get; set; }
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public string UsedText { get; set; }
        public string FreeText { get; set; }
        public double BarWidth { get; set; }
        public Brush BarBrush { get; set; }
        public bool IsChecked { get; set; }
    }

    public sealed class ItemRow
    {
        public string Name { get; set; }
        public string Glyph { get; set; }
        public Brush GlyphBrush { get; set; }
        public string SizeText { get; set; }
        public string FilesText { get; set; }
        public string DateText { get; set; }
        public string Folder { get; set; }
        public string Category { get; set; }
        public Brush CategoryBrush { get; set; }
        public Brush CategoryBack { get; set; }
        public string Advice { get; set; }
        public double BarWidth { get; set; }
        public Brush BarBrush { get; set; }
        public string PctText { get; set; }
        public object Item { get; set; }
        public long Size { get; set; }
    }

    public sealed class DistRow
    {
        public string Name { get; set; }
        public string Desc { get; set; }
        public string SizeText { get; set; }
        public string PctText { get; set; }
        public Brush Brush { get; set; }
    }

    public sealed class TipRow
    {
        public string Glyph { get; set; }
        public string Title { get; set; }
        public string Detail { get; set; }
        public string SizeText { get; set; }
        public Brush Brush { get; set; }
        public Brush Back { get; set; }
    }

    internal sealed class MainUI
    {
        private const string GFolder = "", GFile = "", GFiles = "", GDrive = "", GFolderAdd = "";
        private const double BarMax = 110;

        public readonly Window Win;
        private readonly ItemsControl drivesList, distList, tipsList;
        private readonly Button btnScan, btnAddFolder, btnUp;
        private readonly TextBlock scanLabel, scanGlyph, progPhase, progPath, progCount;
        private readonly CheckBox swClean, swRecycle;
        private readonly FrameworkElement progressPanel, resultsPanel, emptyState;
        private readonly Border progTrack, progBar, distHost, adviceTagBorder, frame;
        private readonly Grid distBar;
        private readonly TextBlock statFreed, statFreedSub, statScanned, statScannedSub, statFiles, statFilesSub, statTime, distTotal;
        private readonly TextBlock folderSummary, adviceTag, adviceText, advicePath, cleanTotal, cleanSub;
        private readonly StackPanel crumbs;
        private readonly ListView folderList, filesList, typesList, cleanList;
        private readonly FrameworkElement[] pages;
        private readonly RadioButton[] navs;
        private readonly DispatcherTimer timer;

        private readonly List<DriveItem> drives = new List<DriveItem>();
        private List<DirNode> roots = new List<DirNode>();
        private List<FileEntry> topFiles = new List<FileEntry>();
        private List<CleanResult> cleanResults = new List<CleanResult>();
        private Scanner scanner;
        private volatile string phase = "";
        private readonly Stopwatch watch = new Stopwatch();
        private bool running;
        private DirNode currentDir;
        private int page;

        private static readonly Dictionary<Kind, Brush> kindBrush = new Dictionary<Kind, Brush>();
        private static readonly Dictionary<Kind, Brush> kindBack = new Dictionary<Kind, Brush>();

        public MainUI()
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("GoCleaner.MainWindow.xaml"))
                Win = (Window)XamlReader.Load(s);

            frame = F<Border>("Frame");
            drivesList = F<ItemsControl>("DrivesList");
            distList = F<ItemsControl>("DistList");
            tipsList = F<ItemsControl>("TipsList");
            btnScan = F<Button>("BtnScan");
            btnAddFolder = F<Button>("BtnAddFolder");
            btnUp = F<Button>("BtnUp");
            scanLabel = F<TextBlock>("ScanLabel");
            scanGlyph = F<TextBlock>("ScanGlyph");
            progPhase = F<TextBlock>("ProgPhase");
            progPath = F<TextBlock>("ProgPath");
            progCount = F<TextBlock>("ProgCount");
            swClean = F<CheckBox>("SwClean");
            swRecycle = F<CheckBox>("SwRecycle");
            progressPanel = F<FrameworkElement>("ProgressPanel");
            resultsPanel = F<FrameworkElement>("ResultsPanel");
            emptyState = F<FrameworkElement>("EmptyState");
            progTrack = F<Border>("ProgTrack");
            progBar = F<Border>("ProgBar");
            distHost = F<Border>("DistHost");
            distBar = F<Grid>("DistBar");
            adviceTagBorder = F<Border>("AdviceTagBorder");
            statFreed = F<TextBlock>("StatFreed");
            statFreedSub = F<TextBlock>("StatFreedSub");
            statScanned = F<TextBlock>("StatScanned");
            statScannedSub = F<TextBlock>("StatScannedSub");
            statFiles = F<TextBlock>("StatFiles");
            statFilesSub = F<TextBlock>("StatFilesSub");
            statTime = F<TextBlock>("StatTime");
            distTotal = F<TextBlock>("DistTotal");
            folderSummary = F<TextBlock>("FolderSummary");
            adviceTag = F<TextBlock>("AdviceTag");
            adviceText = F<TextBlock>("AdviceText");
            advicePath = F<TextBlock>("AdvicePath");
            cleanTotal = F<TextBlock>("CleanTotal");
            cleanSub = F<TextBlock>("CleanSub");
            crumbs = F<StackPanel>("Crumbs");
            folderList = F<ListView>("FolderList");
            filesList = F<ListView>("FilesList");
            typesList = F<ListView>("TypesList");
            cleanList = F<ListView>("CleanList");
            pages = new[] { F<FrameworkElement>("PageHome"), F<FrameworkElement>("PageFolders"), F<FrameworkElement>("PageFiles"), F<FrameworkElement>("PageTypes"), F<FrameworkElement>("PageClean") };
            navs = new[] { F<RadioButton>("NavHome"), F<RadioButton>("NavFolders"), F<RadioButton>("NavFiles"), F<RadioButton>("NavTypes"), F<RadioButton>("NavClean") };

            // Ventana
            F<Button>("BtnMin").Click += delegate { Win.WindowState = WindowState.Minimized; };
            F<Button>("BtnMax").Click += delegate { Win.WindowState = Win.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized; };
            F<Button>("BtnClose").Click += delegate { Win.Close(); };
            Win.StateChanged += delegate
            {
                bool max = Win.WindowState == WindowState.Maximized;
                frame.Margin = max ? new Thickness(7) : new Thickness(0);
                F<Button>("BtnMax").Content = max ? "" : "";
            };
            Win.Closing += delegate { CancelScan(); };
            Win.Loaded += delegate
            {
                var wa = SystemParameters.WorkArea;
                if (Win.ActualHeight > wa.Height || Win.ActualWidth > wa.Width) Win.WindowState = WindowState.Maximized;
            };

            for (int i = 0; i < navs.Length; i++)
            {
                int idx = i;
                navs[i].Checked += delegate { ShowPage(idx); };
            }

            btnScan.Click += delegate { if (running) CancelScan(); else StartScan(); };
            btnAddFolder.Click += delegate { AddFolder(); };
            btnUp.Click += delegate { if (currentDir != null && currentDir.Parent != null) ShowFolder(currentDir.Parent); };
            F<Button>("BtnEmptyScan").Click += delegate { navs[0].IsChecked = true; };
            F<Button>("BtnRepo").Click += delegate { OpenRepo(); };
            F<Border>("HomeBadge").MouseLeftButtonUp += delegate { OpenRepo(); };

            folderList.MouseDoubleClick += delegate { OpenRow(folderList.SelectedItem as ItemRow); };
            folderList.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter) OpenRow(folderList.SelectedItem as ItemRow);
                else if (e.Key == Key.Back && currentDir != null && currentDir.Parent != null) ShowFolder(currentDir.Parent);
            };
            folderList.SelectionChanged += delegate { ShowAdvice(folderList.SelectedItem as ItemRow); };
            filesList.MouseDoubleClick += delegate { Reveal(filesList.SelectedItem as ItemRow); };
            foreach (var lv in new[] { folderList, filesList })
            {
                AttachMenu(lv);
                var l = lv;
                l.KeyDown += (s, e) => { if (e.Key == Key.Delete) RecycleSelected(l); };
            }
            folderList.SizeChanged += delegate { FitColumns(folderList, new double[] { 0.6, 0, 0, 0, 0, 0, 0.4 }); };
            filesList.SizeChanged += delegate { FitColumns(filesList, new double[] { 0.34, 0, 0, 0, 0.36, 0.30 }); };
            typesList.SizeChanged += delegate { FitColumns(typesList, new double[] { 0.5, 0, 0, 0, 0.5 }); };
            cleanList.SizeChanged += delegate { FitColumns(cleanList, new double[] { 0.45, 0, 0, 0, 0.55 }); };

            timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
            timer.Tick += delegate { UpdateProgress(); };

            var targets = Cleaner.GetTargets();
            Classifier.Init(targets);
            LoadDrives();
            ShowPage(0);
        }

        public const string RepoUrl = "https://github.com/GOTHY-SOFTWARE/gocleaner-opensource";

        private void OpenRepo()
        {
            try { Process.Start(new ProcessStartInfo(RepoUrl) { UseShellExecute = true }); }
            catch { MessageBox.Show(Win, RepoUrl, "GoCleaner"); }
        }

        private T F<T>(string name) where T : class
        {
            var o = Win.FindName(name) as T;
            if (o == null) throw new InvalidOperationException("Falta el control " + name);
            return o;
        }

        private static Brush KindBrush(Kind k)
        {
            Brush b;
            if (!kindBrush.TryGetValue(k, out b))
            {
                b = new SolidColorBrush(Classifier.ColorOf(k));
                b.Freeze();
                kindBrush[k] = b;
            }
            return b;
        }

        private static Brush KindBack(Kind k)
        {
            Brush b;
            if (!kindBack.TryGetValue(k, out b))
            {
                Color c = Classifier.ColorOf(k);
                b = new SolidColorBrush(Color.FromArgb(38, c.R, c.G, c.B));
                b.Freeze();
                kindBack[k] = b;
            }
            return b;
        }

        private static Brush Solid(byte r, byte g, byte b)
        {
            var br = new SolidColorBrush(Color.FromRgb(r, g, b));
            br.Freeze();
            return br;
        }

        // =============================================================
        // Navegación
        // =============================================================
        private void ShowPage(int i)
        {
            page = i;
            if (!navs[i].IsChecked.GetValueOrDefault()) navs[i].IsChecked = true;
            bool hasData = roots.Count > 0;
            for (int p = 0; p < pages.Length; p++)
                pages[p].Visibility = p == i && (i == 0 || hasData) ? Visibility.Visible : Visibility.Collapsed;
            emptyState.Visibility = i != 0 && !hasData ? Visibility.Visible : Visibility.Collapsed;
        }

        public void SelectPage(int i) { ShowPage(i); }

        /// <summary>Reparte el ancho sobrante entre las columnas flexibles (con su peso) para que nada quede cortado.</summary>
        private static void FitColumns(ListView lv, double[] weights)
        {
            var gv = lv.View as GridView;
            if (gv == null || gv.Columns.Count != weights.Length || lv.ActualWidth <= 0) return;
            double fixedW = 0, totalWeight = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                if (weights[i] > 0) totalWeight += weights[i];
                else fixedW += gv.Columns[i].Width;
            }
            double free = Math.Max(0, lv.ActualWidth - fixedW - 28);
            for (int i = 0; i < weights.Length; i++)
                if (weights[i] > 0) gv.Columns[i].Width = Math.Max(140, free * weights[i] / totalWeight);
        }

        // =============================================================
        // Unidades
        // =============================================================
        private void LoadDrives()
        {
            drives.Clear();
            foreach (var d in DriveInfo.GetDrives())
            {
                try
                {
                    if (!d.IsReady || (d.DriveType != DriveType.Fixed && d.DriveType != DriveType.Removable)) continue;
                    long used = d.TotalSize - d.TotalFreeSpace;
                    double f = d.TotalSize > 0 ? (double)used / d.TotalSize : 0;
                    bool sys = d.Name.Equals(Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows)), StringComparison.OrdinalIgnoreCase);
                    drives.Add(new DriveItem
                    {
                        Path = d.Name,
                        Glyph = GDrive,
                        Title = (string.IsNullOrEmpty(d.VolumeLabel) ? (sys ? "Disco del sistema" : "Disco local") : d.VolumeLabel) + " (" + d.Name.TrimEnd('\\') + ")",
                        Subtitle = d.DriveType == DriveType.Removable ? "Extraíble" : sys ? "Windows instalado acá" : "Disco interno",
                        UsedText = Fmt.Size(used) + " usados",
                        FreeText = Fmt.Size(d.TotalFreeSpace) + " libres",
                        BarWidth = Math.Max(4, 228 * f),
                        BarBrush = f > 0.9 ? Solid(248, 113, 113) : f > 0.75 ? Solid(251, 191, 36) : (Brush)Win.FindResource("AccentGrad"),
                        IsChecked = d.DriveType == DriveType.Fixed
                    });
                }
                catch { }
            }
            RefreshDrives();
        }

        private void RefreshDrives()
        {
            drivesList.ItemsSource = null;
            drivesList.ItemsSource = drives;
        }

        private void AddFolder()
        {
            using (var dlg = new System.Windows.Forms.FolderBrowserDialog { Description = "Elegí una carpeta para analizar", ShowNewFolderButton = false })
            {
                if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
                string p = dlg.SelectedPath;
                drives.Add(new DriveItem
                {
                    Path = p, Glyph = GFolder, Title = Path.GetFileName(p.TrimEnd('\\')), Subtitle = p,
                    UsedText = "Carpeta", FreeText = "", BarWidth = 0, BarBrush = Brushes.Transparent, IsChecked = true
                });
                RefreshDrives();
            }
        }

        // =============================================================
        // Análisis
        // =============================================================
        private void StartScan()
        {
            var paths = drives.Where(d => d.IsChecked).Select(d => d.Path).ToList();
            if (paths.Count == 0)
            {
                MessageBox.Show(Win, "Marcá al menos un disco o una carpeta.", "GoCleaner", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            bool clean = swClean.IsChecked.GetValueOrDefault(), recycle = swRecycle.IsChecked.GetValueOrDefault();
            SetRunning(true);
            cleanResults = new List<CleanResult>();
            scanner = null;
            var sc = new Scanner();
            var t = new Thread(() =>
            {
                var cr = new List<CleanResult>();
                if (clean || recycle)
                {
                    phase = "Eliminando temporales y cachés";
                    cr = Cleaner.Run(clean ? Cleaner.GetTargets() : new List<CleanTarget>(), recycle, false);
                }
                cleanResults = cr;
                phase = "Analizando";
                scanner = sc;
                var nodes = new DirNode[paths.Count];
                Parallel.For(0, paths.Count, i => { nodes[i] = sc.ScanRoot(paths[i]); });
                var list = nodes.Where(n => n != null).ToList();
                var summary = Summarize(list);
                try { Win.Dispatcher.BeginInvoke(new Action(() => Finished(sc, list, summary))); } catch { }
            });
            t.IsBackground = true;
            t.Start();
        }

        /// <summary>Análisis sincrónico, sin limpieza (modo de prueba para capturas).</summary>
        public void RunSyncForTest(List<string> paths)
        {
            var sc = new Scanner();
            watch.Restart();
            var nodes = paths.Select(p => sc.ScanRoot(p)).ToList();
            var summary = Summarize(nodes);
            watch.Stop();
            Finished(sc, nodes, summary);
        }

        private void CancelScan()
        {
            Cleaner.Cancel = true;
            var sc = scanner;
            if (sc != null) sc.Cancel = true;
            phase = "Cancelando";
        }

        private void SetRunning(bool on)
        {
            running = on;
            scanLabel.Text = on ? "Cancelar" : "Analizar ahora";
            scanGlyph.Text = on ? "" : "";
            btnScan.Background = on ? Solid(220, 38, 38) : (Brush)Win.FindResource("AccentGrad");
            btnAddFolder.IsEnabled = !on;
            drivesList.IsEnabled = !on;
            swClean.IsEnabled = !on;
            swRecycle.IsEnabled = !on;
            progressPanel.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
            var tt = (TranslateTransform)progBar.RenderTransform;
            if (on)
            {
                resultsPanel.Visibility = Visibility.Collapsed;
                progPhase.Text = "Preparando…";
                progPath.Text = "";
                progCount.Text = "";
                watch.Restart();
                timer.Start();
                Win.Dispatcher.BeginInvoke(new Action(() =>
                {
                    double w = Math.Max(400, progTrack.ActualWidth);
                    var anim = new DoubleAnimation(-progBar.Width, w, TimeSpan.FromSeconds(1.5)) { RepeatBehavior = RepeatBehavior.Forever };
                    anim.EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut };
                    tt.BeginAnimation(TranslateTransform.XProperty, anim);
                }), DispatcherPriority.Loaded);
            }
            else
            {
                watch.Stop();
                timer.Stop();
                tt.BeginAnimation(TranslateTransform.XProperty, null);
            }
        }

        private void UpdateProgress()
        {
            var sc = scanner;
            if (sc == null)
            {
                progPhase.Text = phase + "…";
                progPath.Text = Cleaner.Status;
                progCount.Text = Fmt.Duration(watch.Elapsed);
                return;
            }
            progPhase.Text = phase + "…  " + Fmt.Size(Interlocked.Read(ref sc.BytesScanned));
            progCount.Text = Fmt.Count(Interlocked.Read(ref sc.FilesScanned)) + " archivos  ·  " + Fmt.Duration(watch.Elapsed);
            progPath.Text = sc.CurrentPath;
        }

        // ---- Resumen por categoría ----
        internal sealed class Summary
        {
            public long[] KindSizes = new long[Enum.GetValues(typeof(Kind)).Length];
        }

        internal static Summary Summarize(List<DirNode> nodes)
        {
            var s = new Summary();
            var work = new List<KeyValuePair<DirNode, string>>();
            foreach (var n in nodes)
            {
                // Archivos propios de la raíz + cada carpeta de primer nivel en paralelo
                var v = Classifier.ForDir(n.Name);
                s.KindSizes[(int)v.Kind] += n.SmallFilesSize;
                foreach (var f in n.BigFiles) s.KindSizes[(int)Classifier.ForFile(Native.Join(n.Name, f.Name), f.Name).Kind] += f.Size;
                foreach (var c in n.Children) if (!c.Reparse) work.Add(new KeyValuePair<DirNode, string>(c, Native.Join(n.Name, c.Name)));
            }
            object gate = new object();
            Parallel.ForEach(work, kv =>
            {
                var local = new long[s.KindSizes.Length];
                Accumulate(kv.Key, kv.Value, local);
                lock (gate) for (int i = 0; i < local.Length; i++) s.KindSizes[i] += local[i];
            });
            return s;
        }

        private static void Accumulate(DirNode d, string path, long[] sums)
        {
            var v = Classifier.ForDir(path);
            sums[(int)v.Kind] += d.SmallFilesSize;
            foreach (var f in d.BigFiles) sums[(int)Classifier.ForFile(Native.Join(path, f.Name), f.Name).Kind] += f.Size;
            foreach (var c in d.Children) if (!c.Reparse) Accumulate(c, Native.Join(path, c.Name), sums);
        }

        private void Finished(Scanner sc, List<DirNode> nodes, Summary summary)
        {
            SetRunning(false);
            scanner = sc;
            roots = nodes;
            topFiles = sc.TopFiles();
            long freed = cleanResults.Sum(r => r.Bytes);
            long total = nodes.Sum(n => n.Size);

            statFreed.Text = Fmt.Size(freed);
            statFreedSub.Text = cleanResults.Count == 0 ? "limpieza automática desactivada" : Fmt.Count(cleanResults.Sum(r => r.Deleted)) + " archivos temporales borrados";
            statScanned.Text = Fmt.Size(total);
            statScannedSub.Text = nodes.Count == 1 ? "en " + nodes[0].Name.TrimEnd('\\') : "en " + nodes.Count + " ubicaciones";
            statFiles.Text = Fmt.Count(sc.FilesScanned);
            statFilesSub.Text = "en " + Fmt.Count(sc.DirsScanned) + " carpetas" + (sc.DeniedDirs > 0 ? " · " + sc.DeniedDirs + " sin acceso" : "");
            statTime.Text = Fmt.Duration(watch.Elapsed);
            statTimeSub.Text = sc.Cancel ? "cancelado · resultados parciales" : "limpieza + análisis";

            BuildDistribution(summary, total);
            BuildTips(summary);
            BuildFiles();
            BuildTypes(sc);
            BuildClean();
            resultsPanel.Visibility = Visibility.Visible;
            if (roots.Count > 0) ShowFolder(roots[0]);
            ShowPage(page);
        }

        private TextBlock statTimeSub { get { return F<TextBlock>("StatTimeSub"); } }

        private void BuildDistribution(Summary s, long total)
        {
            var order = new[] { Kind.Sistema, Kind.Programa, Kind.Personal, Kind.Apps, Kind.Revisar, Kind.Borrable, Kind.Temporal, Kind.Otro };
            var rows = new List<DistRow>();
            distBar.ColumnDefinitions.Clear();
            distBar.Children.Clear();
            double t = Math.Max(1, s.KindSizes.Sum());
            foreach (var k in order)
            {
                long v = s.KindSizes[(int)k];
                if (v <= 0) continue;
                rows.Add(new DistRow { Name = Classifier.TagOf(k), Desc = Classifier.DescOf(k), SizeText = Fmt.Size(v), PctText = Fmt.Pct(v / t), Brush = KindBrush(k) });
                distBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(v / t, 0.004), GridUnitType.Star) });
                var seg = new Border { Background = KindBrush(k), Margin = new Thickness(0, 0, 2, 0), ToolTip = Classifier.TagOf(k) + ": " + Fmt.Size(v) };
                Grid.SetColumn(seg, distBar.ColumnDefinitions.Count - 1);
                distBar.Children.Add(seg);
            }
            distList.ItemsSource = rows;
            distTotal.Text = Fmt.Size(total) + " en total";
            distHost.SizeChanged -= ClipDist;
            distHost.SizeChanged += ClipDist;
            ClipDist(null, null);
        }

        private void ClipDist(object sender, SizeChangedEventArgs e)
        {
            distBar.Clip = new RectangleGeometry(new Rect(0, 0, distHost.ActualWidth, distHost.ActualHeight), 7, 7);
        }

        private void BuildTips(Summary s)
        {
            var tips = new List<TipRow>();
            Brush green = KindBrush(Kind.Borrable), amber = KindBrush(Kind.Revisar), blue = KindBrush(Kind.Personal), red = KindBrush(Kind.Sistema);
            Brush greenB = KindBack(Kind.Borrable), amberB = KindBack(Kind.Revisar), blueB = KindBack(Kind.Personal), redB = KindBack(Kind.Sistema);

            long borrable = s.KindSizes[(int)Kind.Borrable];
            if (borrable > 50L * 1024 * 1024)
                tips.Add(new TipRow { Glyph = "", Title = "Cachés y archivos borrables", Detail = "Cachés de apps, volcados e instaladores descargados. Buscalos con la etiqueta «Borrable».", SizeText = Fmt.Size(borrable), Brush = green, Back = greenB });

            foreach (var root in roots)
            {
                var hib = root.Parent == null ? root.BigFiles.FirstOrDefault(f => f.Name.Equals("hiberfil.sys", StringComparison.OrdinalIgnoreCase)) : null;
                if (hib != null && hib.Size > 1024L * 1024 * 1024)
                    tips.Add(new TipRow { Glyph = "", Title = "Desactivar la hibernación", Detail = "Si no usás hibernar, ejecutá «powercfg /h off» como administrador.", SizeText = Fmt.Size(hib.Size), Brush = blue, Back = blueB });
                var old = root.Children.FirstOrDefault(c => c.Name.Equals("Windows.old", StringComparison.OrdinalIgnoreCase));
                if (old != null && old.Size > 0)
                    tips.Add(new TipRow { Glyph = "", Title = "Borrar Windows.old", Detail = "Configuración › Sistema › Almacenamiento › Archivos temporales › Instalaciones anteriores.", SizeText = Fmt.Size(old.Size), Brush = green, Back = greenB });
                var bin = root.Children.FirstOrDefault(c => c.Name.Equals("$Recycle.Bin", StringComparison.OrdinalIgnoreCase));
                if (bin != null && bin.Size > 100L * 1024 * 1024)
                    tips.Add(new TipRow { Glyph = "", Title = "Vaciar la papelera", Detail = "Activá «Vaciar papelera» y volvé a analizar.", SizeText = Fmt.Size(bin.Size), Brush = green, Back = greenB });
                var winsxs = FindPath(root, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "WinSxS"));
                if (winsxs != null && winsxs.Size > 10L * 1024 * 1024 * 1024)
                    tips.Add(new TipRow { Glyph = "", Title = "Reducir componentes de Windows", Detail = "DISM /Online /Cleanup-Image /StartComponentCleanup (como administrador).", SizeText = "", Brush = red, Back = redB });
            }
            long downloads = 0;
            foreach (var root in roots)
                foreach (string prof in Cleaner.UserProfiles())
                {
                    var d = FindPath(root, Path.Combine(prof, "Downloads"));
                    if (d != null) downloads += d.Size;
                }
            if (downloads > 1024L * 1024 * 1024)
                tips.Add(new TipRow { Glyph = "", Title = "Revisá tus Descargas", Detail = "Suele haber instaladores y archivos que ya no usás.", SizeText = Fmt.Size(downloads), Brush = amber, Back = amberB });
            long revisar = s.KindSizes[(int)Kind.Revisar];
            if (revisar > 500L * 1024 * 1024 && tips.Count < 5)
                tips.Add(new TipRow { Glyph = "", Title = "Archivos para revisar", Detail = "Logs, respaldos y carpetas temporales de programas.", SizeText = Fmt.Size(revisar), Brush = amber, Back = amberB });
            if (tips.Count == 0)
                tips.Add(new TipRow { Glyph = "", Title = "¡Todo en orden!", Detail = "No encontramos nada grande para liberar además de los temporales.", SizeText = "", Brush = green, Back = greenB });
            tipsList.ItemsSource = tips.Take(5).ToList();
        }

        private static DirNode FindPath(DirNode root, string path)
        {
            string rp = root.Name.TrimEnd('\\');
            if (!path.StartsWith(rp + "\\", StringComparison.OrdinalIgnoreCase)) return null;
            var n = root;
            foreach (string part in path.Substring(rp.Length + 1).Split('\\'))
            {
                n = n.Children.FirstOrDefault(c => c.Name.Equals(part, StringComparison.OrdinalIgnoreCase));
                if (n == null) return null;
            }
            return n;
        }

        // =============================================================
        // Carpetas
        // =============================================================
        private void ShowFolder(DirNode d)
        {
            currentDir = d;
            double total = Math.Max(1, d.Size);
            var rows = new List<ItemRow>();
            string dpath = d.FullPath;
            foreach (var c in d.Children)
            {
                string path = Native.Join(dpath, c.Name);
                var v = Classifier.ForDir(path);
                string note = c.Reparse ? "Acceso directo del sistema (junction) a otra carpeta: no se cuenta para no duplicar." : c.Denied ? "Sin permiso de lectura. " + v.Advice : v.Advice;
                rows.Add(MakeRow(c.Name, GFolder, c.Size, total, v, note, c, Fmt.Count(c.Files), Fmt.Date(c.Modified), null));
            }
            foreach (var f in d.BigFiles)
            {
                var v = Classifier.ForFile(Native.Join(dpath, f.Name), f.Name);
                rows.Add(MakeRow(f.Name, GFile, f.Size, total, v, v.Advice, f, "", Fmt.Date(f.Modified), null));
            }
            if (d.SmallFilesCount > 0)
            {
                var v = Classifier.ForDir(dpath);
                rows.Add(MakeRow(Fmt.Count(d.SmallFilesCount) + (d.SmallFilesCount == 1 ? " archivo" : " archivos") + " de menos de 1 MB", GFiles, d.SmallFilesSize, total, v, v.Advice, null, Fmt.Count(d.SmallFilesCount), "", null));
            }
            rows.Sort((a, b) => b.Size.CompareTo(a.Size));
            folderList.ItemsSource = rows;
            ScrollTop(folderList);
            folderSummary.Text = Fmt.Size(d.Size) + "  ·  " + Fmt.Count(d.Files) + " archivos  ·  " + Fmt.Count(d.Dirs) + " carpetas";
            BuildCrumbs(d);
            var dv = Classifier.ForDir(dpath);
            SetAdvice(dv, dv.Advice, dpath);
            btnUp.IsEnabled = d.Parent != null;
        }

        private static void ScrollTop(ListView lv)
        {
            lv.SelectedItem = null;
            DependencyObject o = lv;
            while (o != null && !(o is ScrollViewer))
                o = VisualTreeHelper.GetChildrenCount(o) > 0 ? VisualTreeHelper.GetChild(o, 0) : null;
            var sv = o as ScrollViewer;
            if (sv != null) sv.ScrollToTop();
        }

        private ItemRow MakeRow(string name, string glyph, long size, double total, Verdict v, string advice, object item, string files, string date, string folder)
        {
            double f = size / total;
            return new ItemRow
            {
                Name = name, Glyph = glyph, GlyphBrush = glyph == GFile ? Solid(138, 149, 174) : Solid(250, 204, 21),
                Size = size, SizeText = Fmt.Size(size), FilesText = files, DateText = date, Folder = folder,
                Category = v.Tag, CategoryBrush = KindBrush(v.Kind), CategoryBack = KindBack(v.Kind),
                Advice = advice, BarWidth = Math.Max(f > 0 ? 3 : 0, BarMax * Math.Min(1, f)), BarBrush = KindBrush(v.Kind), PctText = Fmt.Pct(f), Item = item
            };
        }

        private void BuildCrumbs(DirNode d)
        {
            crumbs.Children.Clear();
            var chain = new List<DirNode>();
            for (var x = d; x != null; x = x.Parent) chain.Insert(0, x);
            for (int i = 0; i < chain.Count; i++)
            {
                var node = chain[i];
                if (i > 0) crumbs.Children.Add(new TextBlock { Text = "", FontFamily = (FontFamily)Win.FindResource("IconFont"), FontSize = 9, Foreground = Solid(78, 89, 117), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2, 0, 2, 0) });
                var b = new Button { Content = node.Parent == null ? node.Name.TrimEnd('\\') : node.Name, Style = (Style)Win.FindResource("Crumb") };
                if (i == chain.Count - 1) { b.Foreground = Brushes.White; b.FontWeight = FontWeights.SemiBold; }
                b.Click += delegate { ShowFolder(node); };
                crumbs.Children.Add(b);
            }
        }

        private void ShowAdvice(ItemRow r)
        {
            if (r == null) return;
            string path = PathOf(r);
            if (path == null) return;
            var v = r.Item is FileEntry ? Classifier.ForFile(path, ((FileEntry)r.Item).Name) : Classifier.ForDir(path);
            SetAdvice(v, r.Advice, path);
        }

        private void SetAdvice(Verdict v, string text, string path)
        {
            adviceTag.Text = v.Tag;
            adviceTag.Foreground = KindBrush(v.Kind);
            adviceTagBorder.Background = KindBack(v.Kind);
            adviceText.Text = string.IsNullOrEmpty(text) ? "Sin recomendaciones especiales." : text;
            advicePath.Text = path;
        }

        private void OpenRow(ItemRow r)
        {
            if (r == null) return;
            var d = r.Item as DirNode;
            if (d != null && !d.Reparse) ShowFolder(d);
            else if (r.Item is FileEntry) Reveal(r);
        }

        // =============================================================
        // Otras listas
        // =============================================================
        private void BuildFiles()
        {
            var rows = new List<ItemRow>();
            double max = topFiles.Count > 0 ? Math.Max(1, topFiles[0].Size) : 1;
            foreach (var f in topFiles)
            {
                string folder = f.Parent.FullPath;
                var v = Classifier.ForFile(Native.Join(folder, f.Name), f.Name);
                var row = MakeRow(f.Name, GFile, f.Size, max, v, v.Advice, f, "", Fmt.Date(f.Modified), folder);
                row.PctText = "";
                rows.Add(row);
            }
            filesList.ItemsSource = rows;
        }

        private static readonly string[] TypeGlyphs = { "", "", "", "", "", "", "", "", "", "", "", "" };
        private static readonly string[] TypeExamples =
        {
            "mp4, mkv, avi, mov…", "jpg, png, heic, psd, raw…", "mp3, wav, flac…", "pdf, docx, xlsx, pptx, txt…", "zip, rar, 7z…",
            "iso, msi, wim, appx…", "exe, dll, sys…", "vhdx, vmdk, sqlite, pst…", "tmp, log, dmp, bak…", "código, json, pdb, librerías…",
            "wad, pak, package, assets…", "archivos sin extensión conocida"
        };
        private static readonly Color[] Palette =
        {
            Color.FromRgb(244, 114, 182), Color.FromRgb(192, 132, 252), Color.FromRgb(129, 140, 248), Color.FromRgb(96, 165, 250),
            Color.FromRgb(34, 211, 238), Color.FromRgb(45, 212, 191), Color.FromRgb(251, 146, 60), Color.FromRgb(250, 204, 21),
            Color.FromRgb(74, 222, 128), Color.FromRgb(167, 139, 250), Color.FromRgb(248, 113, 113), Color.FromRgb(100, 116, 139)
        };

        private void BuildTypes(Scanner sc)
        {
            var rows = new List<ItemRow>();
            double total = Math.Max(1, sc.TypeSizes.Sum());
            double max = Math.Max(1, sc.TypeSizes.Max());
            for (int i = 0; i < FileTypes.Names.Length; i++)
            {
                if (sc.TypeCounts[i] == 0) continue;
                var br = new SolidColorBrush(Palette[i % Palette.Length]);
                br.Freeze();
                rows.Add(new ItemRow
                {
                    Name = FileTypes.Names[i], Glyph = TypeGlyphs[i % TypeGlyphs.Length], GlyphBrush = br, Size = sc.TypeSizes[i],
                    SizeText = Fmt.Size(sc.TypeSizes[i]), FilesText = Fmt.Count(sc.TypeCounts[i]),
                    BarWidth = Math.Max(3, BarMax * sc.TypeSizes[i] / max), BarBrush = br, PctText = Fmt.Pct(sc.TypeSizes[i] / total),
                    Advice = TypeExamples[i % TypeExamples.Length]
                });
            }
            rows.Sort((a, b) => b.Size.CompareTo(a.Size));
            typesList.ItemsSource = rows;
        }

        private void BuildClean()
        {
            var groups = cleanResults.GroupBy(r => r.Label)
                .Select(g => new { Label = g.Key, Bytes = g.Sum(x => x.Bytes), Deleted = g.Sum(x => x.Deleted), Skipped = g.Sum(x => x.Skipped), Recent = g.Sum(x => x.Recent), Paths = g.Select(x => x.Path).ToList() })
                .OrderByDescending(g => g.Bytes).ToList();
            long freed = groups.Sum(g => g.Bytes);
            cleanTotal.Text = cleanResults.Count == 0 ? "No se limpió nada" : Fmt.Size(freed) + " liberados";
            cleanSub.Text = cleanResults.Count == 0
                ? "La limpieza automática estaba desactivada o ya estaba todo limpio."
                : Fmt.Count(groups.Sum(g => g.Deleted)) + " archivos borrados. Los que estaban en uso o se crearon en las últimas 24 horas se dejaron por seguridad.";
            var rows = new List<ItemRow>();
            var b = KindBrush(Kind.Temporal);
            foreach (var g in groups)
            {
                int left = g.Skipped + g.Recent;
                rows.Add(new ItemRow
                {
                    Name = g.Label, Glyph = "", GlyphBrush = b, Size = g.Bytes, SizeText = Fmt.Size(g.Bytes), FilesText = Fmt.Count(g.Deleted),
                    DateText = left == 0 ? "—" : Fmt.Count(left) + (g.Recent > 0 && g.Skipped == 0 ? " recientes" : g.Skipped > 0 && g.Recent == 0 ? " en uso" : " en uso / recientes"),
                    Advice = g.Paths.Count == 1 ? g.Paths[0] : g.Paths[0] + "  (+" + (g.Paths.Count - 1) + " ubicaciones más)"
                });
            }
            cleanList.ItemsSource = rows;
        }

        // =============================================================
        // Acciones (menú contextual)
        // =============================================================
        private void AttachMenu(ListView lv)
        {
            var menu = new ContextMenu { Style = (Style)Win.FindResource("Menu") };
            var miStyle = (Style)Win.FindResource("MenuItemS");
            var open = new MenuItem { Header = "Mostrar en el Explorador", Tag = "", Style = miStyle };
            var copy = new MenuItem { Header = "Copiar ruta", Tag = "", Style = miStyle };
            var del = new MenuItem { Header = "Enviar a la papelera…", Tag = "", Style = miStyle, Foreground = Solid(248, 113, 113) };
            open.Click += delegate { Reveal(lv.SelectedItem as ItemRow); };
            copy.Click += delegate { var r = lv.SelectedItem as ItemRow; string p = r == null ? null : PathOf(r); if (p != null) Clipboard.SetText(p); };
            del.Click += delegate { RecycleSelected(lv); };
            menu.Items.Add(open);
            menu.Items.Add(copy);
            menu.Items.Add(del);
            lv.ContextMenu = menu;
            lv.ContextMenuOpening += (s, e) =>
            {
                var r = lv.SelectedItem as ItemRow;
                if (r == null || !(r.Item is DirNode || r.Item is FileEntry)) e.Handled = true;
            };
        }

        private static string PathOf(ItemRow r)
        {
            var d = r.Item as DirNode;
            if (d != null) return d.FullPath;
            var f = r.Item as FileEntry;
            return f != null ? f.FullPath : null;
        }

        private void Reveal(ItemRow r)
        {
            if (r == null) return;
            string p = PathOf(r);
            if (p == null) return;
            try
            {
                if (r.Item is DirNode) Process.Start("explorer.exe", "\"" + p + "\"");
                else Process.Start("explorer.exe", "/select,\"" + p + "\"");
            }
            catch (Exception ex) { MessageBox.Show(Win, ex.Message, "GoCleaner"); }
        }

        private void RecycleSelected(ListView lv)
        {
            var sel = lv.SelectedItems.OfType<ItemRow>().Where(r => r.Item is DirNode || r.Item is FileEntry).ToList();
            if (sel.Count == 0) return;
            var blocked = new List<string>();
            var risky = new List<string>();
            var ok = new List<ItemRow>();
            long total = 0;
            foreach (var r in sel)
            {
                string p = PathOf(r);
                var d = r.Item as DirNode;
                if (d != null && d.Parent == null) { blocked.Add(p); continue; }
                var v = r.Item is FileEntry ? Classifier.ForFile(p, ((FileEntry)r.Item).Name) : Classifier.ForDir(p);
                if (v.Kind == Kind.Sistema) { blocked.Add(p); continue; }
                if (v.Kind == Kind.Programa || v.Kind == Kind.Apps) risky.Add(p);
                total += r.Size;
                ok.Add(r);
            }
            if (blocked.Count > 0)
                MessageBox.Show(Win, "Estos elementos son del sistema y GoCleaner no los borra:\n\n" + string.Join("\n", blocked.Take(8)), "Protegido", MessageBoxButton.OK, MessageBoxImage.Warning);
            if (ok.Count == 0) return;
            string msg = "¿Enviar " + ok.Count + " elemento(s) (" + Fmt.Size(total) + ") a la papelera de reciclaje?\n\n" + string.Join("\n", ok.Take(8).Select(PathOf));
            if (risky.Count > 0) msg += "\n\nATENCIÓN: algunos pertenecen a programas instalados o a datos de aplicaciones. Borrarlos puede hacer que dejen de funcionar; lo recomendable es desinstalarlos desde Configuración.";
            if (MessageBox.Show(Win, msg, "Confirmar", MessageBoxButton.YesNo, risky.Count > 0 ? MessageBoxImage.Warning : MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;

            Win.Cursor = Cursors.Wait;
            var errors = new List<string>();
            foreach (var r in ok)
            {
                string p = PathOf(r);
                try
                {
                    var d = r.Item as DirNode;
                    if (d != null)
                    {
                        Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(p, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
                        Scanner.RemoveDir(d);
                        topFiles.RemoveAll(f => IsUnder(f.Parent, d));
                    }
                    else
                    {
                        var f = (FileEntry)r.Item;
                        Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(p, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
                        Scanner.RemoveFile(f);
                        topFiles.Remove(f);
                    }
                }
                catch (OperationCanceledException) { }
                catch (Exception ex) { errors.Add(p + ": " + ex.Message); }
            }
            Win.Cursor = null;
            BuildFiles();
            if (currentDir != null) ShowFolder(currentDir);
            statScanned.Text = Fmt.Size(roots.Sum(n => n.Size));
            if (errors.Count > 0) MessageBox.Show(Win, "No se pudieron borrar:\n\n" + string.Join("\n", errors.Take(8)), "GoCleaner", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private static bool IsUnder(DirNode n, DirNode ancestor)
        {
            for (; n != null; n = n.Parent) if (n == ancestor) return true;
            return false;
        }
    }

    internal static class Fmt
    {
        public static string Size(long b)
        {
            if (b < 0) b = 0;
            string[] u = { "B", "KB", "MB", "GB", "TB", "PB" };
            double v = b;
            int i = 0;
            while (v >= 1024 && i < u.Length - 1) { v /= 1024; i++; }
            return (i == 0 ? v.ToString("0") : v.ToString(v >= 100 ? "0" : v >= 10 ? "0.0" : "0.00")) + " " + u[i];
        }

        public static string Count(long n) { return n.ToString("N0"); }

        public static string Pct(double f)
        {
            if (f <= 0) return "0%";
            if (f < 0.001) return "<0,1%";
            return (f * 100).ToString(f >= 0.1 ? "0" : "0.0") + "%";
        }

        public static string Date(DateTime d) { return d == DateTime.MinValue ? "" : d.ToString("dd/MM/yyyy"); }

        public static string Duration(TimeSpan t)
        {
            return t.TotalMinutes >= 1 ? ((int)t.TotalMinutes) + " min " + t.Seconds + " s" : t.TotalSeconds.ToString("0.0") + " s";
        }
    }
}
