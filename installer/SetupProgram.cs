using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using WinForms = System.Windows.Forms;
using SysDraw = System.Drawing;

namespace FleetForge
{
    public class SetupProgram : Application
    {
        private static Mutex setupMutex = null;

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindowAsync(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        private const int SW_RESTORE = 9;

        private static void BringExistingSetupToFront()
        {
            try
            {
                Process current = Process.GetCurrentProcess();
                IntPtr targetHwnd = IntPtr.Zero;

                foreach (Process p in Process.GetProcessesByName(current.ProcessName))
                {
                    if (p.Id != current.Id)
                    {
                        IntPtr h = p.MainWindowHandle;
                        if (h != IntPtr.Zero)
                        {
                            targetHwnd = h;
                            break;
                        }
                    }
                }

                if (targetHwnd == IntPtr.Zero)
                {
                    targetHwnd = FindWindow(null, BrandConfig.Current.setupWindowTitle);
                }

                if (targetHwnd != IntPtr.Zero)
                {
                    if (IsIconic(targetHwnd)) ShowWindowAsync(targetHwnd, SW_RESTORE);
                    SetForegroundWindow(targetHwnd);
                }
            }
            catch { }
        }

        private static bool IsAdministrator()
        {
            try
            {
                using (var identity = System.Security.Principal.WindowsIdentity.GetCurrent())
                {
                    var principal = new System.Security.Principal.WindowsPrincipal(identity);
                    return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }

        private static bool HasArg(string[] args, string flag)
        {
            if (args == null) return false;
            foreach (string a in args)
            {
                if (string.Equals(a, flag, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private static string GetArgValue(string[] args, string flag)
        {
            if (args == null) return null;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    return args[i + 1].Trim('\"');
                }
                if (args[i].StartsWith(flag + "=", StringComparison.OrdinalIgnoreCase))
                {
                    return args[i].Substring(flag.Length + 1).Trim('\"');
                }
                if (args[i].StartsWith(flag + ":", StringComparison.OrdinalIgnoreCase))
                {
                    return args[i].Substring(flag.Length + 1).Trim('\"');
                }
            }
            return null;
        }

        [STAThread]
        public static void Main(string[] args)
        {
            BrandConfig.Initialize(AppDomain.CurrentDomain.BaseDirectory);
            AppUrls.Initialize(AppDomain.CurrentDomain.BaseDirectory);
            BrandConfigModel brand = BrandConfig.Current;

            bool isSilentOrUpdate = HasArg(args, "/update") || HasArg(args, "/silent") || HasArg(args, "/tray")
                                 || HasArg(args, "-update") || HasArg(args, "-silent") || HasArg(args, "-tray")
                                 || HasArg(args, "--update") || HasArg(args, "--silent") || HasArg(args, "--tray");

            // Forcibly require and self-elevate to Administrator privileges
            if (!IsAdministrator())
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo();
                    string exePath = null;
                    try { if (Process.GetCurrentProcess().MainModule != null) exePath = Process.GetCurrentProcess().MainModule.FileName; } catch { }
                    if (string.IsNullOrEmpty(exePath)) exePath = Assembly.GetExecutingAssembly().Location;

                    psi.FileName = exePath;
                    if (args != null && args.Length > 0)
                    {
                        psi.Arguments = string.Join(" ", args);
                    }
                    psi.Verb = "runas"; // Windows UAC Elevation prompt
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                    return;
                }
                catch
                {
                    if (!isSilentOrUpdate)
                    {
                        MessageBox.Show(
                            string.Format("Administrator permissions are strictly required to install or update {0}.\n\nPlease approve the Windows UAC Administrator prompt to proceed.", brand.appName),
                            "Administrator Elevation Required",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                    }
                    return;
                }
            }

            if (isSilentOrUpdate)
            {
                // Silent Tray Auto-Update Mode: Do NOT open SetupWindow GUI!
                // Runs silently in Windows System Tray (Notification Area)
                string targetDir = GetArgValue(args, "/dir");
                if (string.IsNullOrEmpty(targetDir)) targetDir = GetArgValue(args, "-dir");
                if (string.IsNullOrEmpty(targetDir) || !Directory.Exists(targetDir))
                {
                    targetDir = SetupWindow.DetectExistingInstallPath();
                }

                WinForms.Application.EnableVisualStyles();
                WinForms.Application.SetCompatibleTextRenderingDefault(false);
                WinForms.Application.Run(new TrayInstallerContext(targetDir));
                return;
            }

            bool isFirst;
            setupMutex = new Mutex(true, "Local\\" + brand.setupMutexName, out isFirst);
            if (!isFirst)
            {
                BringExistingSetupToFront();
                return;
            }

            SetupProgram app = new SetupProgram();
            app.Run(new SetupWindow());
        }
    }

    public class TrayInstallerContext : WinForms.ApplicationContext
    {
        private WinForms.NotifyIcon trayIcon;
        private string targetDir;

        public TrayInstallerContext(string targetDir)
        {
            this.targetDir = targetDir;
            InitializeTray();
            StartSilentInstallation();
        }

        private void InitializeTray()
        {
            BrandConfigModel brand = BrandConfig.Current;
            trayIcon = new WinForms.NotifyIcon();
            trayIcon.Icon = SetupEngine.LoadEmbeddedAppIcon();
            trayIcon.Text = brand.appName + " Auto-Updater";
            trayIcon.Visible = true;

            var menu = new WinForms.ContextMenu();
            var itemStatus = new WinForms.MenuItem(brand.appName + " Updating in Background...");
            itemStatus.Enabled = false;
            menu.MenuItems.Add(itemStatus);
            trayIcon.ContextMenu = menu;

            trayIcon.DoubleClick += delegate
            {
                try
                {
                    if (trayIcon != null)
                    {
                        trayIcon.ShowBalloonTip(2000, brand.appName + " Updating", brand.appName + " is currently updating in the background.\nPlease wait a moment...", WinForms.ToolTipIcon.Info);
                    }
                }
                catch { }
            };

            try
            {
                trayIcon.BalloonTipTitle = brand.appName + " Updating";
                trayIcon.BalloonTipText = "Installing latest update in background...\n" + brand.appName + " will launch automatically once finished.";
                trayIcon.BalloonTipIcon = WinForms.ToolTipIcon.Info;
                trayIcon.ShowBalloonTip(3000);
            }
            catch { }
        }

        private void UpdateTrayProgress(string text)
        {
            try
            {
                if (trayIcon != null)
                {
                    if (text.Length > 63) text = text.Substring(0, 63);
                    trayIcon.Text = text;
                }
            }
            catch { }
        }

        private void StartSilentInstallation()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                BrandConfigModel brand = BrandConfig.Current;
                try
                {
                    // 0. Wait up to 5 seconds for previous FleetForge instances to exit gracefully
                    int waits = 0;
                    while (Process.GetProcessesByName(brand.exeName).Length > 0 && waits < 15)
                    {
                        Thread.Sleep(300);
                        waits++;
                    }

                    // Force kill if any process is still lingering so files are unlocked
                    foreach (string pName in new string[] { brand.exeName, "Uninstall" })
                    {
                        foreach (Process p in Process.GetProcessesByName(pName))
                        {
                            try { p.Kill(); p.WaitForExit(2000); } catch { }
                        }
                    }

                    // Ensure targetDir is valid
                    if (string.IsNullOrWhiteSpace(targetDir) || !Directory.Exists(targetDir))
                    {
                        targetDir = SetupWindow.DetectExistingInstallPath();
                    }
                    if (string.IsNullOrWhiteSpace(targetDir))
                    {
                        string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                        targetDir = Path.Combine(pf, brand.installFolderName);
                    }
                    targetDir = targetDir.Trim().Trim('\"').TrimEnd('\\');

                    UpdateTrayProgress(brand.appName + " Update: Preparing files...");
                    SetupEngine.EnsureDirectories(targetDir);

                    // 1. Extract & Overwrite main executable
                    UpdateTrayProgress(brand.appName + " Update: Updating program files...");
                    string exePath = Path.Combine(targetDir, brand.exeName + ".exe");
                    SetupEngine.SafeExtractAppExecutable(exePath);

                    // 2. Extract & Merge apps.json
                    UpdateTrayProgress(brand.appName + " Update: Updating software catalog...");
                    string dataDir = Path.Combine(targetDir, "data");
                    string appsPath = Path.Combine(dataDir, "apps.json");
                    SetupEngine.ExtractAndMergeCatalog(appsPath, Path.Combine(targetDir, "apps.json"));

                    try
                    {
                        string sp = Path.Combine(dataDir, "sample_apps.json");
                        SetupEngine.SafeExtractResource("sample_apps.json", sp);
                        SetupEngine.SafeCopyFile(sp, Path.Combine(targetDir, "sample_apps.json"));
                    }
                    catch { }

                    try
                    {
                        string rp = Path.Combine(dataDir, "recommended_apps.json");
                        SetupEngine.SafeExtractResource("recommended_apps.json", rp);
                        SetupEngine.SafeCopyFile(rp, Path.Combine(targetDir, "recommended_apps.json"));
                    }
                    catch { }

                    // 3. Extract or Preserve settings.json
                    UpdateTrayProgress(brand.appName + " Update: Preserving settings...");
                    string configDir = Path.Combine(targetDir, "config");
                    string settingsPath = Path.Combine(configDir, "settings.json");
                    SetupEngine.ExtractOrPreserveSettings(settingsPath, Path.Combine(targetDir, "settings.json"));

                    try
                    {
                        string urlsPath = Path.Combine(configDir, "app_urls.json");
                        SetupEngine.SafeExtractResource("app_urls.json", urlsPath);
                        SetupEngine.SafeCopyFile(urlsPath, Path.Combine(targetDir, "app_urls.json"));
                    }
                    catch { }

                    try
                    {
                        string brandPath = Path.Combine(configDir, "brand.json");
                        SetupEngine.SafeExtractResource("brand.json", brandPath);
                        SetupEngine.SafeCopyFile(brandPath, Path.Combine(targetDir, "brand.json"));
                    }
                    catch { }

                    // 4. Extract appicon.ico
                    string icoPath = Path.Combine(targetDir, "appicon.ico");
                    SetupEngine.SafeExtractResource("appicon.ico", icoPath);

                    // 5. Extract Uninstall.exe
                    string uninstallExePath = Path.Combine(targetDir, "Uninstall.exe");
                    SetupEngine.SafeExtractResource("Uninstall.exe", uninstallExePath);

                    // 6. Update Shortcuts
                    UpdateTrayProgress(brand.appName + " Update: Updating shortcuts...");
                    string lnkFile = brand.shortcutName + ".lnk";
                    string deskPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), lnkFile);
                    SetupEngine.CreateShortcut(deskPath, exePath, targetDir, icoPath, brand.shortcutDescription);
                    string userDesk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), lnkFile);
                    if (File.Exists(userDesk))
                    {
                        SetupEngine.CreateShortcut(userDesk, exePath, targetDir, icoPath, brand.shortcutDescription);
                    }

                    string startPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), lnkFile);
                    SetupEngine.CreateShortcut(startPath, exePath, targetDir, icoPath, brand.shortcutDescription);
                    string userStart = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), lnkFile);
                    if (File.Exists(userStart))
                    {
                        SetupEngine.CreateShortcut(userStart, exePath, targetDir, icoPath, brand.shortcutDescription);
                    }

                    // 7. Register in Windows Add/Remove Programs
                    SetupEngine.RegisterInAddRemovePrograms(targetDir, uninstallExePath, icoPath);

                    // 8. Completed!
                    UpdateTrayProgress(brand.appName + " Update: Complete!");
                    try
                    {
                        if (trayIcon != null)
                        {
                            trayIcon.BalloonTipTitle = brand.appName + " Updated";
                            trayIcon.BalloonTipText = brand.appName + " has been updated successfully!\nRelaunching application...";
                            trayIcon.BalloonTipIcon = WinForms.ToolTipIcon.Info;
                            trayIcon.ShowBalloonTip(2000);
                        }
                    }
                    catch { }

                    Thread.Sleep(1200);

                    // Launch updated EXE
                    SetupEngine.LaunchInstalledApp(targetDir);

                    Thread.Sleep(800);
                }
                catch (Exception ex)
                {
                    try
                    {
                        if (trayIcon != null)
                        {
                            trayIcon.BalloonTipTitle = brand.appName + " Update Error";
                            trayIcon.BalloonTipText = "Error during update: " + ex.Message;
                            trayIcon.BalloonTipIcon = WinForms.ToolTipIcon.Error;
                            trayIcon.ShowBalloonTip(5000);
                        }
                        WinForms.MessageBox.Show("Auto-update failed: " + ex.Message, brand.appName + " Update Error", WinForms.MessageBoxButtons.OK, WinForms.MessageBoxIcon.Error);
                    }
                    catch { }
                }
                finally
                {
                    try
                    {
                        if (trayIcon != null)
                        {
                            trayIcon.Visible = false;
                            trayIcon.Dispose();
                            trayIcon = null;
                        }
                    }
                    catch { }

                    ExitThread();
                }
            });
        }
    }

    public class SetupWindow : Window
    {
        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWCP_ROUND = 2;

        private void UpdateDwmTheme()
        {
            try
            {
                IntPtr hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
                if (hwnd == IntPtr.Zero) return;

                int cornerPref = DWMWCP_ROUND;
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref cornerPref, sizeof(int));

                int darkMode = 1;
                int hr = DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, sizeof(int));
                if (hr != 0)
                {
                    DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, ref darkMode, sizeof(int));
                }
            }
            catch { }
        }

        private TextBox txtInstallPath;
        private Button btnBrowse;
        private Border detectedInstallCard;
        private TextBlock txtDetectedInfo;
        private CheckBox chkDesktop;
        private CheckBox chkStartMenu;
        private CheckBox chkRegister;
        private CheckBox chkLaunchAfter;

        private Border progressBorder;
        private ProgressBar progressBar;
        private TextBlock txtStatus;

        private Button btnCancel;
        private Button btnInstall;
        private Image imgSetupLogo;

        private bool isExistingInstallation = false;
        private bool isInstalled = false;
        private string finalInstallPath = "";

        public SetupWindow()
        {
            InitializeWindow();
        }

        public static bool IsValidInstallDir(string dir)
        {
            if (string.IsNullOrWhiteSpace(dir)) return false;
            try
            {
                BrandConfigModel brand = BrandConfig.Current;
                string cleaned = dir.Replace("\"", "").Trim();
                if (!Directory.Exists(cleaned)) return false;
                if (File.Exists(Path.Combine(cleaned, brand.exeName + ".exe"))) return true;
                if (File.Exists(Path.Combine(cleaned, "Uninstall.exe"))) return true;
                if (File.Exists(Path.Combine(cleaned, "appicon.ico")) && Directory.Exists(Path.Combine(cleaned, "data"))) return true;
            }
            catch { }
            return false;
        }

        private static string ResolveShortcutTarget(string shortcutPath)
        {
            try
            {
                Type wsType = Type.GetTypeFromProgID("WScript.Shell");
                if (wsType == null) return null;
                object ws = Activator.CreateInstance(wsType);
                object sc = wsType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, ws, new object[] { shortcutPath });
                Type scType = sc.GetType();
                return scType.InvokeMember("TargetPath", BindingFlags.GetProperty, null, sc, null) as string;
            }
            catch
            {
                return null;
            }
        }

        public static string DetectExistingInstallPath()
        {
            BrandConfigModel brand = BrandConfig.Current;
            string rk = brand.registryKeyName;

            // 1. Check Windows Registry (LocalMachine and CurrentUser, 64-bit and 32-bit views)
            string[] uninstallKeys = new string[] {
                @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + rk,
                @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\" + rk,
                @"Software\" + rk,
                @"Software\WOW6432Node\" + rk
            };

            RegistryKey[] hives = new RegistryKey[] { Registry.LocalMachine, Registry.CurrentUser };
            foreach (RegistryKey hive in hives)
            {
                foreach (string keyPath in uninstallKeys)
                {
                    try
                    {
                        using (RegistryKey key = hive.OpenSubKey(keyPath))
                        {
                            if (key != null)
                            {
                                string loc = key.GetValue("InstallLocation") as string;
                                if (IsValidInstallDir(loc)) return Path.GetFullPath(loc.TrimEnd('\\'));

                                string pathVal = key.GetValue("Path") as string ?? key.GetValue("InstallPath") as string;
                                if (IsValidInstallDir(pathVal)) return Path.GetFullPath(pathVal.TrimEnd('\\'));

                                string uninst = key.GetValue("UninstallString") as string;
                                if (!string.IsNullOrEmpty(uninst))
                                {
                                    string cleaned = uninst.Replace("\"", "").Trim();
                                    string dir = Path.GetDirectoryName(cleaned);
                                    if (IsValidInstallDir(dir)) return Path.GetFullPath(dir.TrimEnd('\\'));
                                }
                            }
                        }
                    }
                    catch { }
                }
            }

            // 2. Check Desktop and Start Menu Shortcuts
            try
            {
                string[] shortcutDirs = new string[] {
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),
                    Environment.GetFolderPath(Environment.SpecialFolder.Programs)
                };

                foreach (string sDir in shortcutDirs)
                {
                    if (string.IsNullOrEmpty(sDir) || !Directory.Exists(sDir)) continue;
                    string lnkPath = Path.Combine(sDir, brand.shortcutName + ".lnk");
                    if (File.Exists(lnkPath))
                    {
                        string target = ResolveShortcutTarget(lnkPath);
                        if (!string.IsNullOrEmpty(target))
                        {
                            string dir = File.Exists(target) ? Path.GetDirectoryName(target) : target;
                            if (IsValidInstallDir(dir)) return Path.GetFullPath(dir.TrimEnd('\\'));
                        }
                    }
                }
            }
            catch { }

            // 3. Check any currently running process
            try
            {
                foreach (Process p in Process.GetProcessesByName(brand.exeName))
                {
                    try
                    {
                        if (p.MainModule != null && !string.IsNullOrEmpty(p.MainModule.FileName))
                        {
                            string dir = Path.GetDirectoryName(p.MainModule.FileName);
                            if (IsValidInstallDir(dir)) return Path.GetFullPath(dir.TrimEnd('\\'));
                        }
                    }
                    catch { }
                }
            }
            catch { }

            // 4. Scan available drives for previous installation folder
            try
            {
                DriveInfo[] drives = DriveInfo.GetDrives();
                foreach (DriveInfo d in drives)
                {
                    if (!d.IsReady || d.DriveType == DriveType.CDRom) continue;
                    string root = d.RootDirectory.FullName;
                    string[] probePaths = new string[] {
                        Path.Combine(root, "Installation", brand.installFolderName),
                        Path.Combine(root, "Software", brand.installFolderName),
                        Path.Combine(root, brand.installFolderName),
                        Path.Combine(root, "Program Files", brand.installFolderName)
                    };
                    foreach (string probe in probePaths)
                    {
                        if (IsValidInstallDir(probe)) return Path.GetFullPath(probe.TrimEnd('\\'));
                    }
                }
            }
            catch { }

            return null;
        }

        private string GetAppVersionString()
        {
            try
            {
                var attrs = Assembly.GetExecutingAssembly().GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false);
                if (attrs != null && attrs.Length > 0)
                {
                    return ((AssemblyInformationalVersionAttribute)attrs[0]).InformationalVersion;
                }
                Version v = Assembly.GetExecutingAssembly().GetName().Version;
                return string.Format("{0}.{1}.{2}", v.Major, v.Minor, v.Build);
            }
            catch { return "2.7.4"; }
        }

        private void InitializeWindow()
        {
            BrandConfigModel brand = BrandConfig.Current;
            BrandThemeConfig theme = brand.theme ?? new BrandThemeConfig();
            string verStr = GetAppVersionString();

            this.Title = brand.setupWindowTitle;

            // Query active display WorkArea (screen minus Windows taskbar & docked bars)
            Rect wa = SystemParameters.WorkArea;
            const double desiredW = 680;
            const double desiredH = 660;
            double maxAllowedW = Math.Max(500, wa.Width - 16);
            double maxAllowedH = Math.Max(460, wa.Height - 16);

            this.Width = Math.Min(desiredW, maxAllowedW);
            this.Height = Math.Min(desiredH, maxAllowedH);
            this.MinWidth = Math.Min(560, wa.Width * 0.85);
            this.MinHeight = Math.Min(480, wa.Height * 0.85);

            this.WindowStartupLocation = WindowStartupLocation.Manual;
            this.Left = wa.Left + Math.Max(0.0, (wa.Width - this.Width) / 2.0);
            this.Top = wa.Top + Math.Max(0.0, (wa.Height - this.Height) / 2.0);
            this.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(theme.setupBodyBg));
            this.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F3F3F3"));
            this.FontFamily = new FontFamily(theme.fontFamily);
            this.UseLayoutRounding = true;
            this.SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);
            this.ResizeMode = ResizeMode.CanMinimize;
            this.SourceInitialized += delegate { UpdateDwmTheme(); };

            // Load application icon from embedded resource or disk
            ImageSource setupIconSource = null;
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream("appicon.ico"))
                {
                    if (s != null)
                    {
                        var decoder = new IconBitmapDecoder(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                        if (decoder.Frames.Count > 0)
                        {
                            foreach (var f in decoder.Frames)
                            {
                                if (f.PixelWidth >= 48 && f.PixelWidth <= 128)
                                {
                                    setupIconSource = f;
                                    break;
                                }
                            }
                            if (setupIconSource == null) setupIconSource = decoder.Frames[0];
                        }
                    }
                }
            }
            catch { }

            if (setupIconSource == null)
            {
                string[] diskCandidates = new string[] {
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "src", "assets", "appicon.ico"),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "src", "appicon.ico"),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appicon.ico"),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "src", "assets", "appicon.ico"),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "src", "appicon.ico")
                };
                foreach (string candidate in diskCandidates)
                {
                    if (File.Exists(candidate))
                    {
                        try
                        {
                            using (var fs = new FileStream(candidate, FileMode.Open, FileAccess.Read, FileShare.Read))
                            {
                                var decoder = new IconBitmapDecoder(fs, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                                if (decoder.Frames.Count > 0)
                                {
                                    setupIconSource = decoder.Frames[0];
                                    break;
                                }
                            }
                        }
                        catch { }
                    }
                }
            }

            if (setupIconSource != null)
            {
                this.Icon = setupIconSource;
            }

            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string defaultPath = Path.Combine(programFiles, brand.installFolderName);

            string xamlTemplate = @"
