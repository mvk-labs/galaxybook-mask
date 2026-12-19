using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Reflection;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace GalaxyBookMask
{
    public class SamsungAppInfo
    {
        public string Key;
        public string Name;
        public string PackagePrefix;
        public string AppId;

        public SamsungAppInfo(string key, string name, string packagePrefix, string appId)
        {
            Key = key;
            Name = name;
            PackagePrefix = packagePrefix;
            AppId = appId;
        }

        public override string ToString()
        {
            return Name;
        }
    }

    public static class Program
    {
        private const string BiosRegPath = @"HARDWARE\DESCRIPTION\System\BIOS";
        private const string TargetManufacturer = "Samsung";
        private const string TargetProductName = "NP960XFG-KC4UK";
        private const string TaskName = "GalaxyBookMaskSilent";
        private const string LegacyStartupBat = @"C:\ProgramData\Microsoft\Windows\Start Menu\Programs\StartUp\GalaxyBookMask.bat";
        private static readonly string UserStartupBat = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Startup), "GalaxyBookMask.bat");
        private static readonly string ConfigFilePath = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"GalaxyBookMask\config.txt");

        public static readonly SamsungAppInfo[] KnownApps = new SamsungAppInfo[]
        {
            new SamsungAppInfo("notes", "Samsung Notes", "SAMSUNGELECTRONICSCoLtd.SamsungNotes", @"shell:AppsFolder\SAMSUNGELECTRONICSCoLtd.SamsungNotes_wyx1vj98g3asy!App"),
            new SamsungAppInfo("quickshare", "Quick Share", "SAMSUNGELECTRONICSCoLtd.SamsungQuickShare", @"shell:AppsFolder\SAMSUNGELECTRONICSCoLtd.SamsungQuickShare_wyx1vj98g3asy!App"),
            new SamsungAppInfo("gallery", "Samsung Galeri", "SAMSUNGELECTRONICSCO.LTD.PCGallery", @"shell:AppsFolder\SAMSUNGELECTRONICSCO.LTD.PCGallery_3c1yjt4zspk6g!App"),
            new SamsungAppInfo("account", "Samsung Account", "SAMSUNGELECTRONICSCO.LTD.SamsungAccount", @"shell:AppsFolder\SAMSUNGELECTRONICSCO.LTD.SamsungAccount_3c1yjt4zspk6g!App"),
            new SamsungAppInfo("buds", "Galaxy Buds", "SAMSUNGELECTRONICSCO.LTD.GalaxyBuds", @"shell:AppsFolder\SAMSUNGELECTRONICSCO.LTD.GalaxyBuds_3c1yjt4zspk6g!App"),
            new SamsungAppInfo("find", "Samsung Find", "SAMSUNGELECTRONICSCO.LTD.SamsungFind", @"shell:AppsFolder\SAMSUNGELECTRONICSCO.LTD.SamsungFind_3c1yjt4zspk6g!App"),
            new SamsungAppInfo("flow", "Samsung Flow", "SAMSUNGELECTRONICSCoLtd.SamsungFlux", @"shell:AppsFolder\SAMSUNGELECTRONICSCoLtd.SamsungFlux_wyx1vj98g3asy!App"),
            new SamsungAppInfo("screenrec", "Screen Recorder", "SAMSUNGELECTRONICSCO.LTD.SamsungScreenRecording", @"shell:AppsFolder\SAMSUNGELECTRONICSCO.LTD.SamsungScreenRecording_3c1yjt4zspk6g!App"),
            new SamsungAppInfo("smartswitch", "Smart Switch", "SAMSUNGELECTRONICSCO.LTD.SamsungSmartSwitch", @"shell:AppsFolder\SAMSUNGELECTRONICSCO.LTD.SamsungSmartSwitch_3c1yjt4zspk6g!App"),
            new SamsungAppInfo("continuity", "Galaxy Connect", "SAMSUNGELECTRONICSCoLtd.SamsungContinuityService", @"shell:AppsFolder\SAMSUNGELECTRONICSCoLtd.SamsungContinuityService_wyx1vj98g3asy!App"),
            new SamsungAppInfo("experience", "Galaxy Book Experience", "SAMSUNGELECTRONICSCO.LTD.SamsungWelcome", @"shell:AppsFolder\SAMSUNGELECTRONICSCO.LTD.SamsungWelcome_3c1yjt4zspk6g!App")
        };

        [STAThread]
        public static int Main(string[] args)
        {
            AppContext.SetSwitch("Switch.System.Windows.DoNotScaleForDpiChanges", false);

            if (args != null && args.Length > 0)
            {
                string cmd = args[0].Trim().ToLowerInvariant();
                string extra = args.Length > 1 ? args[1].Trim().ToLowerInvariant() : "notes";

                if (cmd == "--apply-silent")
                {
                    return ApplyMask() ? 0 : 1;
                }
                if (cmd == "--restore-silent")
                {
                    return RestoreOriginalMask() ? 0 : 1;
                }
                if (cmd == "--enable-startup")
                {
                    bool taskOk = EnableSilentStartup();
                    bool delOk = RemoveLegacyStartupBat();
                    return (taskOk && delOk) ? 0 : (taskOk ? 2 : 1);
                }
                if (cmd == "--disable-startup")
                {
                    bool ok = DisableSilentStartup();
                    RemoveLegacyStartupBat();
                    return ok ? 0 : 1;
                }
                if (cmd == "--cleanup-legacy")
                {
                    return RemoveLegacyStartupBat() ? 0 : 1;
                }
                if (cmd == "--direct-launch")
                {
                    return DirectLaunchApp(FindAppByKey(extra)) ? 0 : 1;
                }
                if (cmd == "--direct-launch-elevated")
                {
                    return DirectLaunchWithTemporaryMask(FindAppByKey(extra)) ? 0 : 1;
                }
            }

            RunGui();
            return 0;
        }

        private static void RunGui()
        {
            Application app = new Application();
            MainWindow window = new MainWindow();
            app.Run(window);
        }

        public static SamsungAppInfo FindAppByKey(string key)
        {
            foreach (SamsungAppInfo app in KnownApps)
            {
                if (string.Equals(app.Key, key, StringComparison.OrdinalIgnoreCase))
                {
                    return app;
                }
            }
            return KnownApps[0];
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

        public static void GetCurrentBiosValues(out string manufacturer, out string productName)
        {
            manufacturer = "-";
            productName = "-";
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(BiosRegPath, false))
                {
                    if (key != null)
                    {
                        object m = key.GetValue("SystemManufacturer");
                        object p = key.GetValue("SystemProductName");
                        if (m != null) manufacturer = m.ToString();
                        if (p != null) productName = p.ToString();
                    }
                }
            }
            catch { }
        }

        public static void GetRealHardwareValues(out string manufacturer, out string model)
        {
            manufacturer = "Bilinmiyor";
            model = "Bilinmiyor";
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT Manufacturer, Model FROM Win32_ComputerSystem"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        if (obj["Manufacturer"] != null) manufacturer = obj["Manufacturer"].ToString().Trim();
                        if (obj["Model"] != null) model = obj["Model"].ToString().Trim();
                        break;
                    }
                }
            }
            catch { }
        }

        public static bool IsMaskActive()
        {
            string m, p;
            GetCurrentBiosValues(out m, out p);
            return string.Equals(m, TargetManufacturer, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(p, TargetProductName, StringComparison.OrdinalIgnoreCase);
        }

        public static bool ApplyMask()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(BiosRegPath, true))
                {
                    if (key == null) return false;
                    key.SetValue("SystemManufacturer", TargetManufacturer, RegistryValueKind.String);
                    key.SetValue("SystemProductName", TargetProductName, RegistryValueKind.String);
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool RestoreOriginalMask()
        {
            string realMan, realModel;
            GetRealHardwareValues(out realMan, out realModel);
            if (string.IsNullOrEmpty(realMan) || realMan == "Bilinmiyor") return false;
            if (string.IsNullOrEmpty(realModel) || realModel == "Bilinmiyor") return false;

            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(BiosRegPath, true))
                {
                    if (key == null) return false;
                    key.SetValue("SystemManufacturer", realMan, RegistryValueKind.String);
                    key.SetValue("SystemProductName", realModel, RegistryValueKind.String);
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool IsLegacyStartupPresent()
        {
            return File.Exists(LegacyStartupBat) || File.Exists(UserStartupBat);
        }

        public static bool IsLegacyBannerDismissed()
        {
            try
            {
                if (!File.Exists(ConfigFilePath)) return false;
                string content = File.ReadAllText(ConfigFilePath);
                return content.IndexOf("hide_legacy=1", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            catch
            {
                return false;
            }
        }

        public static void DismissLegacyBanner()
        {
            try
            {
                string dir = System.IO.Path.GetDirectoryName(ConfigFilePath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(ConfigFilePath, "hide_legacy=1" + Environment.NewLine);
            }
            catch { }
        }

        public static bool RemoveLegacyStartupBat()
        {
            try
            {
                string[] paths = new string[] { LegacyStartupBat, UserStartupBat };
                foreach (string p in paths)
                {
                    if (File.Exists(p))
                    {
                        File.SetAttributes(p, FileAttributes.Normal);
                        File.Delete(p);
                    }
                }
                Thread.Sleep(150);
                return !File.Exists(LegacyStartupBat) && !File.Exists(UserStartupBat);
            }
            catch
            {
                return false;
            }
        }

        public static bool IsSilentStartupEnabled()
        {
            try
            {
                using (RegistryKey stateKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\GalaxyBookMask", false))
                {
                    if (stateKey != null)
                    {
                        object val = stateKey.GetValue("SilentStartupEnabled");
                        if (val != null)
                        {
                            return val.ToString() == "1";
                        }
                    }
                }
            }
            catch { }

            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Schedule\TaskCache\Tree\" + TaskName, false))
                {
                    if (key != null) return true;
                }
            }
            catch (System.Security.SecurityException)
            {
                // Key exists and is protected under SYSTEM principal
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                return true;
            }
            catch { }

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("schtasks.exe", string.Format("/Query /TN \"{0}\"", TaskName));
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit(4000);
                    return p.ExitCode == 0;
                }
            }
            catch
            {
                return false;
            }
        }

        private static void SetSilentStartupFlag(bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\GalaxyBookMask"))
                {
                    if (key != null)
                    {
                        key.SetValue("SilentStartupEnabled", enabled ? 1 : 0, RegistryValueKind.DWord);
                    }
                }
            }
            catch { }
        }

        public static bool EnableSilentStartup()
        {
            string exePath = Assembly.GetExecutingAssembly().Location;
            string tempXml = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "gbm_task_" + Guid.NewGuid().ToString("N") + ".xml");

            try
            {
                string escapedExe = System.Security.SecurityElement.Escape(exePath);

                string xml = string.Format(
@"<?xml version=""1.0"" encoding=""UTF-16""?>
<Task version=""1.3"" xmlns=""http://schemas.microsoft.com/windows/2004/02/mit/task"">
  <RegistrationInfo>
    <Description>Galaxy Book Mask - Acilis ve oturumda sessiz Samsung Ekosistemi profili uygulayicisi</Description>
  </RegistrationInfo>
  <Triggers>
    <BootTrigger>
      <Enabled>true</Enabled>
    </BootTrigger>
    <LogonTrigger>
      <Enabled>true</Enabled>
    </LogonTrigger>
  </Triggers>
  <Principals>
    <Principal id=""Author"">
      <UserId>S-1-5-18</UserId>
      <RunLevel>HighestAvailable</RunLevel>
    </Principal>
  </Principals>
  <Settings>
    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
    <AllowHardTerminate>true</AllowHardTerminate>
    <StartWhenAvailable>true</StartWhenAvailable>
    <RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable>
    <IdleSettings>
      <StopOnIdleEnd>false</StopOnIdleEnd>
      <RestartOnIdle>false</RestartOnIdle>
    </IdleSettings>
    <AllowStartOnDemand>true</AllowStartOnDemand>
    <Enabled>true</Enabled>
    <Hidden>false</Hidden>
    <RunOnlyIfIdle>false</RunOnlyIfIdle>
    <WakeToRun>false</WakeToRun>
    <ExecutionTimeLimit>PT1M</ExecutionTimeLimit>
    <Priority>7</Priority>
  </Settings>
  <Actions Context=""Author"">
    <Exec>
      <Command>{0}</Command>
      <Arguments>--apply-silent</Arguments>
    </Exec>
  </Actions>
</Task>", escapedExe);

                File.WriteAllText(tempXml, xml, Encoding.Unicode);

                ProcessStartInfo psi = new ProcessStartInfo("schtasks.exe", string.Format("/Create /TN \"{0}\" /XML \"{1}\" /F", TaskName, tempXml));
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit(6000);
                    bool ok = p.ExitCode == 0;
                    if (ok) SetSilentStartupFlag(true);
                    return ok;
                }
            }
            catch
            {
                return false;
            }
            finally
            {
                try { if (File.Exists(tempXml)) File.Delete(tempXml); } catch { }
            }
        }

        public static bool DisableSilentStartup()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("schtasks.exe", string.Format("/Delete /TN \"{0}\" /F", TaskName));
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit(5000);
                    bool ok = p.ExitCode == 0 || !IsSilentStartupEnabled();
                    if (ok) SetSilentStartupFlag(false);
                    return ok;
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool LaunchAppOnly(SamsungAppInfo app)
        {
            if (app == null) return false;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(app.AppId);
                psi.UseShellExecute = true;
                Process.Start(psi);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool DirectLaunchApp(SamsungAppInfo app)
        {
            if (app == null) return false;
            if (IsMaskActive())
            {
                return LaunchAppOnly(app);
            }

            if (!IsAdministrator())
            {
                return RunSelfElevated("--direct-launch-elevated " + app.Key);
            }

            return DirectLaunchWithTemporaryMask(app);
        }

        public static bool DirectLaunchWithTemporaryMask(SamsungAppInfo app)
        {
            if (app == null) return false;
            string prevMan, prevProd;
            GetCurrentBiosValues(out prevMan, out prevProd);

            if (!ApplyMask()) return false;
            bool launched = LaunchAppOnly(app);
            Thread.Sleep(6000);

            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(BiosRegPath, true))
                {
                    if (key != null && !string.IsNullOrEmpty(prevMan) && !string.IsNullOrEmpty(prevProd) && prevMan != "-")
                    {
                        key.SetValue("SystemManufacturer", prevMan, RegistryValueKind.String);
                        key.SetValue("SystemProductName", prevProd, RegistryValueKind.String);
                    }
                    else
                    {
                        RestoreOriginalMask();
                    }
                }
            }
            catch { }

            return launched;
        }

        public static int RunSelfElevatedWithCode(string arguments)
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
                    if (p == null) return -1;
                    p.WaitForExit();
                    return p.ExitCode;
                }
            }
            catch
            {
                return -1;
            }
        }

        public static bool RunSelfElevated(string arguments)
        {
            return RunSelfElevatedWithCode(arguments) == 0;
        }

        public static List<SamsungAppInfo> GetInstalledSamsungApps()
        {
            List<SamsungAppInfo> installed = new List<SamsungAppInfo>();
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages", false))
                {
                    if (key == null) return installed;
                    string[] names = key.GetSubKeyNames();
                    foreach (SamsungAppInfo app in KnownApps)
                    {
                        foreach (string name in names)
                        {
                            if (name.StartsWith(app.PackagePrefix, StringComparison.OrdinalIgnoreCase))
                            {
                                installed.Add(app);
                                break;
                            }
                        }
                    }
                }
            }
            catch { }
            return installed;
        }

        public static bool CreateDesktopShortcut(SamsungAppInfo app, out string shortcutPath)
        {
            string safeName = app != null ? app.Name : "Samsung Notes";
            string appKey = app != null ? app.Key : "notes";
            shortcutPath = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                safeName + " (Galaxy Book).lnk");
            try
            {
                string exePath = Assembly.GetExecutingAssembly().Location;
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                object shell = Activator.CreateInstance(shellType);
                object shortcut = shellType.InvokeMember(
                    "CreateShortcut",
                    BindingFlags.InvokeMethod,
                    null,
                    shell,
                    new object[] { shortcutPath });

                Type scType = shortcut.GetType();
                scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { exePath });
                scType.InvokeMember("Arguments", BindingFlags.SetProperty, null, shortcut, new object[] { "--direct-launch " + appKey });
                scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { System.IO.Path.GetDirectoryName(exePath) });
                scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { safeName + " uygulamasını CMD penceresi olmadan sessizce başlatır" });
                scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { exePath + ",0" });
                scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }

    public class MainWindow : Window
    {
        private Border _statusPill;
        private Ellipse _statusDot;
        private TextBlock _statusPillText;
        private TextBlock _activeProfileText;
        private TextBlock _realHardwareText;
        private TextBlock _appsSummaryText;
        private TextBlock _adminBadgeText;
        private Button _toggleMaskBtn;
        private TextBlock _toggleMaskBtnTitle;
        private TextBlock _toggleMaskBtnSub;
        private ComboBox _appSelector;
        private Button _launchAppBtn;
        private Button _shortcutBtn;
        private CheckBox _startupToggle;
        private Border _legacyWarningCard;
        private Button _cleanupLegacyBtn;
        private Button _dismissLegacyBtn;
        private TextBlock _footerStatusText;
        private bool _suppressStartupEvent = false;

        private const string WindowXaml = @"
<Grid xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
      xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
      Margin='14'
      UseLayoutRounding='True'
      SnapsToDevicePixels='True'
      TextOptions.TextFormattingMode='Display'
      TextOptions.TextRenderingMode='ClearType'
      RenderOptions.BitmapScalingMode='HighQuality'>
    <Grid.Resources>
        <Style x:Key='ModernToggle' TargetType='CheckBox'>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='CheckBox'>
                        <Border x:Name='Track' Width='46' Height='24' CornerRadius='12'
                                Background='#2D3748' BorderBrush='#3E4C63' BorderThickness='1'>
                            <Ellipse x:Name='Thumb' Width='18' Height='18' Fill='#E2E8F0'
                                     HorizontalAlignment='Left' Margin='2,0,0,0'/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property='IsChecked' Value='True'>
                                <Setter TargetName='Track' Property='Background' Value='#2563EB'/>
                                <Setter TargetName='Track' Property='BorderBrush' Value='#3B82F6'/>
                                <Setter TargetName='Thumb' Property='HorizontalAlignment' Value='Right'/>
                                <Setter TargetName='Thumb' Property='Margin' Value='0,0,2,0'/>
                                <Setter TargetName='Thumb' Property='Fill' Value='#FFFFFF'/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style x:Key='DarkComboItem' TargetType='ComboBoxItem'>
            <Setter Property='Foreground' Value='#E2E8F0'/>
            <Setter Property='Background' Value='Transparent'/>
            <Setter Property='Padding' Value='10,7'/>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='ComboBoxItem'>
                        <Border x:Name='Bd' Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}' CornerRadius='6' Margin='2,1'>
                            <ContentPresenter/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property='IsMouseOver' Value='True'>
                                <Setter TargetName='Bd' Property='Background' Value='#2563EB'/>
                                <Setter Property='Foreground' Value='#FFFFFF'/>
                            </Trigger>
                            <Trigger Property='IsSelected' Value='True'>
                                <Setter TargetName='Bd' Property='Background' Value='#1E3A8A'/>
                                <Setter Property='Foreground' Value='#FFFFFF'/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style x:Key='DarkCombo' TargetType='ComboBox'>
            <Setter Property='Foreground' Value='#F1F5F9'/>
            <Setter Property='Background' Value='#1E293B'/>
            <Setter Property='BorderBrush' Value='#334155'/>
            <Setter Property='BorderThickness' Value='1'/>
            <Setter Property='FontSize' Value='12.5'/>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='ItemContainerStyle' Value='{StaticResource DarkComboItem}'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='ComboBox'>
                        <Grid>
                            <ToggleButton x:Name='ToggleBtn' Focusable='False'
                                          IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'
                                          ClickMode='Press' Cursor='Hand'>
                                <ToggleButton.Template>
                                    <ControlTemplate TargetType='ToggleButton'>
                                        <Border x:Name='Bd' CornerRadius='8' Background='#1E293B' BorderBrush='#334155' BorderThickness='1' Padding='11,8'>
                                            <Grid>
                                                <Grid.ColumnDefinitions>
                                                    <ColumnDefinition Width='*'/>
                                                    <ColumnDefinition Width='Auto'/>
                                                </Grid.ColumnDefinitions>
                                                <Path Grid.Column='1' Data='M0,0 L4.5,4.5 L9,0' Stroke='#94A3B8' StrokeThickness='1.6'
                                                      VerticalAlignment='Center' HorizontalAlignment='Right' Margin='8,0,0,0'/>
                                            </Grid>
                                        </Border>
                                        <ControlTemplate.Triggers>
                                            <Trigger Property='IsMouseOver' Value='True'>
                                                <Setter TargetName='Bd' Property='BorderBrush' Value='#475569'/>
                                            </Trigger>
                                        </ControlTemplate.Triggers>
                                    </ControlTemplate>
                                </ToggleButton.Template>
                            </ToggleButton>
                            <ContentPresenter IsHitTestVisible='False'
                                              Content='{TemplateBinding SelectionBoxItem}'
                                              ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}'
                                              Margin='11,0,28,0' VerticalAlignment='Center'/>
                            <Popup x:Name='Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}'
                                   AllowsTransparency='True' Focusable='False' PopupAnimation='Fade'>
                                <Border Background='#161F33' BorderBrush='#334155' BorderThickness='1' CornerRadius='8'
                                        Margin='0,4,0,0' Padding='3' MinWidth='{TemplateBinding ActualWidth}' MaxHeight='240'>
                                    <Border.Resources>
                                        <Style TargetType='ScrollBar'>
                                            <Setter Property='Width' Value='6'/>
                                            <Setter Property='MinWidth' Value='6'/>
                                            <Setter Property='Margin' Value='2,4,2,4'/>
                                            <Setter Property='Background' Value='Transparent'/>
                                            <Setter Property='Template'>
                                                <Setter.Value>
                                                    <ControlTemplate TargetType='ScrollBar'>
                                                        <Grid Background='{TemplateBinding Background}'>
                                                            <Track x:Name='PART_Track' IsDirectionReversed='True'>
                                                                <Track.DecreaseRepeatButton>
                                                                    <RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0' Focusable='False'/>
                                                                </Track.DecreaseRepeatButton>
                                                                <Track.Thumb>
                                                                    <Thumb Cursor='Hand'>
                                                                        <Thumb.Template>
                                                                            <ControlTemplate TargetType='Thumb'>
                                                                                <Border x:Name='ThumbBd' CornerRadius='3' Background='#3B4A66'/>
                                                                                <ControlTemplate.Triggers>
                                                                                    <Trigger Property='IsMouseOver' Value='True'>
                                                                                        <Setter TargetName='ThumbBd' Property='Background' Value='#58709C'/>
                                                                                    </Trigger>
                                                                                    <Trigger Property='IsDragging' Value='True'>
                                                                                        <Setter TargetName='ThumbBd' Property='Background' Value='#3B82F6'/>
                                                                                    </Trigger>
                                                                                </ControlTemplate.Triggers>
                                                                            </ControlTemplate>
                                                                        </Thumb.Template>
                                                                    </Thumb>
                                                                </Track.Thumb>
                                                                <Track.IncreaseRepeatButton>
                                                                    <RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0' Focusable='False'/>
                                                                </Track.IncreaseRepeatButton>
                                                            </Track>
                                                        </Grid>
                                                    </ControlTemplate>
                                                </Setter.Value>
                                            </Setter>
                                        </Style>
                                    </Border.Resources>
                                    <ScrollViewer VerticalScrollBarVisibility='Auto'>
                                        <ItemsPresenter/>
                                    </ScrollViewer>
                                </Border>
                            </Popup>
                        </Grid>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style x:Key='TitleBarBtn' TargetType='Button'>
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

        <Style x:Key='CardActionBtn' TargetType='Button'>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='BorderThickness' Value='1'/>
            <Setter Property='HorizontalContentAlignment' Value='Stretch'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='Button'>
                        <Border x:Name='Bd' CornerRadius='10' Background='{TemplateBinding Background}'
                                BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}'
                                Padding='{TemplateBinding Padding}'>
                            <ContentPresenter/>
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

    <!-- Shadow-only sibling layer so content never rasterizes as a blurry Effect bitmap -->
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
                        <TextBlock Text='Galaxy Book Mask' FontSize='16' FontWeight='SemiBold' Foreground='#F8FAFC'/>
                        <TextBlock Text='Samsung Galaxy Ekosistemi Uyumluluk Yöneticisi' FontSize='11.5' Foreground='#94A3B8' Margin='0,1,0,0'/>
                    </StackPanel>

                    <StackPanel Grid.Column='2' Orientation='Horizontal' VerticalAlignment='Top'>
                        <Button x:Name='MinBtn' Style='{StaticResource TitleBarBtn}' Content='─' FontSize='12' ToolTip='Küçült'/>
                        <Button x:Name='CloseBtn' Style='{StaticResource TitleBarBtn}' Content='✕' FontSize='12' Margin='4,0,0,0' ToolTip='Kapat'/>
                    </StackPanel>
                </Grid>
            </Border>

            <!-- Content -->
            <StackPanel Grid.Row='1' Margin='20,16,20,14'>

                <!-- Legacy warning banner (hidden by default) -->
                <Border x:Name='LegacyWarningCard' Visibility='Collapsed'
                        Background='#2A1E0F' BorderBrush='#92400E' BorderThickness='1'
                        CornerRadius='10' Padding='12,10' Margin='0,0,0,12'>
                    <Grid>
                        <Grid.ColumnDefinitions>
                            <ColumnDefinition Width='*'/>
                            <ColumnDefinition Width='Auto'/>
                        </Grid.ColumnDefinitions>
                        <StackPanel Grid.Column='0' Margin='0,0,10,0'>
                            <TextBlock Text='Eski CMD başlangıç dosyası algılandı' FontSize='12' FontWeight='SemiBold' Foreground='#FCD34D'/>
                            <TextBlock Text='Açılışta siyah CMD ekranı açılmasını önlemek için kaldırıp sessiz moda geçin.'
                                       FontSize='11' Foreground='#FDE68A' TextWrapping='Wrap' Margin='0,2,0,0' Opacity='0.9'/>
                        </StackPanel>
                        <StackPanel Grid.Column='1' Orientation='Horizontal' VerticalAlignment='Center'>
                            <Button x:Name='CleanupLegacyBtn' Style='{StaticResource CardActionBtn}'
                                    Background='#B45309' BorderBrush='#D97706' Padding='10,6'>
                                <TextBlock Text='Temizle' FontSize='11.5' FontWeight='SemiBold' Foreground='White'/>
                            </Button>
                            <Button x:Name='DismissLegacyBtn' Style='{StaticResource TitleBarBtn}'
                                    Content='✕' FontSize='11' Width='26' Height='26' Margin='6,0,0,0'
                                    Foreground='#FDE68A' ToolTip='Uyarıyı gizle'/>
                        </StackPanel>
                    </Grid>
                </Border>

                <!-- Status Card -->
                <Border Background='#161F33' BorderBrush='#243049' BorderThickness='1' CornerRadius='12' Padding='15'>
                    <StackPanel>
                        <Grid Margin='0,0,0,12'>
                            <TextBlock Text='SİSTEM DURUMU' FontSize='10.5' FontWeight='Bold' Foreground='#64748B' VerticalAlignment='Center'/>
                            <Border x:Name='StatusPill' HorizontalAlignment='Right' CornerRadius='12' Padding='11,5'
                                    Background='#113325' BorderBrush='#1F5B40' BorderThickness='1'>
                                <StackPanel Orientation='Horizontal'>
                                    <Ellipse x:Name='StatusDot' Width='7' Height='7' Fill='#34D399' Margin='0,0,6,0' VerticalAlignment='Center'/>
                                    <TextBlock x:Name='StatusPillText' Text='Galaxy Book Modu Aktif' FontSize='11.5' FontWeight='SemiBold' Foreground='#6EE7B7'/>
                                </StackPanel>
                            </Border>
                        </Grid>

                        <Grid Margin='0,2'>
                            <Grid.ColumnDefinitions>
                                <ColumnDefinition Width='118'/>
                                <ColumnDefinition Width='*'/>
                            </Grid.ColumnDefinitions>
                            <TextBlock Grid.Column='0' Text='Aktif BIOS Kimliği' FontSize='12' Foreground='#94A3B8'/>
                            <TextBlock x:Name='ActiveProfileText' Grid.Column='1' Text='Samsung · NP960XFG-KC4UK'
                                       FontSize='12' FontWeight='Medium' Foreground='#F1F5F9' TextTrimming='CharacterEllipsis'/>
                        </Grid>

                        <Grid Margin='0,6,0,2'>
                            <Grid.ColumnDefinitions>
                                <ColumnDefinition Width='118'/>
                                <ColumnDefinition Width='*'/>
                            </Grid.ColumnDefinitions>
                            <TextBlock Grid.Column='0' Text='Gerçek Donanım' FontSize='12' Foreground='#94A3B8'/>
                            <TextBlock x:Name='RealHardwareText' Grid.Column='1' Text='...'
                                       FontSize='12' Foreground='#CBD5E1' TextTrimming='CharacterEllipsis'/>
                        </Grid>

                        <Border Height='1' Background='#222D44' Margin='0,10'/>

                        <Grid>
                            <Grid.ColumnDefinitions>
                                <ColumnDefinition Width='*'/>
                                <ColumnDefinition Width='Auto'/>
                            </Grid.ColumnDefinitions>
                            <TextBlock x:Name='AppsSummaryText' Grid.Column='0' Text='✓ Notes · Quick Share · Account'
                                       FontSize='11.5' Foreground='#34D399' TextTrimming='CharacterEllipsis' Margin='0,0,10,0'/>
                            <TextBlock x:Name='AdminBadgeText' Grid.Column='1' Text='Standart Mod' FontSize='11' Foreground='#64748B'/>
                        </Grid>
                    </StackPanel>
                </Border>

                <!-- Primary Mask Toggle -->
                <Button x:Name='ToggleMaskBtn' Style='{StaticResource CardActionBtn}'
                        Background='#1D4ED8' BorderBrush='#3B82F6' Padding='15,12' Margin='0,12,0,0'>
                    <Grid>
                        <Grid.ColumnDefinitions>
                            <ColumnDefinition Width='*'/>
                            <ColumnDefinition Width='Auto'/>
                        </Grid.ColumnDefinitions>
                        <StackPanel Grid.Column='0'>
                            <TextBlock x:Name='ToggleMaskBtnTitle' Text='Maskeyi Kapat' FontSize='13.5' FontWeight='SemiBold' Foreground='White'/>
                            <TextBlock x:Name='ToggleMaskBtnSub' Text='Notes, Quick Share, Galeri ve tüm Samsung uygulamaları için aktif'
                                       FontSize='11' Foreground='#DBEAFE' Margin='0,2,0,0' Opacity='0.88'/>
                        </StackPanel>
                        <TextBlock Grid.Column='1' Text='⇄' FontSize='16' Foreground='White' Opacity='0.85' VerticalAlignment='Center' Margin='10,0,2,0'/>
                    </Grid>
                </Button>

                <!-- Samsung Ecosystem Quick Launcher -->
                <Border Background='#161F33' BorderBrush='#243049' BorderThickness='1' CornerRadius='12' Padding='15' Margin='0,12,0,0'>
                    <StackPanel>
                        <TextBlock Text='SAMSUNG UYGULAMALARI' FontSize='10.5' FontWeight='Bold' Foreground='#64748B' Margin='0,0,0,8'/>
                        <Grid>
                            <Grid.ColumnDefinitions>
                                <ColumnDefinition Width='*'/>
                                <ColumnDefinition Width='8'/>
                                <ColumnDefinition Width='Auto'/>
                                <ColumnDefinition Width='8'/>
                                <ColumnDefinition Width='Auto'/>
                            </Grid.ColumnDefinitions>

                            <ComboBox x:Name='AppSelector' Grid.Column='0' Style='{StaticResource DarkCombo}'/>

                            <Button x:Name='LaunchAppBtn' Grid.Column='2' Style='{StaticResource CardActionBtn}'
                                    Background='#0F766E' BorderBrush='#14B8A6' Padding='14,8'>
                                <TextBlock Text='Başlat' FontSize='12' FontWeight='SemiBold' Foreground='White'/>
                            </Button>

                            <Button x:Name='ShortcutBtn' Grid.Column='4' Style='{StaticResource CardActionBtn}'
                                    Background='#1E293B' BorderBrush='#334155' Padding='12,8'
                                    ToolTip='Seçili uygulama için masaüstüne sessiz başlatan kısayol ekler'>
                                <TextBlock Text='Kısayol' FontSize='12' FontWeight='Medium' Foreground='#E2E8F0'/>
                            </Button>
                        </Grid>
                        <TextBlock Text='Maske kapalıyken bile seçili uygulamayı geçici maske ile sessizce açabilirsiniz.'
                                   FontSize='11' Foreground='#94A3B8' Margin='0,8,0,0'/>
                    </StackPanel>
                </Border>

                <!-- Startup Settings Card -->
                <Border Background='#161F33' BorderBrush='#243049' BorderThickness='1' CornerRadius='12' Padding='15' Margin='0,12,0,0'>
                    <Grid>
                        <Grid.ColumnDefinitions>
                            <ColumnDefinition Width='*'/>
                            <ColumnDefinition Width='Auto'/>
                        </Grid.ColumnDefinitions>
                        <StackPanel Grid.Column='0' Margin='0,0,12,0'>
                            <TextBlock Text='Windows Açılışında Sessiz Çalıştır' FontSize='13' FontWeight='Medium' Foreground='#F1F5F9'/>
                            <TextBlock Text='Quick Share ve tüm Samsung uygulamaları için açılışta CMD/UAC çıkmadan arka planda maskeler.'
                                       FontSize='11' Foreground='#94A3B8' TextWrapping='Wrap' Margin='0,2,0,0'/>
                        </StackPanel>
                        <CheckBox x:Name='StartupToggle' Grid.Column='1' Style='{StaticResource ModernToggle}' VerticalAlignment='Center'/>
                    </Grid>
                </Border>
            </StackPanel>

            <!-- Footer -->
            <Border Grid.Row='2' Padding='20,10,20,12' Background='#0C111C'
                    CornerRadius='0,0,16,16' BorderBrush='#1E293B' BorderThickness='0,1,0,0'>
                <Grid>
                    <TextBlock x:Name='FooterStatusText' Text='Hazır · Değişiklikler yalnızca yerel kayıt defterinde çalışır.'
                               FontSize='11' Foreground='#94A3B8' VerticalAlignment='Center' TextTrimming='CharacterEllipsis'/>
                    <TextBlock Text='v2.1' FontSize='11' Foreground='#475569' HorizontalAlignment='Right' VerticalAlignment='Center'/>
                </Grid>
            </Border>
        </Grid>
    </Border>
