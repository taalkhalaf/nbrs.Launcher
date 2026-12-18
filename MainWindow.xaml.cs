using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using nbrs.Launcher.Services;

namespace nbrs.Launcher;

public class LauncherSettings
{
    public string LayoutStyle { get; set; } = "honeycomb"; // orbital | honeycomb
    public string Theme { get; set; } = "cyan";
    public bool SilentInstall { get; set; } = true;
    public bool SilentUpdate { get; set; } = false;
    public string InstallRootPath { get; set; } = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "nbrs");
    public Dictionary<string, string> CustomExePaths { get; set; } = new();
}

public class OrbitNode
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string ArabicName { get; set; } = "";
    public string GitHubOwner { get; set; } = "taalkhalaf";
    public string GitHubRepo { get; set; } = "";
    public string FolderName { get; set; } = "";
    public string[] CandidateFolders { get; set; } = Array.Empty<string>();
    public string[] CandidateExes { get; set; } = Array.Empty<string>();
    public string InstalledExePath { get; set; } = "";
    public string Version { get; set; } = "";
    public string LatestVersion { get; set; } = "";
    public string DownloadUrl { get; set; } = "";
    public string AssetName { get; set; } = "";
    public bool IsInstalled { get; set; }
    public bool HasUpdate { get; set; }
    public bool IsSystemNode { get; set; }
    public string Source => string.IsNullOrEmpty(GitHubRepo) ? "محلي" : "GitHub";
    public string SourcePath => string.IsNullOrEmpty(GitHubRepo) ? FolderName : $"github.com/{GitHubOwner}/{GitHubRepo}";
    public string Summary { get; set; } = "";
    public List<string> Features { get; set; } = new();
    public double AngleDeg { get; set; }
    public string IconData { get; set; } = "";
}

public partial class MainWindow : Window
{
    private const double CenterX = 480;
    private const double CenterY = 360;
    private const double OrbitRadius = 155;
    private const double NodeSize = 78;

    private readonly List<OrbitNode> _nodes;
    private OrbitNode? _selectedNode;
    private bool _isExpanded = false;
    private bool _isBusy = false;
    private LauncherSettings _settings = new();
    private GitHubReleaseInfo? _launcherLatestRelease;

    private Point _dragStart;
    private bool _isDragging;

    private Color _themePrimary = (Color)ColorConverter.ConvertFromString("#38BDF8");
    private Color _themeSecondary = (Color)ColorConverter.ConvertFromString("#A855F7");

