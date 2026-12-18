using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
using System.Windows.Shapes;
using System.Windows.Threading;
using Path = System.Windows.Shapes.Path;

namespace GoCleaner
{
    // ---------------- Modelos simples para la interfaz ----------------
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

    public sealed class SimpleRow
    {
        public string Title { get; set; }
        public string Detail { get; set; }
        public string SizeText { get; set; }
    }

    public sealed class DriveResult
    {
        public string Name { get; set; }
        public string Detail { get; set; }
        public string Gain { get; set; }
    }

    /// <summary>
    /// GoCleaner funciona como una visita guiada: una sola pantalla que va cambiando paso a paso.
    /// Bienvenida → Analizando → (Limpieza automática) → Restos de programas → Basura → Revisar → Lo más grande → Ajustes de Windows → Final.
    /// </summary>
    internal sealed class MainUI
    {
        public const string RepoUrl = "https://github.com/GOTHY-SOFTWARE/gocleaner-opensource";

        private enum StepKind { Auto, Leftovers, Borrable, Review, Large, Actions, Done }

        private sealed class Step
        {
            public StepKind Kind;
            public string Title, Subtitle;
            public List<CleanGroup> Groups = new List<CleanGroup>();
        }

        public readonly Window Win;
        private readonly Border frame;
        private readonly FrameworkElement stepHeader, panelWelcome, panelProgress, panelAuto, panelGroups, panelDone, modal, busy, settingsPanel, toast;
        private readonly TextBlock stepText, titleText, subtitleText, progPhase, progSize, progFiles, progPath, autoFreed, autoFreedSub;
        private readonly TextBlock selText, modeText, nextText, nextGlyph, doneFreed, modalTitle, modalText, modalIcon, busyText, busyDetail, toastText, exclEmpty;
        private readonly StackPanel dots;
        private readonly ItemsControl drivesList, autoList, groupsList, actionsList, doneDrives, exclList;
        private readonly Button btnBack, btnSkip, btnNext, modalOk, modalCancel;
        private readonly CheckBox swTemp, swLeftovers, setTemp, setLeftovers, setRecycle;
        private readonly RadioButton themeAuto, themeLight, themeDark;
        private readonly ScrollViewer scroll;
        private readonly DispatcherTimer timer;

        private readonly List<DriveItem> drives = new List<DriveItem>();
        private List<Step> steps = new List<Step>();
        private int current = -1;           // -1 = bienvenida
        private bool analyzing, deleting;
        private volatile Scanner scanner;
        private volatile string phase = "";
        private List<DirNode> roots = new List<DirNode>();
        private List<CleanResult> autoResults = new List<CleanResult>();
        private PlanBuilder.Result plan;
        private readonly ObservableCollection<CleanGroup> shownGroups = new ObservableCollection<CleanGroup>();
        private List<ActionItem> actions = new List<ActionItem>();
        private readonly Dictionary<string, long> freeBefore = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        private long freedTotal;
        private Action modalAction;
        private bool loadingSettings;

        private static readonly Dictionary<Kind, Brush> kindBrush = new Dictionary<Kind, Brush>();
        private static readonly Dictionary<Kind, Brush> kindBack = new Dictionary<Kind, Brush>();

        public MainUI()
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("GoCleaner.MainWindow.xaml"))
                Win = (Window)XamlReader.Load(s);

            frame = F<Border>("Frame");
            stepHeader = F<FrameworkElement>("StepHeader");
            panelWelcome = F<FrameworkElement>("PanelWelcome");
            panelProgress = F<FrameworkElement>("PanelProgress");
            panelAuto = F<FrameworkElement>("PanelAuto");
            panelGroups = F<FrameworkElement>("PanelGroups");
            panelDone = F<FrameworkElement>("PanelDone");
            modal = F<FrameworkElement>("Modal");
            busy = F<FrameworkElement>("Busy");
            settingsPanel = F<FrameworkElement>("SettingsPanel");
            toast = F<FrameworkElement>("Toast");
            stepText = F<TextBlock>("StepText");
            titleText = F<TextBlock>("TitleText");
            subtitleText = F<TextBlock>("SubtitleText");
            progPhase = F<TextBlock>("ProgPhase");
            progSize = F<TextBlock>("ProgSize");
            progFiles = F<TextBlock>("ProgFiles");
            progPath = F<TextBlock>("ProgPath");
            autoFreed = F<TextBlock>("AutoFreed");
            autoFreedSub = F<TextBlock>("AutoFreedSub");
            selText = F<TextBlock>("SelText");
            modeText = F<TextBlock>("ModeText");
            nextText = F<TextBlock>("NextText");
            nextGlyph = F<TextBlock>("NextGlyph");
            doneFreed = F<TextBlock>("DoneFreed");
            modalTitle = F<TextBlock>("ModalTitle");
            modalText = F<TextBlock>("ModalText");
            modalIcon = F<TextBlock>("ModalIcon");
            busyText = F<TextBlock>("BusyText");
            busyDetail = F<TextBlock>("BusyDetail");
            toastText = F<TextBlock>("ToastText");
            exclEmpty = F<TextBlock>("ExclEmpty");
            dots = F<StackPanel>("Dots");
            drivesList = F<ItemsControl>("DrivesList");
            autoList = F<ItemsControl>("AutoList");
            groupsList = F<ItemsControl>("GroupsList");
            actionsList = F<ItemsControl>("ActionsList");
            doneDrives = F<ItemsControl>("DoneDrives");
            exclList = F<ItemsControl>("ExclList");
            btnBack = F<Button>("BtnBack");
            btnSkip = F<Button>("BtnSkip");
            btnNext = F<Button>("BtnNext");
            modalOk = F<Button>("ModalOk");
            modalCancel = F<Button>("ModalCancel");
            swTemp = F<CheckBox>("SwTemp");
            swLeftovers = F<CheckBox>("SwLeftovers");
            setTemp = F<CheckBox>("SetTemp");
            setLeftovers = F<CheckBox>("SetLeftovers");
            setRecycle = F<CheckBox>("SetRecycle");
            themeAuto = F<RadioButton>("ThemeAuto");
            themeLight = F<RadioButton>("ThemeLight");
            themeDark = F<RadioButton>("ThemeDark");
            scroll = F<ScrollViewer>("Scroll");