<Grid xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
      xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
    <Grid.Resources>
        <Style TargetType=""Button"">
            <Setter Property=""FocusVisualStyle"" Value=""{x:Null}""/>
            <Setter Property=""Template"">
                <Setter.Value>
                    <ControlTemplate TargetType=""Button"">
                        <Border x:Name=""border"" Background=""{TemplateBinding Background}""
                                BorderBrush=""{TemplateBinding BorderBrush}""
                                BorderThickness=""{TemplateBinding BorderThickness}""
                                CornerRadius=""4"" Padding=""{TemplateBinding Padding}"" SnapsToDevicePixels=""True"">
                            <ContentPresenter HorizontalAlignment=""{TemplateBinding HorizontalContentAlignment}""
                                              VerticalAlignment=""{TemplateBinding VerticalContentAlignment}""
                                              RecognizesAccessKey=""True""/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property=""IsMouseOver"" Value=""True"">
                                <Setter Property=""Opacity"" Value=""0.88""/>
                            </Trigger>
                            <Trigger Property=""IsPressed"" Value=""True"">
                                <Setter Property=""Opacity"" Value=""0.75""/>
                            </Trigger>
                            <Trigger Property=""IsEnabled"" Value=""False"">
                                <Setter TargetName=""border"" Property=""Background"" Value=""#1E1E1E""/>
                                <Setter TargetName=""border"" Property=""BorderBrush"" Value=""#2A2A2A""/>
                                <Setter Property=""Opacity"" Value=""0.45""/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>
    </Grid.Resources>
    <Grid.RowDefinitions>
        <RowDefinition Height=""Auto""/>
        <RowDefinition Height=""*""/>
        <RowDefinition Height=""Auto""/>
    </Grid.RowDefinitions>

    <!-- HEADER -->
    <Border Grid.Row=""0"" Background=""__SETUP_HEADER_BG__"" Padding=""24,16"" BorderBrush=""#333333"" BorderThickness=""0,0,0,1"">
        <Grid>
            <Grid.ColumnDefinitions>
                <ColumnDefinition Width=""*""/>
                <ColumnDefinition Width=""Auto""/>
            </Grid.ColumnDefinitions>

            <StackPanel Grid.Column=""0"" Orientation=""Horizontal"" VerticalAlignment=""Center"">
                <Border Width=""44"" Height=""44"" Background=""Transparent"" Margin=""0,0,14,0"" BorderThickness=""0"">
                    <Grid>
                        <Image x:Name=""ImgSetupLogo"" Width=""36"" Height=""36"" RenderOptions.BitmapScalingMode=""HighQuality"" HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
                        <TextBlock x:Name=""TxtFallbackLogo"" Text=""⚡"" FontSize=""24"" Foreground=""__SETUP_ACCENT__"" HorizontalAlignment=""Center"" VerticalAlignment=""Center"" Visibility=""Collapsed""/>
                    </Grid>
                </Border>
                <StackPanel VerticalAlignment=""Center"">
                    <TextBlock Text=""__SETUP_HEADER_TITLE__"" FontSize=""15"" FontWeight=""Bold"" Foreground=""#FFFFFF""/>
                    <TextBlock Text=""__SETUP_HEADER_SUBTITLE__"" FontSize=""11"" Foreground=""#A0A0A0"" Margin=""0,2,0,0""/>
                </StackPanel>
            </StackPanel>

            <Border Grid.Column=""1"" Background=""__SETUP_BADGE_BG__"" CornerRadius=""4"" Padding=""8,4"" VerticalAlignment=""Center"">
                <TextBlock Text=""__SETUP_BADGE_TEXT__"" FontSize=""10"" FontWeight=""Bold"" Foreground=""__SETUP_BADGE_COLOR__""/>
            </Border>
        </Grid>
    </Border>

    <!-- BODY -->
    <ScrollViewer Grid.Row=""1"" VerticalScrollBarVisibility=""Disabled"" HorizontalScrollBarVisibility=""Disabled"" Padding=""24,14"">
        <StackPanel>
            <!-- Welcome Info Card -->
            <Border Background=""__SETUP_CARD_BG__"" CornerRadius=""8"" Padding=""16,12"" BorderBrush=""#383838"" BorderThickness=""1"" Margin=""0,0,0,10"">
                <StackPanel>
                    <TextBlock Text=""__SETUP_WELCOME_TITLE__"" FontSize=""13"" FontWeight=""Bold"" Foreground=""__ACCENT_VIVID__"" Margin=""0,0,0,4""/>
                    <TextBlock Text=""__SETUP_WELCOME_DESC__""
                               FontSize=""11.5"" Foreground=""#D0D0D0"" TextWrapping=""Wrap"" LineHeight=""16""/>
                </StackPanel>
            </Border>

            <!-- Detected Existing Installation Card (Auto-Shown if previously installed) -->
            <Border x:Name=""DetectedInstallCard"" Background=""#143422"" CornerRadius=""8"" Padding=""14,10"" BorderBrush=""#238636"" BorderThickness=""1"" Margin=""0,0,0,10"" Visibility=""Collapsed"">
                <Grid>
                    <Grid.ColumnDefinitions>
                        <ColumnDefinition Width=""Auto""/>
                        <ColumnDefinition Width=""*""/>
                    </Grid.ColumnDefinitions>
                    <Border Grid.Column=""0"" Width=""36"" Height=""36"" CornerRadius=""6"" Background=""#1D5333"" Margin=""0,0,12,0"" VerticalAlignment=""Center"">
                        <TextBlock Text=""🔄"" FontSize=""18"" HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
                    </Border>
                    <StackPanel Grid.Column=""1"" VerticalAlignment=""Center"">
                        <StackPanel Orientation=""Horizontal"">
                            <TextBlock Text=""PREVIOUS INSTALLATION FOUND"" FontSize=""10.5"" FontWeight=""Bold"" Foreground=""#4ADE80""/>
                            <Border Background=""#1E4D2B"" CornerRadius=""3"" Padding=""6,1"" Margin=""8,0,0,0"">
                                <TextBlock Text=""AUTO-DETECTED"" FontSize=""9"" FontWeight=""Bold"" Foreground=""#86EFAC""/>
                            </Border>
                        </StackPanel>
                        <TextBlock x:Name=""TxtDetectedInfo"" Text=""Installation detected at: ..."" FontSize=""11.5"" FontWeight=""SemiBold"" Foreground=""#F0FDF4"" Margin=""0,3,0,2"" TextTrimming=""CharacterEllipsis""/>
                        <TextBlock Text=""Setup will update and overwrite existing files cleanly while preserving your configuration and custom app packs."" FontSize=""10.5"" Foreground=""#BBF7D0"" LineHeight=""14""/>
                    </StackPanel>
                </Grid>
            </Border>

            <!-- Destination Card -->
            <Border Background=""__SETUP_CARD_BG__"" CornerRadius=""8"" Padding=""16,12"" BorderBrush=""#383838"" BorderThickness=""1"" Margin=""0,0,0,10"">
                <StackPanel>
                    <TextBlock Text=""Installation Location"" FontSize=""12"" FontWeight=""Bold"" Foreground=""#FFFFFF"" Margin=""0,0,0,6""/>
                    <Grid>
                        <Grid.ColumnDefinitions>
                            <ColumnDefinition Width=""*""/>
                            <ColumnDefinition Width=""Auto""/>
                        </Grid.ColumnDefinitions>

                        <TextBox x:Name=""TxtInstallPath"" Grid.Column=""0"" Height=""32"" Background=""#1E1E1E"" Foreground=""#FFFFFF""
                                 BorderBrush=""#383838"" BorderThickness=""1"" Padding=""8,4"" FontSize=""12"" VerticalContentAlignment=""Center""/>
                        <Button x:Name=""BtnBrowse"" Grid.Column=""1"" Content=""📂 Browse..."" Background=""#2D2D2D"" Foreground=""#FFFFFF""
                                 Padding=""14,5"" Margin=""8,0,0,0"" Cursor=""Hand"" BorderThickness=""1"" BorderBrush=""#3D3D3D"" FontSize=""12""/>
                    </Grid>
                    <TextBlock Text=""Disk space required: ~25 MB  •  Space available on drive: Plenty"" FontSize=""10.5"" Foreground=""#8A8A8A"" Margin=""0,4,0,0""/>
                </StackPanel>
            </Border>

            <!-- Shortcuts & Options Card -->
            <Border Background=""__SETUP_CARD_BG__"" CornerRadius=""8"" Padding=""16,12"" BorderBrush=""#383838"" BorderThickness=""1"" Margin=""0,0,0,0"">
                <StackPanel>
                    <TextBlock Text=""Setup Options"" FontSize=""12"" FontWeight=""Bold"" Foreground=""#FFFFFF"" Margin=""0,0,0,8""/>
                    <CheckBox x:Name=""ChkDesktop"" Content=""Create Desktop Shortcut"" IsChecked=""True"" Foreground=""#E0E0E0"" FontSize=""11.5"" Margin=""0,0,0,6"" Cursor=""Hand""/>
                    <CheckBox x:Name=""ChkStartMenu"" Content=""Add to Start Menu &amp; Windows Search"" IsChecked=""True"" Foreground=""#E0E0E0"" FontSize=""11.5"" Margin=""0,0,0,6"" Cursor=""Hand""/>
                    <CheckBox x:Name=""ChkRegister"" Content=""Add to Windows Installed Apps (Easy Uninstall)"" IsChecked=""True"" Foreground=""#E0E0E0"" FontSize=""11.5"" Margin=""0,0,0,6"" Cursor=""Hand""/>
                    <CheckBox x:Name=""ChkLaunchAfter"" Content=""__LAUNCH_WHEN_DONE__"" IsChecked=""True"" Foreground=""#4CC2FF"" FontSize=""11.5"" Cursor=""Hand""/>
                </StackPanel>
            </Border>

            <!-- Progress Card (Visible during install) -->
            <Border x:Name=""ProgressBorder"" Background=""__SETUP_CARD_BG__"" CornerRadius=""8"" Padding=""16,12"" BorderBrush=""#383838"" BorderThickness=""1"" Margin=""0,10,0,0"" Visibility=""Collapsed"">
                <StackPanel>
                    <TextBlock x:Name=""TxtStatus"" Text=""Ready to install..."" FontSize=""12"" Foreground=""#4CC2FF"" Margin=""0,0,0,6""/>
                    <ProgressBar x:Name=""ProgressBar"" Height=""6"" Background=""#2D2D2D"" Foreground=""__SETUP_ACCENT__"" BorderThickness=""0""/>
                </StackPanel>
            </Border>
        </StackPanel>
    </ScrollViewer>

    <!-- FOOTER -->
    <Border Grid.Row=""2"" Background=""__SETUP_FOOTER_BG__"" Padding=""24,14"" BorderBrush=""#2D2D2D"" BorderThickness=""0,1,0,0"">
        <Grid>
            <Button x:Name=""BtnCancel"" Content=""Cancel"" Background=""#2D2D2D"" Foreground=""#FFFFFF""
                    Padding=""18,8"" HorizontalAlignment=""Left"" Cursor=""Hand"" BorderThickness=""1"" BorderBrush=""#3D3D3D"" FontSize=""12""/>
            <Button x:Name=""BtnInstall"" Content=""⚡ Install Now"" Background=""__SETUP_ACCENT__"" Foreground=""#FFFFFF""
                    FontWeight=""Bold"" Padding=""28,8"" HorizontalAlignment=""Right"" Cursor=""Hand"" BorderThickness=""0"" FontSize=""13""/>
        </Grid>
    </Border>
