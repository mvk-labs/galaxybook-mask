using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Principal;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using Microsoft.Win32;

namespace GalaxyBookMaskSetup
{
    public static class SetupProgram
    {
        public const string AppName = "Galaxy Book Mask";
        public const string AppVersion = "2.1";
        public const string ResourceName = "GalaxyBookMaskSetup.GalaxyBookMask.exe";
        public const string UninstallRegPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\GalaxyBookMask";
        public static readonly string InstallDir = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "GalaxyBookMask");
        public static readonly string StartMenuDir = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),
            "Galaxy Book Mask");

        [STAThread]
        public static int Main(string[] args)
        {
            AppContext.SetSwitch("Switch.System.Windows.DoNotScaleForDpiChanges", false);

            bool startUninstall = false;
            if (args != null && args.Length > 0)
            {
                string cmd = args[0].Trim().ToLowerInvariant();
                if (cmd == "--install-silent")
                {
                    bool enableStartup = args.Length > 1 ? args[1] == "1" : true;
                    bool desktopShortcut = args.Length > 2 ? args[2] == "1" : true;
                    bool launchAfter = args.Length > 3 ? args[3] == "1" : false;
                    return PerformInstall(enableStartup, desktopShortcut, launchAfter) ? 0 : 1;
                }
                if (cmd == "--uninstall-silent")
                {
                    return PerformUninstall() ? 0 : 1;
                }
                if (cmd == "--uninstall")
                {
                    startUninstall = true;
                }
            }

            RunGui(startUninstall);
            return 0;
        }

        private static void RunGui(bool startUninstall)
        {
            Application app = new Application();
            SetupWindow win = new SetupWindow(startUninstall);
            app.Run(win);
        }

        public static bool IsAdministrator()
        {
            try
            {
                WindowsIdentity identity = WindowsIdentity.GetCurrent();
                WindowsPrincipal principal = new WindowsPrincipal(identity);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch
            {
                return false;
            }
        }

        public static bool IsAlreadyInstalled()
        {
            return File.Exists(System.IO.Path.Combine(InstallDir, "GalaxyBookMask.exe"));
        }

        public static bool RunSelfElevated(string arguments)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = Assembly.GetExecutingAssembly().Location;
                psi.Arguments = arguments;
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                using (Process p = Process.Start(psi))
                {
                    if (p == null) return false;
                    p.WaitForExit();
                    return p.ExitCode == 0;
                }
            }
            catch
            {
                return false;
            }
        }

        private static void StopRunningAppInstances()
        {
            try
            {
                Process[] procs = Process.GetProcessesByName("GalaxyBookMask");
                foreach (Process p in procs)
                {
                    try
                    {
                        p.Kill();
                        p.WaitForExit(3000);
                    }
                    catch { }
                }
            }
            catch { }
        }

        private static void RunChildAndWait(string exePath, string arguments)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(exePath, arguments);
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                using (Process p = Process.Start(psi))
                {
                    if (p != null) p.WaitForExit(8000);
                }
            }
            catch { }
        }

        private static void CreateShortcut(string shortcutPath, string targetExe, string arguments, string description)
        {
            string dir = System.IO.Path.GetDirectoryName(shortcutPath);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(shellType);
            object shortcut = shellType.InvokeMember(
                "CreateShortcut",
                BindingFlags.InvokeMethod,
                null,
                shell,
                new object[] { shortcutPath });

            Type scType = shortcut.GetType();
            scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetExe });
            scType.InvokeMember("Arguments", BindingFlags.SetProperty, null, shortcut, new object[] { arguments ?? "" });
            scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { System.IO.Path.GetDirectoryName(targetExe) });
            scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { description });
            scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { targetExe + ",0" });
            scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
        }

        public static bool PerformInstall(bool enableStartup, bool desktopShortcut, bool launchAfter)
        {
            try
            {
                StopRunningAppInstances();

                if (!Directory.Exists(InstallDir))
                {
                    Directory.CreateDirectory(InstallDir);
                }

                string targetExe = System.IO.Path.Combine(InstallDir, "GalaxyBookMask.exe");
                string uninstExe = System.IO.Path.Combine(InstallDir, "Uninstall.exe");

                using (Stream res = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName))
                {
                    if (res == null) return false;
                    using (FileStream fs = File.Open(targetExe, FileMode.Create, FileAccess.Write))
                    {
                        res.CopyTo(fs);
                    }
                }

                string selfPath = Assembly.GetExecutingAssembly().Location;
                if (!string.Equals(selfPath, uninstExe, StringComparison.OrdinalIgnoreCase))
                {
                    File.Copy(selfPath, uninstExe, true);
                }

                // Start Menu shortcuts
                string startMenuLnk = System.IO.Path.Combine(StartMenuDir, "Galaxy Book Mask.lnk");
                CreateShortcut(startMenuLnk, targetExe, "", "Samsung Galaxy Ekosistemi Uyumluluk Yöneticisi");

                // Optional Desktop shortcut
                string desktopLnk = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    "Galaxy Book Mask.lnk");
                if (desktopShortcut)
                {
                    CreateShortcut(desktopLnk, targetExe, "", "Samsung Galaxy Ekosistemi Uyumluluk Yöneticisi");
                }

                // Register in Windows Apps & Features (Add/Remove Programs)
                using (RegistryKey key = Registry.LocalMachine.CreateSubKey(UninstallRegPath))
                {
                    if (key != null)
                    {
                        key.SetValue("DisplayName", AppName, RegistryValueKind.String);
                        key.SetValue("DisplayVersion", AppVersion, RegistryValueKind.String);
                        key.SetValue("Publisher", "Galaxy Book Mask (MIT)", RegistryValueKind.String);
                        key.SetValue("InstallLocation", InstallDir, RegistryValueKind.String);
                        key.SetValue("DisplayIcon", targetExe + ",0", RegistryValueKind.String);
                        key.SetValue("UninstallString", "\"" + uninstExe + "\" --uninstall", RegistryValueKind.String);
                        key.SetValue("QuietUninstallString", "\"" + uninstExe + "\" --uninstall-silent", RegistryValueKind.String);
                        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                        key.SetValue("EstimatedSize", 320, RegistryValueKind.DWord);
                    }
                }

                if (enableStartup)
                {
                    RunChildAndWait(targetExe, "--enable-startup");
                    RunChildAndWait(targetExe, "--apply-silent");
                }

                if (launchAfter)
                {
                    ProcessStartInfo psi = new ProcessStartInfo(targetExe);
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool PerformUninstall()
        {
            try
            {
                StopRunningAppInstances();

                string targetExe = System.IO.Path.Combine(InstallDir, "GalaxyBookMask.exe");
                if (File.Exists(targetExe))
                {
                    RunChildAndWait(targetExe, "--disable-startup");
                    RunChildAndWait(targetExe, "--restore-silent");
                }

                try { Registry.LocalMachine.DeleteSubKeyTree(@"SOFTWARE\GalaxyBookMask", false); } catch { }
                try { Registry.LocalMachine.DeleteSubKeyTree(UninstallRegPath, false); } catch { }

                try
                {
                    if (Directory.Exists(StartMenuDir)) Directory.Delete(StartMenuDir, true);
                }
                catch { }

                try
                {
                    string desktopLnk = System.IO.Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                        "Galaxy Book Mask.lnk");
                    if (File.Exists(desktopLnk)) File.Delete(desktopLnk);
                }
                catch { }

                string selfPath = Assembly.GetExecutingAssembly().Location;
                bool runningFromInstallDir = selfPath.StartsWith(InstallDir, StringComparison.OrdinalIgnoreCase);

                if (runningFromInstallDir)
                {
                    try { if (File.Exists(targetExe)) File.Delete(targetExe); } catch { }
                    try
                    {
                        ProcessStartInfo psi = new ProcessStartInfo("cmd.exe",
                            string.Format("/c ping 127.0.0.1 -n 3 > nul & rmdir /s /q \"{0}\"", InstallDir));
                        psi.CreateNoWindow = true;
                        psi.UseShellExecute = false;
                        psi.WindowStyle = ProcessWindowStyle.Hidden;
                        Process.Start(psi);
                    }
                    catch { }
                }
                else
                {
                    try
                    {
                        if (Directory.Exists(InstallDir)) Directory.Delete(InstallDir, true);
                    }
                    catch { }
                }

                return true;
            }
            catch
            {
                return false;
            }
        }
    }

    public class SetupWindow : Window
    {
        private TextBlock _headerSubtitle;
        private TextBlock _installPathText;
        private CheckBox _chkStartup;
        private CheckBox _chkDesktop;
        private CheckBox _chkLaunch;
        private Button _primaryBtn;
        private TextBlock _primaryBtnText;
        private Button _secondaryBtn;
        private TextBlock _footerText;
        private bool _uninstallMode;
        private bool _completed = false;

        private const string SetupXaml = @"
<Grid xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
      xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
      Margin='14'
      UseLayoutRounding='True'
      SnapsToDevicePixels='True'
      TextOptions.TextFormattingMode='Display'
      TextOptions.TextRenderingMode='ClearType'
      RenderOptions.BitmapScalingMode='HighQuality'>
    <Grid.Resources>
        <Style x:Key='ModernCheck' TargetType='CheckBox'>
            <Setter Property='Foreground' Value='#E2E8F0'/>
            <Setter Property='FontSize' Value='12.5'/>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Margin' Value='0,6'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='CheckBox'>
                        <StackPanel Orientation='Horizontal' Background='Transparent'>
                            <Border x:Name='Box' Width='18' Height='18' CornerRadius='5'
                                    Background='#1E293B' BorderBrush='#475569' BorderThickness='1.2'
                                    VerticalAlignment='Center' Margin='0,0,10,0'>
                                <Path x:Name='Tick' Data='M3,8.5 L6.5,12 L14,4.5' Stroke='White' StrokeThickness='2'
                                      StrokeStartLineCap='Round' StrokeEndLineCap='Round' StrokeLineJoin='Round'
                                      Visibility='Collapsed'/>
                            </Border>
                            <ContentPresenter VerticalAlignment='Center'/>
                        </StackPanel>
                        <ControlTemplate.Triggers>
                            <Trigger Property='IsChecked' Value='True'>
                                <Setter TargetName='Box' Property='Background' Value='#2563EB'/>
                                <Setter TargetName='Box' Property='BorderBrush' Value='#3B82F6'/>
                                <Setter TargetName='Tick' Property='Visibility' Value='Visible'/>
                            </Trigger>
                            <Trigger Property='IsMouseOver' Value='True'>
                                <Setter TargetName='Box' Property='BorderBrush' Value='#60A5FA'/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style x:Key='TitleBtn' TargetType='Button'>
            <Setter Property='Width' Value='30'/>
            <Setter Property='Height' Value='30'/>
            <Setter Property='Background' Value='Transparent'/>
            <Setter Property='Foreground' Value='#94A3B8'/>
            <Setter Property='BorderThickness' Value='0'/>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='Button'>
                        <Border x:Name='Bd' CornerRadius='8' Background='{TemplateBinding Background}'>
                            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property='IsMouseOver' Value='True'>
                                <Setter TargetName='Bd' Property='Background' Value='#1E293B'/>
                                <Setter Property='Foreground' Value='#F8FAFC'/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style x:Key='ActionBtn' TargetType='Button'>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='BorderThickness' Value='1'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='Button'>
                        <Border x:Name='Bd' CornerRadius='10' Background='{TemplateBinding Background}'
                                BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}'
                                Padding='{TemplateBinding Padding}'>
                            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property='IsMouseOver' Value='True'>
                                <Setter TargetName='Bd' Property='Opacity' Value='0.92'/>
                            </Trigger>
                            <Trigger Property='IsPressed' Value='True'>
                                <Setter TargetName='Bd' Property='Opacity' Value='0.82'/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>
    </Grid.Resources>

    <Border Background='#0F1523' CornerRadius='16'>
        <Border.Effect>
            <DropShadowEffect BlurRadius='22' ShadowDepth='4' Opacity='0.55' Color='#000000'/>
        </Border.Effect>
    </Border>

    <Border Background='#0F1523' BorderBrush='#253047' BorderThickness='1' CornerRadius='16'>
        <Grid>
            <Grid.RowDefinitions>
                <RowDefinition Height='Auto'/>
                <RowDefinition Height='*'/>
                <RowDefinition Height='Auto'/>
            </Grid.RowDefinitions>

            <!-- Header -->
            <Border x:Name='DragHeader' Grid.Row='0' Padding='20,16,16,14' Background='#131B2E'
                    CornerRadius='16,16,0,0' BorderBrush='#1E293B' BorderThickness='0,0,0,1'>
                <Grid>
                    <Grid.ColumnDefinitions>
                        <ColumnDefinition Width='Auto'/>
                        <ColumnDefinition Width='*'/>
                        <ColumnDefinition Width='Auto'/>
                    </Grid.ColumnDefinitions>

                    <Border Grid.Column='0' Width='38' Height='38' CornerRadius='10' Margin='0,0,12,0'>
                        <Border.Background>
                            <LinearGradientBrush StartPoint='0,0' EndPoint='1,1'>
                                <GradientStop Color='#1D4ED8' Offset='0'/>
                                <GradientStop Color='#3B82F6' Offset='1'/>
                            </LinearGradientBrush>
                        </Border.Background>
                        <Path Data='M12,3 L14.1,9.9 L21,12 L14.1,14.1 L12,21 L9.9,14.1 L3,12 L9.9,9.9 Z'
                              Fill='White' Stretch='Uniform' Width='20' Height='20'
                              HorizontalAlignment='Center' VerticalAlignment='Center'/>
                    </Border>

                    <StackPanel Grid.Column='1' VerticalAlignment='Center'>
                        <TextBlock Text='Galaxy Book Mask Kurulum' FontSize='16' FontWeight='SemiBold' Foreground='#F8FAFC'/>
                        <TextBlock x:Name='HeaderSubtitle' Text='v2.1 · Windows Kurulum Sihirbazı' FontSize='11.5' Foreground='#94A3B8' Margin='0,1,0,0'/>
                    </StackPanel>

                    <StackPanel Grid.Column='2' Orientation='Horizontal' VerticalAlignment='Top'>
                        <Button x:Name='CloseBtn' Style='{StaticResource TitleBtn}' Content='✕' FontSize='12' ToolTip='Kapat'/>
                    </StackPanel>
                </Grid>
            </Border>

            <!-- Body -->
            <StackPanel Grid.Row='1' Margin='20,16,20,16'>

                <Border Background='#161F33' BorderBrush='#243049' BorderThickness='1' CornerRadius='12' Padding='15'>
                    <StackPanel>
                        <TextBlock Text='HEDEF KLASÖR' FontSize='10.5' FontWeight='Bold' Foreground='#64748B' Margin='0,0,0,6'/>
                        <TextBlock x:Name='InstallPathText' Text='C:\Program Files\GalaxyBookMask'
                                   FontSize='12.5' FontWeight='Medium' Foreground='#F1F5F9' TextTrimming='CharacterEllipsis'/>
                        <TextBlock Text='Başlat Menüsüne ve Yüklü Uygulamalar listesine otomatik eklenir.'
                                   FontSize='11' Foreground='#94A3B8' Margin='0,4,0,0'/>
                    </StackPanel>
                </Border>

                <!-- Install Options -->
                <Border x:Name='InstallOptionsPanel' Background='#161F33' BorderBrush='#243049' BorderThickness='1'
                        CornerRadius='12' Padding='15,12' Margin='0,12,0,0'>
                    <StackPanel>
                        <TextBlock Text='KURULUM SEÇENEKLERİ' FontSize='10.5' FontWeight='Bold' Foreground='#64748B' Margin='0,0,0,4'/>
                        <CheckBox x:Name='ChkStartup' Style='{StaticResource ModernCheck}' IsChecked='True'
                                  Content='Windows açılışında sessiz maskeyi etkinleştir'/>
                        <CheckBox x:Name='ChkDesktop' Style='{StaticResource ModernCheck}' IsChecked='True'
                                  Content='Masaüstüne uygulama kısayolu oluştur'/>
                        <CheckBox x:Name='ChkLaunch' Style='{StaticResource ModernCheck}' IsChecked='True'
                                  Content='Kurulum tamamlandığında uygulamayı başlat'/>
                    </StackPanel>
                </Border>

                <!-- Uninstall Info (visible only in uninstall mode) -->
                <Border x:Name='UninstallInfoPanel' Visibility='Collapsed'
                        Background='#2A181F' BorderBrush='#7F1D1D' BorderThickness='1'
                        CornerRadius='12' Padding='15' Margin='0,12,0,0'>
                    <StackPanel>
                        <TextBlock Text='Kaldırma Onayı' FontSize='13' FontWeight='SemiBold' Foreground='#FECACA'/>
                        <TextBlock Text='Program dosyaları, kısayollar, sessiz başlangıç görevi ve Galaxy Book maskesi sistemden temizlenip gerçek donanım kimliğine dönülecek.'
                                   FontSize='11.5' Foreground='#FCA5A5' TextWrapping='Wrap' Margin='0,5,0,0'/>
                    </StackPanel>
                </Border>

                <!-- Action Buttons -->
                <Grid Margin='0,16,0,0'>
                    <Grid.ColumnDefinitions>
                        <ColumnDefinition Width='*'/>
                        <ColumnDefinition Width='10'/>
                        <ColumnDefinition Width='Auto'/>
                    </Grid.ColumnDefinitions>

                    <Button x:Name='PrimaryBtn' Grid.Column='0' Style='{StaticResource ActionBtn}'
                            Background='#2563EB' BorderBrush='#3B82F6' Padding='16,12'>
                        <TextBlock x:Name='PrimaryBtnText' Text='Kur' FontSize='13.5' FontWeight='SemiBold' Foreground='White'/>
                    </Button>

                    <Button x:Name='SecondaryBtn' Grid.Column='2' Style='{StaticResource ActionBtn}'
                            Background='#1E293B' BorderBrush='#334155' Padding='16,12'>
                        <TextBlock Text='Kapat' FontSize='13' FontWeight='Medium' Foreground='#CBD5E1'/>
                    </Button>
                </Grid>
            </StackPanel>

            <!-- Footer -->
            <Border Grid.Row='2' Padding='20,10,20,12' Background='#0C111C'
                    CornerRadius='0,0,16,16' BorderBrush='#1E293B' BorderThickness='0,1,0,0'>
                <TextBlock x:Name='FooterText' Text='Hazır · Kurulum için yönetici izni istenecektir.'
                           FontSize='11' Foreground='#94A3B8' TextTrimming='CharacterEllipsis'/>
            </Border>
        </Grid>
    </Border>