            ApplyTheme();
            groupsList.ItemsSource = shownGroups;

            // ----- Ventana -----
            F<Button>("BtnMin").Click += delegate { Win.WindowState = WindowState.Minimized; };
            F<Button>("BtnMax").Click += delegate { Win.WindowState = Win.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized; };
            F<Button>("BtnClose").Click += delegate { Win.Close(); };
            Win.StateChanged += delegate
            {
                bool max = Win.WindowState == WindowState.Maximized;
                frame.Margin = max ? new Thickness(7) : new Thickness(0);
                F<Button>("BtnMax").Content = max ? "" : "";
            };
            Win.Loaded += delegate
            {
                var wa = SystemParameters.WorkArea;
                if (Win.ActualHeight > wa.Height || Win.ActualWidth > wa.Width) Win.WindowState = WindowState.Maximized;
            };
            Win.Closing += delegate { Cleaner.Cancel = true; var sc = scanner; if (sc != null) sc.Cancel = true; };
            Win.KeyDown += (s, e) => { if (e.Key == Key.Escape) { CloseModal(); settingsPanel.Visibility = Visibility.Collapsed; } };

            // ----- Barra superior -----
            F<Button>("BtnGitHub").Click += delegate { ConfirmGitHub(); };
            F<Button>("BtnSettings").Click += delegate { OpenSettings(); };
            F<Button>("BtnCloseSettings").Click += delegate { settingsPanel.Visibility = Visibility.Collapsed; };
            F<Button>("BtnBackups").Click += delegate
            {
                Directory.CreateDirectory(Config.RegistryBackupFolder);
                try { Process.Start("explorer.exe", "\"" + Config.RegistryBackupFolder + "\""); } catch { }
            };

            // ----- Pie -----
            btnNext.Click += delegate { OnNext(); };
            btnSkip.Click += delegate { OnSkip(); };
            btnBack.Click += delegate { OnBack(); };
            F<Button>("BtnAddFolder").Click += delegate { AddFolder(); };
            F<Button>("BtnCheckAll").Click += delegate { SetAll(true); };
            F<Button>("BtnCheckNone").Click += delegate { SetAll(false); };

            // ----- Modal -----
            modalOk.Click += delegate { var a = modalAction; CloseModal(); if (a != null) a(); };
            modalCancel.Click += delegate { CloseModal(); };