    public MainWindow()
    {
        InitializeComponent();
        LoadSettings();

        _nodes = new List<OrbitNode>
        {
            new()
            {
                Id = "nbrsplayer",
                Name = "nbrsplayer",
                ArabicName = "مشغل الفيديو",
                GitHubRepo = "nbrsplayer-releases",
                FolderName = "nbrsplayer",
                CandidateFolders = new[] { "nbrsplayer", "MyPlayer", "nbrs.Player" },
                CandidateExes = new[] { "nbrsplayer.exe", "MyPlayer.exe", "nbrs.Player.exe" },
                LatestVersion = "1.2.0",
                DownloadUrl = "https://github.com/taalkhalaf/nbrsplayer-releases/releases/download/v1.2.0/nbrsplayer-Setup-1.2.0.exe",
                AssetName = "nbrsplayer-Setup-1.2.0.exe",
                Summary = "مشغل فيديو احترافي مجاني لويندوز مع تسريع عتادي، دعم الترجمة العربية، وتحديثات رسمية.",
                Features = new() { "• تشغيل عالي الدقة مع استهلاك منخفض", "• تحقق أمني SHA-256 للتحديثات", "• اختصارات سريعة للتحكم" },
                AngleDeg = -152,
                IconData = "M4,6 C4,4.9 4.9,4 6,4 L26,4 C27.1,4 28,4.9 28,6 L28,22 C28,23.1 27.1,24 26,24 L6,24 C4.9,24 4,23.1 4,22 Z M13,9.5 L21,14 L13,18.5 Z"
            },
            new()
            {
                Id = "nbrsflow",
                Name = "nbrsflow",
                ArabicName = "مدير التحميلات والملفات",
                GitHubRepo = "nbrsflow",
                FolderName = "nbrsflow",
                CandidateFolders = new[] { "nbrsflow", "nbrs.Flow" },
                CandidateExes = new[] { "nbrsflow.exe", "nbrs.Flow.exe" },
                LatestVersion = "0.2.12",
                DownloadUrl = "https://github.com/taalkhalaf/nbrsflow/releases/download/v0.2.12/nbrsflow-setup-0.2.12.exe",
                AssetName = "nbrsflow-setup-0.2.12.exe",
                Summary = "مدير تحميلات سريع يعتمد على aria2 مع مستعرض ملفات مزدوج اللوحة يدعم العربية (RTL) والإنجليزية.",
                Features = new() { "• محرك aria2 لتسريع التحميل", "• مستعرض ملفات بلوحتين (Dual-Pane)", "• دعم كامل للواجهة العربية RTL" },
                AngleDeg = -28,
                IconData = "M16,4 L16,18 M10,13 L16,19 L22,13 M6,22 L26,22"
            },
            new()
            {
                Id = "nbrsdrop",
                Name = "nbrs.Drop",
                ArabicName = "مشاركة ونقل الملفات",
                GitHubRepo = "nbrs.Drop",
                FolderName = "nbrs.Drop",
                CandidateFolders = new[] { "nbrs.Drop", "nbrsDrop" },
                CandidateExes = new[] { "nbrs.Drop.App.exe", "nbrs.Drop.exe" },
                LatestVersion = "1.0.0",
                DownloadUrl = "https://github.com/taalkhalaf/nbrs.Drop/releases/download/v1.0.0/nbrs.Drop-v1.0.0-win-x64-portable.zip",
                AssetName = "nbrs.Drop-v1.0.0-win-x64-portable.zip",
                Summary = "أداة سريعة لإرسال واستقبال الملفات بسلاسة بين الأجهزة مع دعم النسخة المحمولة والمثبتة.",
                Features = new() { "• نقل سريع ومباشر للملفات", "• يتوفر بنسخة محمولة Portable ZIP", "• واجهة خفيفة وسهلة الاستخدام" },
                AngleDeg = 22,
                IconData = "M4,7 C4,5.9 4.9,5 6,5 L12,5 L14,8 L26,8 C27.1,8 28,8.9 28,10 L28,22 C28,23.1 27.1,24 26,24 L6,24 C4.9,24 4,23.1 4,22 Z"
            },
            new()
            {
                Id = "nbrstype",
                Name = "nbrstype",
                ArabicName = "الكيبورد الذكي",
                GitHubRepo = "nbrstype",
                FolderName = "nbrstype",
                CandidateFolders = new[] { "nbrstype", "nbrs.Type" },
                CandidateExes = new[] { "nbrstype.exe", "nbrs.Type.exe" },
                Summary = "تطبيق الكتابة والكيبورد الافتراضي من منظومة nbrs (جارٍ تجهيز الإصدار الرسمي على GitHub).",
                Features = new() { "• دعم اللغتين العربية والإنجليزية", "• تكامل مع برامج nbrs", "• يتعرف عليه اللانشر تلقائياً عند وجوده" },
                AngleDeg = 158,
                IconData = "M3,8 C3,6.9 3.9,6 5,6 L27,6 C28.1,6 29,6.9 29,8 L29,20 C29,21.1 28.1,22 27,22 L5,22 C3.9,22 3,21.1 3,20 Z M7,10 L9,10 M12,10 L14,10 M17,10 L19,10 M22,10 L24,10 M9,17 L23,17"
            },
            new()
            {
                Id = "support",
                Name = "Support & Issues",
                ArabicName = "الدعم والبلاغات",
                IsSystemNode = true,
                Version = "GitHub Issues",
                Summary = "فتح صفحة البلاغات أو إرسال تقارير الأعطال من مجلد السجلات الموحد لجميع برامج nbrs.",
                Features = new() { "• فتح GitHub Issues للتطبيق المختار", "• تجميع ملفات السجلات من nbrs\\logs", "• فحص حالة التثبيت والمسارات" },
                AngleDeg = 124,
                IconData = "M16,4 A12,12 0 1,0 16,28 A12,12 0 1,0 16,4 Z M13,12 C13,10.3 14.3,9 16,9 C17.7,9 19,10.3 19,12 C19,13.5 17.5,14.2 16,15.5 L16,17.5 M16,21 L16,22"
            }
        };

        DetectInstalledApps();
        ApplyTheme(_settings.Theme);
        ApplyLayoutChrome();
        SyncSettingsUI();
        StartSciFiAnimations();
        UpdateExpandedVisibility();

        Loaded += async (_, _) => await RefreshCatalogFromGitHubAsync();
    }

    private string SettingsFilePath => System.IO.Path.Combine(_settings.InstallRootPath, "nbrs.Launcher", "launcher_settings.json");

    private void LoadSettings()
    {
        try
        {
            if (File.Exists(SettingsFilePath))
            {
                var json = File.ReadAllText(SettingsFilePath);
                var loaded = JsonSerializer.Deserialize<LauncherSettings>(json);
                if (loaded != null) _settings = loaded;
            }
        }
        catch { }
    }

