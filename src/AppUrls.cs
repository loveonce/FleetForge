using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Reflection;
using System.Web.Script.Serialization;

namespace FleetForge
{
    public class AppUrlsModel
    {
        public string cloudSyncUrl { get; set; }
        public string updateCheckUrl { get; set; }
        public string updateDownloadUrl { get; set; }
        public string recommendedAppsUrl { get; set; }
        public string customAppsUrl { get; set; }
        public string companyWebsiteUrl { get; set; }
        public string githubLatestReleaseApiUrl { get; set; }
        public List<string> updateFallbackUrls { get; set; }
    }

    public static class AppUrls
    {
        // ========================================================================
        // FLEETFORGE CLOUD SYNC & VERSION UPDATE LINKS CONFIGURATION
        // ========================================================================
        // You can change the URLs directly in this file OR in 'app_urls.json' /
        // 'config/app_urls.json' before building the setup.

        // 1. Cloud Synchronization URL (High-speed CDN mirrored JSON catalog link)
        public static string CloudSyncUrl = "https://cdn.jsdelivr.net/gh/loveonce/FleetForge@main/data/apps.json";

        // 2. Version Check URL (Direct raw GitHub origin URL - avoids CDN caching lags)
        public static string UpdateCheckUrl = "https://raw.githubusercontent.com/loveonce/FleetForge/main/data/version.json";

        // 3. Setup Installer Download URL (Executable downloaded when updating)
        public static string UpdateDownloadUrl = "https://raw.githubusercontent.com/loveonce/FleetForge/main/build/FleetForge-Setup.exe";

        // 4. Recommended & Affiliate Partner Software Database URL (Live Governed)
        public static string RecommendedAppsUrl = "https://cdn.jsdelivr.net/gh/loveonce/FleetForge@main/data/recommended_apps.json";

        // 4b. Custom & Affiliate Apps Database URL (Dynamic Remote Override)
        public static string CustomAppsUrl = "https://cdn.jsdelivr.net/gh/loveonce/FleetForge@main/data/custom_apps.json";

        // 5. Company Official Website
        public static string CompanyWebsiteUrl = "https://www.google.com";

        // 6. Optional GitHub Releases API endpoint and fallback check URLs
        public static string GitHubLatestReleaseApiUrl = "https://api.github.com/repos/loveonce/FleetForge/releases/latest";
        public static List<string> UpdateFallbackUrls = new List<string>()
        {
            "https://raw.githubusercontent.com/loveonce/FleetForge/main/data/version.json",
            "https://cdn.jsdelivr.net/gh/loveonce/FleetForge@main/data/version.json",
            "https://raw.githack.com/loveonce/FleetForge/main/data/version.json",
            "https://cdn.statically.io/gh/loveonce/FleetForge/main/data/version.json"
        };

        // ========================================================================
        // LOADER: Automatically loads and merges from app_urls.json if available
        // ========================================================================
        public static void Initialize(string baseDir = null)
        {
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)12288 | (SecurityProtocolType)768 | SecurityProtocolType.Tls;
            }
            catch
            {
                try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls; } catch { }
            }

            string json = null;

            // 1. Check local file paths first (for developer overrides & portable mode)
            try
            {
                if (!string.IsNullOrEmpty(baseDir))
                {
                    string pRoot = Path.Combine(baseDir, "app_urls.json");
                    string pConfig = Path.Combine(baseDir, "config", "app_urls.json");
                    string pData = Path.Combine(baseDir, "data", "app_urls.json");

                    if (File.Exists(pRoot)) json = File.ReadAllText(pRoot, System.Text.Encoding.UTF8);
                    else if (File.Exists(pConfig)) json = File.ReadAllText(pConfig, System.Text.Encoding.UTF8);
                    else if (File.Exists(pData)) json = File.ReadAllText(pData, System.Text.Encoding.UTF8);
                }
            }
            catch { }

            // 2. If not found on disk, read embedded assembly resource
            if (string.IsNullOrEmpty(json))
            {
                try
                {
                    Assembly asm = Assembly.GetExecutingAssembly();
                    string[] resNames = asm.GetManifestResourceNames();
                    foreach (string name in resNames)
                    {
                        if (name.EndsWith("app_urls.json", StringComparison.OrdinalIgnoreCase))
                        {
                            using (Stream s = asm.GetManifestResourceStream(name))
                            {
                                if (s != null)
                                {
                                    using (StreamReader r = new StreamReader(s, System.Text.Encoding.UTF8))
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

            // 3. Parse JSON and apply overrides
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    AppUrlsModel model = ser.Deserialize<AppUrlsModel>(json);
                    if (model != null)
                    {
                        bool hasCustomUpdateUrl = !string.IsNullOrEmpty(model.updateCheckUrl);
                        if (!string.IsNullOrEmpty(model.cloudSyncUrl)) CloudSyncUrl = model.cloudSyncUrl.Trim();
                        if (hasCustomUpdateUrl) UpdateCheckUrl = model.updateCheckUrl.Trim();
                        if (!string.IsNullOrEmpty(model.updateDownloadUrl)) UpdateDownloadUrl = model.updateDownloadUrl.Trim();
                        if (!string.IsNullOrEmpty(model.recommendedAppsUrl)) RecommendedAppsUrl = model.recommendedAppsUrl.Trim();
                        if (!string.IsNullOrEmpty(model.customAppsUrl)) CustomAppsUrl = model.customAppsUrl.Trim();
                        if (!string.IsNullOrEmpty(model.companyWebsiteUrl)) CompanyWebsiteUrl = model.companyWebsiteUrl.Trim();

                        if (model.githubLatestReleaseApiUrl != null)
                        {
                            GitHubLatestReleaseApiUrl = model.githubLatestReleaseApiUrl.Trim();
                        }
                        else if (hasCustomUpdateUrl && UpdateCheckUrl.IndexOf("loveonce/FleetForge", StringComparison.OrdinalIgnoreCase) < 0)
                        {
                            // Prevent custom rebrands from accidentally hitting FleetForge's GitHub releases
                            GitHubLatestReleaseApiUrl = "";
                        }

                        if (model.updateFallbackUrls != null)
                        {
                            UpdateFallbackUrls = new List<string>();
                            foreach (string u in model.updateFallbackUrls)
                            {
                                if (!string.IsNullOrWhiteSpace(u)) UpdateFallbackUrls.Add(u.Trim());
                            }
                        }
                        else if (hasCustomUpdateUrl && UpdateCheckUrl.IndexOf("loveonce/FleetForge", StringComparison.OrdinalIgnoreCase) < 0)
                        {
                            UpdateFallbackUrls = new List<string>() { UpdateCheckUrl };
                        }
                    }
                }
                catch { }
            }
        }
    }
}