            // ----- Opciones rápidas (bienvenida) y configuración -----
            swTemp.IsChecked = Config.AutoTemp;
            swLeftovers.IsChecked = Config.AutoLeftovers;
            swTemp.Click += delegate { Config.AutoTemp = swTemp.IsChecked == true; Config.Save(); };
            swLeftovers.Click += delegate { Config.AutoLeftovers = swLeftovers.IsChecked == true; Config.Save(); };
            setTemp.Click += delegate { Config.AutoTemp = setTemp.IsChecked == true; swTemp.IsChecked = Config.AutoTemp; Config.Save(); };
            setLeftovers.Click += delegate { Config.AutoLeftovers = setLeftovers.IsChecked == true; swLeftovers.IsChecked = Config.AutoLeftovers; Config.Save(); };
            setRecycle.Click += delegate { Config.AutoRecycle = setRecycle.IsChecked == true; Config.Save(); };
            themeAuto.Checked += delegate { SetTheme("auto"); };
            themeLight.Checked += delegate { SetTheme("light"); };
            themeDark.Checked += delegate { SetTheme("dark"); };
            exclList.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((s, e) =>
            {
                var b = e.OriginalSource as Button;
                var path = b == null ? null : b.Tag as string;
                if (path == null) return;
                Config.Exclusions.Remove(path);
                Config.Save();
                RefreshExclusions();
            }));

            // ----- Listas -----
            groupsList.MouseRightButtonUp += GroupsRightClick;
            actionsList.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((s, e) =>
            {
                var b = e.OriginalSource as Button;
                var a = b == null ? null : b.Tag as ActionItem;
                if (a != null) RunAction(a);
            }));

            timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
            timer.Tick += delegate { UpdateProgress(); };

            Classifier.Init(Cleaner.GetTargets());
            ShowWelcome();
        }

        private T F<T>(string name) where T : class
        {
            var o = Win.FindName(name) as T;
            if (o == null) throw new InvalidOperationException("Falta el control " + name);
            return o;
        }

        // =============================================================
        // Colores y tema (día / noche)
        // =============================================================
        internal static Brush KindBrush(Kind k)
        {
            lock (kindBrush)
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
        }

        internal static Brush KindBack(Kind k)
        {
            lock (kindBack)
            {
                Brush b;
                if (!kindBack.TryGetValue(k, out b))
                {
                    Color c = Classifier.ColorOf(k);
                    b = new SolidColorBrush(Color.FromArgb(40, c.R, c.G, c.B));
                    b.Freeze();
                    kindBack[k] = b;
                }
                return b;
            }
        }

        private static SolidColorBrush Hex(string hex)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
        }

        private void ApplyTheme()
        {
            bool dark = Config.IsDark();
            var r = Win.Resources;
            if (dark)
            {
                r["Bg"] = Hex("#0B1020"); r["Surface"] = Hex("#141B31"); r["Surface2"] = Hex("#1C2541"); r["Line"] = Hex("#253054");
                r["Text"] = Hex("#F1F5FB"); r["Muted"] = Hex("#9AA6C2"); r["Faint"] = Hex("#5F6B8A"); r["AccentText"] = Hex("#67E8F9");
                r["Overlay"] = Hex("#B3050816");
            }
            else
            {
                r["Bg"] = Hex("#F3F6FB"); r["Surface"] = Hex("#FFFFFF"); r["Surface2"] = Hex("#EAF0F8"); r["Line"] = Hex("#DCE3EF");
                r["Text"] = Hex("#0F172A"); r["Muted"] = Hex("#56627E"); r["Faint"] = Hex("#97A2B8"); r["AccentText"] = Hex("#0891B2");
                r["Overlay"] = Hex("#800F172A");
            }
        }

        private void SetTheme(string t)
        {
            if (loadingSettings) return;
            Config.Theme = t;
            Config.Save();
            ApplyTheme();
        }

        // =============================================================
        // Bienvenida
        // =============================================================
        private void ShowWelcome()
        {
            current = -1;
            analyzing = false;
            LoadDrives();
            stepHeader.Visibility = Visibility.Collapsed;
            titleText.Text = "¡Hola! Vamos a hacer lugar en tu PC";
            subtitleText.Text = "Te guiamos paso a paso. Primero elegí qué discos querés revisar y tocá «Empezar».";
            ShowOnly(panelWelcome);
            btnBack.Visibility = Visibility.Collapsed;
            btnSkip.Visibility = Visibility.Collapsed;
            btnNext.Visibility = Visibility.Visible;
            SetNext("Empezar", true);
            swTemp.IsChecked = Config.AutoTemp;
            swLeftovers.IsChecked = Config.AutoLeftovers;
            scroll.ScrollToTop();
        }

        private void ShowOnly(FrameworkElement panel)
        {
            foreach (var p in new[] { panelWelcome, panelProgress, panelAuto, panelGroups, (FrameworkElement)actionsList, panelDone })
                p.Visibility = p == panel ? Visibility.Visible : Visibility.Collapsed;
        }

        private void SetNext(string text, bool arrow)
        {
            nextText.Text = text;
            nextGlyph.Visibility = arrow ? Visibility.Visible : Visibility.Collapsed;
        }

        private void LoadDrives()
        {
            var keep = drives.Where(d => d.Glyph == "").ToList(); // carpetas agregadas a mano
            drives.Clear();
            string sysRoot = System.IO.Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows));
            foreach (var d in DriveInfo.GetDrives())
            {
                try
                {
                    if (!d.IsReady || (d.DriveType != DriveType.Fixed && d.DriveType != DriveType.Removable)) continue;
                    long used = d.TotalSize - d.TotalFreeSpace;
                    double f = d.TotalSize > 0 ? (double)used / d.TotalSize : 0;
                    bool sys = d.Name.Equals(sysRoot, StringComparison.OrdinalIgnoreCase);
                    drives.Add(new DriveItem
                    {
                        Path = d.Name, Glyph = d.DriveType == DriveType.Removable ? "" : "",
                        Title = "Disco " + d.Name.TrimEnd('\\'),
                        Subtitle = (string.IsNullOrEmpty(d.VolumeLabel) ? "" : d.VolumeLabel + " · ") +
                                   (d.DriveType == DriveType.Removable ? "Extraíble" : sys ? "Donde está Windows" : "Disco interno"),
                        UsedText = Fmt.Size(used) + " usados",
                        FreeText = Fmt.Size(d.TotalFreeSpace) + " libres",
                        BarWidth = Math.Max(6, 248 * f),
                        BarBrush = f > 0.9 ? KindBrush(Kind.Sistema) : f > 0.75 ? KindBrush(Kind.Revisar) : (Brush)Win.FindResource("AccentGrad"),
                        IsChecked = d.DriveType == DriveType.Fixed
                    });
                }
                catch { }
            }
            drives.AddRange(keep);
            drivesList.ItemsSource = null;
            drivesList.ItemsSource = drives;
        }

        private void AddFolder()
        {
            using (var dlg = new System.Windows.Forms.FolderBrowserDialog { Description = "Elegí una carpeta para revisar", ShowNewFolderButton = false })
            {
                if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
                string p = dlg.SelectedPath;
                drives.Add(new DriveItem
                {
                    Path = p, Glyph = "", Title = System.IO.Path.GetFileName(p.TrimEnd('\\')), Subtitle = p,
                    UsedText = "Carpeta", FreeText = "", BarWidth = 0, BarBrush = Brushes.Transparent, IsChecked = true
                });
                drivesList.ItemsSource = null;
                drivesList.ItemsSource = drives;
            }
        }

        // =============================================================
        // Análisis
        // =============================================================
        private void StartAnalysis()
        {
            var paths = drives.Where(d => d.IsChecked).Select(d => d.Path).ToList();
            if (paths.Count == 0)
            {
                ShowModal("Elegí al menos un disco", "Marcá el disco (o la carpeta) que querés revisar y volvé a tocar «Empezar».", "Entendido", null, "", null);
                return;
            }
            Config.Save();
            freeBefore.Clear();
            foreach (var p in paths) CaptureFree(p, freeBefore);
            freedTotal = 0;

            analyzing = true;
            stepHeader.Visibility = Visibility.Collapsed;
            titleText.Text = "Analizando tu PC…";
            subtitleText.Text = "Tarda unos segundos. Mientras tanto, ya estamos borrando lo que siempre se puede borrar.";
            ShowOnly(panelProgress);
            btnBack.Visibility = Visibility.Collapsed;
            btnNext.Visibility = Visibility.Collapsed;
            btnSkip.Visibility = Visibility.Visible;
            btnSkip.Content = "Cancelar";
            Spin(F<Path>("Spinner"), true);
            phase = "Preparando";
            scanner = null;
            timer.Start();

            bool autoTemp = Config.AutoTemp, autoRecycle = Config.AutoRecycle, autoLeft = Config.AutoLeftovers;
            var t = new Thread(() =>
            {
                var auto = new List<CleanResult>();
                if (autoTemp || autoRecycle)
                {
                    phase = "Borrando temporales";
                    auto.AddRange(Cleaner.Run(autoTemp ? Cleaner.GetTargets() : new List<CleanTarget>(), autoRecycle, false));
                }
                phase = "Revisando tus discos";
                var sc = new Scanner();
                scanner = sc;
                var nodes = new DirNode[paths.Count];
                Parallel.For(0, paths.Count, i => { nodes[i] = sc.ScanRoot(paths[i]); });
                var list = nodes.Where(n => n != null).ToList();

                List<CleanGroup> left = new List<CleanGroup>();
                if (!sc.Cancel)
                {
                    phase = "Buscando restos de programas";
                    try { left = Leftovers.Find(list, KindBrush, KindBack).Groups; } catch { }
                    if (autoLeft && left.Count > 0)
                    {
                        phase = "Borrando restos de programas";
                        var r = new CleanResult { Label = "Restos de programas desinstalados", Path = "" };
                        foreach (var g in left)
                            foreach (var it in g.Items)
                            {
                                bool ok;
                                r.Bytes += Deleter.Delete(it, g.Mode, out ok);
                                if (ok) r.Deleted++; else r.Skipped++;
                            }
                        auto.Add(r);
                        left = new List<CleanGroup>();
                    }
                }
                phase = "Armando tu plan";
                var p = PlanBuilder.Build(list, KindBrush, KindBack);
                try { Win.Dispatcher.BeginInvoke(new Action(() => AnalysisDone(sc, list, auto, left, p))); } catch { }
            });
            t.IsBackground = true;
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
        }

        /// <summary>Versión sincrónica y sin borrar nada (para capturas y pruebas).</summary>
        public void RunSyncForTest(List<string> paths, int step)
        {
            foreach (var p in paths) CaptureFree(p, freeBefore);
            var sc = new Scanner();
            var list = paths.Select(p => sc.ScanRoot(p)).ToList();
            var left = Leftovers.Find(list, KindBrush, KindBack).Groups;
            var plan = PlanBuilder.Build(list, KindBrush, KindBack);
            var auto = new List<CleanResult>
            {
                new CleanResult { Label = "Temporales de Windows y de tu usuario", Bytes = 1288490188, Deleted = 3412 },
                new CleanResult { Label = "Caché de Google Chrome", Bytes = 241172480, Deleted = 1802 },
                new CleanResult { Label = "Informes de errores de Windows", Bytes = 3984588, Deleted = 12 }
            };
            AnalysisDone(sc, list, auto, left, plan);
            if (step >= 0 && step < steps.Count) ShowStep(step);
        }

        /// <summary>
        /// Prueba de punta a punta sobre una carpeta de prueba: recorre el asistente como un usuario
        /// (marca todo, toca Borrar, confirma) y deja un registro. No busca restos reales del sistema:
        /// solo usa la clave de registro de prueba que se le pasa.
        /// </summary>
        public void FlowTest(string dir, string testRegKey, System.Text.StringBuilder log)
        {
            var sc = new Scanner();
            var list = new List<DirNode> { sc.ScanRoot(dir) };
            var p = PlanBuilder.Build(list, KindBrush, KindBack);
            var left = new List<CleanGroup>();
            if (testRegKey != null)
            {
                var g = new CleanGroup { Key = "test", Title = "Restos de «prueba»", Mode = DeleteMode.Permanent, Glyph = "", Color = KindBrush(Kind.Programa), Back = KindBack(Kind.Programa) };
                g.Items.Add(new CleanItem
                {
                    Title = "HKEY_CURRENT_USER\\" + testRegKey, Type = ItemType.RegKey, Path = "HKEY_CURRENT_USER\\" + testRegKey,
                    Hive = Microsoft.Win32.RegistryHive.CurrentUser, View = Microsoft.Win32.RegistryView.Default, SubKey = testRegKey, Group = g
                });
                left.Add(g);
            }
            AnalysisDone(sc, list, new List<CleanResult>(), left, p);
            for (int guard = 0; guard < 20; guard++)
            {
                var st = Cur;
                log.AppendLine("Paso " + (current + 1) + ": " + st.Kind + " — " + titleText.Text);
                foreach (var g in st.Groups) log.AppendLine("    grupo: " + g.Title + " · " + g.SizeText + " · modo " + g.Mode);
                if (st.Kind == StepKind.Done) { log.AppendLine("Final: liberado " + doneFreed.Text); break; }
                if (st.Kind == StepKind.Actions) { log.AppendLine("    (acciones de Windows: no se ejecutan en la prueba)"); Advance(); continue; }
                if (st.Groups.Count > 0) SetAll(true);
                log.AppendLine("    botón: " + nextText.Text);
                OnNext();
                if (modal.Visibility == Visibility.Visible)
                {
                    log.AppendLine("    confirmación: " + modalTitle.Text + " / " + modalText.Text);
                    var a = modalAction; CloseModal(); if (a != null) a();
                }
                for (int w = 0; w < 600 && deleting; w++) { PumpOnce(); Thread.Sleep(50); }
                PumpOnce();
                log.AppendLine("    aviso: " + toastText.Text);
            }
        }

        private static void PumpOnce()
        {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new DispatcherOperationCallback(o => { ((DispatcherFrame)o).Continue = false; return null; }), frame);
            Dispatcher.PushFrame(frame);
        }

        public void ShowWelcomeForTest() { ShowWelcome(); }
        public void ShowSettingsForTest() { OpenSettings(); }
        public void ShowGitHubForTest() { ConfirmGitHub(); }

        public void ExpandFirstGroupForTest()
        {
            if (shownGroups.Count > 0) shownGroups[0].IsExpanded = true;
        }

        private static void CaptureFree(string path, Dictionary<string, long> map)
        {
            try
            {
                string root = System.IO.Path.GetPathRoot(path);
                if (string.IsNullOrEmpty(root) || map.ContainsKey(root)) return;
                var d = new DriveInfo(root);
                if (d.IsReady) map[root] = d.TotalFreeSpace;
            }
            catch { }
        }

        private void UpdateProgress()
        {
            progPhase.Text = phase + "…";
            var sc = scanner;
            if (sc == null) { progPath.Text = Cleaner.Status; return; }
            progSize.Text = Fmt.Size(Interlocked.Read(ref sc.BytesScanned));
            progFiles.Text = Fmt.Count(Interlocked.Read(ref sc.FilesScanned));
            progPath.Text = sc.CurrentPath;
        }

        private void CancelAnalysis()
        {
            Cleaner.Cancel = true;
            var sc = scanner;
            if (sc != null) sc.Cancel = true;
            phase = "Cancelando";
        }

        private void AnalysisDone(Scanner sc, List<DirNode> list, List<CleanResult> auto, List<CleanGroup> left, PlanBuilder.Result p)
        {
            timer.Stop();
            Spin(F<Path>("Spinner"), false);
            analyzing = false;
            if (sc.Cancel) { ShowWelcome(); ShowToast("Análisis cancelado"); return; }
            roots = list;
            autoResults = auto;
            plan = p;
            freedTotal = auto.Sum(r => r.Bytes);

            steps = new List<Step>();
            steps.Add(new Step { Kind = StepKind.Auto });
            if (left.Count > 0)
                steps.Add(new Step
                {
                    Kind = StepKind.Leftovers, Groups = left,
                    Title = "Restos de programas que ya no tenés",
                    Subtitle = "Programas que desinstalaste dejaron carpetas, registros y accesos directos. Ya está todo marcado: tocá «Borrar» y listo."
                });
            if (p.Borrable.Count > 0)
                steps.Add(new Step
                {
                    Kind = StepKind.Borrable, Groups = p.Borrable,
                    Title = "Basura que podés borrar tranquilo",
                    Subtitle = "Cachés, instaladores viejos y volcados de errores. Si algún programa los necesita, los vuelve a crear solo."
                });
            if (p.Review.Count > 0)
                steps.Add(new Step
                {
                    Kind = StepKind.Review, Groups = p.Review,
                    Title = "Revisá esto antes de borrarlo",
                    Subtitle = "Puede que te sirva o no. Marcá lo que ya no necesites: va a la papelera de reciclaje, así que lo podés recuperar."
                });
            if (p.Large.Count > 0)
                steps.Add(new Step
                {
                    Kind = StepKind.Large, Groups = p.Large,
                    Title = "Lo que más lugar ocupa",
                    Subtitle = "Tus archivos más grandes. No marcamos nada: elegí vos lo que ya no quieras."
                });
            actions = BuildActions();
            if (actions.Count > 0 || p.Review.Count > 0)
                steps.Add(new Step
                {
                    Kind = StepKind.Actions,
                    Title = "Últimos ajustes de Windows",
                    Subtitle = "Cada botón hace una sola cosa. Usalos solo si te sirven."
                });
            steps.Add(new Step
            {
                Kind = StepKind.Done,
                Title = "¡Terminamos!",
                Subtitle = "Tu PC tiene más lugar libre. Podés volver a pasar GoCleaner cuando quieras."
            });
            foreach (var st in steps) foreach (var g in st.Groups) g.Changed += UpdateSelection;
            ShowStep(0);
        }

        // =============================================================
        // Pasos
        // =============================================================
        private Step Cur { get { return current >= 0 && current < steps.Count ? steps[current] : null; } }

        private void ShowStep(int i)
        {
            current = i;
            var st = steps[i];
            int counted = steps.Count - 1; // el final no cuenta como paso
            stepHeader.Visibility = st.Kind == StepKind.Done ? Visibility.Collapsed : Visibility.Visible;
            stepText.Text = "Paso " + (i + 1) + " de " + counted;
            BuildDots(i, counted);
            btnBack.Visibility = i > 0 && st.Kind != StepKind.Done ? Visibility.Visible : Visibility.Collapsed;
            btnNext.Visibility = Visibility.Visible;
            btnSkip.Visibility = Visibility.Collapsed;

            switch (st.Kind)
            {
                case StepKind.Auto:
                    ShowAuto();
                    break;
                case StepKind.Leftovers:
                case StepKind.Borrable:
                case StepKind.Review:
                case StepKind.Large:
                    titleText.Text = st.Title;
                    subtitleText.Text = st.Subtitle;
                    shownGroups.Clear();
                    foreach (var g in st.Groups.Where(g => g.Items.Count > 0)) shownGroups.Add(g);
                    ShowOnly(panelGroups);
                    UpdateSelection();
                    break;
                case StepKind.Actions:
                    titleText.Text = st.Title;
                    subtitleText.Text = st.Subtitle;
                    actions = BuildActions();
                    actionsList.ItemsSource = actions;
                    ShowOnly(actionsList);
                    if (actions.Count == 0) subtitleText.Text = "No hace falta ajustar nada más. ¡Bien ahí!";
                    SetNext("Siguiente", true);
                    break;
                case StepKind.Done:
                    ShowDone();
                    break;
            }
            scroll.ScrollToTop();
        }

        private void BuildDots(int cur, int count)
        {
            dots.Children.Clear();
            for (int k = 0; k < count; k++)
            {
                var b = new Border
                {
                    Height = 10, Width = k == cur ? 30 : 10, CornerRadius = new CornerRadius(5), Margin = new Thickness(0, 0, 6, 0),
                    Background = k == cur ? (Brush)Win.FindResource("AccentGrad") : k < cur ? (Brush)Win.FindResource("AccentText") : (Brush)Win.FindResource("Line")
                };
                if (k < cur) b.Opacity = 0.6;
                dots.Children.Add(b);
            }
        }

        private void ShowAuto()
        {
            long freed = autoResults.Sum(r => r.Bytes);
            bool any = autoResults.Count > 0;
            titleText.Text = freed > 0 ? "¡Primer paso listo!" : "Todo estaba limpio";
            subtitleText.Text = freed > 0
                ? "Ya borramos solos los temporales y cachés que siempre se pueden borrar. Acá no tenés que hacer nada."
                : Config.AutoTemp ? "No había temporales para borrar. Sigamos con lo demás."
                : "La limpieza automática está apagada (la podés prender en Configuración). Sigamos con lo demás.";
            autoFreed.Text = Fmt.Size(freed);
            int files = autoResults.Sum(r => r.Deleted);
            autoFreedSub.Text = "liberados automáticamente · " + Fmt.Count(files) + (files == 1 ? " archivo" : " archivos");
            autoList.ItemsSource = autoResults
                .GroupBy(r => r.Label)
                .Select(g => new { Label = g.Key, Bytes = g.Sum(x => x.Bytes), Deleted = g.Sum(x => x.Deleted), Left = g.Sum(x => x.Skipped + x.Recent) })
                .OrderByDescending(g => g.Bytes)
                .Select(g => new SimpleRow
                {
                    Title = g.Label, SizeText = Fmt.Size(g.Bytes),
                    Detail = Fmt.Count(g.Deleted) + (g.Deleted == 1 ? " archivo borrado" : " archivos borrados") + (g.Left > 0 ? " · " + Fmt.Count(g.Left) + " en uso o recientes (se dejaron)" : "")
                }).ToList();
            ((FrameworkElement)autoList.Parent).Visibility = any ? Visibility.Visible : Visibility.Collapsed;
            ShowOnly(panelAuto);
            SetNext("Siguiente", true);
        }

        private void UpdateSelection()
        {
            var st = Cur;
            if (st == null || st.Groups.Count == 0) return;
            long size = 0;
            int count = 0;
            foreach (var g in shownGroups) { size += g.SelectedSize; count += g.SelectedCount; }
            bool recycle = shownGroups.Any(g => g.SelectedCount > 0 && g.Mode == DeleteMode.RecycleBin)
                           && !shownGroups.Any(g => g.SelectedCount > 0 && g.Mode == DeleteMode.Permanent);
            bool mixed = shownGroups.Any(g => g.SelectedCount > 0 && g.Mode == DeleteMode.RecycleBin)
                         && shownGroups.Any(g => g.SelectedCount > 0 && g.Mode == DeleteMode.Permanent);
            if (count == 0)
            {
                selText.Text = "No marcaste nada";
                modeText.Text = "Tocá «Siguiente» para seguir, o marcá lo que quieras borrar.";
                SetNext("Siguiente", true);
                btnSkip.Visibility = Visibility.Collapsed;
            }
            else
            {
                selText.Text = "Vas a liberar " + (size > 0 ? Fmt.Size(size) : Fmt.Count(count) + (count == 1 ? " elemento" : " elementos"));
                modeText.Text = mixed
                    ? "Las descargas y los archivos personales van a la papelera; los temporales se borran directo."
                    : recycle
                    ? "Va a la papelera de reciclaje: si te arrepentís, lo podés recuperar."
                    : st.Kind == StepKind.Leftovers
                        ? "Se borra definitivamente. Del registro se guarda una copia de seguridad."
                        : "Se borra definitivamente: son archivos que se vuelven a crear solos.";
                SetNext((recycle ? "Mandar a la papelera" : "Borrar") + (size > 0 ? " · " + Fmt.Size(size) : ""), false);
                btnSkip.Visibility = Visibility.Visible;
                btnSkip.Content = "Saltar este paso";
            }
        }

        private void SetAll(bool v)
        {
            foreach (var g in shownGroups) g.IsChecked = v;
            UpdateSelection();
        }

        private void OnNext()
        {
            if (deleting) return;
            if (current < 0) { StartAnalysis(); return; }
            var st = Cur;
            if (st == null) return;
            if (st.Kind == StepKind.Done) { ShowWelcome(); return; }
            if (st.Groups.Count > 0)
            {
                var items = shownGroups.SelectMany(g => g.Items.Where(i => i.IsChecked)).ToList();
                if (items.Count > 0) { ConfirmDelete(items, st.Kind, true); return; }
            }
            Advance();
        }

        private void OnSkip()
        {
            if (analyzing) { CancelAnalysis(); return; }
            var st = Cur;
            if (st != null && st.Kind == StepKind.Done) { Win.Close(); return; }
            Advance();
        }

        private void OnBack()
        {
            if (current > 0) ShowStep(current - 1);
        }

        private void Advance()
        {
            if (current + 1 < steps.Count) ShowStep(current + 1);
        }

        // =============================================================
        // Borrado masivo
        // =============================================================
        private static DeleteMode ModeOf(CleanItem i) { return i.Group != null ? i.Group.Mode : DeleteMode.RecycleBin; }

        private void ConfirmDelete(List<CleanItem> items, StepKind kind, bool advanceAfter)
        {
            long size = items.Sum(i => i.Size);
            int toBin = items.Count(i => ModeOf(i) == DeleteMode.RecycleBin);
            bool recycle = toBin == items.Count;
            string what = Fmt.Count(items.Count) + (items.Count == 1 ? " elemento" : " elementos") + (size > 0 ? " (" + Fmt.Size(size) + ")" : "");
            string text;
            if (recycle)
                text = "Vas a mandar " + what + " a la papelera de reciclaje. Si te arrepentís, los podés recuperar desde ahí. (Si algo es más grande que la papelera, Windows lo borra directamente.)";
            else if (toBin > 0)
                text = "Vas a borrar " + what + ". " + Fmt.Count(toBin) + " van a la papelera (los podés recuperar); el resto son temporales y se borran definitivamente.";
            else
                text = "Vas a borrar " + what + " definitivamente." + (items.Any(i => i.Type == ItemType.RegKey || i.Type == ItemType.UninstallEntry)
                    ? " Antes de tocar el registro guardamos una copia de seguridad."
                    : " Son archivos que no hacen falta.");
            ShowModal(recycle ? "¿Mandar a la papelera?" : "¿Borrar " + (size > 0 ? Fmt.Size(size) : what) + "?", text,
                recycle ? "Sí, a la papelera" : "Sí, borrar", "Cancelar", "",
                () => RunDelete(items, recycle, advanceAfter));
        }

        private void RunDelete(List<CleanItem> items, bool allToBin, bool advanceAfter)
        {
            deleting = true;
            busy.Visibility = Visibility.Visible;
            busyText.Text = allToBin ? "Mandando a la papelera…" : "Borrando…";
            busyDetail.Text = "";
            Spin(F<Path>("BusySpinner"), true);
            var t = new Thread(() =>
            {
                long freed = 0;
                var done = new List<CleanItem>();
                int failed = 0;
                for (int i = 0; i < items.Count; i++)
                {
                    var it = items[i];
                    if (i % 5 == 0)
                    {
                        string msg = (i + 1) + " de " + items.Count + " · " + it.Title;
                        Win.Dispatcher.BeginInvoke(new Action(() => busyDetail.Text = msg));
                    }
                    bool ok;
                    freed += Deleter.Delete(it, ModeOf(it), out ok);
                    if (ok) done.Add(it); else failed++;
                }
                Win.Dispatcher.BeginInvoke(new Action(() => DeleteFinished(done, failed, freed, advanceAfter)));
            });
            t.IsBackground = true;
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
        }

        private void DeleteFinished(List<CleanItem> done, int failed, long freed, bool advanceAfter)
        {
            deleting = false;
            busy.Visibility = Visibility.Collapsed;
            Spin(F<Path>("BusySpinner"), false);
            freedTotal += freed;
            foreach (var it in done)
            {
                if (it.Group == null) continue;
                it.Group.Items.Remove(it);
                if (it.Node != null) Scanner.RemoveDir(it.Node);
                else if (it.FileNode != null) Scanner.RemoveFile(it.FileNode);
            }
            foreach (var g in shownGroups.ToList())
            {
                if (g.Items.Count == 0) shownGroups.Remove(g);
                else g.Refresh();
            }
            string msg = "Liberaste " + Fmt.Size(freed);
            if (freed == 0) msg = "Listo: " + Fmt.Count(done.Count) + (done.Count == 1 ? " elemento borrado" : " elementos borrados");
            if (failed > 0) msg += " · " + failed + " no se pudieron (en uso)";
            ShowToast(msg);
            if (advanceAfter) Advance();
            else UpdateSelection();
        }

        // =============================================================
        // Clic derecho: borrar todo el grupo / excluir
        // =============================================================
        private void GroupsRightClick(object sender, MouseButtonEventArgs e)
        {
            var fe = e.OriginalSource as FrameworkElement;
            object ctx = fe != null ? fe.DataContext : null;
            var fce = e.OriginalSource as FrameworkContentElement;
            if (ctx == null && fce != null) ctx = fce.DataContext;
            var menu = new ContextMenu { Style = (Style)Win.FindResource("Menu"), PlacementTarget = groupsList, Placement = PlacementMode.MousePoint };
            var item = ctx as CleanItem;
            var group = ctx as CleanGroup;
            var st = Cur;
            if (st == null) return;
            if (item != null)
            {
                menu.Items.Add(MenuEntry("Borrar solo esto", "", () => ConfirmDelete(new List<CleanItem> { item }, st.Kind, false)));
                menu.Items.Add(MenuEntry("Excluir siempre", "", () => Exclude(new List<CleanItem> { item })));
                if (item.Type == ItemType.File || item.Type == ItemType.Dir || item.Type == ItemType.Shortcut)
                    menu.Items.Add(MenuEntry("Mostrar en el Explorador", "", () => Reveal(item)));
            }
            else if (group != null)
            {
                menu.Items.Add(MenuEntry("Borrar todo este grupo", "", () => ConfirmDelete(group.Items.ToList(), st.Kind, false)));
                menu.Items.Add(MenuEntry("Marcar todo", "", () => { group.IsChecked = true; }));
                menu.Items.Add(MenuEntry("Desmarcar todo", "", () => { group.IsChecked = false; }));
                menu.Items.Add(MenuEntry("Excluir todo el grupo siempre", "", () => Exclude(group.Items.ToList())));
            }
            else return;
            menu.IsOpen = true;
            e.Handled = true;
        }

        private MenuItem MenuEntry(string text, string glyph, Action a)
        {
            var mi = new MenuItem { Header = text, Tag = glyph, Style = (Style)Win.FindResource("MenuItemS") };
            mi.Click += delegate { a(); };
            return mi;
        }

        private void Exclude(List<CleanItem> items)
        {
            foreach (var it in items)
            {
                Config.AddExclusion(it.Path);
                if (it.Group != null) it.Group.Items.Remove(it);
            }
            foreach (var g in shownGroups.ToList())
            {
                if (g.Items.Count == 0) shownGroups.Remove(g);
                else g.Refresh();
            }
            UpdateSelection();
            ShowToast(items.Count == 1 ? "Excluido: no va a volver a aparecer" : Fmt.Count(items.Count) + " elementos excluidos");
        }

        private void Reveal(CleanItem it)
        {
            try
            {
                if (it.Type == ItemType.Dir) Process.Start("explorer.exe", "\"" + it.Path + "\"");
                else Process.Start("explorer.exe", "/select,\"" + it.Path + "\"");
            }
            catch { }
        }

        // =============================================================
        // Ajustes de Windows (botones)
        // =============================================================
        private List<ActionItem> BuildActions()
        {
            var list = new List<ActionItem>();
            if (plan == null) return list;
            var info = new SHQUERYRBINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(SHQUERYRBINFO)) };
            long recycle = 0, recycleItems = 0;
            if (Native.SHQueryRecycleBinW(null, ref info) == 0) { recycle = info.i64Size; recycleItems = info.i64NumItems; }
            if (recycleItems > 0)
                list.Add(new ActionItem
                {
                    Glyph = "", Title = "Vaciar la papelera de reciclaje", Size = recycle,
                    Detail = "Lo que mandaste a la papelera (incluido lo de los pasos anteriores). Después ya no se puede recuperar.",
                    SizeText = Fmt.Size(recycle) + " · " + Fmt.Count(recycleItems) + (recycleItems == 1 ? " elemento" : " elementos"),
                    Color = KindBrush(Kind.Borrable), Back = KindBack(Kind.Borrable), ButtonText = "Vaciar",
                    ConfirmTitle = "¿Vaciar la papelera?", ConfirmText = "Se borra definitivamente todo lo que está en la papelera de reciclaje.",
                    Run = () => Native.SHEmptyRecycleBinW(IntPtr.Zero, null, 0x1 | 0x2 | 0x4) == 0 ? null : "No se pudo vaciar la papelera."
                });
            if (plan.HiberfilSize > 512L * 1024 * 1024)
                list.Add(new ActionItem
                {
                    Glyph = "", Title = "Apagar la hibernación", Size = plan.HiberfilSize,
                    Detail = "Borra el archivo hiberfil.sys. También se apaga el «inicio rápido»: la PC puede tardar unos segundos más en prender.",
                    SizeText = Fmt.Size(plan.HiberfilSize), Color = KindBrush(Kind.Personal), Back = KindBack(Kind.Personal), ButtonText = "Apagar",
                    ConfirmTitle = "¿Apagar la hibernación?", ConfirmText = "Se ejecuta «powercfg /h off». Si después la querés de vuelta, se prende con «powercfg /h on».",
                    Run = () => RunHidden("powercfg.exe", "/h off")
                });
            if (plan.WindowsOldSize > 0)
                list.Add(new ActionItem
                {
                    Glyph = "", Title = "Borrar la versión anterior de Windows", Size = plan.WindowsOldSize,
                    Detail = "La carpeta Windows.old. Si la borrás, ya no podés volver a la versión anterior. Se hace desde Configuración de Windows.",
                    SizeText = Fmt.Size(plan.WindowsOldSize), Color = KindBrush(Kind.Programa), Back = KindBack(Kind.Programa), ButtonText = "Abrir Configuración",
                    Run = () => { try { Process.Start("ms-settings:storagesense"); return null; } catch { return "No se pudo abrir Configuración."; } }
                });
            if (plan.WinSxSSize > 8L * 1024 * 1024 * 1024)
                list.Add(new ActionItem
                {
                    Glyph = "", Title = "Achicar las actualizaciones viejas de Windows", Size = 0,
                    Detail = "Borra versiones viejas de componentes que Windows ya no usa. Tarda unos minutos: se abre una ventana negra, no la cierres.",
                    SizeText = "Puede liberar varios GB", Color = KindBrush(Kind.Sistema), Back = KindBack(Kind.Sistema), ButtonText = "Limpiar",
                    ConfirmTitle = "¿Limpiar componentes de Windows?", ConfirmText = "Se ejecuta la herramienta oficial de Windows (DISM). Tarda varios minutos y no hace falta reiniciar.",
                    Run = () =>
                    {
                        try
                        {
                            Process.Start(new ProcessStartInfo("cmd.exe", "/k \"echo Limpiando componentes de Windows (puede tardar varios minutos)... & Dism.exe /Online /Cleanup-Image /StartComponentCleanup & echo. & echo Listo. Ya podes cerrar esta ventana.\"") { UseShellExecute = true });
                            return null;
                        }
                        catch { return "No se pudo iniciar la limpieza."; }
                    }
                });
            return list;
        }

        private static string RunHidden(string exe, string args)
        {
            try
            {
                using (var p = Process.Start(new ProcessStartInfo(exe, args) { CreateNoWindow = true, UseShellExecute = false }))
                {
                    p.WaitForExit(30000);
                    return p.ExitCode == 0 ? null : "Windows no permitió hacer el cambio.";
                }
            }
            catch (Exception ex) { return ex.Message; }
        }

        private void RunAction(ActionItem a)
        {
            Action run = () =>
            {
                string err = a.Run();
                if (err != null) { ShowModal("No se pudo", err, "Entendido", null, "", null); return; }
                a.IsDone = true;
                freedTotal += a.Size;
                ShowToast(a.Size > 0 ? "Liberaste " + Fmt.Size(a.Size) : "Listo");
            };
            if (a.ConfirmTitle != null) ShowModal(a.ConfirmTitle, a.ConfirmText, "Sí, hacerlo", "Cancelar", a.Glyph, run);
            else run();
        }

        // =============================================================
        // Final
        // =============================================================
        private void ShowDone()
        {
            titleText.Text = "¡Terminamos!";
            subtitleText.Text = "Tu PC tiene más lugar libre. Podés volver a pasar GoCleaner cuando quieras: es gratis y lo va a seguir siendo.";
            doneFreed.Text = Fmt.Size(freedTotal);
            var rows = new List<DriveResult>();
            foreach (var kv in freeBefore)
            {
                try
                {
                    var d = new DriveInfo(kv.Key);
                    long now = d.TotalFreeSpace, gain = now - kv.Value;
                    rows.Add(new DriveResult
                    {
                        Name = "Disco " + kv.Key.TrimEnd('\\'),
                        Detail = "Tenías " + Fmt.Size(kv.Value) + " libres · ahora " + Fmt.Size(now),
                        Gain = gain > 0 ? "+" + Fmt.Size(gain) : ""
                    });
                }
                catch { }
            }
            doneDrives.ItemsSource = rows;
            ShowOnly(panelDone);
            SetNext("Analizar de nuevo", false);
            btnSkip.Visibility = Visibility.Visible;
            btnSkip.Content = "Cerrar";
        }

        // =============================================================
        // Ventanas emergentes, aviso, configuración
        // =============================================================
        private void ShowModal(string title, string text, string ok, string cancel, string glyph, Action onOk)
        {
            modalTitle.Text = title;
            modalText.Text = text;
            modalIcon.Text = glyph;
            modalOk.Content = ok;
            modalCancel.Content = cancel ?? "";
            modalCancel.Visibility = cancel == null ? Visibility.Collapsed : Visibility.Visible;
            modalAction = onOk;
            modal.Visibility = Visibility.Visible;
        }

        private void CloseModal()
        {
            modal.Visibility = Visibility.Collapsed;
            modalAction = null;
        }

        private void ConfirmGitHub()
        {
            ShowModal("Vas a salir de GoCleaner",
                "Se va a abrir tu navegador en el repositorio del proyecto en GitHub:\n" + RepoUrl.Replace("https://", "") +
                "\n\nAhí está el código y las descargas. Para abrirlo hace falta internet. GoCleaner no envía ningún dato tuyo.",
                "Abrir GitHub", "Quedarme acá", "",
                () => { try { Process.Start(new ProcessStartInfo(RepoUrl) { UseShellExecute = true }); } catch { } });
        }

        private void ShowToast(string text)
        {
            toastText.Text = text;
            var a = new DoubleAnimationUsingKeyFrames();
            a.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(180))));
            a.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(2800))));
            a.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(3200))));
            toast.BeginAnimation(UIElement.OpacityProperty, a);
        }

        private static void Spin(Path p, bool on)
        {
            var rt = (RotateTransform)p.RenderTransform;
            if (on) rt.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, 360, TimeSpan.FromSeconds(0.9)) { RepeatBehavior = RepeatBehavior.Forever });
            else rt.BeginAnimation(RotateTransform.AngleProperty, null);
        }

        private void OpenSettings()
        {
            loadingSettings = true;
            themeAuto.IsChecked = Config.Theme == "auto";
            themeLight.IsChecked = Config.Theme == "light";
            themeDark.IsChecked = Config.Theme == "dark";
            setTemp.IsChecked = Config.AutoTemp;
            setLeftovers.IsChecked = Config.AutoLeftovers;
            setRecycle.IsChecked = Config.AutoRecycle;
            loadingSettings = false;
            RefreshExclusions();
            settingsPanel.Visibility = Visibility.Visible;
        }

        private void RefreshExclusions()
        {
            exclList.ItemsSource = null;
            exclList.ItemsSource = Config.Exclusions.ToList();
            exclEmpty.Visibility = Config.Exclusions.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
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