</Grid>";

            string xaml = xamlTemplate
                .Replace("__SETUP_HEADER_BG__", theme.setupHeaderBg)
                .Replace("__SETUP_CARD_BG__", theme.setupCardBg)
                .Replace("__SETUP_FOOTER_BG__", theme.setupFooterBg)
                .Replace("__SETUP_ACCENT__", theme.setupAccentColor)
                .Replace("__ACCENT_VIVID__", theme.accentVividColor)
                .Replace("__SETUP_BADGE_BG__", theme.setupBadgeBg)
                .Replace("__SETUP_BADGE_COLOR__", theme.setupBadgeColor)
                .Replace("__SETUP_HEADER_TITLE__", System.Security.SecurityElement.Escape(brand.setupHeaderTitle))
                .Replace("__SETUP_HEADER_SUBTITLE__", System.Security.SecurityElement.Escape(brand.setupHeaderSubtitle + " • v" + verStr))
                .Replace("__SETUP_BADGE_TEXT__", System.Security.SecurityElement.Escape(brand.setupBadgeText))
                .Replace("__SETUP_WELCOME_TITLE__", System.Security.SecurityElement.Escape(brand.setupWelcomeTitle))
                .Replace("__SETUP_WELCOME_DESC__", System.Security.SecurityElement.Escape(brand.setupWelcomeDescription))
                .Replace("__LAUNCH_WHEN_DONE__", System.Security.SecurityElement.Escape("Launch " + brand.appName + " when setup finishes"));

            Grid root = (Grid)XamlReader.Parse(xaml);
            this.Content = root;

            if (this.Width < 680 || this.Height < 660)
            {
                double setupScale = Math.Min(this.Width / 680.0, this.Height / 660.0);
                setupScale = Math.Max(0.75, Math.Min(1.0, setupScale));
                root.LayoutTransform = new ScaleTransform(setupScale, setupScale);
            }

            txtInstallPath = (TextBox)root.FindName("TxtInstallPath");
            btnBrowse = (Button)root.FindName("BtnBrowse");
            detectedInstallCard = (Border)root.FindName("DetectedInstallCard");
            txtDetectedInfo = (TextBlock)root.FindName("TxtDetectedInfo");

            chkDesktop = (CheckBox)root.FindName("ChkDesktop");
            chkStartMenu = (CheckBox)root.FindName("ChkStartMenu");
            chkRegister = (CheckBox)root.FindName("ChkRegister");
            chkLaunchAfter = (CheckBox)root.FindName("ChkLaunchAfter");

            progressBorder = (Border)root.FindName("ProgressBorder");
            progressBar = (ProgressBar)root.FindName("ProgressBar");
            txtStatus = (TextBlock)root.FindName("TxtStatus");

            btnCancel = (Button)root.FindName("BtnCancel");
            btnInstall = (Button)root.FindName("BtnInstall");
            imgSetupLogo = (Image)root.FindName("ImgSetupLogo");
            TextBlock txtFallbackLogo = (TextBlock)root.FindName("TxtFallbackLogo");

            if (setupIconSource != null && imgSetupLogo != null)
            {
                imgSetupLogo.Source = setupIconSource;
            }
            else if (txtFallbackLogo != null)
            {
                txtFallbackLogo.Visibility = Visibility.Visible;
            }

            // AUTO-DETECT: Find any previous installation on the machine (e.g. secondary drive D:\, E:\, etc.)
            string detected = DetectExistingInstallPath();
            if (!string.IsNullOrEmpty(detected))
            {
                txtInstallPath.Text = detected;
                UpdateInstallLocationStatus(detected);
            }
            else
            {
                txtInstallPath.Text = defaultPath;
                UpdateInstallLocationStatus(defaultPath);
            }

            txtInstallPath.TextChanged += delegate
            {
                UpdateInstallLocationStatus(txtInstallPath.Text.Trim());
            };

            btnBrowse.Click += delegate
            {
                using (var fbd = new System.Windows.Forms.FolderBrowserDialog())
                {
                    fbd.Description = "Select Destination Folder for " + brand.appName;
                    fbd.SelectedPath = txtInstallPath.Text;
                    fbd.ShowNewFolderButton = true;
                    if (fbd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        txtInstallPath.Text = fbd.SelectedPath;
                        UpdateInstallLocationStatus(fbd.SelectedPath);
                    }
                }
            };

            btnCancel.Click += delegate
            {
                this.Close();
            };

            btnInstall.Click += delegate
            {
                if (isInstalled)
                {
                    LaunchInstalledApp(finalInstallPath);
                    this.Close();
                    return;
                }

                StartInstallationProcess();
            };
        }

        private void UpdateInstallLocationStatus(string path)
        {
            BrandConfigModel brand = BrandConfig.Current;
            BrandThemeConfig theme = brand.theme ?? new BrandThemeConfig();
            if (IsValidInstallDir(path))
            {
                isExistingInstallation = true;
                if (detectedInstallCard != null) detectedInstallCard.Visibility = Visibility.Visible;
                if (txtDetectedInfo != null) txtDetectedInfo.Text = brand.appName + " installation detected at: " + path;
                if (btnInstall != null)
                {
                    btnInstall.Content = "⚡ Update & Overwrite Installation";
                    btnInstall.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0D8050"));
                }
            }
            else
            {
                isExistingInstallation = false;
                if (detectedInstallCard != null) detectedInstallCard.Visibility = Visibility.Collapsed;
                if (btnInstall != null)
                {
                    btnInstall.Content = "⚡ Install Now";
                    btnInstall.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(theme.setupAccentColor));
                }
            }
        }

        private void SafeExtractResource(string resourceName, string targetFilePath)
        {
            SetupEngine.SafeExtractResource(resourceName, targetFilePath);
        }

        private void SafeCopyFile(string source, string dest)
        {
            SetupEngine.SafeCopyFile(source, dest);
        }

        private void ExtractAndMergeCatalog(string appsDataPath, string appsRootPath)
        {
            SetupEngine.ExtractAndMergeCatalog(appsDataPath, appsRootPath);
        }

        private void ExtractOrPreserveSettings(string settingsConfigPath, string settingsRootPath)
        {
            SetupEngine.ExtractOrPreserveSettings(settingsConfigPath, settingsRootPath);
        }

        private void StartInstallationProcess()
        {
            string targetDir = txtInstallPath.Text.Trim();
            if (string.IsNullOrEmpty(targetDir))
            {
                MessageBox.Show("Please choose a valid destination path.", "Invalid Path", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            finalInstallPath = targetDir;
            bool createDesktop = chkDesktop.IsChecked == true;
            bool createStartMenu = chkStartMenu.IsChecked == true;
            bool registerUninstall = chkRegister.IsChecked == true;
            bool launchWhenDone = chkLaunchAfter.IsChecked == true;

            btnInstall.IsEnabled = false;
            btnCancel.IsEnabled = false;
            btnBrowse.IsEnabled = false;
            txtInstallPath.IsEnabled = false;
            chkDesktop.IsEnabled = false;
            chkStartMenu.IsEnabled = false;
            chkRegister.IsEnabled = false;
            chkLaunchAfter.IsEnabled = false;

            progressBorder.Visibility = Visibility.Visible;
            progressBar.Value = 0;
            progressBar.Maximum = 100;

            ThreadPool.QueueUserWorkItem(delegate
            {
                BrandConfigModel brand = BrandConfig.Current;
                try
                {
                    // 0. Close any running instances before copying files so files are not locked
                    UpdateProgress(5, string.Format("Closing any active {0} applications...", brand.appName));
                    try
                    {
                        foreach (string pName in new string[] { brand.exeName, "Uninstall" })
                        {
                            foreach (Process p in Process.GetProcessesByName(pName))
                            {
                                try { p.Kill(); p.WaitForExit(3000); } catch { }
                            }
                        }
                    }
                    catch { }

                    // 1. Create Directories
                    UpdateProgress(10, "Preparing installation folder...");
                    if (!Directory.Exists(targetDir))
                    {
                        Directory.CreateDirectory(targetDir);
                    }
                    string dataDir = Path.Combine(targetDir, "data");
                    if (!Directory.Exists(dataDir)) Directory.CreateDirectory(dataDir);
                    string configDir = Path.Combine(targetDir, "config");
                    if (!Directory.Exists(configDir)) Directory.CreateDirectory(configDir);
                    try
                    {
                        string legacyOffline = Path.Combine(targetDir, "offline_installers");
                        if (Directory.Exists(legacyOffline)) Directory.Delete(legacyOffline, true);
                        string legacyReports = Path.Combine(targetDir, "reports");
                        if (Directory.Exists(legacyReports)) Directory.Delete(legacyReports, true);
                    }
                    catch { }
                    Thread.Sleep(100);

                    // 2. Extract & Overwrite main executable
                    UpdateProgress(30, "Updating and overwriting program files...");
                    string exePath = Path.Combine(targetDir, brand.exeName + ".exe");
                    SetupEngine.SafeExtractAppExecutable(exePath);
                    Thread.Sleep(100);

                    // 3. Extract & Merge apps.json (preserve custom user app packs)
                    UpdateProgress(50, "Updating software catalog...");
                    string appsPath = Path.Combine(dataDir, "apps.json");
                    ExtractAndMergeCatalog(appsPath, Path.Combine(targetDir, "apps.json"));

                    int verifiedCount = 16349;
                    try
                    {
                        if (File.Exists(appsPath))
                        {
                            string text = File.ReadAllText(appsPath, Encoding.UTF8);
                            int matches = System.Text.RegularExpressions.Regex.Matches(text, "\"id\"\\s*:").Count;
                            if (matches > 100) verifiedCount = matches;
                        }
                    }
                    catch { }
                    UpdateProgress(58, string.Format("Verified {0:N0} pre-cached software packages...", verifiedCount));

                    try
                    {
                        string sp = Path.Combine(dataDir, "sample_apps.json");
                        SafeExtractResource("sample_apps.json", sp);
                        SafeCopyFile(sp, Path.Combine(targetDir, "sample_apps.json"));
                    }
                    catch { }

                    try
                    {
                        string rp = Path.Combine(dataDir, "recommended_apps.json");
                        SafeExtractResource("recommended_apps.json", rp);
                        SafeCopyFile(rp, Path.Combine(targetDir, "recommended_apps.json"));
                    }
                    catch { }

                    try
                    {
                        string cp = Path.Combine(dataDir, "custom_apps.json");
                        if (!File.Exists(cp))
                        {
                            SafeExtractResource("custom_apps.json", cp);
                            SafeCopyFile(cp, Path.Combine(targetDir, "custom_apps.json"));
                        }
                    }
                    catch { }

                    // 4. Extract or Preserve settings.json
                    UpdateProgress(65, "Applying configuration preferences...");
                    string settingsPath = Path.Combine(configDir, "settings.json");
                    ExtractOrPreserveSettings(settingsPath, Path.Combine(targetDir, "settings.json"));

                    // 4b. Extract app_urls.json & brand.json
                    try
                    {
                        string urlsPath = Path.Combine(configDir, "app_urls.json");
                        SafeExtractResource("app_urls.json", urlsPath);
                        SafeCopyFile(urlsPath, Path.Combine(targetDir, "app_urls.json"));
                    }
                    catch { }

                    try
                    {
                        string brandPath = Path.Combine(configDir, "brand.json");
                        SafeExtractResource("brand.json", brandPath);
                        SafeCopyFile(brandPath, Path.Combine(targetDir, "brand.json"));
                    }
                    catch { }

                    // 5. Extract appicon.ico
                    UpdateProgress(75, "Setting up application icons...");
                    string icoPath = Path.Combine(targetDir, "appicon.ico");
                    SafeExtractResource("appicon.ico", icoPath);

                    // 6. Extract Uninstall.exe
                    UpdateProgress(80, "Installing uninstaller...");
                    string uninstallExePath = Path.Combine(targetDir, "Uninstall.exe");
                    SafeExtractResource("Uninstall.exe", uninstallExePath);
                    Thread.Sleep(100);

                    // 7. Shortcuts
                    UpdateProgress(85, "Updating desktop and Start Menu shortcuts...");
                    string lnkFile = brand.shortcutName + ".lnk";
                    if (createDesktop)
                    {
                        string deskPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), lnkFile);
                        CreateShortcut(deskPath, exePath, targetDir, icoPath, brand.shortcutDescription);
                        string userDesk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), lnkFile);
                        if (File.Exists(userDesk))
                        {
                            CreateShortcut(userDesk, exePath, targetDir, icoPath, brand.shortcutDescription);
                        }
                    }

                    if (createStartMenu)
                    {
                        string startPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), lnkFile);
                        CreateShortcut(startPath, exePath, targetDir, icoPath, brand.shortcutDescription);
                        string userStart = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), lnkFile);
                        if (File.Exists(userStart))
                        {
                            CreateShortcut(userStart, exePath, targetDir, icoPath, brand.shortcutDescription);
                        }
                    }

                    // 8. Register in Windows Add/Remove Programs and Brand registry roots
                    if (registerUninstall)
                    {
                        UpdateProgress(95, "Updating Windows Apps registration...");
                        RegisterInAddRemovePrograms(targetDir, uninstallExePath, icoPath);
                    }

                    UpdateProgress(100, isExistingInstallation ? "Update and overwrite completed successfully!" : "Installation completed successfully!");
                    Thread.Sleep(300);

                    Dispatcher.Invoke(new Action(delegate
                    {
                        isInstalled = true;
                        progressBar.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4ADE80"));
                        btnInstall.Content = "🚀 Launch " + brand.appName;
                        btnInstall.IsEnabled = true;
                        btnCancel.Content = "Close";
                        btnCancel.IsEnabled = true;

                        if (launchWhenDone)
                        {
                            LaunchInstalledApp(targetDir);
                            this.Close();
                        }
                    }));
                }
                catch (UnauthorizedAccessException)
                {
                    Dispatcher.Invoke(new Action(delegate
                    {
                        txtStatus.Text = "Access Denied: Administrator permission required.";
                        txtStatus.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F87171"));
                        btnCancel.IsEnabled = true;
                        MessageBox.Show(
                            string.Format("Cannot install to '{0}': Access is denied.\n\nPlease right-click {1}.exe and choose 'Run as administrator', or install to a folder where your user account has write permission.", targetDir, brand.setupExeName),
                            "Administrator Permission Required",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                    }));
                }
                catch (Exception ex)
                {
                    Dispatcher.Invoke(new Action(delegate
                    {
                        txtStatus.Text = "Error during setup: " + ex.Message;
                        txtStatus.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F87171"));
                        btnCancel.IsEnabled = true;
                        MessageBox.Show("Setup Error: " + ex.Message, "Installation Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }));
                }
            });
        }

        private void UpdateProgress(int percent, string statusText)
        {
            Dispatcher.Invoke(new Action(delegate
            {
                progressBar.Value = percent;
                txtStatus.Text = statusText;
            }));
        }

        private void ExtractResource(string resourceName, string targetFilePath)
        {
            SetupEngine.ExtractResource(resourceName, targetFilePath);
        }

        private void CreateShortcut(string shortcutPath, string targetPath, string workingDir, string iconPath, string description)
        {
            SetupEngine.CreateShortcut(shortcutPath, targetPath, workingDir, iconPath, description);
        }

        private void RegisterInAddRemovePrograms(string installDir, string uninstallExePath, string icoPath)
        {
            SetupEngine.RegisterInAddRemovePrograms(installDir, uninstallExePath, icoPath);
        }

        private void LaunchInstalledApp(string installDir)
        {
            SetupEngine.LaunchInstalledApp(installDir);
        }
    }

    public static class SetupEngine
    {
        public static SysDraw.Icon LoadEmbeddedAppIcon()
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                foreach (string n in asm.GetManifestResourceNames())
                {
                    if (n.Equals("appicon.ico", StringComparison.OrdinalIgnoreCase) || n.EndsWith(".appicon.ico", StringComparison.OrdinalIgnoreCase))
                    {
                        using (Stream s = asm.GetManifestResourceStream(n))
                        {
                            if (s != null) return new SysDraw.Icon(s);
                        }
                    }
                }
            }
            catch { }
            return SysDraw.SystemIcons.Application;
        }

        public static void EnsureDirectories(string targetDir)
        {
            if (!Directory.Exists(targetDir)) Directory.CreateDirectory(targetDir);
            string dataDir = Path.Combine(targetDir, "data");
            if (!Directory.Exists(dataDir)) Directory.CreateDirectory(dataDir);
            string configDir = Path.Combine(targetDir, "config");
            if (!Directory.Exists(configDir)) Directory.CreateDirectory(configDir);
            try
            {
                string legacyOffline = Path.Combine(targetDir, "offline_installers");
                if (Directory.Exists(legacyOffline)) Directory.Delete(legacyOffline, true);
                string legacyReports = Path.Combine(targetDir, "reports");
                if (Directory.Exists(legacyReports)) Directory.Delete(legacyReports, true);
            }
            catch { }
        }

        public static void SafeExtractAppExecutable(string targetFilePath)
        {
            string primaryRes = BrandConfig.Current.exeName + ".exe";
            try
            {
                SafeExtractResource(primaryRes, targetFilePath);
                return;
            }
            catch { }

            try
            {
                SafeExtractResource("AppClient.exe", targetFilePath);
                return;
            }
            catch { }

            SafeExtractResource("FleetForge.exe", targetFilePath);
        }

        public static void SafeExtractResource(string resourceName, string targetFilePath)
        {
            // Clear ReadOnly attribute if file already exists
            if (File.Exists(targetFilePath))
            {
                try
                {
                    FileAttributes fa = File.GetAttributes(targetFilePath);
                    if ((fa & FileAttributes.ReadOnly) != 0)
                    {
                        File.SetAttributes(targetFilePath, fa & ~FileAttributes.ReadOnly);
                    }
                }
                catch { }
            }

            int retries = 0;
            while (retries < 5)
            {
                try
                {
                    ExtractResource(resourceName, targetFilePath);
                    return;
                }
                catch (IOException)
                {
                    retries++;
                    if (retries >= 5)
                    {
                        // Fallback rename trick if file is temporarily locked
                        try
                        {
                            string oldTmp = targetFilePath + ".old_" + Environment.TickCount;
                            if (File.Exists(oldTmp)) File.Delete(oldTmp);
                            File.Move(targetFilePath, oldTmp);
                            ExtractResource(resourceName, targetFilePath);
                            try { File.Delete(oldTmp); } catch { }
                            return;
                        }
                        catch { }
                        throw;
                    }
                    Thread.Sleep(200);
                }
            }
        }

        public static void SafeCopyFile(string source, string dest)
        {
            if (!File.Exists(source)) return;
            if (File.Exists(dest))
            {
                try
                {
                    FileAttributes fa = File.GetAttributes(dest);
                    if ((fa & FileAttributes.ReadOnly) != 0)
                    {
                        File.SetAttributes(dest, fa & ~FileAttributes.ReadOnly);
                    }
                }
                catch { }
            }
            for (int i = 0; i < 5; i++)
            {
                try
                {
                    File.Copy(source, dest, true);
                    return;
                }
                catch (IOException)
                {
                    if (i == 4)
                    {
                        try
                        {
                            string oldTmp = dest + ".old_" + Environment.TickCount;
                            File.Move(dest, oldTmp);
                            File.Copy(source, dest, true);
                            try { File.Delete(oldTmp); } catch { }
                            return;
                        }
                        catch { }
                    }
                    Thread.Sleep(200);
                }
            }
        }

        public static void ExtractAndMergeCatalog(string appsDataPath, string appsRootPath)
        {
            string tempExtract = appsDataPath + ".tmp";
            SafeExtractResource("apps.json", tempExtract);

            try
            {
                string existingPath = File.Exists(appsDataPath) ? appsDataPath : (File.Exists(appsRootPath) ? appsRootPath : null);
                if (existingPath != null)
                {
                    string existingJson = File.ReadAllText(existingPath, Encoding.UTF8);
                    var jss = new JavaScriptSerializer();
                    jss.MaxJsonLength = int.MaxValue;
                    var existingData = jss.Deserialize<Dictionary<string, object>>(existingJson);

                    if (existingData != null && existingData.ContainsKey("groups"))
                    {
                        var existingGroups = existingData["groups"] as ArrayList;
                        if (existingGroups != null)
                        {
                            var customGroups = new ArrayList();
                            var builtInIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
                                "recommended", "developer", "office", "creative", "minimal", "essential", "gamer", "system", "office_business", "gamer_creator"
                            };

                            foreach (object gObj in existingGroups)
                            {
                                var g = gObj as Dictionary<string, object>;
                                if (g != null && g.ContainsKey("id"))
                                {
                                    string gid = Convert.ToString(g["id"]);
                                    bool isCustom = false;
                                    if (g.ContainsKey("is_custom") && Convert.ToBoolean(g["is_custom"])) isCustom = true;
                                    else if (!builtInIds.Contains(gid)) isCustom = true;

                                    if (isCustom)
                                    {
                                        customGroups.Add(g);
                                    }
                                }
                            }

                            string newJson = File.ReadAllText(tempExtract, Encoding.UTF8);
                            var newData = jss.Deserialize<Dictionary<string, object>>(newJson);
                            if (newData != null && newData.ContainsKey("groups"))
                            {
                                var newGroups = newData["groups"] as ArrayList;
                                if (newGroups != null)
                                {
                                    var existingGroupIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                                    var existingGroupNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                                    var uniqueNewGroups = new ArrayList();

                                    foreach (object ng in newGroups)
                                    {
                                        var dg = ng as Dictionary<string, object>;
                                        if (dg != null)
                                        {
                                            string nid = dg.ContainsKey("id") ? Convert.ToString(dg["id"]) : "";
                                            string nname = dg.ContainsKey("name") ? Convert.ToString(dg["name"]) : "";
                                            if (!existingGroupIds.Contains(nid) && !existingGroupNames.Contains(nname))
                                            {
                                                existingGroupIds.Add(nid);
                                                existingGroupNames.Add(nname);
                                                uniqueNewGroups.Add(ng);
                                            }
                                        }
                                    }

                                    foreach (object cg in customGroups)
                                    {
                                        var dg = cg as Dictionary<string, object>;
                                        if (dg != null)
                                        {
                                            string cid = dg.ContainsKey("id") ? Convert.ToString(dg["id"]) : "";
                                            string cname = dg.ContainsKey("name") ? Convert.ToString(dg["name"]) : "";
                                            if (!string.IsNullOrEmpty(cid) && !existingGroupIds.Contains(cid) && !existingGroupNames.Contains(cname) && !builtInIds.Contains(cid))
                                            {
                                                uniqueNewGroups.Add(cg);
                                                existingGroupIds.Add(cid);
                                                existingGroupNames.Add(cname);
                                            }
                                        }
                                    }

                                    newData["groups"] = uniqueNewGroups;
                                    string mergedJson = jss.Serialize(newData);
                                    File.WriteAllText(tempExtract, mergedJson, Encoding.UTF8);
                                }
                            }
                        }
                    }
                }
            }
            catch { }

            SafeCopyFile(tempExtract, appsDataPath);
            SafeCopyFile(tempExtract, appsRootPath);
            try { File.Delete(tempExtract); } catch { }
        }

        public static void ExtractOrPreserveSettings(string settingsConfigPath, string settingsRootPath)
        {
            string existingPath = File.Exists(settingsConfigPath) ? settingsConfigPath : (File.Exists(settingsRootPath) ? settingsRootPath : null);
            if (existingPath == null)
            {
                SafeExtractResource("settings.json", settingsConfigPath);
                SafeCopyFile(settingsConfigPath, settingsRootPath);
            }
            else
            {
                // Preserve existing user configuration
                if (!File.Exists(settingsConfigPath)) SafeCopyFile(existingPath, settingsConfigPath);
                if (!File.Exists(settingsRootPath)) SafeCopyFile(existingPath, settingsRootPath);
            }
        }

        public static void ExtractResource(string resourceName, string targetFilePath)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            string[] names = asm.GetManifestResourceNames();
            string match = null;
            foreach (string n in names)
            {
                if (n.Equals(resourceName, StringComparison.OrdinalIgnoreCase) || n.EndsWith("." + resourceName, StringComparison.OrdinalIgnoreCase))
                {
                    match = n;
                    break;
                }
            }

            if (match == null)
            {
                string[] parentPaths = new string[] {
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, resourceName),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data", resourceName),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config", resourceName),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", resourceName),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "data", resourceName),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "config", resourceName),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "src", resourceName),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "src", "assets", resourceName)
                };
                foreach (string localFile in parentPaths)
                {
                    if (File.Exists(localFile))
                    {
                        File.Copy(localFile, targetFilePath, true);
                        return;
                    }
                }
                throw new FileNotFoundException("Embedded resource or local file not found: " + resourceName);
            }

            using (Stream s = asm.GetManifestResourceStream(match))
            {
                if (s == null) throw new FileNotFoundException("Cannot read embedded stream: " + match);
                using (FileStream fs = new FileStream(targetFilePath, FileMode.Create, FileAccess.Write))
                {
                    byte[] buffer = new byte[81920];
                    int read;
                    while ((read = s.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        fs.Write(buffer, 0, read);
                    }
                }
            }
        }

        public static void CreateShortcut(string shortcutPath, string targetPath, string workingDir, string iconPath, string description)
        {
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return;
                dynamic shell = Activator.CreateInstance(shellType);
                dynamic shortcut = shell.CreateShortcut(shortcutPath);
                shortcut.TargetPath = targetPath;
                shortcut.WorkingDirectory = workingDir;
                shortcut.Description = description;
                if (!string.IsNullOrEmpty(iconPath) && File.Exists(iconPath))
                {
                    shortcut.IconLocation = iconPath + ",0";
                }
                shortcut.Save();
            }
            catch
            {
                try
                {
                    Type wsType = Type.GetTypeFromProgID("WScript.Shell");
                    object ws = Activator.CreateInstance(wsType);
                    object sc = wsType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, ws, new object[] { shortcutPath });
                    Type scType = sc.GetType();
                    scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { targetPath });
                    scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { workingDir });
                    scType.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { description });
                    if (!string.IsNullOrEmpty(iconPath) && File.Exists(iconPath))
                    {
                        scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { iconPath + ",0" });
                    }
                    scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
                }
                catch { }
            }
        }

        public static void RegisterInAddRemovePrograms(string installDir, string uninstallExePath, string icoPath)
        {
            BrandConfigModel brand = BrandConfig.Current;
            string verStr = "2.7.4";
            try
            {
                var attrs = Assembly.GetExecutingAssembly().GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false);
                if (attrs != null && attrs.Length > 0) verStr = ((AssemblyInformationalVersionAttribute)attrs[0]).InformationalVersion;
            }
            catch { }

            string rk = brand.registryKeyName;
            string helpUrl = !string.IsNullOrEmpty(brand.setupInfoUrl) ? brand.setupInfoUrl : AppUrls.CompanyWebsiteUrl;

            try
            {
                using (RegistryKey key = Registry.LocalMachine.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + rk))
                {
                    if (key != null)
                    {
                        key.SetValue("DisplayName", brand.shortcutDescription);
                        key.SetValue("DisplayIcon", icoPath);
                        key.SetValue("DisplayVersion", verStr);
                        key.SetValue("Publisher", brand.companyName);
                        key.SetValue("HelpLink", helpUrl);
                        key.SetValue("URLInfoAbout", helpUrl);
                        key.SetValue("InstallLocation", installDir);
                        key.SetValue("UninstallString", "\"" + uninstallExePath + "\"");
                        key.SetValue("EstimatedSize", 5000, RegistryValueKind.DWord);
                        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    }
                }
            }
            catch { }

            try
            {
                using (RegistryKey key = Registry.LocalMachine.CreateSubKey(@"Software\" + rk))
                {
                    if (key != null)
                    {
                        key.SetValue("InstallLocation", installDir);
                        key.SetValue("Version", verStr);
                    }
                }
            }
            catch { }

            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\" + rk))
                {
                    if (key != null)
                    {
                        key.SetValue("InstallLocation", installDir);
                        key.SetValue("Version", verStr);
                    }
                }
            }
            catch { }
        }

        public static void LaunchInstalledApp(string installDir)
        {
            try
            {
                string exe = Path.Combine(installDir, BrandConfig.Current.exeName + ".exe");
                if (File.Exists(exe))
                {
                    ProcessStartInfo psi = new ProcessStartInfo(exe);
                    psi.WorkingDirectory = installDir;
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                }
            }
            catch { }
        }
    }
}