</Grid>";

        public SetupWindow(bool uninstallMode)
        {
            _uninstallMode = uninstallMode;

            Title = "Galaxy Book Mask Kurulum";
            Width = 470;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.CanMinimize;

            try
            {
                System.Drawing.Icon ico = System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
                if (ico != null)
                {
                    Icon = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                        ico.Handle,
                        Int32Rect.Empty,
                        System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                }
            }
            catch { }

            Grid root = (Grid)XamlReader.Parse(SetupXaml);
            Content = root;

            _headerSubtitle = (TextBlock)root.FindName("HeaderSubtitle");
            _installPathText = (TextBlock)root.FindName("InstallPathText");
            Border installOptBorder = (Border)root.FindName("InstallOptionsPanel");
            Border uninstallBorder = (Border)root.FindName("UninstallInfoPanel");
            _chkStartup = (CheckBox)root.FindName("ChkStartup");
            _chkDesktop = (CheckBox)root.FindName("ChkDesktop");
            _chkLaunch = (CheckBox)root.FindName("ChkLaunch");
            _primaryBtn = (Button)root.FindName("PrimaryBtn");
            _primaryBtnText = (TextBlock)root.FindName("PrimaryBtnText");
            _secondaryBtn = (Button)root.FindName("SecondaryBtn");
            _footerText = (TextBlock)root.FindName("FooterText");

            _installPathText.Text = SetupProgram.InstallDir;

            Border dragHeader = (Border)root.FindName("DragHeader");
            Button closeBtn = (Button)root.FindName("CloseBtn");
            dragHeader.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed) DragMove();
            };
            closeBtn.Click += delegate { Close(); };
            _secondaryBtn.Click += delegate { Close(); };

            BrushConverter bc = new BrushConverter();
            if (_uninstallMode)
            {
                _headerSubtitle.Text = "v2.1 · Program Kaldırma Sihirbazı";
                installOptBorder.Visibility = Visibility.Collapsed;
                uninstallBorder.Visibility = Visibility.Visible;
                _primaryBtn.Background = (Brush)bc.ConvertFromString("#B91C1C");
                _primaryBtn.BorderBrush = (Brush)bc.ConvertFromString("#EF4444");
                _primaryBtnText.Text = "Kaldır";
                _footerText.Text = "Kaldırma işlemi için yönetici izni istenecektir.";
            }
            else if (SetupProgram.IsAlreadyInstalled())
            {
                _headerSubtitle.Text = "v2.1 · Mevcut Kurulum Güncelleme";
                _primaryBtnText.Text = "Güncelle / Yeniden Kur";
            }

            _primaryBtn.Click += OnPrimaryClick;
        }

        private void SetFooter(string msg, string color)
        {
            _footerText.Text = msg;
            _footerText.Foreground = (Brush)new BrushConverter().ConvertFromString(color);
        }

        private void OnPrimaryClick(object sender, RoutedEventArgs e)
        {
            if (_completed)
            {
                Close();
                return;
            }

            if (_uninstallMode)
            {
                SetFooter("Kaldırılıyor...", "#60A5FA");
                bool ok = SetupProgram.IsAdministrator()
                    ? SetupProgram.PerformUninstall()
                    : SetupProgram.RunSelfElevated("--uninstall-silent");
                if (ok)
                {
                    _completed = true;
                    _primaryBtnText.Text = "Tamamlandı (Kapat)";
                    BrushConverter bc = new BrushConverter();
                    _primaryBtn.Background = (Brush)bc.ConvertFromString("#0F766E");
                    _primaryBtn.BorderBrush = (Brush)bc.ConvertFromString("#14B8A6");
                    SetFooter("Galaxy Book Mask sistemden başarıyla kaldırıldı.", "#6EE7B7");
                }
                else
                {
                    SetFooter("Kaldırma iptal edildi veya yönetici izni verilmedi.", "#FBBF24");
                }
                return;
            }

            bool enStartup = _chkStartup.IsChecked == true;
            bool enDesktop = _chkDesktop.IsChecked == true;
            bool enLaunch = _chkLaunch.IsChecked == true;

            SetFooter("Kuruluyor...", "#60A5FA");
            bool installed;
            if (SetupProgram.IsAdministrator())
            {
                installed = SetupProgram.PerformInstall(enStartup, enDesktop, enLaunch);
            }
            else
            {
                string args = string.Format("--install-silent {0} {1} {2}",
                    enStartup ? "1" : "0",
                    enDesktop ? "1" : "0",
                    enLaunch ? "1" : "0");
                installed = SetupProgram.RunSelfElevated(args);
            }

            if (installed)
            {
                _completed = true;
                _primaryBtnText.Text = "Kurulum Tamamlandı (Kapat)";
                BrushConverter bc = new BrushConverter();
                _primaryBtn.Background = (Brush)bc.ConvertFromString("#0F766E");
                _primaryBtn.BorderBrush = (Brush)bc.ConvertFromString("#14B8A6");
                SetFooter("C:\\Program Files\\GalaxyBookMask konumuna başarıyla kuruldu.", "#6EE7B7");
            }
            else
            {
                SetFooter("Kurulum iptal edildi veya yönetici izni verilmedi.", "#FBBF24");
            }
        }
    }
}
