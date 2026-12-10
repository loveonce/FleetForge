using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;

namespace FleetForge
{
    public class BrandThemeConfig
    {
        public string defaultTheme { get; set; }
        public string primaryColor { get; set; }
        public string primaryHoverColor { get; set; }
        public string accentVividColor { get; set; }
        public string sidebarBgLight { get; set; }
        public string sidebarBgDark { get; set; }
        public string appBgLight { get; set; }
        public string appBgDark { get; set; }
        public string cardBgLight { get; set; }
        public string cardBgDark { get; set; }
        public string borderLight { get; set; }
        public string borderDark { get; set; }
        public string heroGradientLight1 { get; set; }
        public string heroGradientLight2 { get; set; }
        public string heroGradientLight3 { get; set; }
        public string heroGradientLight4 { get; set; }
        public string heroBorderLight { get; set; }
        public string heroGradientDark1 { get; set; }
        public string heroGradientDark2 { get; set; }
        public string heroBorderDark { get; set; }
        public int buttonCornerRadius { get; set; }
        public int cardCornerRadius { get; set; }
        public string fontFamily { get; set; }
        public string setupHeaderBg { get; set; }
        public string setupBodyBg { get; set; }
        public string setupCardBg { get; set; }
        public string setupFooterBg { get; set; }
        public string setupAccentColor { get; set; }
        public string setupBadgeColor { get; set; }
        public string setupBadgeBg { get; set; }
        public bool? showHeroMascot { get; set; }
        public bool? showWizardSteps { get; set; }
        public bool? showSidebarFooterCompany { get; set; }

        public BrandThemeConfig()
        {
            defaultTheme = "system";
            primaryColor = "#0066FF";
            primaryHoverColor = "#0052CC";
            accentVividColor = "#38BDF8";
            sidebarBgLight = "#FFFFFF";
            sidebarBgDark = "#1E293B";
            appBgLight = "#F8FAFC";
            appBgDark = "#0F172A";
            cardBgLight = "#FFFFFF";
            cardBgDark = "#1E293B";
            borderLight = "#E2E8F0";
            borderDark = "#334155";
            heroGradientLight1 = "#E6F0FC";
            heroGradientLight2 = "#EEF5FE";
            heroGradientLight3 = "#F7FAFE";
            heroGradientLight4 = "#FFFFFF";
            heroBorderLight = "#D5E4F7";
            heroGradientDark1 = "#142136";
            heroGradientDark2 = "#1A283F";
            heroBorderDark = "#263B59";
            buttonCornerRadius = 8;
            cardCornerRadius = 12;
            fontFamily = "Segoe UI Variable Text, Segoe UI Variable, Segoe UI, sans-serif";
            setupHeaderBg = "#242424";
            setupBodyBg = "#202020";
            setupCardBg = "#272727";
            setupFooterBg = "#1E1E1E";
            setupAccentColor = "#0078D4";
            setupBadgeColor = "#4ADE80";
            setupBadgeBg = "#133824";
            showHeroMascot = true;
            showWizardSteps = true;
            showSidebarFooterCompany = true;
        }
    }

    public class BrandAssetsConfig
    {
        public string appIcon { get; set; }
        public string brandLogo { get; set; }
        public string heroMascot { get; set; }
        public string heroCatalog { get; set; }
        public string packRecommended { get; set; }
        public string packDev { get; set; }
        public string packOffice { get; set; }
        public string packDesign { get; set; }
        public string packMinimal { get; set; }

        public BrandAssetsConfig()
        {
            appIcon = "appicon.ico";
            brandLogo = "brand_cube.png";
            heroMascot = "hero_mascot.png";
            heroCatalog = "hero_catalog.png";
            packRecommended = "recommended.png";
            packDev = "pack_dev.png";
            packOffice = "pack_office.png";
            packDesign = "pack_design.png";
            packMinimal = "pack_minimal.png";
        }
    }

