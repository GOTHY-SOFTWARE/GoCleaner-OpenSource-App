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
[assembly: System.Reflection.AssemblyDescription("GoCleaner - analizador de espacio y limpiador de temporales (open source)")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.0.0")]

namespace GoCleaner
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            // Modos de diagnóstico (no borran nada):
            //   --report <ruta> <salida.txt>        analiza y escribe un informe de texto
            //   --dryclean <salida.txt>             muestra qué limpiaría, sin borrar
            //   --shot <ruta> <salida.png> [página] captura de la interfaz con los resultados
            if (args.Length >= 3 && args[0] == "--report") return Report(args[1], args[2]);
            if (args.Length >= 2 && args[0] == "--dryclean") return DryClean(args[1]);
            if (args.Length >= 3 && args[0] == "--shot") return Shot(args[1], args[2], args.Length > 3 ? int.Parse(args[3]) : 0);

            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            app.DispatcherUnhandledException += (s, e) =>
            {
                MessageBox.Show("Ocurrió un error inesperado:\n\n" + e.Exception.Message, "GoCleaner", MessageBoxButton.OK, MessageBoxImage.Error);
                e.Handled = true;
            };
            var ui = new MainUI();
            app.Run(ui.Win);
            return 0;
        }

        private static int Report(string path, string outFile)
        {
            Classifier.Init(Cleaner.GetTargets());
            var sc = new Scanner();
            var sw = Stopwatch.StartNew();
            var root = sc.ScanRoot(path);
            sw.Stop();
            var sb = new StringBuilder();
            sb.AppendLine("Ruta: " + path);
            sb.AppendLine("Tiempo: " + sw.Elapsed.TotalSeconds.ToString("0.00") + " s");
            sb.AppendLine("Total: " + Fmt.Size(root.Size) + "  archivos=" + sc.FilesScanned + "  carpetas=" + sc.DirsScanned + "  sin acceso=" + sc.DeniedDirs);
            sw.Restart();
            var sum = MainUI.Summarize(new List<DirNode> { root });
            sb.AppendLine("Resumen por categoría: " + sw.Elapsed.TotalSeconds.ToString("0.00") + " s");
            foreach (Kind k in Enum.GetValues(typeof(Kind))) sb.AppendLine(string.Format("   {0,-14} {1}", k, Fmt.Size(sum.KindSizes[(int)k])));
            var revisar = new List<KeyValuePair<string, long>>();
            CollectKind(root, Kind.Revisar, revisar);
            foreach (var kv in revisar.OrderByDescending(x => x.Value).Take(10)) sb.AppendLine(string.Format("      revisar {0,10}  {1}", Fmt.Size(kv.Value), kv.Key));
            sb.AppendLine();
            foreach (var c in root.Children.Take(25))
            {
                var v = Classifier.ForDir(c.FullPath);
                sb.AppendLine(string.Format("{0,12}  {1,-40} [{2}] {3}", Fmt.Size(c.Size), c.Name, v.Tag, v.Advice));
            }
            sb.AppendLine();
            foreach (var f in sc.TopFiles().Take(30))
            {
                var v = Classifier.ForFile(f.FullPath, f.Name);
                sb.AppendLine(string.Format("{0,12}  [{1}] {2}", Fmt.Size(f.Size), v.Tag, f.FullPath));
            }
            File.WriteAllText(outFile, sb.ToString(), Encoding.UTF8);
            return 0;
        }

        // Lista las carpetas de más arriba que caen en una categoría (diagnóstico).
        private static void CollectKind(DirNode d, Kind k, List<KeyValuePair<string, long>> acc)
        {
            foreach (var c in d.Children)
            {
                if (c.Reparse) continue;
                string p = c.FullPath;
                if (Classifier.ForDir(p).Kind == k) acc.Add(new KeyValuePair<string, long>(p, c.Size));
                else CollectKind(c, k, acc);
            }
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

        private static int Shot(string path, string png, int page)
        {
            var app = new Application();
            var ui = new MainUI();
            ui.Win.WindowStartupLocation = WindowStartupLocation.Manual;
            ui.Win.Left = 0;
            ui.Win.Top = 0;
            ui.Win.Show();
            ui.Win.WindowState = WindowState.Normal;
            ui.Win.Width = 1320;
            ui.Win.Height = 840;
            Pump();
            if (path != "-") ui.RunSyncForTest(new List<string> { path });
            ui.SelectPage(page);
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