</Grid>";

        public MainWindow()
        {
            Title = "Galaxy Book Mask";
            Width = 510;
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

            Grid root = (Grid)XamlReader.Parse(WindowXaml);
            Content = root;

            _statusPill = (Border)root.FindName("StatusPill");
            _statusDot = (Ellipse)root.FindName("StatusDot");
            _statusPillText = (TextBlock)root.FindName("StatusPillText");
            _activeProfileText = (TextBlock)root.FindName("ActiveProfileText");
            _realHardwareText = (TextBlock)root.FindName("RealHardwareText");
            _appsSummaryText = (TextBlock)root.FindName("AppsSummaryText");
            _adminBadgeText = (TextBlock)root.FindName("AdminBadgeText");
            _toggleMaskBtn = (Button)root.FindName("ToggleMaskBtn");
            _toggleMaskBtnTitle = (TextBlock)root.FindName("ToggleMaskBtnTitle");
            _toggleMaskBtnSub = (TextBlock)root.FindName("ToggleMaskBtnSub");
            _appSelector = (ComboBox)root.FindName("AppSelector");
            _launchAppBtn = (Button)root.FindName("LaunchAppBtn");
            _shortcutBtn = (Button)root.FindName("ShortcutBtn");
            _startupToggle = (CheckBox)root.FindName("StartupToggle");
            _legacyWarningCard = (Border)root.FindName("LegacyWarningCard");
            _cleanupLegacyBtn = (Button)root.FindName("CleanupLegacyBtn");
            _dismissLegacyBtn = (Button)root.FindName("DismissLegacyBtn");
            _footerStatusText = (TextBlock)root.FindName("FooterStatusText");

            Border dragHeader = (Border)root.FindName("DragHeader");
            Button minBtn = (Button)root.FindName("MinBtn");
            Button closeBtn = (Button)root.FindName("CloseBtn");

            dragHeader.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed) DragMove();
            };
            minBtn.Click += delegate { WindowState = WindowState.Minimized; };
            closeBtn.Click += delegate { Close(); };

            _toggleMaskBtn.Click += OnToggleMaskClick;
            _launchAppBtn.Click += OnLaunchAppClick;
            _shortcutBtn.Click += OnShortcutClick;
            _startupToggle.Click += OnStartupToggleClick;
            _cleanupLegacyBtn.Click += OnCleanupLegacyClick;
            _dismissLegacyBtn.Click += OnDismissLegacyClick;

            PopulateAppSelector();
            RefreshState();
        }

        private void PopulateAppSelector()
        {
            List<SamsungAppInfo> installed = Program.GetInstalledSamsungApps();
            _appSelector.Items.Clear();
            if (installed.Count == 0)
            {
                foreach (SamsungAppInfo app in Program.KnownApps)
                {
                    _appSelector.Items.Add(app);
                }
            }
            else
            {
                foreach (SamsungAppInfo app in installed)
                {
                    _appSelector.Items.Add(app);
                }
            }
            if (_appSelector.Items.Count > 0)
            {
                _appSelector.SelectedIndex = 0;
            }
        }

        private void SetFooter(string message, string hexColor)
        {
            _footerStatusText.Text = message;
            _footerStatusText.Foreground = (Brush)new BrushConverter().ConvertFromString(hexColor);
        }

        private void RefreshState()
        {
            string curMan, curProd;
            Program.GetCurrentBiosValues(out curMan, out curProd);
            _activeProfileText.Text = string.Format("{0} · {1}", curMan, curProd);

            string realMan, realModel;
            Program.GetRealHardwareValues(out realMan, out realModel);
            _realHardwareText.Text = string.Format("{0} · {1}", realMan, realModel);

            bool active = Program.IsMaskActive();
            BrushConverter bc = new BrushConverter();

            if (active)
            {
                _statusPill.Background = (Brush)bc.ConvertFromString("#113325");
                _statusPill.BorderBrush = (Brush)bc.ConvertFromString("#1F5B40");
                _statusDot.Fill = (Brush)bc.ConvertFromString("#34D399");
                _statusPillText.Text = "Galaxy Book Modu Aktif";
                _statusPillText.Foreground = (Brush)bc.ConvertFromString("#6EE7B7");

                _toggleMaskBtn.Background = (Brush)bc.ConvertFromString("#2B1B24");
                _toggleMaskBtn.BorderBrush = (Brush)bc.ConvertFromString("#881337");
                _toggleMaskBtnTitle.Text = "Maskeyi Kapat";
                _toggleMaskBtnSub.Text = "Orijinal donanım kimliğine geri dön";
                _toggleMaskBtnSub.Foreground = (Brush)bc.ConvertFromString("#FECDD3");
            }
            else
            {
                _statusPill.Background = (Brush)bc.ConvertFromString("#2B2111");
                _statusPill.BorderBrush = (Brush)bc.ConvertFromString("#784912");
                _statusDot.Fill = (Brush)bc.ConvertFromString("#FBBF24");
                _statusPillText.Text = "Orijinal Donanım";
                _statusPillText.Foreground = (Brush)bc.ConvertFromString("#FDE68A");

                _toggleMaskBtn.Background = (Brush)bc.ConvertFromString("#1D4ED8");
                _toggleMaskBtn.BorderBrush = (Brush)bc.ConvertFromString("#3B82F6");
                _toggleMaskBtnTitle.Text = "Galaxy Book Maskesini Aç";
                _toggleMaskBtnSub.Text = "Notes, Quick Share, Galeri ve tüm Samsung uygulamaları için";
                _toggleMaskBtnSub.Foreground = (Brush)bc.ConvertFromString("#DBEAFE");
            }

            List<SamsungAppInfo> installed = Program.GetInstalledSamsungApps();
            if (installed.Count > 0)
            {
                List<string> highlights = new List<string>();
                foreach (SamsungAppInfo a in installed)
                {
                    if (a.Key == "notes") highlights.Add("Notes");
                    else if (a.Key == "quickshare") highlights.Add("Quick Share");
                    else if (a.Key == "gallery") highlights.Add("Galeri");
                }
                int extra = installed.Count - highlights.Count;
                string summary = "✓ " + (highlights.Count > 0 ? string.Join(" · ", highlights.ToArray()) : installed[0].Name);
                if (extra > 0)
                {
                    summary += string.Format(" (+{0} Samsung uyg.)", extra);
                }
                _appsSummaryText.Text = summary;
                _appsSummaryText.Foreground = (Brush)bc.ConvertFromString("#34D399");
            }
            else
            {
                _appsSummaryText.Text = "Kurulu Samsung Store uygulaması bulunamadı";
                _appsSummaryText.Foreground = (Brush)bc.ConvertFromString("#FBBF24");
            }

            bool isAdmin = Program.IsAdministrator();
            _adminBadgeText.Text = isAdmin ? "Yönetici" : "Standart Mod";
            _adminBadgeText.Foreground = (Brush)bc.ConvertFromString(isAdmin ? "#60A5FA" : "#64748B");

            bool silentStartup = Program.IsSilentStartupEnabled();
            _suppressStartupEvent = true;
            _startupToggle.IsChecked = silentStartup;
            _suppressStartupEvent = false;

            bool showLegacy = Program.IsLegacyStartupPresent() && !Program.IsLegacyBannerDismissed();
            _legacyWarningCard.Visibility = showLegacy ? Visibility.Visible : Visibility.Collapsed;
        }

        private void OnToggleMaskClick(object sender, RoutedEventArgs e)
        {
            bool currentlyActive = Program.IsMaskActive();
            bool ok;
            if (currentlyActive)
            {
                ok = Program.IsAdministrator() ? Program.RestoreOriginalMask() : Program.RunSelfElevated("--restore-silent");
                RefreshState();
                SetFooter(ok ? "Maske kapatıldı, gerçek donanım kimliği geri yüklendi." : "İşlem iptal edildi veya yönetici izni verilmedi.",
                          ok ? "#6EE7B7" : "#FBBF24");
            }
            else
            {
                ok = Program.IsAdministrator() ? Program.ApplyMask() : Program.RunSelfElevated("--apply-silent");
                RefreshState();
                SetFooter(ok ? "Galaxy Book maskesi uygulandı. Tüm Samsung uygulamaları hazır." : "İşlem iptal edildi veya yönetici izni verilmedi.",
                          ok ? "#6EE7B7" : "#FBBF24");
            }
        }

        private void OnLaunchAppClick(object sender, RoutedEventArgs e)
        {
            SamsungAppInfo selected = _appSelector.SelectedItem as SamsungAppInfo;
            if (selected == null) selected = Program.KnownApps[0];

            if (Program.IsMaskActive())
            {
                bool ok = Program.LaunchAppOnly(selected);
                SetFooter(ok ? (selected.Name + " başlatıldı.") : (selected.Name + " başlatılamadı."), ok ? "#6EE7B7" : "#F87171");
            }
            else
            {
                SetFooter(selected.Name + " geçici maske ile başlatılıyor...", "#60A5FA");
                Thread t = new Thread(delegate()
                {
                    bool ok = Program.DirectLaunchApp(selected);
                    Dispatcher.Invoke(new Action(delegate()
                    {
                        RefreshState();
                        SetFooter(ok ? (selected.Name + " başlatıldı ve sistem kimliği korundu.") : "Başlatma iptal edildi veya başarısız oldu.",
                                  ok ? "#6EE7B7" : "#FBBF24");
                    }));
                });
                t.IsBackground = true;
                t.Start();
            }
        }

        private void OnStartupToggleClick(object sender, RoutedEventArgs e)
        {
            if (_suppressStartupEvent) return;
            bool enable = _startupToggle.IsChecked == true;
            if (enable)
            {
                int code;
                if (Program.IsAdministrator())
                {
                    bool tOk = Program.EnableSilentStartup();
                    bool dOk = Program.RemoveLegacyStartupBat();
                    code = (tOk && dOk) ? 0 : (tOk ? 2 : 1);
                }
                else
                {
                    code = Program.RunSelfElevatedWithCode("--enable-startup");
                }
                RefreshState();
                if (code == 0)
                {
                    SetFooter("Sessiz başlangıç aktif! Açılışta CMD penceresi çıkmayacak.", "#6EE7B7");
                }
                else if (code == 2)
                {
                    SetFooter("Sessiz başlangıç kuruldu; ancak eski .bat dosyası antivirüs tarafından korunuyor olabilir.", "#FBBF24");
                }
                else
                {
                    SetFooter("Sessiz başlangıç ayarlanamadı (yönetici izni gerekli).", "#FBBF24");
                }
            }
            else
            {
                bool ok = Program.IsAdministrator()
                    ? (Program.DisableSilentStartup() && Program.RemoveLegacyStartupBat())
                    : Program.RunSelfElevated("--disable-startup");
                RefreshState();
                SetFooter(ok ? "Otomatik başlangıç kapatıldı." : "Otomatik başlangıç kaldırılamadı (izin gerekli).",
                          ok ? "#6EE7B7" : "#FBBF24");
            }
        }

        private void OnCleanupLegacyClick(object sender, RoutedEventArgs e)
        {
            int code;
            if (Program.IsAdministrator())
            {
                bool tOk = Program.EnableSilentStartup();
                bool dOk = Program.RemoveLegacyStartupBat();
                code = (tOk && dOk) ? 0 : (tOk ? 2 : 1);
            }
            else
            {
                code = Program.RunSelfElevatedWithCode("--enable-startup");
            }

            if (code == 0)
            {
                Program.DismissLegacyBanner();
                RefreshState();
                SetFooter("Eski .bat başlangıçtan temizlendi ve sessiz başlangıç kuruldu.", "#6EE7B7");
            }
            else if (code == 2)
            {
                RefreshState();
                SetFooter("Sessiz başlangıç aktif; eski .bat dosyası silinemedi (antivirüs engeli olabilir). Başlangıç klasörü açılıyor...", "#FBBF24");
                try
                {
                    Process.Start("explorer.exe", @"C:\ProgramData\Microsoft\Windows\Start Menu\Programs\StartUp");
                }
                catch { }
            }
            else
            {
                RefreshState();
                SetFooter("Temizleme iptal edildi veya yönetici izni verilmedi.", "#FBBF24");
            }
        }

        private void OnDismissLegacyClick(object sender, RoutedEventArgs e)
        {
            Program.DismissLegacyBanner();
            RefreshState();
            SetFooter("Başlangıç uyarısı gizlendi.", "#94A3B8");
        }

        private void OnShortcutClick(object sender, RoutedEventArgs e)
        {
            SamsungAppInfo selected = _appSelector.SelectedItem as SamsungAppInfo;
            if (selected == null) selected = Program.KnownApps[0];

            string path;
            bool ok = Program.CreateDesktopShortcut(selected, out path);
            SetFooter(ok ? ("Masaüstüne '" + selected.Name + " (Galaxy Book)' kısayolu oluşturuldu.") : "Kısayol oluşturulamadı.",
                      ok ? "#6EE7B7" : "#F87171");
        }
    }
}