    public class BrandConfigModel
    {
        public string brandId { get; set; }
        public string appName { get; set; }
        public string appNamePart1 { get; set; }
        public string appNamePart2 { get; set; }
        public string appTagline { get; set; }
        public string appShortTagline { get; set; }
        public string editionLabel { get; set; }
        public string aboutEditionSuffix { get; set; }
        public string welcomeDescription { get; set; }
        public string splashFooterText { get; set; }

        public string companyName { get; set; }
        public string companyUpper { get; set; }
        public string copyrightText { get; set; }
        public string trademark { get; set; }
        public string licenseLabel { get; set; }
        public string updateChannelLabel { get; set; }
        public string catalogLibraryName { get; set; }
        public string engineName { get; set; }
        public string deliveryMethodName { get; set; }
        public string sidebarFooterPrefix { get; set; }

        public string exeName { get; set; }
        public string setupExeName { get; set; }
        public string installFolderName { get; set; }
        public string tempDownloadFolderName { get; set; }
        public string registryKeyName { get; set; }
        public string shortcutName { get; set; }
        public string shortcutDescription { get; set; }
        public string mutexName { get; set; }
        public string setupMutexName { get; set; }
        public List<string> legacyProcessNames { get; set; }
        public List<string> legacyUninstallKeys { get; set; }

        public string setupWindowTitle { get; set; }
        public string setupHeaderTitle { get; set; }
        public string setupHeaderSubtitle { get; set; }
        public string setupBadgeText { get; set; }
        public string setupWelcomeTitle { get; set; }
        public string setupWelcomeDescription { get; set; }
        public string setupInfoUrl { get; set; }

        public BrandThemeConfig theme { get; set; }
        public BrandAssetsConfig assets { get; set; }

        public BrandConfigModel()
        {
            brandId = "fleetforge";
            appName = "FleetForge";
            appNamePart1 = "FLEET";
            appNamePart2 = "FORGE";
            appTagline = "Zero-Touch Machine Setup & Enterprise Software Deployment";
            appShortTagline = "One-Click Software Installer for Windows";
            editionLabel = "Enterprise IT Edition";
            aboutEditionSuffix = "Personal & Work Edition";
            welcomeDescription = "FleetForge is a simple, one-click software installer made by Love Malhotra. It helps you quickly install your favorite everyday apps, office tools, and development software on any Windows PC without any hassle.";
            splashFooterText = "Windows 11 Edition • Fast Enterprise Deployment";

            companyName = "Love Malhotra";
            companyUpper = "LOVE MALHOTRA";
            copyrightText = "Copyright © 2026 Love Malhotra. All rights reserved.";
            trademark = "FleetForge™";
            licenseLabel = "Enterprise Proprietary";
            updateChannelLabel = "GitHub Releases (loveonce)";
            catalogLibraryName = "FleetForge Enterprise Cloud Catalog";
            engineName = "FleetForge Engine";
            deliveryMethodName = "FleetForge Delivery Engine";
            sidebarFooterPrefix = "Design and Develop by";

            exeName = "FleetForge";
            setupExeName = "FleetForge-Setup";
            installFolderName = "FleetForge";
            tempDownloadFolderName = "FleetForgeDownloads";
            registryKeyName = "FleetForge";
            shortcutName = "FleetForge";
            shortcutDescription = "FleetForge — One-Click App Setup & Software Manager";
            mutexName = "FleetForge_SingleInstance_LoveMalhotra";
            setupMutexName = "FleetForge_Setup_SingleInstance";
            legacyProcessNames = new List<string>() { "InnovanaPreInstaller" };
            legacyUninstallKeys = new List<string>() { "InnovanaPreInstaller" };

            setupWindowTitle = "FleetForge Setup Wizard — Love Malhotra";
            setupHeaderTitle = "FLEETFORGE SETUP";
            setupHeaderSubtitle = "Love Malhotra • Easy App Setup";
            setupBadgeText = "WINDOWS 11 READY";
            setupWelcomeTitle = "Welcome to FleetForge Setup";
            setupWelcomeDescription = "This installer sets up FleetForge on your computer. FleetForge lets you install all your favorite applications, office tools, and web browsers in one simple click.";
            setupInfoUrl = "https://github.com/loveonce/FleetForge";

            theme = new BrandThemeConfig();
            assets = new BrandAssetsConfig();
        }
    }