    private void SaveSettings()
    {
        try
        {
            var dir = System.IO.Path.GetDirectoryName(SettingsFilePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(SettingsFilePath, JsonSerializer.Serialize(_settings, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }

    private async Task RefreshCatalogFromGitHubAsync()
    {
        foreach (var node in _nodes.Where(n => !n.IsSystemNode && !string.IsNullOrEmpty(n.GitHubRepo)))
        {
            var rel = await AppCatalogService.FetchLatestReleaseAsync(node.GitHubOwner, node.GitHubRepo);
            if (rel != null)
            {
                if (!string.IsNullOrEmpty(rel.LatestVersion)) node.LatestVersion = rel.LatestVersion;
                if (!string.IsNullOrEmpty(rel.DownloadUrl)) node.DownloadUrl = rel.DownloadUrl;
                if (!string.IsNullOrEmpty(rel.AssetName)) node.AssetName = rel.AssetName;
            }
        }

        _launcherLatestRelease = await AppCatalogService.FetchLatestReleaseAsync("taalkhalaf", "nbrs.Launcher");
        DetectInstalledApps();
        if (_isExpanded) RenderOrbit();
    }

    private void DetectInstalledApps()
    {
        foreach (var node in _nodes)
        {
            if (node.IsSystemNode) continue;
            _settings.CustomExePaths.TryGetValue(node.Id, out var savedPath);
            var folders = node.CandidateFolders.Length > 0 ? node.CandidateFolders : new[] { node.FolderName };
            var (exePath, regVersion) = AppCatalogService.FindInstalledExecutable(
                _settings.InstallRootPath, node.Name, folders, node.CandidateExes, savedPath);

            if (!string.IsNullOrEmpty(exePath))
            {
                node.IsInstalled = true;
                node.InstalledExePath = exePath;
                string detectedVer = AppCatalogService.ReadExeVersion(exePath);
                if (string.IsNullOrEmpty(detectedVer)) detectedVer = regVersion;
                node.Version = string.IsNullOrEmpty(detectedVer) ? node.LatestVersion : detectedVer;
                node.HasUpdate = !string.IsNullOrEmpty(node.LatestVersion) &&
                                 AppCatalogService.IsNewerVersion(node.LatestVersion, node.Version);
            }
            else
            {
                node.IsInstalled = false;
                node.InstalledExePath = "";
                node.Version = node.LatestVersion;
                node.HasUpdate = false;
            }
        }
    }

    private void StartSciFiAnimations()
    {
        OuterHudRotate.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, 360, TimeSpan.FromSeconds(36))
        {
            RepeatBehavior = RepeatBehavior.Forever
        });
        InnerHudRotate.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(360, 0, TimeSpan.FromSeconds(22))
        {
            RepeatBehavior = RepeatBehavior.Forever
        });
        HubShadow.BeginAnimation(DropShadowEffect.OpacityProperty, new DoubleAnimation(0.55, 0.95, TimeSpan.FromSeconds(2.2))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        });
        HexHubShadow.BeginAnimation(DropShadowEffect.OpacityProperty, new DoubleAnimation(0.55, 0.95, TimeSpan.FromSeconds(2.2))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        });
    }

    private void SyncSettingsUI()
    {
        LayoutStyleCombo.SelectedIndex = _settings.LayoutStyle == "honeycomb" ? 1 : 0;
        InstallRootBox.Text = _settings.InstallRootPath;
        SilentInstallCheck.IsChecked = _settings.SilentInstall;
        SilentUpdateCheck.IsChecked = _settings.SilentUpdate;
        ThemeCombo.SelectedIndex = _settings.Theme switch
        {
            "violet" => 1,
            "emerald" => 2,
            _ => 0
        };
    }

    private void ApplyTheme(string theme)
    {
        _settings.Theme = theme;
        (_themePrimary, _themeSecondary) = theme switch
        {
            "violet" => ((Color)ColorConverter.ConvertFromString("#C084FC"), (Color)ColorConverter.ConvertFromString("#F472B6")),
            "emerald" => ((Color)ColorConverter.ConvertFromString("#34D399"), (Color)ColorConverter.ConvertFromString("#38BDF8")),
            _ => ((Color)ColorConverter.ConvertFromString("#38BDF8"), (Color)ColorConverter.ConvertFromString("#A855F7"))
        };

        HaloStop1.Color = _themePrimary;
        HaloStop2.Color = _themeSecondary;
        HubShadow.Color = _themePrimary;
        SphereStop1.Color = Color.FromArgb(0x88, _themePrimary.R, _themePrimary.G, _themePrimary.B);

        HexHaloStop1.Color = _themePrimary;
        HexHaloStop2.Color = _themeSecondary;
        HexHubShadow.Color = _themePrimary;
        HexSphereStop1.Color = Color.FromArgb(0x88, _themePrimary.R, _themePrimary.G, _themePrimary.B);

        if (_isExpanded) RenderOrbit();
    }

    private void ApplyLayoutChrome()
    {
        bool isHex = _settings.LayoutStyle == "honeycomb";
        HubCircleVisual.Visibility = isHex ? Visibility.Collapsed : Visibility.Visible;
        HubHexVisual.Visibility = isHex ? Visibility.Visible : Visibility.Collapsed;

        MainOrbitRing.Visibility = isHex ? Visibility.Collapsed : Visibility.Visible;
        DashedOrbitRing.Visibility = isHex ? Visibility.Collapsed : Visibility.Visible;
        InnerHudRing.Visibility = isHex ? Visibility.Collapsed : Visibility.Visible;

        Canvas.SetTop(HubActionsBar, isHex ? 138 : 224);
    }

    private void UpdateExpandedVisibility()
    {
        HubHintText.Text = _isExpanded ? "اضغط للإخفاء" : "اضغط للفتح";
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

        if (_isExpanded)
        {
            OrbitBackdrop.Visibility = Visibility.Visible;
            OrbitSystemContainer.Visibility = Visibility.Visible;
            RenderOrbit();

            OrbitBackdrop.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)));
            OrbitSystemContainer.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(240)));
            OrbitScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.72, 1.0, TimeSpan.FromMilliseconds(260)) { EasingFunction = ease });
            OrbitScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.72, 1.0, TimeSpan.FromMilliseconds(260)) { EasingFunction = ease });
        }
        else
        {
            GlassSidePanel.Visibility = Visibility.Collapsed;
            var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(180));
            fadeOut.Completed += (_, _) =>
            {
                if (!_isExpanded)
                {
                    OrbitBackdrop.Visibility = Visibility.Collapsed;
                    OrbitSystemContainer.Visibility = Visibility.Collapsed;
                }
            };
            OrbitBackdrop.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(180)));
            OrbitSystemContainer.BeginAnimation(OpacityProperty, fadeOut);
            OrbitScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.0, 0.72, TimeSpan.FromMilliseconds(180)) { EasingFunction = ease });
            OrbitScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.0, 0.72, TimeSpan.FromMilliseconds(180)) { EasingFunction = ease });
        }
    }

    private (double x, double y) PolarToCartesian(double cx, double cy, double radius, double angleDeg)
    {
        double rad = angleDeg * Math.PI / 180.0;
        return (cx + radius * Math.Cos(rad), cy + radius * Math.Sin(rad));
    }

    private void RenderOrbit()
    {
        ApplyLayoutChrome();
        LinesLayer.Children.Clear();
        NodesLayer.Children.Clear();
        SubOrbitLayer.Children.Clear();

        if (_settings.LayoutStyle == "honeycomb")
        {
            RenderHoneycomb();
            return;
        }

        foreach (var node in _nodes)
        {
            bool isSelected = _selectedNode?.Id == node.Id;
            var (nx, ny) = PolarToCartesian(CenterX, CenterY, OrbitRadius, node.AngleDeg);
            var (innerX, innerY) = PolarToCartesian(CenterX, CenterY, 72, node.AngleDeg);

            LinesLayer.Children.Add(new Line
            {
                X1 = innerX,
                Y1 = innerY,
                X2 = nx,
                Y2 = ny,
                Stroke = isSelected
                    ? new SolidColorBrush(Color.FromArgb(0xBB, _themePrimary.R, _themePrimary.G, _themePrimary.B))
                    : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4094A3B8")),
                StrokeThickness = isSelected ? 1.8 : 1.0
            });

            var dot = new Ellipse
            {
                Width = 6,
                Height = 6,
                Fill = isSelected
                    ? new SolidColorBrush(_themePrimary)
                    : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#88CBD5E1"))
            };
            Canvas.SetLeft(dot, innerX - 3);
            Canvas.SetTop(dot, innerY - 3);
            LinesLayer.Children.Add(dot);

            if (isSelected)
            {
                var pulse = new Ellipse
                {
                    Width = 8,
                    Height = 8,
                    Fill = Brushes.White,
                    Effect = new DropShadowEffect { Color = _themePrimary, BlurRadius = 12, ShadowDepth = 0, Opacity = 1 }
                };
                LinesLayer.Children.Add(pulse);
                pulse.BeginAnimation(Canvas.LeftProperty, new DoubleAnimation(innerX - 4, nx - 4, TimeSpan.FromSeconds(1.1)) { RepeatBehavior = RepeatBehavior.Forever });
                pulse.BeginAnimation(Canvas.TopProperty, new DoubleAnimation(innerY - 4, ny - 4, TimeSpan.FromSeconds(1.1)) { RepeatBehavior = RepeatBehavior.Forever });
            }

            var nodeGrid = new Grid { Width = NodeSize, Height = NodeSize, Cursor = Cursors.Hand };

            if (isSelected)
            {
                nodeGrid.Children.Add(new Ellipse
                {
                    Margin = new Thickness(-4),
                    Stroke = new SolidColorBrush(_themePrimary),
                    StrokeThickness = 2.2,
                    Effect = new DropShadowEffect { Color = _themePrimary, BlurRadius = 20, ShadowDepth = 0, Opacity = 0.85 }
                });
            }

            nodeGrid.Children.Add(new Ellipse
            {
                Stroke = isSelected
                    ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E0F2FE"))
                    : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#66CBD5E1")),
                StrokeThickness = 1.2,
                Fill = new RadialGradientBrush(
                    isSelected ? Color.FromArgb(0x88, _themePrimary.R, _themePrimary.G, _themePrimary.B) : (Color)ColorConverter.ConvertFromString("#55334155"),
                    (Color)ColorConverter.ConvertFromString("#CC0F172A"))
            });

            var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            stack.Children.Add(new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(node.IconData),
                Stroke = Brushes.White,
                StrokeThickness = 1.8,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Width = 24,
                Height = 24,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 4)
            });
            stack.Children.Add(new TextBlock
            {
                Text = node.IsSystemNode ? "الدعم" : (node.IsInstalled ? "مثبّت" : (string.IsNullOrEmpty(node.DownloadUrl) ? "قريباً" : "غير مثبّت")),
                FontSize = 9.5,
                Foreground = node.IsInstalled
                    ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#86EFAC"))
                    : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#CBD5E1")),
                HorizontalAlignment = HorizontalAlignment.Center
            });
            nodeGrid.Children.Add(stack);

            if (node.IsInstalled && node.HasUpdate)
            {
                nodeGrid.Children.Add(new Ellipse
                {
                    Width = 10,
                    Height = 10,
                    Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F59E0B")),
                    Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A")),
                    StrokeThickness = 1.5,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, 5, 5, 0)
                });
            }

            nodeGrid.MouseLeftButtonUp += (_, _) =>
            {
                _selectedNode = (_selectedNode?.Id == node.Id) ? null : node;
                RenderOrbit();
            };

            Canvas.SetLeft(nodeGrid, nx - NodeSize / 2);
            Canvas.SetTop(nodeGrid, ny - NodeSize / 2);
            NodesLayer.Children.Add(nodeGrid);

            var labelPill = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EB0B101B")),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(isSelected ? "#AA38BDF8" : "#4494A3B8")),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(9, 3, 9, 3),
                HorizontalAlignment = HorizontalAlignment.Center,
                Child = new TextBlock
                {
                    Text = node.ArabicName,
                    FontSize = 11,
                    FontWeight = isSelected ? FontWeights.Bold : FontWeights.Medium,
                    Foreground = Brushes.White
                }
            };

            var labelHost = new Grid { Width = 150, IsHitTestVisible = false };
            labelHost.Children.Add(labelPill);
            bool placeAbove = isSelected && node.AngleDeg > 0;
            Canvas.SetLeft(labelHost, nx - 75);
            Canvas.SetTop(labelHost, placeAbove ? (ny - NodeSize / 2 - 28) : (ny + NodeSize / 2 + 6));
            NodesLayer.Children.Add(labelHost);

            if (isSelected)
            {
                RenderSelectedSubOrbit(node, nx, ny);
            }
        }
    }

    private PointCollection CreateHexPoints(double width, double height, double inset = 0)
    {
        double w = width - inset * 2;
        double h = height - inset * 2;
        double cx = width / 2;
        double cy = height / 2;
        return new PointCollection
        {
            new Point(cx, inset),
            new Point(cx + w / 2, cy - h / 4),
            new Point(cx + w / 2, cy + h / 4),
            new Point(cx, height - inset),
            new Point(cx - w / 2, cy + h / 4),
            new Point(cx - w / 2, cy - h / 4)
        };
    }

    private void RenderHoneycomb()
    {
        double[] hexAngles = { -120, -60, 0, 120, 180 };
        double hexDistance = 136;
        double hexW = 104;
        double hexH = 120;

        for (int i = 0; i < _nodes.Count && i < hexAngles.Length; i++)
        {
            var node = _nodes[i];
            double angle = hexAngles[i];
            bool isSelected = _selectedNode?.Id == node.Id;
            var (nx, ny) = PolarToCartesian(CenterX, CenterY, hexDistance, angle);
            var (innerX, innerY) = PolarToCartesian(CenterX, CenterY, 68, angle);

            LinesLayer.Children.Add(new Line
            {
                X1 = innerX,
                Y1 = innerY,
                X2 = nx,
                Y2 = ny,
                Stroke = isSelected
                    ? new SolidColorBrush(Color.FromArgb(0xCC, _themePrimary.R, _themePrimary.G, _themePrimary.B))
                    : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4094A3B8")),
                StrokeThickness = isSelected ? 2.0 : 1.0
            });

            var hexGrid = new Grid { Width = hexW, Height = hexH, Cursor = Cursors.Hand };

            if (isSelected)
            {
                hexGrid.Children.Add(new Polygon
                {
                    Points = CreateHexPoints(hexW, hexH, -3),
                    Stroke = new SolidColorBrush(_themePrimary),
                    StrokeThickness = 2.4,
                    Effect = new DropShadowEffect { Color = _themePrimary, BlurRadius = 20, ShadowDepth = 0, Opacity = 0.85 }
                });
            }

            hexGrid.Children.Add(new Polygon
            {
                Points = CreateHexPoints(hexW, hexH, 1),
                Stroke = isSelected
                    ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E0F2FE"))
                    : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#66CBD5E1")),
                StrokeThickness = 1.2,
                Fill = new RadialGradientBrush(
                    isSelected ? Color.FromArgb(0x88, _themePrimary.R, _themePrimary.G, _themePrimary.B) : (Color)ColorConverter.ConvertFromString("#55334155"),
                    (Color)ColorConverter.ConvertFromString("#D60F172A"))
            });

            var stack = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(6, 0, 6, 0)
            };
            stack.Children.Add(new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(node.IconData),
                Stroke = Brushes.White,
                StrokeThickness = 1.8,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Width = 24,
                Height = 24,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 5)
            });
            stack.Children.Add(new TextBlock
            {
                Text = node.ArabicName,
                FontSize = 10,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                HorizontalAlignment = HorizontalAlignment.Center
            });
            stack.Children.Add(new TextBlock
            {
                Text = node.IsSystemNode ? "الدعم" : (node.IsInstalled ? "مثبّت" : (string.IsNullOrEmpty(node.DownloadUrl) ? "قريباً" : "غير مثبّت")),
                FontSize = 9,
                Foreground = node.IsInstalled
                    ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#86EFAC"))
                    : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#94A3B8")),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 2, 0, 0)
            });
            hexGrid.Children.Add(stack);

            if (node.IsInstalled && node.HasUpdate)
            {
                hexGrid.Children.Add(new Ellipse
                {
                    Width = 9,
                    Height = 9,
                    Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F59E0B")),
                    Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A")),
                    StrokeThickness = 1.5,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, 24, 14, 0)
                });
            }

            hexGrid.MouseLeftButtonUp += (_, _) =>
            {
                _selectedNode = (_selectedNode?.Id == node.Id) ? null : node;
                RenderOrbit();
            };

            Canvas.SetLeft(hexGrid, nx - hexW / 2);
            Canvas.SetTop(hexGrid, ny - hexH / 2);
            NodesLayer.Children.Add(hexGrid);

            if (isSelected)
            {
                RenderSelectedSubOrbit(node, nx, ny, angle, 78);
            }
        }
    }

    private void RenderSelectedSubOrbit(OrbitNode node, double nx, double ny, double? overrideAngle = null, double subRadius = 68)
    {
        double baseAngle = overrideAngle ?? node.AngleDeg;
        var actions = new List<(string Label, string Icon, double AngleOffset, string Tag, bool HasDot)>();

        if (node.IsSystemNode)
        {
            actions.Add(("فتح الدعم", "M16,8 L16,9 M16,13 L16,22", -25.0, "support", false));
            actions.Add(("التفاصيل", "M7,4 L21,4 L25,8 L25,26 L5,26 L5,4 Z", 25.0, "info", false));
        }
        else if (node.IsInstalled)
        {
            actions.Add(("تشغيل", "M10,7 L22,14 L10,21 Z", -36.0, "launch", false));
            actions.Add(("التفاصيل", "M16,8 L16,9 M16,13 L16,22", 0.0, "info", false));
            actions.Add(("تحديث", "M6,16 A10,10 0 1,1 24,21 M24,14 L24,21 L17,21", 36.0, "update", node.HasUpdate));
        }
        else
        {
            actions.Add(("تحميل", "M16,4 L16,18 M10,13 L16,19 L22,13 M6,22 L26,22", -24.0, "download", false));
            actions.Add(("التفاصيل", "M16,8 L16,9 M16,13 L16,22", 24.0, "info", false));
        }

        double minOffset = actions.Min(a => a.AngleOffset) - 6;
        double maxOffset = actions.Max(a => a.AngleOffset) + 6;
        var arcStart = PolarToCartesian(nx, ny, subRadius, baseAngle + minOffset);
        var arcEnd = PolarToCartesian(nx, ny, subRadius, baseAngle + maxOffset);
        SubOrbitLayer.Children.Add(new System.Windows.Shapes.Path
        {
            Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#66CBD5E1")),
            StrokeThickness = 1,
            IsHitTestVisible = false,
            Data = new PathGeometry(new[]
            {
                new PathFigure(new Point(arcStart.x, arcStart.y), new[]
                {
                    new ArcSegment(new Point(arcEnd.x, arcEnd.y), new Size(subRadius, subRadius), 0, false, SweepDirection.Clockwise, true)
                }, false)
            })
        });

        foreach (var act in actions)
        {
            var (ax, ay) = PolarToCartesian(nx, ny, subRadius, baseAngle + act.AngleOffset);
            var btn = new Button { Style = (Style)FindResource("OrbitActionBtn"), Tag = act.Tag };

            var iconGrid = new Grid();
            iconGrid.Children.Add(new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(act.Icon),
                Stroke = Brushes.White,
                StrokeThickness = 1.8,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Width = 15,
                Height = 15,
                Stretch = Stretch.Uniform
            });
            if (act.HasDot)
            {
                iconGrid.Children.Add(new Ellipse
                {
                    Width = 8,
                    Height = 8,
                    Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F59E0B")),
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, -6, -6, 0)
                });
            }

            btn.Content = iconGrid;
            btn.Click += SubAction_Click;
            Canvas.SetLeft(btn, ax - 19);
            Canvas.SetTop(btn, ay - 19);
            SubOrbitLayer.Children.Add(btn);

            var actPill = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EB0B101B")),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4494A3B8")),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(7, 2, 7, 2),
                HorizontalAlignment = HorizontalAlignment.Center,
                Child = new TextBlock { Text = act.Label, FontSize = 10, Foreground = Brushes.White }
            };
            var actHost = new Grid { Width = 84, IsHitTestVisible = false };
            actHost.Children.Add(actPill);
            var (alx, aly) = PolarToCartesian(nx, ny, subRadius + 32, baseAngle + act.AngleOffset);
            Canvas.SetLeft(actHost, alx - 42);
            Canvas.SetTop(actHost, aly - 10);
            SubOrbitLayer.Children.Add(actHost);
        }
    }

    private async void SubAction_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not string tag || _selectedNode == null) return;

        if (tag == "launch")
            LaunchNode(_selectedNode);
        else if (tag is "download" or "update")
            await InstallOrUpdateNodeAsync(_selectedNode);
        else if (tag is "info" or "support")
            OpenInfoPanel(_selectedNode);
    }

    private void LaunchNode(OrbitNode node)
    {
        if (!string.IsNullOrEmpty(node.InstalledExePath) && File.Exists(node.InstalledExePath))
        {
            Process.Start(new ProcessStartInfo(node.InstalledExePath)
            {
                UseShellExecute = true,
                WorkingDirectory = System.IO.Path.GetDirectoryName(node.InstalledExePath)
            });
            ShowQuickStatus($"تم تشغيل {node.ArabicName}");
        }
        else
        {
            ShowQuickStatus($"لم يتم العثور على الملف التنفيذي لـ {node.ArabicName}");
        }
    }

    private async Task InstallOrUpdateNodeAsync(OrbitNode node)
    {
        if (_isBusy) return;
        if (string.IsNullOrEmpty(node.DownloadUrl) || string.IsNullOrEmpty(node.AssetName))
        {
            ShowQuickStatus($"لا يوجد إصدار منشور على GitHub بعد لـ {node.Name}");
            return;
        }

        _isBusy = true;
        StatusPill.Visibility = Visibility.Visible;
        StatusPillText.Text = $"جارٍ بدء تحميل {node.Name}...";
        StatusPillProgress.Value = 5;

        try
        {
            string targetDir = System.IO.Path.Combine(_settings.InstallRootPath, node.FolderName);
            await AppCatalogService.DownloadAndInstallAsync(
                node.DownloadUrl,
                node.AssetName,
                targetDir,
                _settings.SilentInstall,
                (pct, msg) => Dispatcher.Invoke(() =>
                {
                    StatusPillProgress.Value = pct;
                    StatusPillText.Text = msg;
                }));

            DetectInstalledApps();
            if (_isExpanded) RenderOrbit();
            ShowQuickStatus($"تم تثبيت/تحديث {node.Name} بنجاح!");
        }
        catch (Exception ex)
        {
            ShowQuickStatus($"تعذّر التحميل: {ex.Message}");
        }
        finally
        {
            _isBusy = false;
        }
    }

    private void OpenInfoPanel(OrbitNode node)
    {
        InfoPanelContent.Visibility = Visibility.Visible;
        SettingsPanelContent.Visibility = Visibility.Collapsed;

        PanelTitle.Text = node.ArabicName;
        PanelSubtitle.Text = $"{node.Name}  •  {(string.IsNullOrEmpty(node.Version) ? "غير محدد" : "v" + node.Version)}";
        PanelBody.Text = node.Summary;
        PanelFeatures.ItemsSource = node.Features;
        PanelSourceLabel.Text = node.IsInstalled
            ? $"مثبّت في: {node.InstalledExePath}"
            : $"المصدر: {node.Source}  •  المجلد المستهدف: nbrs\\{node.FolderName}";
        PanelSourcePath.Text = node.SourcePath;

        if (node.IsSystemNode)
        {
            PanelPrimaryBtn.Content = "فتح GitHub Issues";
            PanelSecondaryBtn.Content = "فتح مجلد السجلات";
            PanelSecondaryBtn.Visibility = Visibility.Visible;
        }
        else if (node.IsInstalled)
        {
            PanelPrimaryBtn.Content = "تشغيل";
            PanelSecondaryBtn.Content = node.HasUpdate ? $"تحديث (v{node.LatestVersion})" : "إعادة فحص";
            PanelSecondaryBtn.Visibility = Visibility.Visible;
        }
        else
        {
            PanelPrimaryBtn.Content = string.IsNullOrEmpty(node.DownloadUrl) ? "فتح GitHub" : "تحميل وتثبيت";
            PanelSecondaryBtn.Content = "ربط برنامج مثبت";
            PanelSecondaryBtn.Visibility = Visibility.Visible;
        }

        GlassSidePanel.Visibility = Visibility.Visible;
    }

    private static string CurrentLauncherVersion
    {
        get
        {
            var v = Assembly.GetExecutingAssembly().GetName().Version;
            return v != null ? $"{v.Major}.{v.Minor}.{v.Build}" : "1.0.3";
        }
    }

    private async void HubUpdate_Click(object sender, RoutedEventArgs e)
    {
        ShowQuickStatus("جارٍ فحص التحديثات من GitHub...");
        await RefreshCatalogFromGitHubAsync();
        if (_launcherLatestRelease != null && AppCatalogService.IsNewerVersion(_launcherLatestRelease.LatestVersion, CurrentLauncherVersion))
            ShowQuickStatus($"يتوفر تحديث جديد للانشر: v{_launcherLatestRelease.LatestVersion}");
        else
            ShowQuickStatus($"nbrs Launcher محدّث لأحدث إصدار (v{CurrentLauncherVersion})");
    }

    private void HubInfo_Click(object sender, RoutedEventArgs e)
    {
        InfoPanelContent.Visibility = Visibility.Visible;
        SettingsPanelContent.Visibility = Visibility.Collapsed;

        PanelTitle.Text = "nbrs Launcher";
        PanelSubtitle.Text = $"الإصدار المستقل v{CurrentLauncherVersion}";
        PanelBody.Text = "المركز الموحّد لإدارة وتشغيل وتحديث جميع تطبيقات nbrs من مستودعات GitHub أو المجلدات المحلية.";
        PanelFeatures.ItemsSource = new List<string>
        {
            "• متصل بمستودعات taalkhalaf على GitHub",
            "• تثبيت وتحديث صامت في مسار nbrs الموحد",
            "• يدعم نمط الخلايا السداسية والحلقة المدارية"
        };
        PanelSourceLabel.Text = "المسار الرئيسي للتثبيت (nbrs)";
        PanelSourcePath.Text = _settings.InstallRootPath;
        PanelPrimaryBtn.Content = "فحص التحديثات";
        PanelSecondaryBtn.Content = "الإعدادات";
        PanelSecondaryBtn.Visibility = Visibility.Visible;
        GlassSidePanel.Visibility = Visibility.Visible;
    }

    private void HubSettings_Click(object sender, RoutedEventArgs e)
    {
        PanelTitle.Text = "إعدادات nbrs Launcher";
        PanelSubtitle.Text = "التخصيص ومسار التثبيت الموحّد";
        InfoPanelContent.Visibility = Visibility.Collapsed;
        SettingsPanelContent.Visibility = Visibility.Visible;
        GlassSidePanel.Visibility = Visibility.Visible;
    }

    private void LayoutStyleCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        if (LayoutStyleCombo.SelectedItem is ComboBoxItem item && item.Tag is string tag)
        {
            _settings.LayoutStyle = tag;
            SaveSettings();
            ApplyLayoutChrome();
            if (_isExpanded) RenderOrbit();
        }
    }

    private void ThemeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        if (ThemeCombo.SelectedItem is ComboBoxItem item && item.Tag is string tag)
        {
            ApplyTheme(tag);
            SaveSettings();
        }
    }

    private void SaveSettings_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        _settings.SilentInstall = SilentInstallCheck.IsChecked == true;
        _settings.SilentUpdate = SilentUpdateCheck.IsChecked == true;
        SaveSettings();
    }

    private void BrowseRootFolder_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "اختر المجلد الرئيسي لتثبيت برامج nbrs",
            InitialDirectory = Directory.Exists(_settings.InstallRootPath) ? _settings.InstallRootPath : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
        };
        if (dialog.ShowDialog() == true)
        {
            _settings.InstallRootPath = dialog.FolderName;
            InstallRootBox.Text = _settings.InstallRootPath;
            SaveSettings();
            DetectInstalledApps();
            if (_isExpanded) RenderOrbit();
            ShowQuickStatus("تم تحديث مسار التثبيت الرئيسي وإعادة الفحص");
        }
    }

    private void RescanApps_Click(object sender, RoutedEventArgs e)
    {
        _settings.InstallRootPath = InstallRootBox.Text.Trim();
        SaveSettings();
        DetectInstalledApps();
        if (_isExpanded) RenderOrbit();
        ShowQuickStatus("تم فحص الجهاز وتحديث حالات البرامج");
    }

    private void ShowQuickStatus(string msg)
    {
        StatusPill.Visibility = Visibility.Visible;
        StatusPillText.Text = msg;
        StatusPillProgress.Value = 100;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        timer.Tick += (_, _) =>
        {
            if (!_isBusy) StatusPill.Visibility = Visibility.Collapsed;
            timer.Stop();
        };
        timer.Start();
    }

    private void CenterHub_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            _dragStart = e.GetPosition(this);
            _isDragging = false;
        }
    }

    private void CenterHub_MouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed && !_isDragging)
        {
            var pos = e.GetPosition(this);
            if (Math.Abs(pos.X - _dragStart.X) > 6 || Math.Abs(pos.Y - _dragStart.Y) > 6)
            {
                _isDragging = true;
                DragMove();
            }
        }
    }

    private void CenterHub_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDragging)
        {
            _isExpanded = !_isExpanded;
            _selectedNode = null;
            UpdateExpandedVisibility();
        }
    }

    private async void PanelPrimary_Click(object sender, RoutedEventArgs e)
    {
        if (PanelTitle.Text == "nbrs Launcher")
        {
            HubUpdate_Click(sender, e);
            return;
        }
        if (_selectedNode == null) return;

        if (_selectedNode.IsSystemNode)
        {
            Process.Start(new ProcessStartInfo("https://github.com/taalkhalaf") { UseShellExecute = true });
        }
        else if (_selectedNode.IsInstalled)
        {
            LaunchNode(_selectedNode);
        }
        else if (!string.IsNullOrEmpty(_selectedNode.DownloadUrl))
        {
            await InstallOrUpdateNodeAsync(_selectedNode);
        }
        else
        {
            Process.Start(new ProcessStartInfo($"https://github.com/{_selectedNode.GitHubOwner}/{_selectedNode.GitHubRepo}") { UseShellExecute = true });
        }
    }

    private async void PanelSecondary_Click(object sender, RoutedEventArgs e)
    {
        if (PanelTitle.Text == "nbrs Launcher")
        {
            HubSettings_Click(sender, e);
            return;
        }
        if (_selectedNode == null) return;

        if (_selectedNode.IsSystemNode)
        {
            string logsDir = System.IO.Path.Combine(_settings.InstallRootPath, "nbrs.Launcher", "logs");
            Directory.CreateDirectory(logsDir);
            Process.Start(new ProcessStartInfo(logsDir) { UseShellExecute = true });
        }
        else if (_selectedNode.IsInstalled)
        {
            if (_selectedNode.HasUpdate)
                await InstallOrUpdateNodeAsync(_selectedNode);
            else
            {
                DetectInstalledApps();
                if (_isExpanded) RenderOrbit();
                OpenInfoPanel(_selectedNode);
            }
        }
        else
        {
            // Link pre-installed .exe on PC
            var dlg = new OpenFileDialog
            {
                Title = $"اختر الملف التنفيذي لـ {_selectedNode.Name}",
                Filter = "Executable Files (*.exe)|*.exe"
            };
            if (dlg.ShowDialog() == true)
            {
                _settings.CustomExePaths[_selectedNode.Id] = dlg.FileName;
                SaveSettings();
                DetectInstalledApps();
                if (_isExpanded) RenderOrbit();
                OpenInfoPanel(_selectedNode);
                ShowQuickStatus($"تم ربط {_selectedNode.Name} بنجاح!");
            }
        }
    }

    private void ClosePanel_Click(object sender, RoutedEventArgs e) => GlassSidePanel.Visibility = Visibility.Collapsed;
    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) Close();
    }
}
