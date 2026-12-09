using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using Microsoft.Win32;

namespace FleetForge
{
    public class UninstallProgram
    {
        [STAThread]
        public static void Main(string[] args)
        {
            string appDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
            BrandConfig.Initialize(appDir);
            BrandConfigModel brand = BrandConfig.Current;

            MessageBoxResult res = MessageBox.Show(
                string.Format("Are you sure you want to uninstall {0} from your computer?", brand.appName),
                "Uninstall " + brand.appName,
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (res != MessageBoxResult.Yes) return;

            try
            {
                // Kill running processes
                List<string> procNames = new List<string>();
                if (!string.IsNullOrEmpty(brand.exeName)) procNames.Add(brand.exeName);
                if (brand.legacyProcessNames != null)
                {
                    foreach (string lp in brand.legacyProcessNames)
                    {
                        if (!string.IsNullOrWhiteSpace(lp) && !procNames.Contains(lp)) procNames.Add(lp);
                    }
                }
                foreach (string pName in procNames)
                {
                    foreach (Process p in Process.GetProcessesByName(pName))
                    {
                        try { p.Kill(); } catch { }
                    }
                }

                // Remove Desktop & Start Menu Shortcuts
                List<string> shortcutNames = new List<string>();
                if (!string.IsNullOrEmpty(brand.shortcutName)) shortcutNames.Add(brand.shortcutName + ".lnk");
                if (!string.IsNullOrEmpty(brand.appName) && brand.appName != brand.shortcutName) shortcutNames.Add(brand.appName + ".lnk");
                if (string.Equals(brand.brandId, "fleetforge", StringComparison.OrdinalIgnoreCase))
                {
                    shortcutNames.Add("Innovana Pre Installer.lnk");
                }

                string[] shortcutDirs = new string[] {
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),
                    Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms)
                };

                foreach (string sDir in shortcutDirs)
                {
                    if (string.IsNullOrEmpty(sDir)) continue;
                    foreach (string sName in shortcutNames)
                    {
                        string lnk = Path.Combine(sDir, sName);
                        if (File.Exists(lnk)) try { File.Delete(lnk); } catch { }
                    }
                }

                // Remove Registry Keys
                List<string> regKeys = new List<string>();
                if (!string.IsNullOrEmpty(brand.registryKeyName)) regKeys.Add(brand.registryKeyName);
                if (brand.legacyUninstallKeys != null)
                {
                    foreach (string lk in brand.legacyUninstallKeys)
                    {
                        if (!string.IsNullOrWhiteSpace(lk) && !regKeys.Contains(lk)) regKeys.Add(lk);
                    }
                }

                foreach (string rk in regKeys)
                {
                    try { Registry.LocalMachine.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + rk, false); } catch { }
                    try { Registry.LocalMachine.DeleteSubKeyTree(@"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\" + rk, false); } catch { }
                    try { Registry.LocalMachine.DeleteSubKeyTree(@"Software\" + rk, false); } catch { }
                    try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\" + rk, false); } catch { }
                    try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + rk, false); } catch { }
                }

                // Remove AppData\Local\<InstallFolderName> directory (logs, error-log, and session data)
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string brandAppData = Path.Combine(localAppData, brand.installFolderName);
                if (Directory.Exists(brandAppData))
                {
                    try { Directory.Delete(brandAppData, true); } catch { }
                }

                // Self-deleting cmd trick (removes both appDir and any lingering AppData\Local\<Brand> files)
                string cmdArgs = string.Format("/c timeout /t 1 /nobreak >nul & rmdir /s /q \"{0}\" & rmdir /s /q \"{1}\"", appDir, brandAppData);
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", cmdArgs);
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                Process.Start(psi);

                MessageBox.Show(
                    string.Format("{0} has been successfully uninstalled from this computer.", brand.appName),
                    "Uninstall Complete",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Uninstall error: " + ex.Message, "Uninstall Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