    public static class BrandConfig
    {
        private static BrandConfigModel _current = null;
        private static bool _initialized = false;

        public static BrandConfigModel Current
        {
            get
            {
                if (!_initialized || _current == null)
                {
                    Initialize(AppDomain.CurrentDomain.BaseDirectory);
                }
                return _current;
            }
        }

        public static void Initialize(string baseDir = null)
        {
            if (_initialized && _current != null) return;

            BrandConfigModel defaults = new BrandConfigModel();
            string json = null;

            try
            {
                if (!string.IsNullOrEmpty(baseDir))
                {
                    string[] candidates = new string[]
                    {
                        Path.Combine(baseDir, "brand.json"),
                        Path.Combine(baseDir, "config", "brand.json"),
                        Path.Combine(baseDir, "data", "brand.json")
                    };
                    foreach (string c in candidates)
                    {
                        if (File.Exists(c))
                        {
                            json = File.ReadAllText(c, Encoding.UTF8);
                            break;
                        }
                    }
                }
            }
            catch { }

            if (string.IsNullOrEmpty(json))
            {
                try
                {
                    Assembly asm = Assembly.GetExecutingAssembly();
                    string[] resNames = asm.GetManifestResourceNames();
                    foreach (string name in resNames)
                    {
                        if (name.Equals("brand.json", StringComparison.OrdinalIgnoreCase) ||
                            name.EndsWith(".brand.json", StringComparison.OrdinalIgnoreCase))
                        {
                            using (Stream s = asm.GetManifestResourceStream(name))
                            {
                                if (s != null)
                                {
                                    using (StreamReader r = new StreamReader(s, Encoding.UTF8))
                                    {
                                        json = r.ReadToEnd();
                                    }
                                }
                            }
                            break;
                        }
                    }
                }
                catch { }
            }

            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    BrandConfigModel parsed = ser.Deserialize<BrandConfigModel>(json);
                    if (parsed != null)
                    {
                        MergeFrom(defaults, parsed);
                    }
                }
                catch { }
            }

