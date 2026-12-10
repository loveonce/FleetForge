using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WinForms = System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Rebrand Studio")]
[assembly: AssemblyDescription("White-Label Rebrand & Multi-Brand Build Manager")]
[assembly: AssemblyProduct("Rebrand Studio")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace FleetForge
{
    public class BrandVersionModel
    {
        public string version { get; set; }
        public int versionCode { get; set; }
        public string buildDate { get; set; }
        public string title { get; set; }
        public string company { get; set; }
        public string website { get; set; }
        public List<string> changelog { get; set; }
        public string downloadUrl { get; set; }

        public BrandVersionModel()
        {
            version = "1.0.0";
            versionCode = 100;
            buildDate = DateTime.Now.ToString("yyyy-MM-dd");
            title = "App v1.0.0";
            company = "My Company";
            website = "https://example.com";
            changelog = new List<string>() { "Initial branded release" };
            downloadUrl = "";
        }
    }

    public class RebrandStudioApp
    {
        [STAThread]
        public static void Main(string[] args)
        {
            try
            {
                Application app = new Application();
                RebrandStudioWindow win = new RebrandStudioWindow();
                app.Run(win);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Rebrand Studio failed to start:\n\n" + ex.Message, "Rebrand Studio Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    public class RebrandStudioWindow : Window
    {
        private string rootDir;
        private string rebrandsDir;
        private string activeBrandFile;
        private string currentBrandFolder;
        private string activeBrandName = "fleetforge";
        private bool isLoadingUi = false;
        private bool isBuilding = false;
        private JavaScriptSerializer jsonSerializer;

        private BrandConfigModel currentBrand;
        private AppUrlsModel currentUrls;
        private BrandVersionModel currentVersion;

        // Top Bar Controls
        private ComboBox cmbBrands;
        private TextBlock txtActiveBadge;
        private Button btnSetActive;
        private Button btnNewBrand;
        private Button btnOpenFolder;
        private Button btnDeleteBrand;

        // Tab Buttons & Views
        private Button tabBtnIdentity;
        private Button tabBtnTheme;
        private Button tabBtnAssets;
        private Button tabBtnUrls;
        private Button tabBtnBuild;
        private ScrollViewer viewIdentity;
        private ScrollViewer viewTheme;
        private ScrollViewer viewAssets;
        private ScrollViewer viewUrls;
        private Grid viewBuild;

        // Bottom Action Bar
        private TextBlock txtBottomStatus;
        private Button btnSaveOnly;
        private Button btnSaveAndBuild;

        // Identity Fields
        private TextBox txtBrandId;
        private TextBox txtAppName;
        private TextBox txtPart1;
        private TextBox txtPart2;
        private TextBlock txtSplitPreview1;
        private TextBlock txtSplitPreview2;
        private TextBox txtTagline;
        private TextBox txtShortTagline;
        private TextBox txtEditionLabel;
        private TextBox txtAboutEditionSuffix;
        private TextBox txtWelcomeDesc;
        private TextBox txtSplashFooter;

        private TextBox txtCompanyName;
        private TextBox txtCompanyUpper;
        private TextBox txtSidebarFooterPrefix;
        private TextBox txtCopyright;
        private TextBox txtTrademark;
        private TextBox txtLicenseLabel;
        private TextBox txtUpdateChannel;
        private TextBox txtCatalogLib;
        private TextBox txtEngineName;
        private TextBox txtDeliveryMethod;

        private TextBox txtExeName;
        private TextBox txtSetupExeName;
        private TextBox txtInstallFolder;
        private TextBox txtTempFolder;
        private TextBox txtRegistryKey;
        private TextBox txtShortcutName;
        private TextBox txtShortcutDesc;
        private TextBox txtMutexName;
        private TextBox txtSetupMutexName;

        private TextBox txtSetupWindowTitle;
        private TextBox txtSetupHeaderTitle;
        private TextBox txtSetupHeaderSubtitle;
        private TextBox txtSetupBadgeText;
        private TextBox txtSetupWelcomeTitle;
        private TextBox txtSetupWelcomeDesc;
        private TextBox txtSetupInfoUrl;

        // Theme Fields
        private ComboBox cmbDefaultTheme;
        private TextBox txtBtnCornerRadius;
        private TextBox txtCardCornerRadius;
        private TextBox txtFontFamily;
        private CheckBox chkShowHeroMascot;
        private CheckBox chkShowWizardSteps;
        private CheckBox chkShowFooterCompany;
        private Dictionary<string, TextBox> colorInputs = new Dictionary<string, TextBox>();
        private Dictionary<string, Border> colorSwatches = new Dictionary<string, Border>();

        // Asset Fields
        private Dictionary<string, TextBox> assetInputs = new Dictionary<string, TextBox>();
        private Dictionary<string, Image> assetPreviews = new Dictionary<string, Image>();

        // URLs & Version Fields
        private TextBox txtVerString;
        private TextBox txtVerCode;
        private TextBox txtVerBuildDate;
        private TextBox txtVerTitle;
        private TextBox txtVerCompany;
        private TextBox txtVerWebsite;
        private TextBox txtVerDownloadUrl;
        private TextBox txtVerChangelog;

        private TextBox txtUrlCloudSync;
        private TextBox txtUrlUpdateCheck;
        private TextBox txtUrlUpdateDownload;
        private TextBox txtUrlRecommended;
        private TextBox txtUrlCustomApps;
        private TextBox txtUrlCompanyWeb;
        private TextBox txtUrlGitHubApi;
        private TextBox txtUrlFallbacks;

        // Build Console Controls
        private TextBlock txtBuildSummary;
        private TextBlock txtBuildStatusPill;
        private Border badgeBuildStatus;
        private Button btnBuildAll;
        private Button btnBuildExeOnly;
        private Button btnBuildInstallerOnly;
        private Button btnOpenDistFolder;
        private TextBox txtBuildLog;

        // New Brand Modal
        private Grid modalNewBrand;
        private Border newBrandCard;
        private TextBox txtNewBrandAppName;
        private TextBox txtNewBrandId;
        private TextBox txtNewBrandCompany;
        private ComboBox cmbNewBrandSource;

        // Responsive Layout Containers
        private Border topBar;
        private Grid topGrid;
        private WrapPanel topLeftWrap;
        private StackPanel titleStack;
        private WrapPanel topBtns;
        private Grid bodyGrid;
        private Border navPane;
        private ScrollViewer navScroll;
        private WrapPanel navWrap;
        private Border tipBox;
        private Grid contentHost;
        private Border bottomBar;
        private Grid botGrid;
        private WrapPanel botBtns;
        private Grid identityBannerGrid;
        private Button btnAutoGenIds;
        private Grid buildHeaderGrid;
        private readonly List<Grid> responsiveTwoColGrids = new List<Grid>();
        private readonly Dictionary<UIElement, int[]> twoColOrigMeta = new Dictionary<UIElement, int[]>();
        private readonly List<Grid> responsiveAssetGrids = new List<Grid>();

        public RebrandStudioWindow()
        {
            jsonSerializer = new JavaScriptSerializer();
            jsonSerializer.MaxJsonLength = int.MaxValue;

            ResolveRepositoryRoot();
            BuildWindowUi();
            LoadBrandList(null);
            SwitchTab("identity");
        }

        private void ResolveRepositoryRoot()
        {
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates = new string[]
            {
                exeDir,
                Path.GetFullPath(Path.Combine(exeDir, "..")),
                Path.GetFullPath(Path.Combine(exeDir, "..", "..")),
                Path.GetFullPath(Path.Combine(exeDir, "..", "..", "..")),
                Environment.CurrentDirectory
            };

            foreach (string c in candidates)
            {
                if (Directory.Exists(Path.Combine(c, "rebrands")) &&
                    (File.Exists(Path.Combine(c, "RebrandStudio", "scripts", "Build-Brand.ps1")) ||
                     File.Exists(Path.Combine(c, "scripts", "Build-Brand.ps1"))))
                {
                    rootDir = c;
                    break;
                }
            }

            if (string.IsNullOrEmpty(rootDir))
            {
                rootDir = exeDir;
            }

            rebrandsDir = Path.Combine(rootDir, "rebrands");
            activeBrandFile = Path.Combine(rebrandsDir, "active_brand.txt");
            if (!Directory.Exists(rebrandsDir))
            {
                Directory.CreateDirectory(rebrandsDir);
            }
        }

        private static SolidColorBrush HexBrush(string hex)
        {
            try
            {
                return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            }
            catch
            {
                return new SolidColorBrush(Color.FromRgb(100, 116, 139));
            }
        }

        private static string SlugifyBrandId(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "mybrand";
            string s = Regex.Replace(name.Trim().ToLowerInvariant(), @"[^a-z0-9]+", "");
            return string.IsNullOrEmpty(s) ? "mybrand" : s;
        }

        private static string CleanPascalName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "MyBrand";
            string s = Regex.Replace(name.Trim(), @"[^A-Za-z0-9]+", "");
            return string.IsNullOrEmpty(s) ? "MyBrand" : s;
        }

        private static void SplitNameParts(string appName, out string p1, out string p2)
        {
            string trimmed = (appName ?? "MyBrand").Trim();
            if (trimmed.Contains(" "))
            {
                int idx = trimmed.IndexOf(' ');
                p1 = trimmed.Substring(0, idx).ToUpperInvariant();
                p2 = trimmed.Substring(idx + 1).Replace(" ", "").ToUpperInvariant();
                return;
            }

            MatchCollection words = Regex.Matches(trimmed, @"[A-Z][a-z0-9]*|[a-z0-9]+|[A-Z]+");
            if (words.Count >= 2)
            {
                StringBuilder left = new StringBuilder();
                for (int i = 0; i < words.Count - 1; i++) left.Append(words[i].Value);
                p1 = left.ToString().ToUpperInvariant();
                p2 = words[words.Count - 1].Value.ToUpperInvariant();
            }
            else if (trimmed.Length >= 6)
            {
                int mid = trimmed.Length / 2;
                p1 = trimmed.Substring(0, mid).ToUpperInvariant();
                p2 = trimmed.Substring(mid).ToUpperInvariant();
            }
            else
            {
                p1 = trimmed.ToUpperInvariant();
                p2 = "";
            }
        }

        private void BuildWindowUi()
        {
            this.Title = "Rebrand Studio — White-Label App & Installer Manager";
            Rect wa = SystemParameters.WorkArea;
            double safeMinW = Math.Min(540, Math.Max(380, wa.Width - 24));
            double safeMinH = Math.Min(460, Math.Max(340, wa.Height - 24));
            this.MinWidth = safeMinW;
            this.MinHeight = safeMinH;
            this.Width = Math.Min(1180, Math.Max(safeMinW, Math.Round(wa.Width * 0.86)));
            this.Height = Math.Min(780, Math.Max(safeMinH, Math.Round(wa.Height * 0.88)));
            this.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            this.Background = HexBrush("#0F172A");
            this.Foreground = HexBrush("#F8FAFC");
            this.FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI Variable, Segoe UI, sans-serif");
            this.UseLayoutRounding = true;
            this.SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);

            Grid outerGrid = new Grid() { Background = HexBrush("#0F172A") };

            Grid mainLayout = new Grid();
            mainLayout.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto }); // Top bar
            mainLayout.RowDefinitions.Add(new RowDefinition() { Height = new GridLength(1, GridUnitType.Star) }); // Content
            mainLayout.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto }); // Bottom action bar

            // TOP HEADER BAR
            topBar = new Border()
            {
                Background = HexBrush("#1E293B"),
                BorderBrush = HexBrush("#334155"),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(18, 12, 18, 12)
            };
            topGrid = new Grid();
            topGrid.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            topGrid.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1, GridUnitType.Star) });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });

            topLeftWrap = new WrapPanel() { VerticalAlignment = VerticalAlignment.Center };

            titleStack = new StackPanel() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 2, 18, 2) };
            TextBlock lblTitle = new TextBlock()
            {
                Text = "Rebrand Studio",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = HexBrush("#FFFFFF")
            };
            TextBlock lblSub = new TextBlock()
            {
                Text = "Edit brand config, theme, assets, URLs & build EXE",
                FontSize = 11,
                Foreground = HexBrush("#94A3B8"),
                TextWrapping = TextWrapping.Wrap
            };
            titleStack.Children.Add(lblTitle);
            titleStack.Children.Add(lblSub);
            topLeftWrap.Children.Add(titleStack);

            WrapPanel brandPickPanel = new WrapPanel() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 2, 0, 2) };
            brandPickPanel.Children.Add(new TextBlock()
            {
                Text = "Brand Folder:",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = HexBrush("#CBD5E1"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 2, 8, 2)
            });

            cmbBrands = new ComboBox()
            {
                Width = 210,
                MinWidth = 140,
                Height = 32,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                VerticalContentAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 2, 0, 2)
            };
            cmbBrands.SelectionChanged += delegate
            {
                if (isLoadingUi) return;
                string sel = cmbBrands.SelectedItem as string;
                if (!string.IsNullOrEmpty(sel))
                {
                    LoadBrand(sel);
                }
            };
            brandPickPanel.Children.Add(cmbBrands);

            Border activePill = new Border()
            {
                Background = HexBrush("#064E3B"),
                BorderBrush = HexBrush("#059669"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10, 4, 10, 4),
                Margin = new Thickness(10, 2, 0, 2),
                VerticalAlignment = VerticalAlignment.Center
            };
            txtActiveBadge = new TextBlock()
            {
                Text = "ACTIVE BRAND",
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = HexBrush("#34D399")
            };
            activePill.Child = txtActiveBadge;
            brandPickPanel.Children.Add(activePill);

            topLeftWrap.Children.Add(brandPickPanel);
            Grid.SetRow(topLeftWrap, 0);
            Grid.SetColumn(topLeftWrap, 0);
            topGrid.Children.Add(topLeftWrap);

            topBtns = new WrapPanel() { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
            btnNewBrand = MakeButton("+ New Brand", "#0066FF", "#FFFFFF", false);
            btnNewBrand.Margin = new Thickness(0, 2, 8, 2);
            btnNewBrand.Click += delegate { OpenNewBrandModal(); };

            btnSetActive = MakeButton("Set Active", "#334155", "#F8FAFC", true);
            btnSetActive.Margin = new Thickness(0, 2, 8, 2);
            btnSetActive.Click += delegate { SetCurrentAsActiveBrand(); };

            btnOpenFolder = MakeButton("Open Folder", "#334155", "#F8FAFC", true);
            btnOpenFolder.Margin = new Thickness(0, 2, 8, 2);
            btnOpenFolder.Click += delegate { OpenSelectedBrandFolder(); };

            btnDeleteBrand = MakeButton("Delete", "#7F1D1D", "#FECACA", true);
            btnDeleteBrand.BorderBrush = HexBrush("#DC2626");
            btnDeleteBrand.Margin = new Thickness(0, 2, 0, 2);
            btnDeleteBrand.Click += delegate { DeleteSelectedBrand(); };

            topBtns.Children.Add(btnNewBrand);
            topBtns.Children.Add(btnSetActive);
            topBtns.Children.Add(btnOpenFolder);
            topBtns.Children.Add(btnDeleteBrand);
            Grid.SetRow(topBtns, 0);
            Grid.SetColumn(topBtns, 1);
            topGrid.Children.Add(topBtns);

            topBar.Child = topGrid;
            Grid.SetRow(topBar, 0);
            mainLayout.Children.Add(topBar);

            // BODY (Adaptive Left Sidebar / Compact Top Tabs + Content)
            bodyGrid = new Grid();
            bodyGrid.RowDefinitions.Add(new RowDefinition() { Height = new GridLength(1, GridUnitType.Star) });
            bodyGrid.RowDefinitions.Add(new RowDefinition() { Height = new GridLength(0) });
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(210) });
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1, GridUnitType.Star) });

            navPane = new Border()
            {
                Background = HexBrush("#141B2D"),
                BorderBrush = HexBrush("#334155"),
                BorderThickness = new Thickness(0, 0, 1, 0),
                Padding = new Thickness(12, 16, 12, 16)
            };
            navScroll = new ScrollViewer()
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
            StackPanel navStack = new StackPanel();
            navWrap = new WrapPanel() { Orientation = Orientation.Vertical };
            tabBtnIdentity = MakeNavTab("Identity & Paths", "identity");
            tabBtnTheme    = MakeNavTab("Theme & Colors", "theme");
            tabBtnAssets   = MakeNavTab("Icons & Images", "assets");
            tabBtnUrls     = MakeNavTab("URLs & Version", "urls");
            tabBtnBuild    = MakeNavTab("Build & Generate", "build");
            navWrap.Children.Add(tabBtnIdentity);
            navWrap.Children.Add(tabBtnTheme);
            navWrap.Children.Add(tabBtnAssets);
            navWrap.Children.Add(tabBtnUrls);
            navWrap.Children.Add(tabBtnBuild);
            navStack.Children.Add(navWrap);

            tipBox = new Border()
            {
                Background = HexBrush("#1E293B"),
                BorderBrush = HexBrush("#334155"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 20, 0, 0)
            };
            TextBlock tipTxt = new TextBlock()
            {
                Text = "Workflow:\n1. Select or + New Brand\n2. Click Auto-Generate IDs\n3. Set Colors, Icons & URLs\n4. Click Save & Build!",
                FontSize = 11,
                Foreground = HexBrush("#94A3B8"),
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 17
            };
            tipBox.Child = tipTxt;
            navStack.Children.Add(tipBox);

            navScroll.Content = navStack;
            navPane.Child = navScroll;
            Grid.SetRow(navPane, 0);
            Grid.SetColumn(navPane, 0);
            bodyGrid.Children.Add(navPane);

            // Content Area Container
            contentHost = new Grid() { Margin = new Thickness(18, 16, 18, 16) };
            viewIdentity = BuildIdentityView();
            viewTheme    = BuildThemeView();
            viewAssets   = BuildAssetsView();
            viewUrls     = BuildUrlsView();
            viewBuild    = BuildConsoleView();

            contentHost.Children.Add(viewIdentity);
            contentHost.Children.Add(viewTheme);
            contentHost.Children.Add(viewAssets);
            contentHost.Children.Add(viewUrls);
            contentHost.Children.Add(viewBuild);
            Grid.SetRow(contentHost, 0);
            Grid.SetColumn(contentHost, 1);
            bodyGrid.Children.Add(contentHost);

            Grid.SetRow(bodyGrid, 1);
            mainLayout.Children.Add(bodyGrid);

            // BOTTOM BAR
            bottomBar = new Border()
            {
                Background = HexBrush("#1E293B"),
                BorderBrush = HexBrush("#334155"),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(18, 10, 18, 10)
            };
            botGrid = new Grid();
            botGrid.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            botGrid.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            botGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1, GridUnitType.Star) });
            botGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });

            txtBottomStatus = new TextBlock()
            {
                Text = "Ready.",
                FontSize = 12,
                Foreground = HexBrush("#94A3B8"),
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.Wrap
            };
            Grid.SetRow(txtBottomStatus, 0);
            Grid.SetColumn(txtBottomStatus, 0);
            botGrid.Children.Add(txtBottomStatus);

            botBtns = new WrapPanel() { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
            btnSaveOnly = MakeButton("Save All Changes", "#334155", "#FFFFFF", true);
            btnSaveOnly.Padding = new Thickness(16, 8, 16, 8);
            btnSaveOnly.Margin = new Thickness(0, 2, 10, 2);
            btnSaveOnly.Click += delegate
            {
                if (SaveCurrentBrand())
                {
                    SetStatus("Saved brand.json, app_urls.json & version.json for '" + currentBrandFolder + "'!", "#34D399");
                }
            };

            btnSaveAndBuild = MakeButton("Save & Generate Build (App + Setup)", "#059669", "#FFFFFF", false);
            btnSaveAndBuild.Padding = new Thickness(20, 8, 20, 8);
            btnSaveAndBuild.Margin = new Thickness(0, 2, 0, 2);
            btnSaveAndBuild.Click += delegate
            {
                if (SaveCurrentBrand())
                {
                    SwitchTab("build");
                    StartBrandBuild("All");
                }
            };

            botBtns.Children.Add(btnSaveOnly);
            botBtns.Children.Add(btnSaveAndBuild);
            Grid.SetRow(botBtns, 0);
            Grid.SetColumn(botBtns, 1);
            botGrid.Children.Add(botBtns);

            bottomBar.Child = botGrid;
            Grid.SetRow(bottomBar, 2);
            mainLayout.Children.Add(bottomBar);

            outerGrid.Children.Add(mainLayout);

            // NEW BRAND MODAL OVERLAY
            modalNewBrand = BuildNewBrandModal();
            outerGrid.Children.Add(modalNewBrand);

            this.Content = outerGrid;
            this.Loaded += delegate
            {
                ClampToWorkArea();
                ApplyResponsiveLayout();
            };
            this.SizeChanged += delegate
            {
                ApplyResponsiveLayout();
            };
        }

        private Button MakeButton(string text, string bgHex, string fgHex, bool hasBorder)
        {
            Button btn = new Button()
            {
                Content = text,
                Background = HexBrush(bgHex),
                Foreground = HexBrush(fgHex),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Padding = new Thickness(14, 6, 14, 6),
                Cursor = Cursors.Hand,
                BorderThickness = new Thickness(hasBorder ? 1 : 0),
                BorderBrush = HexBrush("#475569")
            };
            return btn;
        }

        private Button MakeNavTab(string title, string tag)
        {
            Button btn = new Button()
            {
                Content = title,
                Tag = tag,
                Height = 38,
                Margin = new Thickness(0, 0, 0, 6),
                Padding = new Thickness(12, 0, 12, 0),
                HorizontalContentAlignment = HorizontalAlignment.Left,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Background = Brushes.Transparent,
                Foreground = HexBrush("#CBD5E1"),
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
            btn.Click += delegate { SwitchTab(tag); };
            return btn;
        }

        private void SwitchTab(string tab)
        {
            viewIdentity.Visibility = (tab == "identity") ? Visibility.Visible : Visibility.Collapsed;
            viewTheme.Visibility    = (tab == "theme") ? Visibility.Visible : Visibility.Collapsed;
            viewAssets.Visibility   = (tab == "assets") ? Visibility.Visible : Visibility.Collapsed;
            viewUrls.Visibility     = (tab == "urls") ? Visibility.Visible : Visibility.Collapsed;
            viewBuild.Visibility    = (tab == "build") ? Visibility.Visible : Visibility.Collapsed;

            Button[] tabs = new Button[] { tabBtnIdentity, tabBtnTheme, tabBtnAssets, tabBtnUrls, tabBtnBuild };
            foreach (Button b in tabs)
            {
                bool active = string.Equals(b.Tag as string, tab, StringComparison.OrdinalIgnoreCase);
                b.Background = active ? HexBrush("#1E3A8A") : Brushes.Transparent;
                b.Foreground = active ? HexBrush("#FFFFFF") : HexBrush("#94A3B8");
            }
        }

        private Border MakeSectionCard(string heading, UIElement child)
        {
            Border b = new Border()
            {
                Background = HexBrush("#1E293B"),
                BorderBrush = HexBrush("#334155"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16),
                Margin = new Thickness(0, 0, 0, 14)
            };
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock()
            {
                Text = heading,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = HexBrush("#38BDF8"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 12)
            });
            sp.Children.Add(child);
            b.Child = sp;
            return b;
        }

        private TextBox MakeInputBox(bool multiline = false)
        {
            TextBox tb = new TextBox()
            {
                Background = HexBrush("#0F172A"),
                Foreground = HexBrush("#F8FAFC"),
                CaretBrush = HexBrush("#38BDF8"),
                BorderBrush = HexBrush("#475569"),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8, 6, 8, 6),
                FontSize = 12
            };
            if (multiline)
            {
                tb.AcceptsReturn = true;
                tb.TextWrapping = TextWrapping.Wrap;
                tb.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                tb.Height = 72;
            }
            return tb;
        }

        private void AddLabeledField(Grid g, int row, int col, string label, FrameworkElement input, string hint = null)
        {
            while (g.RowDefinitions.Count <= row) g.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            StackPanel sp = new StackPanel() { Margin = new Thickness(col == 0 ? 0 : 10, 0, col == 0 ? 10 : 0, 10) };
            sp.Children.Add(new TextBlock()
            {
                Text = label,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = HexBrush("#CBD5E1"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 4)
            });
            sp.Children.Add(input);
            if (!string.IsNullOrEmpty(hint))
            {
                sp.Children.Add(new TextBlock()
                {
                    Text = hint,
                    FontSize = 10,
                    Foreground = HexBrush("#64748B"),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 3, 0, 0)
                });
            }
            Grid.SetRow(sp, row);
            Grid.SetColumn(sp, col);
            g.Children.Add(sp);
        }

        private Grid MakeTwoColGrid()
        {
            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1, GridUnitType.Star) });
            responsiveTwoColGrids.Add(g);
            return g;
        }

        private void ClampToWorkArea()
        {
            Rect wa = SystemParameters.WorkArea;
            if (this.Width > wa.Width) this.Width = wa.Width;
            if (this.Height > wa.Height) this.Height = wa.Height;
            if (this.Left < wa.Left) this.Left = wa.Left;
            if (this.Top < wa.Top) this.Top = wa.Top;
            if (this.Left + this.Width > wa.Right) this.Left = Math.Max(wa.Left, wa.Right - this.Width);
            if (this.Top + this.Height > wa.Bottom) this.Top = Math.Max(wa.Top, wa.Bottom - this.Height);
        }

        private void ApplyResponsiveLayout()
        {
            double w = (this.ActualWidth > 0) ? this.ActualWidth : this.Width;
            double h = (this.ActualHeight > 0) ? this.ActualHeight : this.Height;
            if (w <= 0 || h <= 0) return;

            bool compact = (w < 760);
            bool medium = (w >= 760 && w < 980);
            bool narrowTop = (w < 1040);

            // Top bar responsiveness
            if (topBar != null && topGrid != null && topLeftWrap != null && topBtns != null)
            {
                topBar.Padding = compact ? new Thickness(12, 10, 12, 10) : new Thickness(18, 12, 18, 12);
                if (titleStack != null) titleStack.Margin = compact ? new Thickness(0, 2, 12, 2) : new Thickness(0, 2, 18, 2);
                if (cmbBrands != null) cmbBrands.Width = (w < 600) ? 150 : (compact ? 180 : 210);

                if (narrowTop)
                {
                    Grid.SetRow(topLeftWrap, 0);
                    Grid.SetColumn(topLeftWrap, 0);
                    Grid.SetColumnSpan(topLeftWrap, 2);
                    Grid.SetRow(topBtns, 1);
                    Grid.SetColumn(topBtns, 0);
                    Grid.SetColumnSpan(topBtns, 2);
                    topBtns.HorizontalAlignment = HorizontalAlignment.Left;
                    topBtns.Margin = new Thickness(0, 8, 0, 0);
                }
                else
                {
                    Grid.SetRow(topLeftWrap, 0);
                    Grid.SetColumn(topLeftWrap, 0);
                    Grid.SetColumnSpan(topLeftWrap, 1);
                    Grid.SetRow(topBtns, 0);
                    Grid.SetColumn(topBtns, 1);
                    Grid.SetColumnSpan(topBtns, 1);
                    topBtns.HorizontalAlignment = HorizontalAlignment.Right;
                    topBtns.Margin = new Thickness(12, 0, 0, 0);
                }
            }

            // Body & Navigation (Sidebar on wide/medium, Horizontal Top Tab Strip on compact)
            double navWidth = compact ? 0 : (medium ? 176 : 210);
            double hostMarginH = compact ? 12 : (medium ? 14 : 18);
            if (bodyGrid != null && navPane != null && navWrap != null && contentHost != null)
            {
                Button[] tabs = new Button[] { tabBtnIdentity, tabBtnTheme, tabBtnAssets, tabBtnUrls, tabBtnBuild };
                if (compact)
                {
                    bodyGrid.ColumnDefinitions[0].Width = new GridLength(1, GridUnitType.Star);
                    bodyGrid.ColumnDefinitions[1].Width = new GridLength(0);
                    bodyGrid.RowDefinitions[0].Height = GridLength.Auto;
                    bodyGrid.RowDefinitions[1].Height = new GridLength(1, GridUnitType.Star);
                    Grid.SetRow(navPane, 0);
                    Grid.SetColumn(navPane, 0);
                    Grid.SetColumnSpan(navPane, 2);
                    Grid.SetRow(contentHost, 1);
                    Grid.SetColumn(contentHost, 0);
                    Grid.SetColumnSpan(contentHost, 2);

                    navPane.BorderThickness = new Thickness(0, 0, 0, 1);
                    navPane.Padding = new Thickness(12, 8, 12, 4);
                    if (navScroll != null) navScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
                    navWrap.Orientation = Orientation.Horizontal;
                    if (tipBox != null) tipBox.Visibility = Visibility.Collapsed;
                    contentHost.Margin = new Thickness(12, 10, 12, 10);

                    foreach (Button b in tabs)
                    {
                        if (b == null) continue;
                        b.Width = Double.NaN;
                        b.Height = 32;
                        b.Margin = new Thickness(0, 0, 6, 6);
                        b.Padding = new Thickness(12, 4, 12, 4);
                        b.HorizontalContentAlignment = HorizontalAlignment.Center;
                    }
                }
                else
                {
                    bodyGrid.ColumnDefinitions[0].Width = new GridLength(navWidth);
                    bodyGrid.ColumnDefinitions[1].Width = new GridLength(1, GridUnitType.Star);
                    bodyGrid.RowDefinitions[0].Height = new GridLength(1, GridUnitType.Star);
                    bodyGrid.RowDefinitions[1].Height = new GridLength(0);
                    Grid.SetRow(navPane, 0);
                    Grid.SetColumn(navPane, 0);
                    Grid.SetColumnSpan(navPane, 1);
                    Grid.SetRow(contentHost, 0);
                    Grid.SetColumn(contentHost, 1);
                    Grid.SetColumnSpan(contentHost, 1);

                    navPane.BorderThickness = new Thickness(0, 0, 1, 0);
                    navPane.Padding = new Thickness(12, 14, 12, 14);
                    if (navScroll != null) navScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                    navWrap.Orientation = Orientation.Vertical;
                    if (tipBox != null) tipBox.Visibility = (h >= 660) ? Visibility.Visible : Visibility.Collapsed;
                    contentHost.Margin = medium ? new Thickness(14, 12, 14, 12) : new Thickness(18, 16, 18, 16);

                    foreach (Button b in tabs)
                    {
                        if (b == null) continue;
                        b.Width = Math.Max(120, navWidth - 24);
                        b.Height = 38;
                        b.Margin = new Thickness(0, 0, 0, 6);
                        b.Padding = new Thickness(12, 0, 12, 0);
                        b.HorizontalContentAlignment = HorizontalAlignment.Left;
                    }
                }
            }

            // Effective content width inside cards
            double contentW = Math.Max(300, w - navWidth - (hostMarginH * 2) - 42);
            bool singleColForms = (contentW < 600);

            // Reflow all MakeTwoColGrid forms cleanly between 2-column and 1-column
            foreach (Grid g in responsiveTwoColGrids)
            {
                if (g == null || g.ColumnDefinitions.Count < 2) continue;

                List<UIElement> items = new List<UIElement>();
                foreach (UIElement el in g.Children)
                {
                    if (!twoColOrigMeta.ContainsKey(el))
                    {
                        twoColOrigMeta[el] = new int[] { Grid.GetRow(el), Grid.GetColumn(el), Grid.GetColumnSpan(el) };
                    }
                    items.Add(el);
                }
                items.Sort(delegate(UIElement a, UIElement b)
                {
                    int[] ma = twoColOrigMeta[a];
                    int[] mb = twoColOrigMeta[b];
                    int ka = ma[0] * 2 + ma[1];
                    int kb = mb[0] * 2 + mb[1];
                    return ka.CompareTo(kb);
                });

                if (singleColForms)
                {
                    g.ColumnDefinitions[0].Width = new GridLength(1, GridUnitType.Star);
                    g.ColumnDefinitions[1].Width = new GridLength(0);
                    while (g.RowDefinitions.Count < items.Count) g.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });

                    for (int i = 0; i < items.Count; i++)
                    {
                        UIElement el = items[i];
                        Grid.SetRow(el, i);
                        Grid.SetColumn(el, 0);
                        Grid.SetColumnSpan(el, 1);
                        FrameworkElement fe = el as FrameworkElement;
                        if (fe != null) fe.Margin = new Thickness(0, 0, 0, 10);
                    }
                }
                else
                {
                    g.ColumnDefinitions[0].Width = new GridLength(1, GridUnitType.Star);
                    g.ColumnDefinitions[1].Width = new GridLength(1, GridUnitType.Star);
                    int maxOrigRow = 0;
                    foreach (UIElement el in items)
                    {
                        int[] meta = twoColOrigMeta[el];
                        if (meta[0] > maxOrigRow) maxOrigRow = meta[0];
                    }
                    while (g.RowDefinitions.Count <= maxOrigRow) g.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });

                    foreach (UIElement el in items)
                    {
                        int[] meta = twoColOrigMeta[el];
                        int r = meta[0];
                        int c = meta[1];
                        int span = Math.Max(1, meta[2]);
                        Grid.SetRow(el, r);
                        Grid.SetColumn(el, c);
                        Grid.SetColumnSpan(el, span);
                        FrameworkElement fe = el as FrameworkElement;
                        if (fe != null)
                        {
                            if (span > 1)
                                fe.Margin = new Thickness(0, 0, 0, 10);
                            else
                                fe.Margin = new Thickness(c == 0 ? 0 : 10, 0, c == 0 ? 10 : 0, 10);
                        }
                    }
                }
            }

            // Identity quick generator banner
            if (identityBannerGrid != null && btnAutoGenIds != null)
            {
                if (contentW < 600)
                {
                    Grid.SetRow(btnAutoGenIds, 1);
                    Grid.SetColumn(btnAutoGenIds, 0);
                    Grid.SetColumnSpan(btnAutoGenIds, 2);
                    btnAutoGenIds.HorizontalAlignment = HorizontalAlignment.Left;
                    btnAutoGenIds.Margin = new Thickness(0, 10, 0, 0);
                }
                else
                {
                    Grid.SetRow(btnAutoGenIds, 0);
                    Grid.SetColumn(btnAutoGenIds, 1);
                    Grid.SetColumnSpan(btnAutoGenIds, 1);
                    btnAutoGenIds.HorizontalAlignment = HorizontalAlignment.Right;
                    btnAutoGenIds.Margin = new Thickness(12, 0, 0, 0);
                }
            }

            // Build console header card
            if (buildHeaderGrid != null && badgeBuildStatus != null)
            {
                if (contentW < 520)
                {
                    Grid.SetRow(badgeBuildStatus, 1);
                    Grid.SetColumn(badgeBuildStatus, 0);
                    Grid.SetColumnSpan(badgeBuildStatus, 2);
                    badgeBuildStatus.HorizontalAlignment = HorizontalAlignment.Left;
                    badgeBuildStatus.Margin = new Thickness(0, 8, 0, 0);
                }
                else
                {
                    Grid.SetRow(badgeBuildStatus, 0);
                    Grid.SetColumn(badgeBuildStatus, 1);
                    Grid.SetColumnSpan(badgeBuildStatus, 1);
                    badgeBuildStatus.HorizontalAlignment = HorizontalAlignment.Right;
                    badgeBuildStatus.Margin = new Thickness(12, 0, 0, 0);
                }
            }

            // Asset rows: drop Browse button below input on narrow widths
            bool stackAssets = (contentW < 520);
            foreach (Grid ag in responsiveAssetGrids)
            {
                if (ag == null || ag.Children.Count < 3 || ag.RowDefinitions.Count < 2) continue;
                FrameworkElement midEl = ag.Children[1] as FrameworkElement;
                FrameworkElement btnEl = ag.Children[2] as FrameworkElement;
                if (stackAssets)
                {
                    if (midEl != null) midEl.Margin = new Thickness(0);
                    if (btnEl != null)
                    {
                        Grid.SetRow(btnEl, 1);
                        Grid.SetColumn(btnEl, 1);
                        btnEl.HorizontalAlignment = HorizontalAlignment.Left;
                        btnEl.Margin = new Thickness(0, 8, 0, 0);
                    }
                }
                else
                {
                    if (midEl != null) midEl.Margin = new Thickness(0, 0, 12, 0);
                    if (btnEl != null)
                    {
                        Grid.SetRow(btnEl, 0);
                        Grid.SetColumn(btnEl, 2);
                        btnEl.HorizontalAlignment = HorizontalAlignment.Right;
                        btnEl.Margin = new Thickness(0);
                    }
                }
            }

            // Bottom action bar
            if (bottomBar != null && botGrid != null && botBtns != null)
            {
                bottomBar.Padding = compact ? new Thickness(12, 10, 12, 10) : new Thickness(18, 10, 18, 10);
                if (w < 780)
                {
                    Grid.SetRow(botBtns, 1);
                    Grid.SetColumn(botBtns, 0);
                    Grid.SetColumnSpan(botBtns, 2);
                    botBtns.HorizontalAlignment = HorizontalAlignment.Left;
                    botBtns.Margin = new Thickness(0, 8, 0, 0);
                }
                else
                {
                    Grid.SetRow(botBtns, 0);
                    Grid.SetColumn(botBtns, 1);
                    Grid.SetColumnSpan(botBtns, 1);
                    botBtns.HorizontalAlignment = HorizontalAlignment.Right;
                    botBtns.Margin = new Thickness(12, 0, 0, 0);
                }
            }

            // New Brand Modal sizing
            if (newBrandCard != null)
            {
                newBrandCard.Width = Math.Min(480, Math.Max(300, w - 40));
                newBrandCard.MaxHeight = Math.Max(260, h - 40);
            }
        }

        private ScrollViewer BuildIdentityView()
        {
            ScrollViewer sv = new ScrollViewer() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel root = new StackPanel() { Margin = new Thickness(0, 0, 8, 0) };

            // Quick Auto-Generator Banner
            Border genBanner = new Border()
            {
                Background = HexBrush("#172554"),
                BorderBrush = HexBrush("#1D4ED8"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(0, 0, 0, 14)
            };
            identityBannerGrid = new Grid();
            identityBannerGrid.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            identityBannerGrid.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            identityBannerGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1, GridUnitType.Star) });
            identityBannerGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });

            StackPanel gbText = new StackPanel() { VerticalAlignment = VerticalAlignment.Center };
            gbText.Children.Add(new TextBlock()
            {
                Text = "Quick Brand ID & Field Generator",
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = HexBrush("#FFFFFF"),
                TextWrapping = TextWrapping.Wrap
            });
            gbText.Children.Add(new TextBlock()
            {
                Text = "Enter App Name & Company Name below, then click Auto-Generate to fill Brand ID, EXE names, Registry, Mutex & Setup Wizard texts.",
                FontSize = 11,
                Foreground = HexBrush("#BFDBFE"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 0)
            });
            Grid.SetRow(gbText, 0);
            Grid.SetColumn(gbText, 0);
            identityBannerGrid.Children.Add(gbText);

            btnAutoGenIds = MakeButton("Auto-Generate All IDs from App Name", "#0066FF", "#FFFFFF", false);
            btnAutoGenIds.Padding = new Thickness(16, 8, 16, 8);
            btnAutoGenIds.VerticalAlignment = VerticalAlignment.Center;
            btnAutoGenIds.Click += delegate { AutoGenerateFieldsFromAppAndCompany(); };
            Grid.SetRow(btnAutoGenIds, 0);
            Grid.SetColumn(btnAutoGenIds, 1);
            identityBannerGrid.Children.Add(btnAutoGenIds);
            genBanner.Child = identityBannerGrid;
            root.Children.Add(genBanner);

            // Section 1: App Identity
            Grid g1 = MakeTwoColGrid();
            txtAppName = MakeInputBox();
            txtBrandId = MakeInputBox();
            txtPart1 = MakeInputBox();
            txtPart2 = MakeInputBox();
            txtTagline = MakeInputBox();
            txtShortTagline = MakeInputBox();
            txtEditionLabel = MakeInputBox();
            txtAboutEditionSuffix = MakeInputBox();
            txtSplashFooter = MakeInputBox();
            txtWelcomeDesc = MakeInputBox(true);

            txtPart1.TextChanged += delegate { UpdateSplitPreview(); };
            txtPart2.TextChanged += delegate { UpdateSplitPreview(); };

            AddLabeledField(g1, 0, 0, "App Name (Display Name)", txtAppName, "e.g. OneClickBox");
            AddLabeledField(g1, 0, 1, "Brand ID (Lowercase Slug)", txtBrandId, "Auto-generated, no spaces (e.g. oneclickbox)");
            AddLabeledField(g1, 1, 0, "Title Split Part 1 (White)", txtPart1);
            AddLabeledField(g1, 1, 1, "Title Split Part 2 (Accent)", txtPart2);

            WrapPanel splitPreviewRow = new WrapPanel() { Margin = new Thickness(0, 0, 0, 10) };
            splitPreviewRow.Children.Add(new TextBlock() { Text = "Logo Split Preview: ", FontSize = 11, Foreground = HexBrush("#94A3B8"), VerticalAlignment = VerticalAlignment.Center });
            txtSplitPreview1 = new TextBlock() { Text = "FLEET", FontSize = 16, FontWeight = FontWeights.Bold, Foreground = HexBrush("#FFFFFF") };
            txtSplitPreview2 = new TextBlock() { Text = "FORGE", FontSize = 16, FontWeight = FontWeights.Bold, Foreground = HexBrush("#38BDF8") };
            splitPreviewRow.Children.Add(txtSplitPreview1);
            splitPreviewRow.Children.Add(txtSplitPreview2);
            while (g1.RowDefinitions.Count <= 2) g1.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            Grid.SetRow(splitPreviewRow, 2);
            Grid.SetColumnSpan(splitPreviewRow, 2);
            g1.Children.Add(splitPreviewRow);

            AddLabeledField(g1, 3, 0, "Main Tagline (Window Title)", txtTagline);
            AddLabeledField(g1, 3, 1, "Short Tagline (About Modal)", txtShortTagline);
            AddLabeledField(g1, 4, 0, "Edition Label", txtEditionLabel);
            AddLabeledField(g1, 4, 1, "About Edition Suffix", txtAboutEditionSuffix);
            AddLabeledField(g1, 5, 0, "Splash Footer Text", txtSplashFooter);
            AddLabeledField(g1, 6, 0, "Welcome / About Description", txtWelcomeDesc);
            Grid.SetColumnSpan(txtWelcomeDesc.Parent as FrameworkElement, 2);
            root.Children.Add(MakeSectionCard("1. Application Identity", g1));

            // Section 2: Company & Product Naming
            Grid g2 = MakeTwoColGrid();
            txtCompanyName = MakeInputBox();
            txtCompanyUpper = MakeInputBox();
            txtSidebarFooterPrefix = MakeInputBox();
            txtCopyright = MakeInputBox();
            txtTrademark = MakeInputBox();
            txtLicenseLabel = MakeInputBox();
            txtUpdateChannel = MakeInputBox();
            txtCatalogLib = MakeInputBox();
            txtEngineName = MakeInputBox();
            txtDeliveryMethod = MakeInputBox();

            AddLabeledField(g2, 0, 0, "Company / Creator Name", txtCompanyName);
            AddLabeledField(g2, 0, 1, "Company Uppercase (Sidebar)", txtCompanyUpper);
            AddLabeledField(g2, 1, 0, "Sidebar Footer Prefix", txtSidebarFooterPrefix, "e.g. Powered by / Design and Develop by");
            AddLabeledField(g2, 1, 1, "Copyright Text", txtCopyright);
            AddLabeledField(g2, 2, 0, "Trademark", txtTrademark);
            AddLabeledField(g2, 2, 1, "License Label", txtLicenseLabel);
            AddLabeledField(g2, 3, 0, "Update Channel Label", txtUpdateChannel);
            AddLabeledField(g2, 3, 1, "Catalog Library Name", txtCatalogLib);
            AddLabeledField(g2, 4, 0, "Deployment Engine Name", txtEngineName);
            AddLabeledField(g2, 4, 1, "Delivery Method Name", txtDeliveryMethod);
            root.Children.Add(MakeSectionCard("2. Company & Platform Strings", g2));

            // Section 3: Windows EXE, Folders, Registry & Mutex
            Grid g3 = MakeTwoColGrid();
            txtExeName = MakeInputBox();
            txtSetupExeName = MakeInputBox();
            txtInstallFolder = MakeInputBox();
            txtTempFolder = MakeInputBox();
            txtRegistryKey = MakeInputBox();
            txtShortcutName = MakeInputBox();
            txtShortcutDesc = MakeInputBox();
            txtMutexName = MakeInputBox();
            txtSetupMutexName = MakeInputBox();

            AddLabeledField(g3, 0, 0, "Main Executable Name (no .exe)", txtExeName);
            AddLabeledField(g3, 0, 1, "Setup Executable Name (no .exe)", txtSetupExeName);
            AddLabeledField(g3, 1, 0, "Install & AppData Folder Name", txtInstallFolder);
            AddLabeledField(g3, 1, 1, "Temp Download Cache Folder", txtTempFolder);
            AddLabeledField(g3, 2, 0, "Registry Uninstall Key Name", txtRegistryKey);
            AddLabeledField(g3, 2, 1, "Desktop / Start Menu Shortcut Name", txtShortcutName);
            AddLabeledField(g3, 3, 0, "App Single-Instance Mutex", txtMutexName);
            AddLabeledField(g3, 3, 1, "Setup Wizard Mutex", txtSetupMutexName);
            AddLabeledField(g3, 4, 0, "Shortcut Description", txtShortcutDesc);
            Grid.SetColumnSpan(txtShortcutDesc.Parent as FrameworkElement, 2);
            root.Children.Add(MakeSectionCard("3. Windows Executables, Paths & Isolation IDs", g3));

            // Section 4: Installer Setup Wizard
            Grid g4 = MakeTwoColGrid();
            txtSetupWindowTitle = MakeInputBox();
            txtSetupHeaderTitle = MakeInputBox();
            txtSetupHeaderSubtitle = MakeInputBox();
            txtSetupBadgeText = MakeInputBox();
            txtSetupWelcomeTitle = MakeInputBox();
            txtSetupInfoUrl = MakeInputBox();
            txtSetupWelcomeDesc = MakeInputBox(true);

            AddLabeledField(g4, 0, 0, "Setup Window Title", txtSetupWindowTitle);
            AddLabeledField(g4, 0, 1, "Setup Header Title", txtSetupHeaderTitle);
            AddLabeledField(g4, 1, 0, "Setup Header Subtitle", txtSetupHeaderSubtitle);
            AddLabeledField(g4, 1, 1, "Top-Right Badge Text", txtSetupBadgeText);
            AddLabeledField(g4, 2, 0, "Setup Welcome Heading", txtSetupWelcomeTitle);
            AddLabeledField(g4, 2, 1, "Setup Info URL (Release Notes Link)", txtSetupInfoUrl);
            AddLabeledField(g4, 3, 0, "Setup Welcome Description", txtSetupWelcomeDesc);
            Grid.SetColumnSpan(txtSetupWelcomeDesc.Parent as FrameworkElement, 2);
            root.Children.Add(MakeSectionCard("4. Setup Installer Wizard Text", g4));

            sv.Content = root;
            return sv;
        }

        private void UpdateSplitPreview()
        {
            if (txtSplitPreview1 != null && txtPart1 != null) txtSplitPreview1.Text = txtPart1.Text ?? "";
            if (txtSplitPreview2 != null && txtPart2 != null) txtSplitPreview2.Text = txtPart2.Text ?? "";
        }

        private static string ReplaceCaseInsensitive(string input, string search, string replacement)
        {
            if (string.IsNullOrEmpty(input) || string.IsNullOrEmpty(search)) return input;
            return Regex.Replace(input, Regex.Escape(search), replacement ?? "", RegexOptions.IgnoreCase);
        }

        private string ConvertBrandPlaceholders(string text, string app, string slug, string cleanExe, string comp)
        {
            if (string.IsNullOrEmpty(text)) return text;
            string s = text;
            s = s.Replace("MyBrand-Setup.exe", cleanExe + "-Setup.exe");
            s = ReplaceCaseInsensitive(s, "mybrand-setup.exe", cleanExe + "-Setup.exe");
            s = s.Replace("MyBrand", app);
            s = ReplaceCaseInsensitive(s, "mybrand", slug);
            s = s.Replace("My Company", comp);
            s = s.Replace("MY COMPANY", comp.ToUpperInvariant());
            return s;
        }

        private void AutoGenerateFieldsFromAppAndCompany()
        {
            string app = (txtAppName.Text ?? "").Trim();
            if (string.IsNullOrEmpty(app)) app = CleanPascalName(currentBrandFolder);
            string comp = (txtCompanyName.Text ?? "").Trim();
            if (string.IsNullOrEmpty(comp)) comp = "My Company";

            string slug = SlugifyBrandId(app);
            string cleanExe = CleanPascalName(app);
            string compClean = CleanPascalName(comp);
            string p1, p2;
            SplitNameParts(app, out p1, out p2);

            txtAppName.Text = app;
            txtBrandId.Text = slug;
            txtPart1.Text = p1;
            txtPart2.Text = p2;
            if (string.IsNullOrWhiteSpace(txtTagline.Text) || txtTagline.Text.Contains("MyBrand") || txtTagline.Text.Contains("FleetForge"))
                txtTagline.Text = "Automated Workstation Setup & Software Deployment";
            if (string.IsNullOrWhiteSpace(txtShortTagline.Text) || txtShortTagline.Text.Contains("MyBrand"))
                txtShortTagline.Text = "One-Click Software Installer for Windows";
            txtWelcomeDesc.Text = app + " is a simple, one-click software installer built by " + comp + " for automated PC provisioning and software setup.";

            txtCompanyName.Text = comp;
            txtCompanyUpper.Text = comp.ToUpperInvariant();
            txtCopyright.Text = "Copyright © " + DateTime.Now.Year + " " + comp + ". All rights reserved.";
            txtTrademark.Text = app + "™";
            if (string.IsNullOrWhiteSpace(txtUpdateChannel.Text) || txtUpdateChannel.Text.Contains("My Company") || txtUpdateChannel.Text.Contains("MyBrand"))
                txtUpdateChannel.Text = comp + " Release CDN";
            txtCatalogLib.Text = app + " Cloud Catalog";
            txtEngineName.Text = app + " Engine";
            txtDeliveryMethod.Text = app + " Delivery Engine";

            txtExeName.Text = cleanExe;
            txtSetupExeName.Text = cleanExe + "-Setup";
            txtInstallFolder.Text = cleanExe;
            txtTempFolder.Text = cleanExe + "Downloads";
            txtRegistryKey.Text = cleanExe;
            txtShortcutName.Text = app;
            txtShortcutDesc.Text = app + " — One-Click Software Installer";
            txtMutexName.Text = cleanExe + "_SingleInstance_" + compClean;
            txtSetupMutexName.Text = cleanExe + "_Setup_SingleInstance";

            txtSetupWindowTitle.Text = app + " Setup Wizard — " + comp;
            txtSetupHeaderTitle.Text = cleanExe.ToUpperInvariant() + " SETUP";
            txtSetupHeaderSubtitle.Text = comp + " • Easy Software Setup";
            txtSetupWelcomeTitle.Text = "Welcome to " + app + " Setup";
            txtSetupWelcomeDesc.Text = "This installer sets up " + app + " on your computer. " + app + " lets you install all your favorite applications, office tools, and utilities in one simple click.";

            // Convert every "mybrand" / "MyBrand" placeholder in Version & URL fields
            if (txtVerTitle != null) txtVerTitle.Text = app + " v" + (txtVerString.Text ?? "1.0.0");
            if (txtVerCompany != null) txtVerCompany.Text = comp;
            if (txtVerDownloadUrl != null) txtVerDownloadUrl.Text = ConvertBrandPlaceholders(txtVerDownloadUrl.Text, app, slug, cleanExe, comp);
            if (txtVerChangelog != null) txtVerChangelog.Text = ConvertBrandPlaceholders(txtVerChangelog.Text, app, slug, cleanExe, comp);

            TextBox[] urlBoxes = new TextBox[] { txtUrlCloudSync, txtUrlUpdateCheck, txtUrlUpdateDownload, txtUrlRecommended, txtUrlCustomApps, txtUrlCompanyWeb, txtUrlGitHubApi, txtUrlFallbacks };
            foreach (TextBox ub in urlBoxes)
            {
                if (ub != null) ub.Text = ConvertBrandPlaceholders(ub.Text, app, slug, cleanExe, comp);
            }

            if (txtVerWebsite != null && !string.IsNullOrWhiteSpace(txtVerWebsite.Text) && !txtVerWebsite.Text.Contains("example.com"))
            {
                string site = txtVerWebsite.Text.Trim();
                if (txtUrlCompanyWeb != null && (string.IsNullOrWhiteSpace(txtUrlCompanyWeb.Text) || txtUrlCompanyWeb.Text.Contains("example.com")))
                    txtUrlCompanyWeb.Text = site;
                if (txtSetupInfoUrl != null && (string.IsNullOrWhiteSpace(txtSetupInfoUrl.Text) || txtSetupInfoUrl.Text.Contains("example.com")))
                    txtSetupInfoUrl.Text = site;
            }

            // Also update settings.json placeholders on disk if present
            if (!string.IsNullOrEmpty(currentBrandFolder))
            {
                try
                {
                    string sp = Path.Combine(rebrandsDir, currentBrandFolder, "data", "settings.json");
                    if (File.Exists(sp))
                    {
                        string st = File.ReadAllText(sp, Encoding.UTF8);
                        string updatedSt = ConvertBrandPlaceholders(st, app, slug, cleanExe, comp);
                        if (!string.Equals(st, updatedSt, StringComparison.Ordinal))
                        {
                            File.WriteAllText(sp, updatedSt, Encoding.UTF8);
                        }
                    }
                }
                catch { }
            }

            SetStatus("Generated Brand ID '" + slug + "' and converted all brand links/fields for " + app + "!", "#38BDF8");
        }

        private ScrollViewer BuildThemeView()
        {
            ScrollViewer sv = new ScrollViewer() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel root = new StackPanel() { Margin = new Thickness(0, 0, 8, 0) };

            // Presets
            WrapPanel presetsWrap = new WrapPanel() { Margin = new Thickness(0, 0, 0, 4) };
            presetsWrap.Children.Add(MakePresetBtn("FleetForge Blue", "#0066FF", "#0052CC", "#38BDF8", "#0078D4", "system"));
            presetsWrap.Children.Add(MakePresetBtn("Emerald Dark", "#059669", "#047857", "#34D399", "#059669", "dark"));
            presetsWrap.Children.Add(MakePresetBtn("Crimson Pro", "#DC2626", "#B91C1C", "#F87171", "#DC2626", "dark"));
            presetsWrap.Children.Add(MakePresetBtn("Royal Indigo", "#6366F1", "#4F46E5", "#A5B4FC", "#6366F1", "system"));
            presetsWrap.Children.Add(MakePresetBtn("Amber Gold", "#D97706", "#B45309", "#FBBF24", "#D97706", "dark"));
            root.Children.Add(MakeSectionCard("Quick Color Theme Presets (1-Click)", presetsWrap));

            // Behavior & Layout Options
            Grid gOpt = MakeTwoColGrid();
            cmbDefaultTheme = new ComboBox() { Height = 30, VerticalContentAlignment = VerticalAlignment.Center };
            cmbDefaultTheme.Items.Add("system");
            cmbDefaultTheme.Items.Add("light");
            cmbDefaultTheme.Items.Add("dark");
            txtBtnCornerRadius = MakeInputBox();
            txtCardCornerRadius = MakeInputBox();
            txtFontFamily = MakeInputBox();

            AddLabeledField(gOpt, 0, 0, "Default Startup Theme", cmbDefaultTheme, "system, light, or dark");
            AddLabeledField(gOpt, 0, 1, "UI Font Family", txtFontFamily);
            AddLabeledField(gOpt, 1, 0, "Button Corner Radius (px)", txtBtnCornerRadius);
            AddLabeledField(gOpt, 1, 1, "Card Corner Radius (px)", txtCardCornerRadius);

            WrapPanel checksPanel = new WrapPanel() { Margin = new Thickness(0, 6, 0, 0) };
            chkShowHeroMascot = new CheckBox() { Content = "Show Hero Mascot Image", Foreground = HexBrush("#E2E8F0"), Margin = new Thickness(0, 0, 18, 6), Cursor = Cursors.Hand };
            chkShowWizardSteps = new CheckBox() { Content = "Show 1-2-3 Wizard Steps", Foreground = HexBrush("#E2E8F0"), Margin = new Thickness(0, 0, 18, 6), Cursor = Cursors.Hand };
            chkShowFooterCompany = new CheckBox() { Content = "Show Sidebar Company Footer", Foreground = HexBrush("#E2E8F0"), Margin = new Thickness(0, 0, 0, 6), Cursor = Cursors.Hand };
            checksPanel.Children.Add(chkShowHeroMascot);
            checksPanel.Children.Add(chkShowWizardSteps);
            checksPanel.Children.Add(chkShowFooterCompany);
            while (gOpt.RowDefinitions.Count <= 2) gOpt.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            Grid.SetRow(checksPanel, 2);
            Grid.SetColumnSpan(checksPanel, 2);
            gOpt.Children.Add(checksPanel);
            root.Children.Add(MakeSectionCard("Layout, Typography & Visibility", gOpt));

            // Color Grid
            Grid gColors = MakeTwoColGrid();
            string[,] colorDefs = new string[,]
            {
                { "primaryColor", "Primary Accent Color" },
                { "primaryHoverColor", "Primary Hover Color" },
                { "accentVividColor", "Vivid Highlight Accent (Dark)" },
                { "setupAccentColor", "Setup Installer Accent" },
                { "sidebarBgLight", "Sidebar Background (Light)" },
                { "sidebarBgDark", "Sidebar Background (Dark)" },
                { "appBgLight", "Main Window Bg (Light)" },
                { "appBgDark", "Main Window Bg (Dark)" },
                { "cardBgLight", "Cards Background (Light)" },
                { "cardBgDark", "Cards Background (Dark)" },
                { "borderLight", "Border Color (Light)" },
                { "borderDark", "Border Color (Dark)" },
                { "heroGradientLight1", "Hero Gradient Start (Light)" },
                { "heroGradientDark1", "Hero Gradient Start (Dark)" },
                { "heroGradientLight4", "Hero Gradient End (Light)" },
                { "heroGradientDark2", "Hero Gradient End (Dark)" },
                { "heroBorderLight", "Hero Border (Light)" },
                { "heroBorderDark", "Hero Border (Dark)" },
                { "setupHeaderBg", "Setup Wizard Header Bg" },
                { "setupBodyBg", "Setup Wizard Body Bg" },
                { "setupCardBg", "Setup Wizard Card Bg" },
                { "setupFooterBg", "Setup Wizard Footer Bg" },
                { "setupBadgeColor", "Setup Badge Text Color" },
                { "setupBadgeBg", "Setup Badge Background" }
            };

            for (int i = 0; i < colorDefs.GetLength(0); i++)
            {
                string key = colorDefs[i, 0];
                string label = colorDefs[i, 1];
                AddColorPickerRow(gColors, i / 2, i % 2, key, label);
            }
            root.Children.Add(MakeSectionCard("Brand Color Palette (Click Color Swatch to Pick)", gColors));

            sv.Content = root;
            return sv;
        }

        private Button MakePresetBtn(string label, string primary, string hover, string vivid, string setupAccent, string defTheme)
        {
            Button btn = new Button()
            {
                Background = HexBrush("#0F172A"),
                Foreground = HexBrush("#F8FAFC"),
                BorderBrush = HexBrush(primary),
                BorderThickness = new Thickness(1.5),
                Padding = new Thickness(12, 7, 12, 7),
                Margin = new Thickness(0, 0, 8, 8),
                Cursor = Cursors.Hand
            };
            StackPanel sp = new StackPanel() { Orientation = Orientation.Horizontal };
            sp.Children.Add(new Border() { Width = 14, Height = 14, CornerRadius = new CornerRadius(7), Background = HexBrush(primary), Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center });
            sp.Children.Add(new TextBlock() { Text = label, FontSize = 11.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
            btn.Content = sp;
            btn.Click += delegate
            {
                SetColorField("primaryColor", primary);
                SetColorField("primaryHoverColor", hover);
                SetColorField("accentVividColor", vivid);
                SetColorField("setupAccentColor", setupAccent);
                cmbDefaultTheme.SelectedItem = defTheme;
                if (defTheme == "dark")
                {
                    SetColorField("heroGradientDark1", BrandConfig.BlendHex(primary, "#0F172A", 0.55));
                    SetColorField("heroGradientDark2", "#0F172A");
                    SetColorField("heroBorderDark", hover);
                }
                else
                {
                    SetColorField("heroGradientLight1", BrandConfig.BlendHex(primary, "#FFFFFF", 0.88));
                    SetColorField("heroGradientLight4", "#FFFFFF");
                    SetColorField("heroBorderLight", BrandConfig.BlendHex(primary, "#FFFFFF", 0.72));
                }
                SetStatus("Applied '" + label + "' preset palette.", "#34D399");
            };
            return btn;
        }

        private void AddColorPickerRow(Grid g, int row, int col, string key, string label)
        {
            while (g.RowDefinitions.Count <= row) g.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });

            Grid rowGrid = new Grid() { Margin = new Thickness(col == 0 ? 0 : 10, 0, col == 0 ? 10 : 0, 10) };
            rowGrid.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            rowGrid.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });

            TextBlock lbl = new TextBlock()
            {
                Text = label,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = HexBrush("#CBD5E1"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 4)
            };
            Grid.SetRow(lbl, 0);
            rowGrid.Children.Add(lbl);

            Grid pickGrid = new Grid();
            pickGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });
            pickGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1, GridUnitType.Star) });

            Border swatch = new Border()
            {
                Width = 30,
                Height = 30,
                CornerRadius = new CornerRadius(6),
                BorderBrush = HexBrush("#64748B"),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 8, 0),
                Cursor = Cursors.Hand,
                ToolTip = "Click to pick color"
            };
            TextBox tb = MakeInputBox();
            colorSwatches[key] = swatch;
            colorInputs[key] = tb;

            tb.TextChanged += delegate
            {
                swatch.Background = HexBrush(tb.Text);
            };
            swatch.MouseLeftButtonUp += delegate
            {
                WinForms.ColorDialog dlg = new WinForms.ColorDialog();
                try
                {
                    Color c = (Color)ColorConverter.ConvertFromString(tb.Text);
                    dlg.Color = System.Drawing.Color.FromArgb(c.R, c.G, c.B);
                }
                catch { }
                dlg.FullOpen = true;
                if (dlg.ShowDialog() == WinForms.DialogResult.OK)
                {
                    tb.Text = string.Format("#{0:X2}{1:X2}{2:X2}", dlg.Color.R, dlg.Color.G, dlg.Color.B);
                }
            };

            Grid.SetColumn(swatch, 0);
            Grid.SetColumn(tb, 1);
            pickGrid.Children.Add(swatch);
            pickGrid.Children.Add(tb);

            Grid.SetRow(pickGrid, 1);
            rowGrid.Children.Add(pickGrid);
            Grid.SetRow(rowGrid, row);
            Grid.SetColumn(rowGrid, col);
            g.Children.Add(rowGrid);
        }

        private void SetColorField(string key, string hex)
        {
            if (colorInputs.ContainsKey(key) && !string.IsNullOrEmpty(hex))
            {
                colorInputs[key].Text = hex;
            }
        }

        private string GetColorField(string key, string fallback)
        {
            if (colorInputs.ContainsKey(key) && !string.IsNullOrWhiteSpace(colorInputs[key].Text))
            {
                return colorInputs[key].Text.Trim();
            }
            return fallback;
        }

        private ScrollViewer BuildAssetsView()
        {
            ScrollViewer sv = new ScrollViewer() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel root = new StackPanel() { Margin = new Thickness(0, 0, 8, 0) };

            StackPanel rowsHost = new StackPanel();
            string[,] assetDefs = new string[,]
            {
                { "appIcon", "Main App & Installer Icon (.ico)", "Icon Files (*.ico)|*.ico|All Files (*.*)|*.*", "appicon.ico" },
                { "brandLogo", "Sidebar Brand Logo (.png)", "PNG Images (*.png)|*.png|All Files (*.*)|*.*", "brand_cube.png" },
                { "heroMascot", "Quick Setup Hero Illustration (.png)", "PNG Images (*.png)|*.png|All Files (*.*)|*.*", "hero_mascot.png" },
                { "heroCatalog", "All Apps Catalog Hero (.png)", "PNG Images (*.png)|*.png|All Files (*.*)|*.*", "hero_catalog.png" },
                { "packRecommended", "Recommended Pack Badge (.png)", "PNG Images (*.png)|*.png|All Files (*.*)|*.*", "recommended.png" },
                { "packDev", "Developer Pack Icon (.png)", "PNG Images (*.png)|*.png|All Files (*.*)|*.*", "pack_dev.png" },
                { "packOffice", "Office Pack Icon (.png)", "PNG Images (*.png)|*.png|All Files (*.*)|*.*", "pack_office.png" },
                { "packDesign", "Design Pack Icon (.png)", "PNG Images (*.png)|*.png|All Files (*.*)|*.*", "pack_design.png" },
                { "packMinimal", "Minimal Pack Icon (.png)", "PNG Images (*.png)|*.png|All Files (*.*)|*.*", "pack_minimal.png" }
            };

            for (int i = 0; i < assetDefs.GetLength(0); i++)
            {
                string key = assetDefs[i, 0];
                string label = assetDefs[i, 1];
                string filter = assetDefs[i, 2];
                string defaultFn = assetDefs[i, 3];
                rowsHost.Children.Add(CreateAssetRow(key, label, filter, defaultFn));
            }

            root.Children.Add(MakeSectionCard("Brand Logos, Icons & Pack Artwork (Replaces Existing File in assets/)", rowsHost));
            sv.Content = root;
            return sv;
        }

        private Border CreateAssetRow(string key, string label, string filter, string defaultFn)
        {
            Border rowCard = new Border()
            {
                Background = HexBrush("#0F172A"),
                BorderBrush = HexBrush("#334155"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 8)
            };
            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });
            responsiveAssetGrids.Add(g);

            Border thumbBox = new Border()
            {
                Width = 44,
                Height = 44,
                CornerRadius = new CornerRadius(8),
                Background = HexBrush("#1E293B"),
                BorderBrush = HexBrush("#334155"),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 12, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            Image img = new Image() { Width = 34, Height = 34, Stretch = Stretch.Uniform };
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
            thumbBox.Child = img;
            assetPreviews[key] = img;
            Grid.SetColumn(thumbBox, 0);
            g.Children.Add(thumbBox);

            StackPanel mid = new StackPanel() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
            mid.Children.Add(new TextBlock() { Text = label, FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = HexBrush("#F8FAFC"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) });
            TextBox tb = MakeInputBox();
            assetInputs[key] = tb;
            tb.TextChanged += delegate { RefreshAssetPreview(key); };
            mid.Children.Add(tb);
            Grid.SetColumn(mid, 1);
            g.Children.Add(mid);

            Button btnBrowse = MakeButton("Replace Image...", "#334155", "#FFFFFF", true);
            btnBrowse.VerticalAlignment = VerticalAlignment.Center;
            btnBrowse.Click += delegate
            {
                OpenFileDialog ofd = new OpenFileDialog();
                ofd.Filter = filter;
                if (ofd.ShowDialog() == true && File.Exists(ofd.FileName))
                {
                    try
                    {
                        string assetsDir = Path.Combine(rebrandsDir, currentBrandFolder, "assets");
                        if (!Directory.Exists(assetsDir)) Directory.CreateDirectory(assetsDir);

                        string oldFn = (tb.Text ?? "").Trim();
                        string srcExt = Path.GetExtension(ofd.FileName);
                        string defExt = Path.GetExtension(defaultFn);
                        string targetFn = string.Equals(srcExt, defExt, StringComparison.OrdinalIgnoreCase)
                            ? defaultFn
                            : (Path.GetFileNameWithoutExtension(defaultFn) + srcExt.ToLowerInvariant());

                        string target = Path.Combine(assetsDir, targetFn);
                        if (!string.Equals(Path.GetFullPath(ofd.FileName), Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase))
                        {
                            File.Copy(ofd.FileName, target, true);
                        }

                        if (!string.IsNullOrEmpty(oldFn) && !string.Equals(oldFn, targetFn, StringComparison.OrdinalIgnoreCase))
                        {
                            bool usedElsewhere = false;
                            foreach (KeyValuePair<string, TextBox> kv in assetInputs)
                            {
                                if (kv.Key != key && string.Equals((kv.Value.Text ?? "").Trim(), oldFn, StringComparison.OrdinalIgnoreCase))
                                {
                                    usedElsewhere = true;
                                    break;
                                }
                            }
                            if (!usedElsewhere)
                            {
                                string oldPath = Path.Combine(assetsDir, oldFn);
                                try { if (File.Exists(oldPath)) File.Delete(oldPath); } catch { }
                            }
                        }

                        tb.Text = targetFn;
                        RefreshAssetPreview(key);
                        SaveCurrentBrand();
                        SetStatus("Replaced '" + targetFn + "' in rebrands\\" + currentBrandFolder + "\\assets\\", "#34D399");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Could not copy asset: " + ex.Message, "Asset Copy Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            };
            Grid.SetColumn(btnBrowse, 2);
            g.Children.Add(btnBrowse);

            rowCard.Child = g;
            return rowCard;
        }

        private void RefreshAssetPreview(string key)
        {
            if (!assetPreviews.ContainsKey(key) || !assetInputs.ContainsKey(key)) return;
            Image img = assetPreviews[key];
            string fn = (assetInputs[key].Text ?? "").Trim();
            img.Source = null;
            if (string.IsNullOrEmpty(fn) || string.IsNullOrEmpty(currentBrandFolder)) return;

            string[] paths = new string[]
            {
                Path.Combine(rebrandsDir, currentBrandFolder, "assets", fn),
                Path.Combine(rootDir, "src", "assets", fn)
            };
            foreach (string p in paths)
            {
                if (File.Exists(p))
                {
                    try
                    {
                        byte[] bytes = File.ReadAllBytes(p);
                        if (p.EndsWith(".ico", StringComparison.OrdinalIgnoreCase))
                        {
                            using (MemoryStream ms = new MemoryStream(bytes))
                            {
                                IconBitmapDecoder dec = new IconBitmapDecoder(ms, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                                if (dec.Frames.Count > 0)
                                {
                                    BitmapFrame chosen = dec.Frames[0];
                                    foreach (BitmapFrame f in dec.Frames)
                                    {
                                        if (f.PixelWidth >= 32 && f.PixelWidth <= 128) { chosen = f; break; }
                                    }
                                    img.Source = chosen;
                                    return;
                                }
                            }
                        }
                        else
                        {
                            using (MemoryStream ms = new MemoryStream(bytes))
                            {
                                BitmapImage bi = new BitmapImage();
                                bi.BeginInit();
                                bi.CacheOption = BitmapCacheOption.OnLoad;
                                bi.StreamSource = ms;
                                bi.EndInit();
                                bi.Freeze();
                                img.Source = bi;
                                return;
                            }
                        }
                    }
                    catch { }
                }
            }
        }

        private ScrollViewer BuildUrlsView()
        {
            ScrollViewer sv = new ScrollViewer() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel root = new StackPanel() { Margin = new Thickness(0, 0, 8, 0) };

            // Version Section
            Grid gv = MakeTwoColGrid();
            txtVerString = MakeInputBox();
            txtVerCode = MakeInputBox();
            txtVerBuildDate = MakeInputBox();
            txtVerTitle = MakeInputBox();
            txtVerCompany = MakeInputBox();
            txtVerWebsite = MakeInputBox();
            txtVerDownloadUrl = MakeInputBox();
            txtVerChangelog = MakeInputBox(true);
            txtVerChangelog.Height = 96;

            AddLabeledField(gv, 0, 0, "Version (e.g. 1.0.0)", txtVerString);
            AddLabeledField(gv, 0, 1, "Numeric Version Code (e.g. 100)", txtVerCode);
            AddLabeledField(gv, 1, 0, "Release Build Date", txtVerBuildDate);
            AddLabeledField(gv, 1, 1, "Release Title", txtVerTitle);
            AddLabeledField(gv, 2, 0, "Release Company", txtVerCompany);
            AddLabeledField(gv, 2, 1, "Product Website URL", txtVerWebsite);
            AddLabeledField(gv, 3, 0, "Installer Download URL", txtVerDownloadUrl);
            Grid.SetColumnSpan(txtVerDownloadUrl.Parent as FrameworkElement, 2);
            AddLabeledField(gv, 4, 0, "Release Changelog (One bullet item per line)", txtVerChangelog);
            Grid.SetColumnSpan(txtVerChangelog.Parent as FrameworkElement, 2);
            root.Children.Add(MakeSectionCard("Release Version & Changelog (data/version.json)", gv));

            // URLs Section
            Grid gu = MakeTwoColGrid();
            txtUrlCloudSync = MakeInputBox();
            txtUrlUpdateCheck = MakeInputBox();
            txtUrlUpdateDownload = MakeInputBox();
            txtUrlRecommended = MakeInputBox();
            txtUrlCustomApps = MakeInputBox();
            txtUrlCompanyWeb = MakeInputBox();
            txtUrlGitHubApi = MakeInputBox();
            txtUrlFallbacks = MakeInputBox(true);

            AddLabeledField(gu, 0, 0, "Cloud Catalog Sync URL (apps.json)", txtUrlCloudSync);
            AddLabeledField(gu, 0, 1, "Update Check URL (version.json)", txtUrlUpdateCheck);
            AddLabeledField(gu, 1, 0, "Auto-Update Setup Download URL", txtUrlUpdateDownload);
            AddLabeledField(gu, 1, 1, "Recommended Apps URL", txtUrlRecommended);
            AddLabeledField(gu, 2, 0, "Custom / Affiliate Apps URL", txtUrlCustomApps);
            AddLabeledField(gu, 2, 1, "Company / Creator Website URL", txtUrlCompanyWeb);
            AddLabeledField(gu, 3, 0, "GitHub Latest Release API URL (Optional)", txtUrlGitHubApi);
            Grid.SetColumnSpan(txtUrlGitHubApi.Parent as FrameworkElement, 2);
            AddLabeledField(gu, 4, 0, "Fallback Version Check URLs (One URL per line)", txtUrlFallbacks);
            Grid.SetColumnSpan(txtUrlFallbacks.Parent as FrameworkElement, 2);
            root.Children.Add(MakeSectionCard("Cloud & Update Server Links (app_urls.json)", gu));

            // Quick Edit Brand Data JSONs
            WrapPanel jsonLinks = new WrapPanel();
            Button bWebRec = MakeButton("Open Catalog Builder (Web UI)", "#0066FF", "#FFFFFF", false);
            bWebRec.Margin = new Thickness(0, 0, 10, 6);
            bWebRec.Click += delegate { OpenBrandWebBuilder("RecommendedAppsBuilder.html"); };
            Button bWebAff = MakeButton("Open Affiliate Builder (Web UI)", "#7C3AED", "#FFFFFF", false);
            bWebAff.Margin = new Thickness(0, 0, 10, 6);
            bWebAff.Click += delegate { OpenBrandWebBuilder("AffiliateAppsBuilder.html"); };
            Button bRec = MakeButton("Edit recommended_apps.json", "#334155", "#FFFFFF", true);
            bRec.Margin = new Thickness(0, 0, 10, 6);
            bRec.Click += delegate { OpenBrandDataFile("recommended_apps.json"); };
            Button bCust = MakeButton("Edit custom_apps.json", "#334155", "#FFFFFF", true);
            bCust.Margin = new Thickness(0, 0, 10, 6);
            bCust.Click += delegate { OpenBrandDataFile("custom_apps.json"); };
            Button bSet = MakeButton("Edit settings.json", "#334155", "#FFFFFF", true);
            bSet.Margin = new Thickness(0, 0, 0, 6);
            bSet.Click += delegate { OpenBrandDataFile("settings.json"); };
            jsonLinks.Children.Add(bWebRec);
            jsonLinks.Children.Add(bWebAff);
            jsonLinks.Children.Add(bRec);
            jsonLinks.Children.Add(bCust);
            jsonLinks.Children.Add(bSet);
            root.Children.Add(MakeSectionCard("Brand Catalog Builders & Data Files (rebrands/<brand>/tools/ & data/)", jsonLinks));

            sv.Content = root;
            return sv;
        }

        private void OpenBrandWebBuilder(string htmlFileName)
        {
            if (string.IsNullOrEmpty(currentBrandFolder)) return;
            SaveCurrentBrand();
            SyncBrandTools(currentBrandFolder);
            string htmlPath = Path.Combine(rebrandsDir, currentBrandFolder, "tools", "html", htmlFileName);
            if (!File.Exists(htmlPath))
            {
                MessageBox.Show("Builder HTML not found: " + htmlPath, "Missing Builder", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            try { Process.Start(new ProcessStartInfo(htmlPath) { UseShellExecute = true }); } catch { }
        }

        private void SyncBrandTools(string brandFolder)
        {
            if (string.IsNullOrEmpty(brandFolder)) return;
            try
            {
                string bDir = Path.Combine(rebrandsDir, brandFolder);
                string dstTools = Path.Combine(bDir, "tools");
                string dstHtml = Path.Combine(dstTools, "html");
                string dstJs = Path.Combine(dstTools, "js");
                Directory.CreateDirectory(dstHtml);
                Directory.CreateDirectory(dstJs);

                string srcHtml = Path.Combine(rootDir, "build", "tools", "html");
                if (!Directory.Exists(srcHtml)) srcHtml = Path.Combine(rootDir, "tools", "html");
                string srcJs = Path.Combine(rootDir, "build", "tools", "js");
                if (!Directory.Exists(srcJs)) srcJs = Path.Combine(rootDir, "tools", "js");
                foreach (string fn in new string[] { "RecommendedAppsBuilder.html", "AffiliateAppsBuilder.html" })
                {
                    string sp = Path.Combine(srcHtml, fn);
                    string dp = Path.Combine(dstHtml, fn);
                    if (File.Exists(sp)) File.Copy(sp, dp, true);
                }

                string srcAppsJs = Path.Combine(srcJs, "apps_data.js");
                string dstAppsJs = Path.Combine(dstJs, "apps_data.js");
                if (File.Exists(srcAppsJs) && !File.Exists(dstAppsJs))
                {
                    File.Copy(srcAppsJs, dstAppsJs, true);
                }

                string openBatPath = Path.Combine(dstTools, "Open-Builder.bat");
                string openBat =
                    "@echo off\r\n" +
                    "setlocal\r\n" +
                    "title " + brandFolder + " Catalog & Affiliate Builder\r\n" +
                    "powershell -NoProfile -ExecutionPolicy Bypass -Command \"$t='%~dp0'; $b=Split-Path -Parent $t; $nl=[Environment]::NewLine; $o=''; if(Test-Path ($p1=Join-Path $b 'brand.json')){$o+='window.BRAND_BUILDER_BRAND='+(Get-Content $p1 -Raw -Encoding UTF8).Trim()+';'+$nl}; if(Test-Path ($p2=Join-Path $b 'data\\recommended_apps.json')){$o+='window.BRAND_BUILDER_RECOMMENDED='+(Get-Content $p2 -Raw -Encoding UTF8).Trim()+';'+$nl}; if(Test-Path ($p3=Join-Path $b 'data\\custom_apps.json')){$o+='window.BRAND_BUILDER_CUSTOM='+(Get-Content $p3 -Raw -Encoding UTF8).Trim()+';'+$nl}; [IO.File]::WriteAllText((Join-Path $t 'js\\brand_context.js'), $o, [Text.Encoding]::UTF8)\"\r\n" +
                    "start \"\" \"%~dp0html\\RecommendedAppsBuilder.html\"\r\n" +
                    "exit /b 0\r\n";
                File.WriteAllText(openBatPath, openBat, Encoding.ASCII);

                // Write js/brand_context.js directly from this brand's JSON files
                StringBuilder ctx = new StringBuilder();
                ctx.AppendLine("// Auto-generated brand builder context for: " + brandFolder);
                string bj = Path.Combine(bDir, "brand.json");
                string rj = Path.Combine(bDir, "data", "recommended_apps.json");
                string cj = Path.Combine(bDir, "data", "custom_apps.json");
                if (File.Exists(bj)) ctx.AppendLine("window.BRAND_BUILDER_BRAND = " + File.ReadAllText(bj, Encoding.UTF8).Trim() + ";");
                if (File.Exists(rj)) ctx.AppendLine("window.BRAND_BUILDER_RECOMMENDED = " + File.ReadAllText(rj, Encoding.UTF8).Trim() + ";");
                if (File.Exists(cj)) ctx.AppendLine("window.BRAND_BUILDER_CUSTOM = " + File.ReadAllText(cj, Encoding.UTF8).Trim() + ";");
                File.WriteAllText(Path.Combine(dstJs, "brand_context.js"), ctx.ToString(), Encoding.UTF8);
            }
            catch { }
        }

        private void OpenBrandDataFile(string fileName)
        {
            if (string.IsNullOrEmpty(currentBrandFolder)) return;
            string p = Path.Combine(rebrandsDir, currentBrandFolder, "data", fileName);
            if (!File.Exists(p))
            {
                MessageBox.Show("File not found: " + p, "Missing Data File", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            try { Process.Start("notepad.exe", "\"" + p + "\""); } catch { }
        }

        private Grid BuildConsoleView()
        {
            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition() { Height = new GridLength(1, GridUnitType.Star) });

            Border headerCard = new Border()
            {
                Background = HexBrush("#1E293B"),
                BorderBrush = HexBrush("#334155"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16),
                Margin = new Thickness(0, 0, 0, 12)
            };
            buildHeaderGrid = new Grid();
            buildHeaderGrid.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            buildHeaderGrid.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            buildHeaderGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1, GridUnitType.Star) });
            buildHeaderGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });

            txtBuildSummary = new TextBlock()
            {
                Text = "Ready to compile branded App EXE, Uninstaller & Setup Wizard.",
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = HexBrush("#E2E8F0"),
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.Wrap
            };
            Grid.SetRow(txtBuildSummary, 0);
            Grid.SetColumn(txtBuildSummary, 0);
            buildHeaderGrid.Children.Add(txtBuildSummary);

            badgeBuildStatus = new Border()
            {
                Background = HexBrush("#1E3A8A"),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 4, 12, 4),
                VerticalAlignment = VerticalAlignment.Center
            };
            txtBuildStatusPill = new TextBlock()
            {
                Text = "READY",
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = HexBrush("#93C5FD")
            };
            badgeBuildStatus.Child = txtBuildStatusPill;
            Grid.SetRow(badgeBuildStatus, 0);
            Grid.SetColumn(badgeBuildStatus, 1);
            buildHeaderGrid.Children.Add(badgeBuildStatus);
            headerCard.Child = buildHeaderGrid;
            Grid.SetRow(headerCard, 0);
            g.Children.Add(headerCard);

            WrapPanel btnBar = new WrapPanel() { Margin = new Thickness(0, 0, 0, 12) };
            btnBuildAll = MakeButton("Generate Full Build (App + Uninstall + Setup)", "#059669", "#FFFFFF", false);
            btnBuildAll.Padding = new Thickness(16, 8, 16, 8);
            btnBuildAll.Margin = new Thickness(0, 0, 10, 6);
            btnBuildAll.Click += delegate { if (SaveCurrentBrand()) StartBrandBuild("All"); };

            btnBuildExeOnly = MakeButton("Regenerate App EXE Only", "#0066FF", "#FFFFFF", false);
            btnBuildExeOnly.Padding = new Thickness(14, 8, 14, 8);
            btnBuildExeOnly.Margin = new Thickness(0, 0, 10, 6);
            btnBuildExeOnly.Click += delegate { if (SaveCurrentBrand()) StartBrandBuild("ExeOnly"); };

            btnBuildInstallerOnly = MakeButton("Regenerate Setup Wizard Only", "#0284C7", "#FFFFFF", false);
            btnBuildInstallerOnly.Padding = new Thickness(14, 8, 14, 8);
            btnBuildInstallerOnly.Margin = new Thickness(0, 0, 10, 6);
            btnBuildInstallerOnly.Click += delegate { if (SaveCurrentBrand()) StartBrandBuild("InstallerOnly"); };

            btnOpenDistFolder = MakeButton("Open Build Output (build/)", "#334155", "#FFFFFF", true);
            btnOpenDistFolder.Padding = new Thickness(14, 8, 14, 8);
            btnOpenDistFolder.Margin = new Thickness(0, 0, 0, 6);
            btnOpenDistFolder.Click += delegate
            {
                string brandFolder = currentBrandFolder ?? "fleetforge";
                string buildDir = Path.Combine(rebrandsDir, brandFolder, "build");
                if (!Directory.Exists(buildDir)) buildDir = Path.Combine(rebrandsDir, brandFolder);
                if (!Directory.Exists(buildDir)) buildDir = rebrandsDir;
                try { Process.Start("explorer.exe", buildDir); } catch { }
            };

            btnBar.Children.Add(btnBuildAll);
            btnBar.Children.Add(btnBuildExeOnly);
            btnBar.Children.Add(btnBuildInstallerOnly);
            btnBar.Children.Add(btnOpenDistFolder);
            Grid.SetRow(btnBar, 1);
            g.Children.Add(btnBar);

            Border logCard = new Border()
            {
                Background = HexBrush("#030712"),
                BorderBrush = HexBrush("#334155"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12)
            };
            txtBuildLog = new TextBox()
            {
                Background = Brushes.Transparent,
                Foreground = HexBrush("#6EE7B7"),
                BorderThickness = new Thickness(0),
                FontFamily = new FontFamily("Consolas, Lucida Console"),
                FontSize = 12,
                IsReadOnly = true,
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            logCard.Child = txtBuildLog;
            Grid.SetRow(logCard, 2);
            g.Children.Add(logCard);

            return g;
        }

        private Grid BuildNewBrandModal()
        {
            Grid overlay = new Grid() { Background = HexBrush("#99000000"), Visibility = Visibility.Collapsed };
            newBrandCard = new Border()
            {
                Width = 460,
                Background = HexBrush("#1E293B"),
                BorderBrush = HexBrush("#475569"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(20),
                Margin = new Thickness(16),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            ScrollViewer modalScroll = new ScrollViewer()
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock() { Text = "Create New Rebrand", FontSize = 17, FontWeight = FontWeights.Bold, Foreground = HexBrush("#FFFFFF"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) });
            sp.Children.Add(new TextBlock() { Text = "Creates an isolated folder under rebrands/ with auto-generated IDs & files.", FontSize = 11.5, Foreground = HexBrush("#94A3B8"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 14) });

            txtNewBrandAppName = MakeInputBox();
            txtNewBrandId = MakeInputBox();
            txtNewBrandCompany = MakeInputBox();
            cmbNewBrandSource = new ComboBox() { Height = 30, VerticalContentAlignment = VerticalAlignment.Center };

            txtNewBrandAppName.TextChanged += delegate
            {
                txtNewBrandId.Text = SlugifyBrandId(txtNewBrandAppName.Text);
            };

            sp.Children.Add(new TextBlock() { Text = "App Name (e.g. QuickRig)", FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = HexBrush("#CBD5E1"), Margin = new Thickness(0, 0, 0, 4) });
            txtNewBrandAppName.Margin = new Thickness(0, 0, 0, 10);
            sp.Children.Add(txtNewBrandAppName);

            sp.Children.Add(new TextBlock() { Text = "Brand ID / Folder Name (auto-generated lowercase)", FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = HexBrush("#CBD5E1"), Margin = new Thickness(0, 0, 0, 4) });
            txtNewBrandId.Margin = new Thickness(0, 0, 0, 10);
            sp.Children.Add(txtNewBrandId);

            sp.Children.Add(new TextBlock() { Text = "Company / Creator Name", FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = HexBrush("#CBD5E1"), Margin = new Thickness(0, 0, 0, 4) });
            txtNewBrandCompany.Margin = new Thickness(0, 0, 0, 10);
            sp.Children.Add(txtNewBrandCompany);

            sp.Children.Add(new TextBlock() { Text = "Copy Starter Files From", FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = HexBrush("#CBD5E1"), Margin = new Thickness(0, 0, 0, 4) });
            cmbNewBrandSource.Margin = new Thickness(0, 0, 0, 16);
            sp.Children.Add(cmbNewBrandSource);

            WrapPanel btns = new WrapPanel() { HorizontalAlignment = HorizontalAlignment.Right };
            Button btnCancel = MakeButton("Cancel", "#334155", "#FFFFFF", true);
            btnCancel.Margin = new Thickness(0, 2, 10, 2);
            btnCancel.Click += delegate { modalNewBrand.Visibility = Visibility.Collapsed; };

            Button btnCreate = MakeButton("Create Brand", "#0066FF", "#FFFFFF", false);
            btnCreate.Margin = new Thickness(0, 2, 0, 2);
            btnCreate.Click += delegate { CreateNewBrandFromModal(); };
            btns.Children.Add(btnCancel);
            btns.Children.Add(btnCreate);
            sp.Children.Add(btns);

            modalScroll.Content = sp;
            newBrandCard.Child = modalScroll;
            overlay.Children.Add(newBrandCard);
            return overlay;
        }

        private void OpenNewBrandModal()
        {
            cmbNewBrandSource.Items.Clear();
            if (Directory.Exists(Path.Combine(rebrandsDir, "_template"))) cmbNewBrandSource.Items.Add("_template");
            foreach (object item in cmbBrands.Items) cmbNewBrandSource.Items.Add(item);
            if (cmbNewBrandSource.Items.Count > 0) cmbNewBrandSource.SelectedIndex = 0;

            txtNewBrandAppName.Text = "";
            txtNewBrandId.Text = "";
            txtNewBrandCompany.Text = "";
            modalNewBrand.Visibility = Visibility.Visible;
            txtNewBrandAppName.Focus();
        }

        private void CreateNewBrandFromModal()
        {
            string app = (txtNewBrandAppName.Text ?? "").Trim();
            string id = SlugifyBrandId(string.IsNullOrWhiteSpace(txtNewBrandId.Text) ? app : txtNewBrandId.Text);
            string comp = (txtNewBrandCompany.Text ?? "").Trim();
            if (string.IsNullOrEmpty(app))
            {
                MessageBox.Show("Please enter an App Name.", "Missing Name", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (string.IsNullOrEmpty(comp)) comp = "My Company";

            string destDir = Path.Combine(rebrandsDir, id);
            if (Directory.Exists(destDir))
            {
                MessageBox.Show("A brand folder named '" + id + "' already exists.", "Brand Exists", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string srcFolder = (cmbNewBrandSource.SelectedItem as string) ?? "_template";
            string srcDir = Path.Combine(rebrandsDir, srcFolder);
            if (!Directory.Exists(srcDir))
            {
                MessageBox.Show("Template folder not found: " + srcDir, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                CopyDirectoryRecursive(srcDir, destDir);
                modalNewBrand.Visibility = Visibility.Collapsed;
                LoadBrandList(id);
                txtAppName.Text = app;
                txtCompanyName.Text = comp;
                AutoGenerateFieldsFromAppAndCompany();
                SaveCurrentBrand();
                SetStatus("Created new rebrand folder 'rebrands\\" + id + "\\'!", "#34D399");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to create brand: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static void CopyDirectoryRecursive(string src, string dst)
        {
            Directory.CreateDirectory(dst);
            foreach (string f in Directory.GetFiles(src))
            {
                File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), true);
            }
            foreach (string d in Directory.GetDirectories(src))
            {
                string dirName = Path.GetFileName(d);
                if (string.Equals(dirName, "build", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(dirName, "dist", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                CopyDirectoryRecursive(d, Path.Combine(dst, dirName));
            }
        }

        private void LoadBrandList(string selectBrandFolder)
        {
            isLoadingUi = true;
            try
            {
                activeBrandName = File.Exists(activeBrandFile) ? File.ReadAllText(activeBrandFile, Encoding.UTF8).Trim() : "fleetforge";
                if (string.IsNullOrEmpty(activeBrandName)) activeBrandName = "fleetforge";

                cmbBrands.Items.Clear();
                string[] dirs = Directory.GetDirectories(rebrandsDir);
                Array.Sort(dirs, StringComparer.OrdinalIgnoreCase);
                foreach (string d in dirs)
                {
                    string name = Path.GetFileName(d);
                    if (name.StartsWith("_")) continue;
                    if (File.Exists(Path.Combine(d, "brand.json")))
                    {
                        cmbBrands.Items.Add(name);
                    }
                }

                string target = selectBrandFolder;
                if (string.IsNullOrEmpty(target) || !cmbBrands.Items.Contains(target))
                {
                    target = cmbBrands.Items.Contains(activeBrandName) ? activeBrandName : (cmbBrands.Items.Count > 0 ? cmbBrands.Items[0] as string : null);
                }

                if (!string.IsNullOrEmpty(target))
                {
                    cmbBrands.SelectedItem = target;
                    LoadBrand(target);
                }
            }
            finally
            {
                isLoadingUi = false;
            }
        }

        private void LoadBrand(string folderName)
        {
            currentBrandFolder = folderName;
            string bDir = Path.Combine(rebrandsDir, folderName);

            currentBrand = new BrandConfigModel();
            try
            {
                string bj = Path.Combine(bDir, "brand.json");
                if (File.Exists(bj))
                {
                    BrandConfigModel parsed = jsonSerializer.Deserialize<BrandConfigModel>(File.ReadAllText(bj, Encoding.UTF8));
                    if (parsed != null) currentBrand = parsed;
                }
            }
            catch { }
            if (currentBrand.theme == null) currentBrand.theme = new BrandThemeConfig();
            if (currentBrand.assets == null) currentBrand.assets = new BrandAssetsConfig();

            currentUrls = new AppUrlsModel();
            try
            {
                string uj = Path.Combine(bDir, "app_urls.json");
                if (File.Exists(uj))
                {
                    AppUrlsModel parsedU = jsonSerializer.Deserialize<AppUrlsModel>(File.ReadAllText(uj, Encoding.UTF8));
                    if (parsedU != null) currentUrls = parsedU;
                }
            }
            catch { }

            currentVersion = new BrandVersionModel();
            try
            {
                string vj = Path.Combine(bDir, "data", "version.json");
                if (!File.Exists(vj)) vj = Path.Combine(rootDir, "data", "version.json");
                if (File.Exists(vj))
                {
                    BrandVersionModel parsedV = jsonSerializer.Deserialize<BrandVersionModel>(File.ReadAllText(vj, Encoding.UTF8));
                    if (parsedV != null) currentVersion = parsedV;
                }
            }
            catch { }

            PopulateUiFromModels();
        }

        private void PopulateUiFromModels()
        {
            BrandConfigModel b = currentBrand;
            BrandThemeConfig t = b.theme;
            BrandAssetsConfig a = b.assets;

            bool isActive = string.Equals(currentBrandFolder, activeBrandName, StringComparison.OrdinalIgnoreCase);
            txtActiveBadge.Text = isActive ? "ACTIVE DEFAULT" : "CUSTOM BRAND";
            btnSetActive.IsEnabled = !isActive;
            btnDeleteBrand.IsEnabled = !string.Equals(currentBrandFolder, "fleetforge", StringComparison.OrdinalIgnoreCase);

            txtBrandId.Text = b.brandId ?? "";
            txtAppName.Text = b.appName ?? "";
            txtPart1.Text = b.appNamePart1 ?? "";
            txtPart2.Text = b.appNamePart2 ?? "";
            txtTagline.Text = b.appTagline ?? "";
            txtShortTagline.Text = b.appShortTagline ?? "";
            txtEditionLabel.Text = b.editionLabel ?? "";
            txtAboutEditionSuffix.Text = b.aboutEditionSuffix ?? "";
            txtWelcomeDesc.Text = b.welcomeDescription ?? "";
            txtSplashFooter.Text = b.splashFooterText ?? "";

            txtCompanyName.Text = b.companyName ?? "";
            txtCompanyUpper.Text = b.companyUpper ?? "";
            txtSidebarFooterPrefix.Text = b.sidebarFooterPrefix ?? "";
            txtCopyright.Text = b.copyrightText ?? "";
            txtTrademark.Text = b.trademark ?? "";
            txtLicenseLabel.Text = b.licenseLabel ?? "";
            txtUpdateChannel.Text = b.updateChannelLabel ?? "";
            txtCatalogLib.Text = b.catalogLibraryName ?? "";
            txtEngineName.Text = b.engineName ?? "";
            txtDeliveryMethod.Text = b.deliveryMethodName ?? "";

            txtExeName.Text = b.exeName ?? "";
            txtSetupExeName.Text = b.setupExeName ?? "";
            txtInstallFolder.Text = b.installFolderName ?? "";
            txtTempFolder.Text = b.tempDownloadFolderName ?? "";
            txtRegistryKey.Text = b.registryKeyName ?? "";
            txtShortcutName.Text = b.shortcutName ?? "";
            txtShortcutDesc.Text = b.shortcutDescription ?? "";
            txtMutexName.Text = b.mutexName ?? "";
            txtSetupMutexName.Text = b.setupMutexName ?? "";

            txtSetupWindowTitle.Text = b.setupWindowTitle ?? "";
            txtSetupHeaderTitle.Text = b.setupHeaderTitle ?? "";
            txtSetupHeaderSubtitle.Text = b.setupHeaderSubtitle ?? "";
            txtSetupBadgeText.Text = b.setupBadgeText ?? "";
            txtSetupWelcomeTitle.Text = b.setupWelcomeTitle ?? "";
            txtSetupWelcomeDesc.Text = b.setupWelcomeDescription ?? "";
            txtSetupInfoUrl.Text = b.setupInfoUrl ?? "";

            cmbDefaultTheme.SelectedItem = !string.IsNullOrEmpty(t.defaultTheme) ? t.defaultTheme.ToLowerInvariant() : "system";
            txtBtnCornerRadius.Text = (t.buttonCornerRadius > 0 ? t.buttonCornerRadius : 8).ToString();
            txtCardCornerRadius.Text = (t.cardCornerRadius > 0 ? t.cardCornerRadius : 12).ToString();
            txtFontFamily.Text = t.fontFamily ?? "Segoe UI Variable Text, Segoe UI Variable, Segoe UI, sans-serif";
            chkShowHeroMascot.IsChecked = !t.showHeroMascot.HasValue || t.showHeroMascot.Value;
            chkShowWizardSteps.IsChecked = !t.showWizardSteps.HasValue || t.showWizardSteps.Value;
            chkShowFooterCompany.IsChecked = !t.showSidebarFooterCompany.HasValue || t.showSidebarFooterCompany.Value;

            SetColorField("primaryColor", t.primaryColor);
            SetColorField("primaryHoverColor", t.primaryHoverColor);
            SetColorField("accentVividColor", t.accentVividColor);
            SetColorField("setupAccentColor", t.setupAccentColor);
            SetColorField("sidebarBgLight", t.sidebarBgLight);
            SetColorField("sidebarBgDark", t.sidebarBgDark);
            SetColorField("appBgLight", t.appBgLight);
            SetColorField("appBgDark", t.appBgDark);
            SetColorField("cardBgLight", t.cardBgLight);
            SetColorField("cardBgDark", t.cardBgDark);
            SetColorField("borderLight", t.borderLight);
            SetColorField("borderDark", t.borderDark);
            SetColorField("heroGradientLight1", t.heroGradientLight1);
            SetColorField("heroGradientLight4", t.heroGradientLight4);
            SetColorField("heroBorderLight", t.heroBorderLight);
            SetColorField("heroGradientDark1", t.heroGradientDark1);
            SetColorField("heroGradientDark2", t.heroGradientDark2);
            SetColorField("heroBorderDark", t.heroBorderDark);
            SetColorField("setupHeaderBg", t.setupHeaderBg);
            SetColorField("setupBodyBg", t.setupBodyBg);
            SetColorField("setupCardBg", t.setupCardBg);
            SetColorField("setupFooterBg", t.setupFooterBg);
            SetColorField("setupBadgeColor", t.setupBadgeColor);
            SetColorField("setupBadgeBg", t.setupBadgeBg);

            assetInputs["appIcon"].Text = a.appIcon ?? "appicon.ico";
            assetInputs["brandLogo"].Text = a.brandLogo ?? "brand_cube.png";
            assetInputs["heroMascot"].Text = a.heroMascot ?? "hero_mascot.png";
            assetInputs["heroCatalog"].Text = a.heroCatalog ?? "hero_catalog.png";
            assetInputs["packRecommended"].Text = a.packRecommended ?? "recommended.png";
            assetInputs["packDev"].Text = a.packDev ?? "pack_dev.png";
            assetInputs["packOffice"].Text = a.packOffice ?? "pack_office.png";
            assetInputs["packDesign"].Text = a.packDesign ?? "pack_design.png";
            assetInputs["packMinimal"].Text = a.packMinimal ?? "pack_minimal.png";
            foreach (string k in assetInputs.Keys) RefreshAssetPreview(k);

            txtVerString.Text = currentVersion.version ?? "1.0.0";
            txtVerCode.Text = (currentVersion.versionCode > 0 ? currentVersion.versionCode : 100).ToString();
            txtVerBuildDate.Text = currentVersion.buildDate ?? DateTime.Now.ToString("yyyy-MM-dd");
            txtVerTitle.Text = currentVersion.title ?? "";
            txtVerCompany.Text = currentVersion.company ?? "";
            txtVerWebsite.Text = currentVersion.website ?? "";
            txtVerDownloadUrl.Text = currentVersion.downloadUrl ?? "";
            txtVerChangelog.Text = (currentVersion.changelog != null) ? string.Join(Environment.NewLine, currentVersion.changelog.ToArray()) : "";

            txtUrlCloudSync.Text = currentUrls.cloudSyncUrl ?? "";
            txtUrlUpdateCheck.Text = currentUrls.updateCheckUrl ?? "";
            txtUrlUpdateDownload.Text = currentUrls.updateDownloadUrl ?? "";
            txtUrlRecommended.Text = currentUrls.recommendedAppsUrl ?? "";
            txtUrlCustomApps.Text = currentUrls.customAppsUrl ?? "";
            txtUrlCompanyWeb.Text = currentUrls.companyWebsiteUrl ?? "";
            txtUrlGitHubApi.Text = currentUrls.githubLatestReleaseApiUrl ?? "";
            txtUrlFallbacks.Text = (currentUrls.updateFallbackUrls != null) ? string.Join(Environment.NewLine, currentUrls.updateFallbackUrls.ToArray()) : "";

            UpdateSplitPreview();
            txtBuildSummary.Text = string.Format("Brand '{0}' ({1} v{2}) — Output: rebrands\\{0}\\build\\", currentBrandFolder, b.appName, currentVersion.version);
            SetStatus("Loaded brand '" + currentBrandFolder + "'.", "#94A3B8");
        }

        private bool SaveCurrentBrand()
        {
            if (string.IsNullOrEmpty(currentBrandFolder)) return false;
            try
            {
                BrandConfigModel b = currentBrand ?? new BrandConfigModel();
                if (b.theme == null) b.theme = new BrandThemeConfig();
                if (b.assets == null) b.assets = new BrandAssetsConfig();

                b.brandId = SlugifyBrandId(string.IsNullOrWhiteSpace(txtBrandId.Text) ? currentBrandFolder : txtBrandId.Text);
                b.appName = (txtAppName.Text ?? "").Trim();
                b.appNamePart1 = (txtPart1.Text ?? "").Trim();
                b.appNamePart2 = (txtPart2.Text ?? "").Trim();
                b.appTagline = (txtTagline.Text ?? "").Trim();
                b.appShortTagline = (txtShortTagline.Text ?? "").Trim();
                b.editionLabel = (txtEditionLabel.Text ?? "").Trim();
                b.aboutEditionSuffix = (txtAboutEditionSuffix.Text ?? "").Trim();
                b.welcomeDescription = (txtWelcomeDesc.Text ?? "").Trim();
                b.splashFooterText = (txtSplashFooter.Text ?? "").Trim();

                b.companyName = (txtCompanyName.Text ?? "").Trim();
                b.companyUpper = (txtCompanyUpper.Text ?? "").Trim();
                b.sidebarFooterPrefix = (txtSidebarFooterPrefix.Text ?? "").Trim();
                b.copyrightText = (txtCopyright.Text ?? "").Trim();
                b.trademark = (txtTrademark.Text ?? "").Trim();
                b.licenseLabel = (txtLicenseLabel.Text ?? "").Trim();
                b.updateChannelLabel = (txtUpdateChannel.Text ?? "").Trim();
                b.catalogLibraryName = (txtCatalogLib.Text ?? "").Trim();
                b.engineName = (txtEngineName.Text ?? "").Trim();
                b.deliveryMethodName = (txtDeliveryMethod.Text ?? "").Trim();

                b.exeName = (txtExeName.Text ?? "").Trim();
                b.setupExeName = (txtSetupExeName.Text ?? "").Trim();
                b.installFolderName = (txtInstallFolder.Text ?? "").Trim();
                b.tempDownloadFolderName = (txtTempFolder.Text ?? "").Trim();
                b.registryKeyName = (txtRegistryKey.Text ?? "").Trim();
                b.shortcutName = (txtShortcutName.Text ?? "").Trim();
                b.shortcutDescription = (txtShortcutDesc.Text ?? "").Trim();
                b.mutexName = (txtMutexName.Text ?? "").Trim();
                b.setupMutexName = (txtSetupMutexName.Text ?? "").Trim();

                b.setupWindowTitle = (txtSetupWindowTitle.Text ?? "").Trim();
                b.setupHeaderTitle = (txtSetupHeaderTitle.Text ?? "").Trim();
                b.setupHeaderSubtitle = (txtSetupHeaderSubtitle.Text ?? "").Trim();
                b.setupBadgeText = (txtSetupBadgeText.Text ?? "").Trim();
                b.setupWelcomeTitle = (txtSetupWelcomeTitle.Text ?? "").Trim();
                b.setupWelcomeDescription = (txtSetupWelcomeDesc.Text ?? "").Trim();
                b.setupInfoUrl = (txtSetupInfoUrl.Text ?? "").Trim();

                BrandThemeConfig t = b.theme;
                t.defaultTheme = (cmbDefaultTheme.SelectedItem as string) ?? "system";
                int btnR = 8; int.TryParse(txtBtnCornerRadius.Text, out btnR);
                int crdR = 12; int.TryParse(txtCardCornerRadius.Text, out crdR);
                t.buttonCornerRadius = btnR > 0 ? btnR : 8;
                t.cardCornerRadius = crdR > 0 ? crdR : 12;
                t.fontFamily = (txtFontFamily.Text ?? "").Trim();
                t.showHeroMascot = chkShowHeroMascot.IsChecked == true;
                t.showWizardSteps = chkShowWizardSteps.IsChecked == true;
                t.showSidebarFooterCompany = chkShowFooterCompany.IsChecked == true;

                t.primaryColor = GetColorField("primaryColor", t.primaryColor);
                t.primaryHoverColor = GetColorField("primaryHoverColor", t.primaryHoverColor);
                t.accentVividColor = GetColorField("accentVividColor", t.accentVividColor);
                t.setupAccentColor = GetColorField("setupAccentColor", t.setupAccentColor);
                t.sidebarBgLight = GetColorField("sidebarBgLight", t.sidebarBgLight);
                t.sidebarBgDark = GetColorField("sidebarBgDark", t.sidebarBgDark);
                t.appBgLight = GetColorField("appBgLight", t.appBgLight);
                t.appBgDark = GetColorField("appBgDark", t.appBgDark);
                t.cardBgLight = GetColorField("cardBgLight", t.cardBgLight);
                t.cardBgDark = GetColorField("cardBgDark", t.cardBgDark);
                t.borderLight = GetColorField("borderLight", t.borderLight);
                t.borderDark = GetColorField("borderDark", t.borderDark);
                t.heroGradientLight1 = GetColorField("heroGradientLight1", t.heroGradientLight1);
                t.heroGradientLight4 = GetColorField("heroGradientLight4", t.heroGradientLight4);
                t.heroBorderLight = GetColorField("heroBorderLight", t.heroBorderLight);
                t.heroGradientDark1 = GetColorField("heroGradientDark1", t.heroGradientDark1);
                t.heroGradientDark2 = GetColorField("heroGradientDark2", t.heroGradientDark2);
                t.heroBorderDark = GetColorField("heroBorderDark", t.heroBorderDark);
                t.setupHeaderBg = GetColorField("setupHeaderBg", t.setupHeaderBg);
                t.setupBodyBg = GetColorField("setupBodyBg", t.setupBodyBg);
                t.setupCardBg = GetColorField("setupCardBg", t.setupCardBg);
                t.setupFooterBg = GetColorField("setupFooterBg", t.setupFooterBg);
                t.setupBadgeColor = GetColorField("setupBadgeColor", t.setupBadgeColor);
                t.setupBadgeBg = GetColorField("setupBadgeBg", t.setupBadgeBg);

                b.assets.appIcon = assetInputs["appIcon"].Text.Trim();
                b.assets.brandLogo = assetInputs["brandLogo"].Text.Trim();
                b.assets.heroMascot = assetInputs["heroMascot"].Text.Trim();
                b.assets.heroCatalog = assetInputs["heroCatalog"].Text.Trim();
                b.assets.packRecommended = assetInputs["packRecommended"].Text.Trim();
                b.assets.packDev = assetInputs["packDev"].Text.Trim();
                b.assets.packOffice = assetInputs["packOffice"].Text.Trim();
                b.assets.packDesign = assetInputs["packDesign"].Text.Trim();
                b.assets.packMinimal = assetInputs["packMinimal"].Text.Trim();

                string bDir = Path.Combine(rebrandsDir, currentBrandFolder);
                string dataDir = Path.Combine(bDir, "data");
                if (!Directory.Exists(dataDir)) Directory.CreateDirectory(dataDir);

                File.WriteAllText(Path.Combine(bDir, "brand.json"), PrettyJson(jsonSerializer.Serialize(b)), Encoding.UTF8);

                AppUrlsModel u = currentUrls ?? new AppUrlsModel();
                u.cloudSyncUrl = (txtUrlCloudSync.Text ?? "").Trim();
                u.updateCheckUrl = (txtUrlUpdateCheck.Text ?? "").Trim();
                u.updateDownloadUrl = (txtUrlUpdateDownload.Text ?? "").Trim();
                u.recommendedAppsUrl = (txtUrlRecommended.Text ?? "").Trim();
                u.customAppsUrl = (txtUrlCustomApps.Text ?? "").Trim();
                u.companyWebsiteUrl = (txtUrlCompanyWeb.Text ?? "").Trim();
                u.githubLatestReleaseApiUrl = (txtUrlGitHubApi.Text ?? "").Trim();
                u.updateFallbackUrls = new List<string>();
                foreach (string line in (txtUrlFallbacks.Text ?? "").Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (!string.IsNullOrWhiteSpace(line)) u.updateFallbackUrls.Add(line.Trim());
                }
                File.WriteAllText(Path.Combine(bDir, "app_urls.json"), PrettyJson(jsonSerializer.Serialize(u)), Encoding.UTF8);

                BrandVersionModel v = currentVersion ?? new BrandVersionModel();
                v.version = (txtVerString.Text ?? "1.0.0").Trim();
                int vc = 100; int.TryParse(txtVerCode.Text, out vc);
                v.versionCode = vc > 0 ? vc : 100;
                v.buildDate = (txtVerBuildDate.Text ?? "").Trim();
                v.title = (txtVerTitle.Text ?? "").Trim();
                v.company = (txtVerCompany.Text ?? "").Trim();
                v.website = (txtVerWebsite.Text ?? "").Trim();
                v.downloadUrl = (txtVerDownloadUrl.Text ?? "").Trim();
                v.changelog = new List<string>();
                foreach (string line in (txtVerChangelog.Text ?? "").Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (!string.IsNullOrWhiteSpace(line)) v.changelog.Add(line.Trim());
                }
                File.WriteAllText(Path.Combine(dataDir, "version.json"), PrettyJson(jsonSerializer.Serialize(v)), Encoding.UTF8);

                txtBrandId.Text = b.brandId;
                txtBuildSummary.Text = string.Format("Brand '{0}' ({1} v{2}) — Output: rebrands\\{0}\\build\\", currentBrandFolder, b.appName, v.version);
                SyncBrandTools(currentBrandFolder);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to save brand configuration:\n\n" + ex.Message, "Save Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        private void SetCurrentAsActiveBrand()
        {
            if (string.IsNullOrEmpty(currentBrandFolder)) return;
            try
            {
                File.WriteAllText(activeBrandFile, currentBrandFolder + Environment.NewLine, Encoding.UTF8);
                activeBrandName = currentBrandFolder;
                PopulateUiFromModels();
                SetStatus("'" + currentBrandFolder + "' is now the active default brand.", "#34D399");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not set active brand: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OpenSelectedBrandFolder()
        {
            if (string.IsNullOrEmpty(currentBrandFolder)) return;
            string dir = Path.Combine(rebrandsDir, currentBrandFolder);
            try { if (Directory.Exists(dir)) Process.Start("explorer.exe", dir); } catch { }
        }

        private void DeleteSelectedBrand()
        {
            if (string.IsNullOrEmpty(currentBrandFolder) || string.Equals(currentBrandFolder, "fleetforge", StringComparison.OrdinalIgnoreCase))
                return;

            MessageBoxResult res = MessageBox.Show(
                "Delete rebrand folder 'rebrands\\" + currentBrandFolder + "' permanently?",
                "Confirm Delete Brand",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (res != MessageBoxResult.Yes) return;

            try
            {
                Directory.Delete(Path.Combine(rebrandsDir, currentBrandFolder), true);
                if (string.Equals(activeBrandName, currentBrandFolder, StringComparison.OrdinalIgnoreCase))
                {
                    File.WriteAllText(activeBrandFile, "fleetforge" + Environment.NewLine, Encoding.UTF8);
                }
                LoadBrandList(null);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to delete brand: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void StartBrandBuild(string mode)
        {
            if (isBuilding || string.IsNullOrEmpty(currentBrandFolder)) return;

            string psScript = Path.Combine(rootDir, "RebrandStudio", "scripts", "Build-Brand.ps1");
            if (!File.Exists(psScript)) psScript = Path.Combine(rootDir, "scripts", "Build-Brand.ps1");
            if (!File.Exists(psScript))
            {
                MessageBox.Show("Build script missing: " + psScript, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            isBuilding = true;
            SetBuildControlsEnabled(false);
            txtBuildLog.Clear();
            txtBuildLog.AppendText("=== Starting build for brand '" + currentBrandFolder + "' (Mode: " + mode + ") ===" + Environment.NewLine);
            badgeBuildStatus.Background = HexBrush("#92400E");
            txtBuildStatusPill.Text = "BUILDING...";
            txtBuildStatusPill.Foreground = HexBrush("#FDE68A");
            SetStatus("Compiling brand '" + currentBrandFolder + "'...", "#FBBF24");

            string brandArg = currentBrandFolder;
            ThreadPool.QueueUserWorkItem(delegate
            {
                int exitCode = -1;
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo(
                        "powershell.exe",
                        string.Format("-NoProfile -ExecutionPolicy Bypass -File \"{0}\" -BrandId \"{1}\" -Mode {2}", psScript, brandArg, mode));
                    psi.WorkingDirectory = rootDir;
                    psi.CreateNoWindow = true;
                    psi.UseShellExecute = false;
                    psi.RedirectStandardOutput = true;
                    psi.RedirectStandardError = true;

                    using (Process p = new Process())
                    {
                        p.StartInfo = psi;
                        p.OutputDataReceived += delegate(object s, DataReceivedEventArgs e)
                        {
                            if (e.Data != null) AppendBuildLogLine(e.Data);
                        };
                        p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e)
                        {
                            if (e.Data != null) AppendBuildLogLine("[ERR] " + e.Data);
                        };
                        p.Start();
                        p.BeginOutputReadLine();
                        p.BeginErrorReadLine();
                        p.WaitForExit();
                        exitCode = p.ExitCode;
                    }
                }
                catch (Exception ex)
                {
                    AppendBuildLogLine("[EXCEPTION] " + ex.Message);
                }

                Dispatcher.Invoke(new Action(delegate
                {
                    isBuilding = false;
                    SetBuildControlsEnabled(true);
                    if (exitCode == 0)
                    {
                        badgeBuildStatus.Background = HexBrush("#064E3B");
                        txtBuildStatusPill.Text = "SUCCEEDED";
                        txtBuildStatusPill.Foreground = HexBrush("#34D399");
                        AppendBuildLogLine(Environment.NewLine + "[DONE] Build ready in: rebrands\\" + brandArg + "\\build\\");
                        SetStatus("Build succeeded for '" + brandArg + "' -> rebrands\\" + brandArg + "\\build\\", "#34D399");
                    }
                    else
                    {
                        badgeBuildStatus.Background = HexBrush("#7F1D1D");
                        txtBuildStatusPill.Text = "FAILED (" + exitCode + ")";
                        txtBuildStatusPill.Foreground = HexBrush("#FECACA");
                        SetStatus("Build failed with exit code " + exitCode, "#F87171");
                    }
                }));
            });
        }

        private void AppendBuildLogLine(string line)
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                txtBuildLog.AppendText(line + Environment.NewLine);
                txtBuildLog.ScrollToEnd();
            }));
        }

        private void SetBuildControlsEnabled(bool enabled)
        {
            btnBuildAll.IsEnabled = enabled;
            btnBuildExeOnly.IsEnabled = enabled;
            btnBuildInstallerOnly.IsEnabled = enabled;
            btnSaveAndBuild.IsEnabled = enabled;
            cmbBrands.IsEnabled = enabled;
        }

        private void SetStatus(string msg, string colorHex)
        {
            if (txtBottomStatus != null)
            {
                txtBottomStatus.Text = msg;
                txtBottomStatus.Foreground = HexBrush(colorHex);
            }
        }

        private static string PrettyJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return json;
            StringBuilder sb = new StringBuilder();
            bool inQuotes = false;
            int indent = 0;
            for (int i = 0; i < json.Length; i++)
            {
                char ch = json[i];
                if (ch == '"' && (i == 0 || json[i - 1] != '\\')) inQuotes = !inQuotes;
                if (!inQuotes)
                {
                    if (ch == '{' || ch == '[')
                    {
                        sb.Append(ch);
                        sb.AppendLine();
                        indent++;
                        sb.Append(new string(' ', indent * 2));
                    }
                    else if (ch == '}' || ch == ']')
                    {
                        sb.AppendLine();
                        indent = Math.Max(0, indent - 1);
                        sb.Append(new string(' ', indent * 2));
                        sb.Append(ch);
                    }
                    else if (ch == ',')
                    {
                        sb.Append(ch);
                        sb.AppendLine();
                        sb.Append(new string(' ', indent * 2));
                    }
                    else if (ch == ':')
                    {
                        sb.Append(": ");
                    }
                    else if (!char.IsWhiteSpace(ch))
                    {
                        sb.Append(ch);
                    }
                }
                else
                {
                    sb.Append(ch);
                }
            }
            return sb.ToString();
        }
    }
}
