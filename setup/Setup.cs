using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media.Animation;
using System.Windows.Media;
using Microsoft.Win32;

[assembly: AssemblyTitle("Instalador de GoCleaner")]
[assembly: AssemblyProduct("GoCleaner")]
[assembly: AssemblyCompany("Gothy Software")]
[assembly: AssemblyCopyright("© 2026 Gothy Software")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

namespace GoCleanerSetup
{
    internal static class Setup
    {
        public const string AppName = "GoCleaner";
        public const string Publisher = "Gothy Software";
        public const string Version = "1.1.0";
        public const string UninstKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\GoCleaner";

        public static string InstallDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Publisher, AppName); }
        }

        public static string StartMenuLink
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), AppName + ".lnk"); }
        }

        public static string DesktopLink
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), AppName + ".lnk"); }
        }

        [STAThread]
        private static int Main(string[] args)
        {
            bool silent = Array.Exists(args, a => a.Equals("/S", StringComparison.OrdinalIgnoreCase) || a.Equals("/silent", StringComparison.OrdinalIgnoreCase));
            if (Array.Exists(args, a => a.Equals("/uninstall", StringComparison.OrdinalIgnoreCase)))
                return Uninstall(silent);
            if (silent) return Install(true) == null ? 0 : 1;

            var app = new Application();
            if (args.Length >= 2 && args[0] == "--shot")
            {
                // Captura de la pantalla del instalador (no instala nada)
                var w = new SetupWindow().Win;
                w.Show();
                w.Dispatcher.Invoke(new Action(() => { }), System.Windows.Threading.DispatcherPriority.ContextIdle);
                var root = (FrameworkElement)w.Content;
                var rtb = new System.Windows.Media.Imaging.RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                var dv = new DrawingVisual();
                using (var dc = dv.RenderOpen())
                {
                    dc.DrawRectangle(w.Background, null, new Rect(0, 0, root.ActualWidth, root.ActualHeight));
                    dc.DrawRectangle(new VisualBrush(root), null, new Rect(0, 0, root.ActualWidth, root.ActualHeight));
                }
                rtb.Render(dv);
                var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
                enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(rtb));
                using (var fs = File.Create(args[1])) enc.Save(fs);
                w.Close();
                return 0;
            }
            app.Run(new SetupWindow().Win);
            return 0;
        }

        /// <summary>Instala. Devuelve null si salió bien, o el mensaje de error.</summary>
        public static string Install(bool desktopIcon)
        {
            try
            {
                KillRunning();
                string dir = InstallDir;
                Directory.CreateDirectory(dir);
                string exe = Path.Combine(dir, AppName + ".exe");
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("GoCleaner.exe"))
                using (FileStream fs = File.Create(exe))
                    s.CopyTo(fs);

                string uninst = Path.Combine(dir, "Desinstalar.exe");
                string self = Assembly.GetExecutingAssembly().Location;
                if (!string.Equals(Path.GetFullPath(self), Path.GetFullPath(uninst), StringComparison.OrdinalIgnoreCase))
                    File.Copy(self, uninst, true);

                CreateShortcut(StartMenuLink, exe, dir, "GoCleaner - analizar y limpiar el disco");
                if (desktopIcon) CreateShortcut(DesktopLink, exe, dir, "GoCleaner - analizar y limpiar el disco");
                else if (File.Exists(DesktopLink)) File.Delete(DesktopLink);

                using (var k = Registry.LocalMachine.CreateSubKey(UninstKey))
                {
                    k.SetValue("DisplayName", "GoCleaner");
                    k.SetValue("DisplayVersion", Version);
                    k.SetValue("Publisher", Publisher);
                    k.SetValue("DisplayIcon", exe + ",0");
                    k.SetValue("InstallLocation", dir);
                    k.SetValue("UninstallString", "\"" + uninst + "\" /uninstall");
                    k.SetValue("QuietUninstallString", "\"" + uninst + "\" /uninstall /S");
                    k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    k.SetValue("EstimatedSize", (int)((new FileInfo(exe).Length + new FileInfo(uninst).Length) / 1024), RegistryValueKind.DWord);
                    k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
                }
                return null;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }

        public static void Launch()
        {
            string exe = Path.Combine(InstallDir, AppName + ".exe");
            try { Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = InstallDir, UseShellExecute = true }); } catch { }
        }

        private static void KillRunning()
        {
            foreach (var p in Process.GetProcessesByName(AppName))
            {
                try { p.Kill(); p.WaitForExit(3000); } catch { }
            }
        }

        private static int Uninstall(bool silent)
        {
            if (!silent && MessageBox.Show("¿Desinstalar GoCleaner?", "GoCleaner", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return 1;
            KillRunning();
            try { if (File.Exists(StartMenuLink)) File.Delete(StartMenuLink); } catch { }
            try { if (File.Exists(DesktopLink)) File.Delete(DesktopLink); } catch { }
            try { Registry.LocalMachine.DeleteSubKeyTree(UninstKey, false); } catch { }
            string dir = InstallDir;
            try { File.Delete(Path.Combine(dir, AppName + ".exe")); } catch { }
            // El desinstalador no puede borrarse a sí mismo mientras corre: lo hace cmd al terminar.
            string parent = Path.GetDirectoryName(dir);
            try
            {
                Process.Start(new ProcessStartInfo("cmd.exe", "/c ping 127.0.0.1 -n 3 > nul & rmdir /s /q \"" + dir + "\" & rmdir \"" + parent + "\"")
                {
                    CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath()
                });
            }
            catch { }
            if (!silent) MessageBox.Show("GoCleaner se desinstaló.", "GoCleaner", MessageBoxButton.OK, MessageBoxImage.Information);
            return 0;
        }

        private static void CreateShortcut(string lnkPath, string target, string workDir, string description)
        {
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(t);
            object lnk = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
            Type lt = lnk.GetType();
            lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, lnk, new object[] { target });
            lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, lnk, new object[] { workDir });
            lt.InvokeMember("Description", BindingFlags.SetProperty, null, lnk, new object[] { description });
            lt.InvokeMember("IconLocation", BindingFlags.SetProperty, null, lnk, new object[] { target + ",0" });
            lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, lnk, null);
            System.Runtime.InteropServices.Marshal.FinalReleaseComObject(lnk);
            System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell);
        }
    }

    internal sealed class SetupWindow
    {
        public readonly Window Win;

        private const string Xaml = @"
<Window xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
        xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
        xmlns:shell='clr-namespace:System.Windows.Shell;assembly=PresentationFramework'
        Title='Instalar GoCleaner' Width='600' Height='460' ResizeMode='NoResize' WindowStartupLocation='CenterScreen'
        Background='#0A0F1E' Foreground='#E8ECF5' FontFamily='Segoe UI Variable Text, Segoe UI' FontSize='13' UseLayoutRounding='True'>
  <shell:WindowChrome.WindowChrome>
    <shell:WindowChrome CaptionHeight='40' ResizeBorderThickness='0' GlassFrameThickness='0' CornerRadius='0'/>
  </shell:WindowChrome.WindowChrome>
  <Window.Resources>
    <FontFamily x:Key='Icon'>Segoe Fluent Icons, Segoe MDL2 Assets</FontFamily>
    <LinearGradientBrush x:Key='Accent' StartPoint='0,0' EndPoint='1,1'>
      <GradientStop Color='#22D3EE' Offset='0'/><GradientStop Color='#6366F1' Offset='1'/>
    </LinearGradientBrush>
    <Style x:Key='Primary' TargetType='Button'>
      <Setter Property='Foreground' Value='White'/><Setter Property='FontSize' Value='14.5'/><Setter Property='FontWeight' Value='SemiBold'/>
      <Setter Property='Cursor' Value='Hand'/><Setter Property='Background' Value='{StaticResource Accent}'/>
      <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
        <Grid>
          <Border CornerRadius='23' Background='{TemplateBinding Background}' Opacity='0.45' Margin='6,10,6,-6' IsHitTestVisible='False'><Border.Effect><BlurEffect Radius='18'/></Border.Effect></Border>
          <Border CornerRadius='23' Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
          <Border x:Name='hl' CornerRadius='23' Background='White' Opacity='0' IsHitTestVisible='False'/>
        </Grid>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='hl' Property='Opacity' Value='0.1'/></Trigger>
          <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.5'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate></Setter.Value></Setter>
    </Style>
    <Style x:Key='Ghost' TargetType='Button'>
      <Setter Property='Foreground' Value='#C3CBDC'/><Setter Property='Cursor' Value='Hand'/>
      <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
        <Border x:Name='bd' CornerRadius='23' Background='#151F38' BorderBrush='#24314F' BorderThickness='1' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
        <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bd' Property='Background' Value='#1C2847'/></Trigger></ControlTemplate.Triggers>
      </ControlTemplate></Setter.Value></Setter>
    </Style>
    <Style x:Key='Chrome' TargetType='Button'>
      <Setter Property='Foreground' Value='#8A95AE'/><Setter Property='FontFamily' Value='{StaticResource Icon}'/><Setter Property='FontSize' Value='10'/>
      <Setter Property='Width' Value='46'/><Setter Property='Height' Value='40'/><Setter Property='shell:WindowChrome.IsHitTestVisibleInChrome' Value='True'/>
      <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
        <Border x:Name='bd' Background='Transparent'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
        <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bd' Property='Background' Value='#E81123'/><Setter Property='Foreground' Value='White'/></Trigger></ControlTemplate.Triggers>
      </ControlTemplate></Setter.Value></Setter>
    </Style>
    <Style x:Key='Switch' TargetType='CheckBox'>
      <Setter Property='Cursor' Value='Hand'/><Setter Property='Foreground' Value='#E8ECF5'/>
      <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'>
        <Grid Background='Transparent'>
          <Grid.ColumnDefinitions><ColumnDefinition Width='Auto'/><ColumnDefinition/></Grid.ColumnDefinitions>
          <Border x:Name='track' Width='40' Height='22' CornerRadius='11' Background='#24314F' VerticalAlignment='Center'>
            <Border x:Name='knob' Width='16' Height='16' CornerRadius='8' Background='#8A95AE' HorizontalAlignment='Left' Margin='3,0'/>
          </Border>
          <ContentPresenter Grid.Column='1' Margin='12,0,0,0' VerticalAlignment='Center'/>
        </Grid>
        <ControlTemplate.Triggers>
          <Trigger Property='IsChecked' Value='True'><Setter TargetName='track' Property='Background' Value='{StaticResource Accent}'/><Setter TargetName='knob' Property='HorizontalAlignment' Value='Right'/><Setter TargetName='knob' Property='Background' Value='White'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate></Setter.Value></Setter>
    </Style>
  </Window.Resources>
  <Border BorderBrush='#1E2A47' BorderThickness='1'>
    <Grid ClipToBounds='True'>
      <Ellipse Width='420' Height='420' Fill='{StaticResource Accent}' Opacity='0.10' HorizontalAlignment='Right' VerticalAlignment='Top' Margin='0,-220,-160,0'>
        <Ellipse.Effect><BlurEffect Radius='90'/></Ellipse.Effect>
      </Ellipse>
      <Button x:Name='BtnClose' Style='{StaticResource Chrome}' Content='&#xE8BB;' HorizontalAlignment='Right' VerticalAlignment='Top'/>
      <StackPanel Margin='40,44,40,0'>
        <StackPanel Orientation='Horizontal'>
          <Grid Width='64' Height='64'>
            <Border CornerRadius='22' Background='{StaticResource Accent}'>
              <Border.Effect><DropShadowEffect Color='#22D3EE' BlurRadius='24' ShadowDepth='0' Opacity='0.4'/></Border.Effect>
            </Border>
            <Ellipse Width='32' Height='32' Fill='White' HorizontalAlignment='Left' VerticalAlignment='Top' Margin='11,22,0,0'/>
            <Path Data='M 17.5,35 A 10.5,10.5 0 0 1 25.5,27' Stroke='#22D3EE' StrokeThickness='3' StrokeStartLineCap='Round' StrokeEndLineCap='Round' Opacity='0.75'/>
            <Ellipse Width='16' Height='16' Fill='White' Opacity='0.94' HorizontalAlignment='Left' VerticalAlignment='Top' Margin='38.5,13,0,0'/>
            <Ellipse Width='8.5' Height='8.5' Fill='White' Opacity='0.82' HorizontalAlignment='Left' VerticalAlignment='Top' Margin='45.7,37.7,0,0'/>
            <Path Data='M 16.5,8 L 17.9,13 L 22.8,14.5 L 17.9,16 L 16.5,21 L 15.1,16 L 10.2,14.5 L 15.1,13 Z' Fill='White'/>
          </Grid>
          <StackPanel Margin='16,0,0,0' VerticalAlignment='Center'>
            <StackPanel Orientation='Horizontal'>
              <TextBlock FontSize='28' FontWeight='Bold' FontFamily='Segoe UI Variable Display, Segoe UI'><Run Text='Go' Foreground='#67E8F9'/><Run Text='Cleaner' Foreground='White'/></TextBlock>
              <Border Background='#2DD4BF' CornerRadius='6' Padding='7,2' Margin='12,0,0,0' VerticalAlignment='Center'>
                <TextBlock Text='OPEN SOURCE' FontSize='11' FontWeight='Bold' Foreground='#052421'/>
              </Border>
            </StackPanel>
            <TextBlock Text='by Gothy Software  ·  versión 1.1' Foreground='#6B7794' FontSize='12.5'/>
          </StackPanel>
        </StackPanel>

        <Grid x:Name='PageInstall' Margin='0,30,0,0'>
          <StackPanel>
            <TextBlock TextWrapping='Wrap' Foreground='#A3ADC2' FontSize='13.5' LineHeight='20'>Te guía paso a paso para hacer lugar en tu PC: borra temporales, cachés y restos de programas desinstalados, y te muestra lo que más ocupa para que decidas.</TextBlock>
            <Border Background='#111A30' BorderBrush='#1A2541' BorderThickness='1' CornerRadius='22' Padding='18,12' Margin='0,18,0,0'>
              <DockPanel>
                <TextBlock Text='&#xE8B7;' FontFamily='{StaticResource Icon}' Foreground='#5EEAD4' FontSize='15' VerticalAlignment='Center'/>
                <TextBlock x:Name='PathText' Margin='12,0,0,0' Foreground='#C3CBDC' VerticalAlignment='Center' TextTrimming='CharacterEllipsis'/>
              </DockPanel>
            </Border>
            <CheckBox x:Name='ChkDesktop' Style='{StaticResource Switch}' IsChecked='True' Margin='2,18,0,0' Content='Crear acceso directo en el escritorio'/>
            <TextBlock Margin='0,18,0,0' Foreground='#5EB5A8' FontSize='11.5' TextWrapping='Wrap'>Este software es open source, y será gratis de por vida. Funciona sin internet y no envía datos.</TextBlock>
          </StackPanel>
        </Grid>

        <StackPanel x:Name='PageWorking' Margin='0,46,0,0' Visibility='Collapsed'>
          <TextBlock x:Name='WorkText' Text='Instalando GoCleaner…' FontSize='17' FontWeight='SemiBold'/>
          <Border x:Name='Track' Height='6' CornerRadius='3' Background='#1E2A47' Margin='0,16,0,0' ClipToBounds='True'>
            <Border x:Name='Bar' Width='160' HorizontalAlignment='Left' CornerRadius='3' Background='{StaticResource Accent}'>
              <Border.RenderTransform><TranslateTransform/></Border.RenderTransform>
            </Border>
          </Border>
        </StackPanel>

        <StackPanel x:Name='PageDone' Margin='0,34,0,0' Visibility='Collapsed'>
          <StackPanel Orientation='Horizontal'>
            <Border Width='34' Height='34' CornerRadius='17' Background='#0F2E2B'>
              <TextBlock Text='&#xE73E;' FontFamily='{StaticResource Icon}' Foreground='#2DD4BF' FontSize='15' HorizontalAlignment='Center' VerticalAlignment='Center'/>
            </Border>
            <TextBlock Text='¡Listo! GoCleaner quedó instalado.' FontSize='18' FontWeight='SemiBold' Margin='14,0,0,0' VerticalAlignment='Center'/>
          </StackPanel>
          <TextBlock Margin='48,8,0,0' Foreground='#8A95AE' TextWrapping='Wrap'>Lo encontrás en el menú Inicio. Se desinstala desde Configuración › Aplicaciones.</TextBlock>
        </StackPanel>
      </StackPanel>

      <StackPanel Orientation='Horizontal' HorizontalAlignment='Right' VerticalAlignment='Bottom' Margin='0,0,40,32'>
        <Button x:Name='BtnCancel' Style='{StaticResource Ghost}' Content='Cancelar' Height='46' Padding='22,0' Margin='0,0,12,0'/>
        <Button x:Name='BtnInstall' Style='{StaticResource Primary}' Height='46' MinWidth='160' Padding='26,0'>
          <TextBlock x:Name='InstallLabel' Text='Instalar'/>
        </Button>
      </StackPanel>
    </Grid>
  </Border>
</Window>";

        private bool done;

        public SetupWindow()
        {
            Win = (Window)XamlReader.Parse(Xaml);
            ((TextBlock)Win.FindName("PathText")).Text = Setup.InstallDir;
            var btnInstall = (Button)Win.FindName("BtnInstall");
            var btnCancel = (Button)Win.FindName("BtnCancel");
            var label = (TextBlock)Win.FindName("InstallLabel");
            var chk = (CheckBox)Win.FindName("ChkDesktop");
            ((Button)Win.FindName("BtnClose")).Click += delegate { Win.Close(); };
            btnCancel.Click += delegate { Win.Close(); };

            btnInstall.Click += delegate
            {
                if (done) { Setup.Launch(); Win.Close(); return; }
                bool desktop = chk.IsChecked.GetValueOrDefault();
                Show("PageWorking");
                btnInstall.IsEnabled = false;
                btnCancel.Visibility = Visibility.Collapsed;
                var bar = (FrameworkElement)Win.FindName("Bar");
                var anim = new DoubleAnimation(-160, 520, TimeSpan.FromSeconds(1.2)) { RepeatBehavior = RepeatBehavior.Forever };
                ((TranslateTransform)bar.RenderTransform).BeginAnimation(TranslateTransform.XProperty, anim);
                var t = new Thread(() =>
                {
                    Thread.Sleep(700);
                    string err = Setup.Install(desktop);
                    Win.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        ((TranslateTransform)bar.RenderTransform).BeginAnimation(TranslateTransform.XProperty, null);
                        btnInstall.IsEnabled = true;
                        if (err != null)
                        {
                            Show("PageInstall");
                            btnCancel.Visibility = Visibility.Visible;
                            label.Text = "Reintentar";
                            MessageBox.Show(Win, "No se pudo instalar:\n\n" + err, "GoCleaner", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }
                        done = true;
                        Show("PageDone");
                        label.Text = "Abrir GoCleaner";
                        btnCancel.Content = "Cerrar";
                        btnCancel.Visibility = Visibility.Visible;
                    }));
                });
                t.IsBackground = true;
                t.Start();
            };
        }

        private void Show(string page)
        {
            foreach (var p in new[] { "PageInstall", "PageWorking", "PageDone" })
                ((FrameworkElement)Win.FindName(p)).Visibility = p == page ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