            _current = defaults;
            _initialized = true;
        }

        private static string Pick(string overrideVal, string fallbackVal)
        {
            return !string.IsNullOrWhiteSpace(overrideVal) ? overrideVal.Trim() : fallbackVal;
        }

        private static void MergeFrom(BrandConfigModel dst, BrandConfigModel src)
        {
            dst.brandId = Pick(src.brandId, dst.brandId);
            dst.appName = Pick(src.appName, dst.appName);
            if (src.appNamePart1 != null) dst.appNamePart1 = src.appNamePart1;
            if (src.appNamePart2 != null) dst.appNamePart2 = src.appNamePart2;
            else if (!string.IsNullOrWhiteSpace(src.appName) && string.IsNullOrWhiteSpace(src.appNamePart1))
            {
                dst.appNamePart1 = src.appName.ToUpperInvariant();
                dst.appNamePart2 = "";
            }

            dst.appTagline = Pick(src.appTagline, dst.appTagline);
            dst.appShortTagline = Pick(src.appShortTagline, dst.appShortTagline);
            dst.editionLabel = Pick(src.editionLabel, dst.editionLabel);
            dst.aboutEditionSuffix = Pick(src.aboutEditionSuffix, dst.aboutEditionSuffix);
            dst.welcomeDescription = Pick(src.welcomeDescription, dst.welcomeDescription);
            dst.splashFooterText = Pick(src.splashFooterText, dst.splashFooterText);

            dst.companyName = Pick(src.companyName, dst.companyName);
            dst.companyUpper = Pick(src.companyUpper, !string.IsNullOrWhiteSpace(src.companyName) ? src.companyName.Trim().ToUpperInvariant() : dst.companyUpper);
            dst.copyrightText = Pick(src.copyrightText, dst.copyrightText);
            dst.trademark = Pick(src.trademark, !string.IsNullOrWhiteSpace(src.appName) ? src.appName.Trim() + "™" : dst.trademark);
            dst.licenseLabel = Pick(src.licenseLabel, dst.licenseLabel);
            dst.updateChannelLabel = Pick(src.updateChannelLabel, dst.updateChannelLabel);
            dst.catalogLibraryName = Pick(src.catalogLibraryName, dst.catalogLibraryName);
            dst.engineName = Pick(src.engineName, !string.IsNullOrWhiteSpace(src.appName) ? src.appName.Trim() + " Engine" : dst.engineName);
            dst.deliveryMethodName = Pick(src.deliveryMethodName, !string.IsNullOrWhiteSpace(src.appName) ? src.appName.Trim() + " Delivery Engine" : dst.deliveryMethodName);
            dst.sidebarFooterPrefix = Pick(src.sidebarFooterPrefix, dst.sidebarFooterPrefix);

            dst.exeName = Pick(src.exeName, dst.exeName);
            dst.setupExeName = Pick(src.setupExeName, !string.IsNullOrWhiteSpace(src.exeName) ? src.exeName.Trim() + "-Setup" : dst.setupExeName);
            dst.installFolderName = Pick(src.installFolderName, dst.installFolderName);
            dst.tempDownloadFolderName = Pick(src.tempDownloadFolderName, dst.tempDownloadFolderName);
            dst.registryKeyName = Pick(src.registryKeyName, dst.registryKeyName);
            dst.shortcutName = Pick(src.shortcutName, dst.appName);
            dst.shortcutDescription = Pick(src.shortcutDescription, dst.shortcutDescription);
            dst.mutexName = Pick(src.mutexName, dst.mutexName);
            dst.setupMutexName = Pick(src.setupMutexName, dst.setupMutexName);

            if (src.legacyProcessNames != null) dst.legacyProcessNames = src.legacyProcessNames;
            if (src.legacyUninstallKeys != null) dst.legacyUninstallKeys = src.legacyUninstallKeys;

            dst.setupWindowTitle = Pick(src.setupWindowTitle, dst.setupWindowTitle);
            dst.setupHeaderTitle = Pick(src.setupHeaderTitle, dst.setupHeaderTitle);
            dst.setupHeaderSubtitle = Pick(src.setupHeaderSubtitle, dst.setupHeaderSubtitle);
            dst.setupBadgeText = Pick(src.setupBadgeText, dst.setupBadgeText);
            dst.setupWelcomeTitle = Pick(src.setupWelcomeTitle, dst.setupWelcomeTitle);
            dst.setupWelcomeDescription = Pick(src.setupWelcomeDescription, dst.setupWelcomeDescription);
            dst.setupInfoUrl = Pick(src.setupInfoUrl, dst.setupInfoUrl);

            if (src.theme != null)
            {
                BrandThemeConfig st = src.theme;
                BrandThemeConfig dt = dst.theme;
                dt.defaultTheme = Pick(st.defaultTheme, dt.defaultTheme);
                dt.primaryColor = Pick(st.primaryColor, dt.primaryColor);
                dt.primaryHoverColor = Pick(st.primaryHoverColor, dt.primaryHoverColor);
                dt.accentVividColor = Pick(st.accentVividColor, dt.accentVividColor);
                dt.sidebarBgLight = Pick(st.sidebarBgLight, dt.sidebarBgLight);
                dt.sidebarBgDark = Pick(st.sidebarBgDark, dt.sidebarBgDark);
                dt.appBgLight = Pick(st.appBgLight, dt.appBgLight);
                dt.appBgDark = Pick(st.appBgDark, dt.appBgDark);
                dt.cardBgLight = Pick(st.cardBgLight, dt.cardBgLight);
                dt.cardBgDark = Pick(st.cardBgDark, dt.cardBgDark);
                dt.borderLight = Pick(st.borderLight, dt.borderLight);
                dt.borderDark = Pick(st.borderDark, dt.borderDark);
                dt.heroGradientLight1 = Pick(st.heroGradientLight1, dt.heroGradientLight1);
                dt.heroGradientLight2 = Pick(st.heroGradientLight2, dt.heroGradientLight2);
                dt.heroGradientLight3 = Pick(st.heroGradientLight3, dt.heroGradientLight3);
                dt.heroGradientLight4 = Pick(st.heroGradientLight4, dt.heroGradientLight4);
                dt.heroBorderLight = Pick(st.heroBorderLight, dt.heroBorderLight);
                dt.heroGradientDark1 = Pick(st.heroGradientDark1, dt.heroGradientDark1);
                dt.heroGradientDark2 = Pick(st.heroGradientDark2, dt.heroGradientDark2);
                dt.heroBorderDark = Pick(st.heroBorderDark, dt.heroBorderDark);
                if (st.buttonCornerRadius > 0) dt.buttonCornerRadius = st.buttonCornerRadius;
                if (st.cardCornerRadius > 0) dt.cardCornerRadius = st.cardCornerRadius;
                dt.fontFamily = Pick(st.fontFamily, dt.fontFamily);
                dt.setupHeaderBg = Pick(st.setupHeaderBg, dt.setupHeaderBg);
                dt.setupBodyBg = Pick(st.setupBodyBg, dt.setupBodyBg);
                dt.setupCardBg = Pick(st.setupCardBg, dt.setupCardBg);
                dt.setupFooterBg = Pick(st.setupFooterBg, dt.setupFooterBg);
                dt.setupAccentColor = Pick(st.setupAccentColor, dt.setupAccentColor);
                dt.setupBadgeColor = Pick(st.setupBadgeColor, dt.setupBadgeColor);
                dt.setupBadgeBg = Pick(st.setupBadgeBg, dt.setupBadgeBg);
                if (st.showHeroMascot.HasValue) dt.showHeroMascot = st.showHeroMascot.Value;
                if (st.showWizardSteps.HasValue) dt.showWizardSteps = st.showWizardSteps.Value;
                if (st.showSidebarFooterCompany.HasValue) dt.showSidebarFooterCompany = st.showSidebarFooterCompany.Value;
            }

            if (src.assets != null)
            {
                BrandAssetsConfig sa = src.assets;
                BrandAssetsConfig da = dst.assets;
                da.appIcon = Pick(sa.appIcon, da.appIcon);
                da.brandLogo = Pick(sa.brandLogo, da.brandLogo);
                da.heroMascot = Pick(sa.heroMascot, da.heroMascot);
                da.heroCatalog = Pick(sa.heroCatalog, da.heroCatalog);
                da.packRecommended = Pick(sa.packRecommended, da.packRecommended);
                da.packDev = Pick(sa.packDev, da.packDev);
                da.packOffice = Pick(sa.packOffice, da.packOffice);
                da.packDesign = Pick(sa.packDesign, da.packDesign);
                da.packMinimal = Pick(sa.packMinimal, da.packMinimal);
            }
        }

        private static string _cachedVersion = null;

        public static string GetAppVersion()
        {
            if (_cachedVersion != null) return _cachedVersion;
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                object[] attrs = asm.GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false);
                if (attrs != null && attrs.Length > 0)
                {
                    AssemblyInformationalVersionAttribute info = attrs[0] as AssemblyInformationalVersionAttribute;
                    if (info != null && !string.IsNullOrWhiteSpace(info.InformationalVersion))
                    {
                        _cachedVersion = info.InformationalVersion.Trim();
                        return _cachedVersion;
                    }
                }
                Version v = asm.GetName().Version;
                if (v != null)
                {
                    _cachedVersion = string.Format("{0}.{1}.{2}", v.Major, v.Minor, v.Build);
                    return _cachedVersion;
                }
            }
            catch { }
            _cachedVersion = "2.7.4";
            return _cachedVersion;
        }

        public static BrandThemeConfig Theme
        {
            get
            {
                BrandConfigModel c = Current;
                if (c.theme == null) c.theme = new BrandThemeConfig();
                return c.theme;
            }
        }

        public static BrandAssetsConfig Assets
        {
            get
            {
                BrandConfigModel c = Current;
                if (c.assets == null) c.assets = new BrandAssetsConfig();
                return c.assets;
            }
        }

        public static string PrimaryHex { get { return Pick(Theme.primaryColor, "#0066FF"); } }
        public static string PrimaryHoverHex { get { return Pick(Theme.primaryHoverColor, "#0052CC"); } }
        public static string AccentVividHex { get { return Pick(Theme.accentVividColor, "#38BDF8"); } }
        public static string SetupAccentHex { get { return Pick(Theme.setupAccentColor, "#0078D4"); } }

        public static string AppBgHex(bool isLight)
        {
            return isLight ? Pick(Theme.appBgLight, "#F8FAFC") : Pick(Theme.appBgDark, "#0F172A");
        }

        public static string SidebarBgHex(bool isLight)
        {
            return isLight ? Pick(Theme.sidebarBgLight, "#FFFFFF") : Pick(Theme.sidebarBgDark, "#1E293B");
        }

        public static string CardBgHex(bool isLight)
        {
            return isLight ? Pick(Theme.cardBgLight, "#FFFFFF") : Pick(Theme.cardBgDark, "#1E293B");
        }

        public static string BorderHex(bool isLight)
        {
            return isLight ? Pick(Theme.borderLight, "#E2E8F0") : Pick(Theme.borderDark, "#334155");
        }

        public static string SubtleTintHex(bool isLight)
        {
            string p = PrimaryHex;
            if (string.Equals(p, "#0066FF", StringComparison.OrdinalIgnoreCase))
            {
                return isLight ? "#EFF6FF" : "#1C2E42";
            }
            return BlendHex(p, isLight ? "#FFFFFF" : "#0F172A", isLight ? 0.90 : 0.78);
        }

        public static string NavActiveBgHex(bool isLight)
        {
            string p = PrimaryHex;
            if (string.Equals(p, "#0066FF", StringComparison.OrdinalIgnoreCase))
            {
                return isLight ? "#EDF5FF" : "#1E3A8A";
            }
            return BlendHex(p, isLight ? "#FFFFFF" : "#0F172A", isLight ? 0.88 : 0.65);
        }

        public static string BlendHex(string fgHex, string bgHex, double bgWeight)
        {
            try
            {
                int fr, fg, fb, br, bg, bb;
                ParseHexRgb(fgHex, out fr, out fg, out fb);
                ParseHexRgb(bgHex, out br, out bg, out bb);
                double fw = 1.0 - bgWeight;
                int r = Math.Max(0, Math.Min(255, (int)Math.Round(fr * fw + br * bgWeight)));
                int g = Math.Max(0, Math.Min(255, (int)Math.Round(fg * fw + bg * bgWeight)));
                int b = Math.Max(0, Math.Min(255, (int)Math.Round(fb * fw + bb * bgWeight)));
                return string.Format("#{0:X2}{1:X2}{2:X2}", r, g, b);
            }
            catch
            {
                return bgHex;
            }
        }

        private static void ParseHexRgb(string hex, out int r, out int g, out int b)
        {
            string s = (hex ?? "#0066FF").Trim().TrimStart('#');
            if (s.Length == 8) s = s.Substring(2);
            r = Convert.ToInt32(s.Substring(0, 2), 16);
            g = Convert.ToInt32(s.Substring(2, 2), 16);
            b = Convert.ToInt32(s.Substring(4, 2), 16);
        }

        public static string GetUserAgentString(string suffix = null)
        {
            string safeId = string.IsNullOrEmpty(Current.brandId) ? Current.exeName : Current.appName;
            if (string.IsNullOrEmpty(safeId)) safeId = "FleetForge";
            safeId = safeId.Replace(" ", "");
            if (!string.IsNullOrEmpty(suffix)) safeId = safeId + "-" + suffix;
            return safeId + "/" + GetAppVersion();
        }
    }
}
