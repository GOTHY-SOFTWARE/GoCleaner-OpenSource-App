using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

[assembly: System.Reflection.AssemblyTitle("GoCleaner")]
[assembly: System.Reflection.AssemblyProduct("GoCleaner")]
[assembly: System.Reflection.AssemblyCompany("Gothy Software")]
[assembly: System.Reflection.AssemblyCopyright("© 2026 Gothy Software")]
[assembly: System.Reflection.AssemblyDescription("GoCleaner - limpiador de disco guiado, gratis y open source")]
[assembly: System.Reflection.AssemblyVersion("1.1.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.1.0.0")]

namespace GoCleaner
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            // Modos de diagnóstico (NO borran nada):
            //   --plan <ruta> <salida.txt>               qué propondría cada paso del asistente
            //   --dryclean <salida.txt>                  qué borraría la limpieza automática
            //   --shot <ruta|-> <salida.png> <paso> [dia|noche]   captura de un paso (-1 bienvenida, 98 configuración, 97 aviso de GitHub)
            if (args.Length >= 3 && args[0] == "--plan") return PlanReport(args[1], args[2]);
            if (args.Length >= 2 && args[0] == "--dryclean") return DryClean(args[1]);
            if (args.Length >= 3 && args[0] == "--flowtest")
            {
                // --flowtest <carpeta de prueba> <salida.txt> [clave HKCU de prueba]   (SÍ borra, pero solo lo de la carpeta/clave de prueba)
                var app2 = new Application();
                Config.Load();
                var ui2 = new MainUI();
                ui2.Win.Show();
                var log = new StringBuilder();
                ui2.FlowTest(args[1], args.Length > 3 ? args[3] : null, log);
                File.WriteAllText(args[2], log.ToString(), Encoding.UTF8);
                ui2.Win.Close();
                return 0;
            }
            if (args.Length >= 4 && args[0] == "--shot") return Shot(args[1], args[2], int.Parse(args[3]), args.Length > 4 ? args[4] : null);

            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            app.DispatcherUnhandledException += (s, e) =>
            {
                MessageBox.Show("Ocurrió un error inesperado:\n\n" + e.Exception.Message, "GoCleaner", MessageBoxButton.OK, MessageBoxImage.Error);
                e.Handled = true;
            };
            Config.Load();
            var ui = new MainUI();
            app.Run(ui.Win);
            return 0;
        }

        private static int PlanReport(string path, string outFile)
        {
            Config.Load();
            Classifier.Init(Cleaner.GetTargets());
            var sw = Stopwatch.StartNew();
            var sc = new Scanner();
            var roots = new List<DirNode> { sc.ScanRoot(path) };
            var tScan = sw.Elapsed.TotalSeconds;
            sw.Restart();
            var left = Leftovers.Find(roots, MainUI.KindBrush, MainUI.KindBack);
            var tLeft = sw.Elapsed.TotalSeconds;
            sw.Restart();
            var plan = PlanBuilder.Build(roots, MainUI.KindBrush, MainUI.KindBack);
            var tPlan = sw.Elapsed.TotalSeconds;

            var sb = new StringBuilder();
            sb.AppendLine("SIMULACIÓN — no se borró nada");
            sb.AppendLine(string.Format("Análisis {0:0.0} s · restos {1:0.0} s · plan {2:0.0} s · {3} archivos", tScan, tLeft, tPlan, sc.FilesScanned));
            Action<string, IEnumerable<CleanGroup>> dump = (title, groups) =>
            {
                sb.AppendLine();
                sb.AppendLine("=== " + title + " ===");
                foreach (var g in groups)
                {
                    sb.AppendLine(string.Format("[{0}] {1}  —  {2} · {3}", g.IsChecked == true ? "x" : g.IsChecked == false ? " " : "~", g.Title, g.SizeText, g.CountText));
                    foreach (var i in g.Items.Take(12)) sb.AppendLine(string.Format("      {0,10}  {1}  ({2})", i.SizeText, i.Path, i.Detail));
                    if (g.Items.Count > 12) sb.AppendLine("      … y " + (g.Items.Count - 12) + " más");
                }
            };
            dump("Restos de programas desinstalados", left.Groups);
            dump("Basura que se puede borrar", plan.Borrable);
            dump("Revisar antes de borrar", plan.Review);
            dump("Lo más grande", plan.Large);
            sb.AppendLine();
            sb.AppendLine("Papelera: " + Fmt.Size(plan.RecycleBinSize) + " · hiberfil: " + Fmt.Size(plan.HiberfilSize) + " · Windows.old: " + Fmt.Size(plan.WindowsOldSize) + " · WinSxS: " + Fmt.Size(plan.WinSxSSize));
            File.WriteAllText(outFile, sb.ToString(), Encoding.UTF8);
            return 0;
        }

        private static int DryClean(string outFile)
        {
            var targets = Cleaner.GetTargets();
            var res = Cleaner.Run(targets, true, true);
            var sb = new StringBuilder();
            sb.AppendLine("SIMULACIÓN (no se borró nada). Ubicaciones vigiladas: " + targets.Count);
            foreach (var r in res)
                sb.AppendLine(string.Format("{0,12}  borrables={1,-6} recientes={2,-6} {3}  ({4})", Fmt.Size(r.Bytes), r.Deleted, r.Recent, r.Label, r.Path));
            sb.AppendLine("TOTAL: " + Fmt.Size(res.Sum(r => r.Bytes)));
            File.WriteAllText(outFile, sb.ToString(), Encoding.UTF8);
            return 0;
        }

        private static void Pump()
        {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new DispatcherOperationCallback(o => { ((DispatcherFrame)o).Continue = false; return null; }), frame);
            Dispatcher.PushFrame(frame);
        }

        private static int Shot(string path, string png, int step, string theme)
        {
            var app = new Application();
            Config.Load();
            string savedTheme = Config.Theme;
            if (theme == "dia") Config.Theme = "light";
            if (theme == "noche") Config.Theme = "dark";
            var ui = new MainUI();
            Config.Theme = savedTheme; // la captura no cambia la preferencia guardada
            ui.Win.WindowStartupLocation = WindowStartupLocation.Manual;
            ui.Win.Left = 0;
            ui.Win.Top = 0;
            ui.Win.Width = 1120;
            ui.Win.Height = 800;
            ui.Win.Show();
            Pump();
            if (path != "-" && step >= 0 && step < 90)
            {
                ui.RunSyncForTest(new List<string> { path }, step);
                ui.ExpandFirstGroupForTest();
            }
            else if (step == 98) ui.ShowSettingsForTest();
            else if (step == 97) ui.ShowGitHubForTest();
            for (int i = 0; i < 6; i++) { Pump(); System.Threading.Thread.Sleep(60); }
            var root = (FrameworkElement)ui.Win.Content;
            var rtb = new RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.DrawRectangle(ui.Win.Background, null, new Rect(0, 0, root.ActualWidth, root.ActualHeight));
                dc.DrawRectangle(new VisualBrush(root), null, new Rect(0, 0, root.ActualWidth, root.ActualHeight));
            }
            rtb.Render(dv);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            using (var fs = File.Create(png)) enc.Save(fs);
            ui.Win.Close();
            return 0;
        }
    }
}
