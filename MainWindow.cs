using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;

namespace HardwareInfoApp
{
    public class MainWindow : Window
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct MARGINS
        {
            public int cxLeftWidth;
            public int cxRightWidth;
            public int cyTopHeight;
            public int cyBottomHeight;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ACCENTPOLICY
        {
            public int AccentState;
            public int AccentFlags;
            public uint GradientColor;
            public int AnimationId;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WINCOMPATTRDATA
        {
            public int Attribute;
            public IntPtr Data;
            public int SizeOfData;
        }

        [DllImport("dwmapi.dll", PreserveSig = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("dwmapi.dll", PreserveSig = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGINS pMarInset);

        [DllImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WINCOMPATTRDATA data);

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWA_CAPTION_COLOR = 35;
        private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
        private const int DWMSBT_NONE = 1;
        private const int DWMSBT_TRANSIENTWINDOW = 3;

        // 100% Opaque Accents, Text & Icons
        private static readonly Brush PurpleBrush = BrushFromHex("#FFA78BFA");
        private static readonly Brush GreenBrush = BrushFromHex("#FF34D399");
        private static readonly Brush AmberBrush = BrushFromHex("#FFFBBF24");
        private static readonly Brush RedBrush = BrushFromHex("#FFF87171");
        private static readonly Brush CyanBrush = BrushFromHex("#FF22D3EE");
        private static readonly Brush IndigoBrush = BrushFromHex("#FF818CF8");
        private static readonly Brush RoseBrush = BrushFromHex("#FFFB7185");

        private static readonly Brush TextPrimary = BrushFromHex("#FFF8FAFC");
        private static readonly Brush TextSecondary = BrushFromHex("#FFCBD5E1");
        private static readonly Brush TextMuted = BrushFromHex("#FF94A3B8");
        private static readonly Brush BarTrack = BrushFromHex("#991E293B");
        private static readonly Brush RowDivider = BrushFromHex("#2EFFFFFF");

        private static readonly FontFamily UiFont = new FontFamily("Segoe UI Variable Text, Segoe UI");
        private static readonly FontFamily DisplayFont = new FontFamily("Segoe UI Variable Display, Segoe UI");
        private static readonly FontFamily MonoFont = new FontFamily("Cascadia Code, Consolas, Courier New");
        private static readonly FontFamily IconFont = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");

        private static readonly Dictionary<string, string> AccentPalette = new Dictionary<string, string>
        {
            { "SkyBlue",  "#FF60CDFF" },
            { "AeroCyan", "#FF22D3EE" },
            { "Emerald",  "#FF34D399" },
            { "Violet",   "#FFA78BFA" },
            { "Amber",    "#FFFBBF24" },
            { "Rose",     "#FFFB7185" }
        };

        private readonly AppSettings _settings;
        private readonly LiveTelemetrySampler _telemetry = new LiveTelemetrySampler();
        private readonly DispatcherTimer _liveTimer = new DispatcherTimer();
        private readonly List<double> _cpuHistory = new List<double>();
        private readonly List<double> _gpuHistory = new List<double>();
        private readonly List<double> _ramHistory = new List<double>();
        private readonly List<double> _netHistory = new List<double>();
        private LiveSample _latestSample = new LiveSample();
        private BenchmarkResult _lastBenchmark;
        private bool _benchmarkRunning;
        private List<PingResultInfo> _pingResults;
        private bool _pingRunning;
        private System.Windows.Forms.NotifyIcon _trayIcon;

        private HardwareSnapshot _snapshot;
        private string _activeSection = "Overview";
        private bool _privacyMode = true;
        private string _glassStyle = "Aero"; // "Aero", "Acrylic", "Solid"
        private int _glassOpacity = 62;      // 45..100
        private string _accentKey = "SkyBlue";
        private Brush _accentBrush;
        private string _searchQuery = "";
        private ImageSource _appIconSource;

        private Grid _rootGrid;
        private Border _sidebarBorder;
        private Border _topBar;

        private readonly Dictionary<string, Border> _navItems = new Dictionary<string, Border>();
        private readonly Dictionary<string, Border> _navIndicators = new Dictionary<string, Border>();
        private readonly Dictionary<string, TextBlock> _navLabels = new Dictionary<string, TextBlock>();
        private readonly Dictionary<string, TextBlock> _navIcons = new Dictionary<string, TextBlock>();
        private readonly Dictionary<string, Border> _accentDots = new Dictionary<string, Border>();

        private StackPanel _contentHost;
        private TextBlock _sectionTitle;
        private TextBlock _sectionSubtitle;
        private TextBlock _machineNameText;
        private TextBlock _statusText;
        private TextBlock _createdByText;
        private TextBlock _supportLabelText;
        private TextBlock _opacityLabelText;
        private TextBlock _opacityValText;
        private TextBlock _accentLabelText;
        private Slider _opacitySlider;
        private TextBox _searchBox;
        private TextBlock _searchPlaceholder;
        private Button _langBtn;
        private Button _glassBtn;
        private Button _hudBtn;
        private Button _privacyBtn;
        private Button _exportBtn;
        private Button _copyBtn;
        private Button _refreshBtn;

        private TextBlock _liveCpuVal;
        private TextBlock _liveGpuVal;
        private TextBlock _liveGpuSub;
        private TextBlock _liveRamVal;
        private TextBlock _liveRamSub;
        private TextBlock _liveNetVal;
        private TextBlock _liveNetSub;
        private Polyline _liveCpuLine;
        private Polyline _liveGpuLine;
        private Polyline _liveRamLine;
        private Polyline _liveNetLine;

        public MainWindow()
        {
            _settings = AppSettings.Load();
            _privacyMode = _settings.PrivacyMode;
            _glassStyle = _settings.GlassStyle;
            _glassOpacity = _settings.GlassOpacity;
            _accentKey = AccentPalette.ContainsKey(_settings.AccentKey) ? _settings.AccentKey : "SkyBlue";
            _accentBrush = BrushFromHex(AccentPalette[_accentKey]);

            if (_settings.UseGeorgian.HasValue)
            {
                Localization.SetGeorgian(_settings.UseGeorgian.Value);
            }

            Title = Localization.T("AppTitle");
            Width = 1240;
            Height = 790;
            MinWidth = 980;
            MinHeight = 620;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = (_glassStyle == "Solid") ? BrushFromHex("#FF0B0E14") : Brushes.Transparent;
            Foreground = TextPrimary;
            FontFamily = UiFont;

            SourceInitialized += OnSourceInitialized;
            Loaded += OnWindowLoaded;
            PreviewKeyDown += OnWindowPreviewKeyDown;
            Closed += OnWindowClosed;

            ApplyWindowIcon();
            InitSystemTray();
            ApplyModernScrollBarStyle();
            BuildLayout();
            ApplyLocalizedChrome();
            ApplySurfaceTheme();

            _liveTimer.Interval = TimeSpan.FromMilliseconds(1200);
            _liveTimer.Tick += OnLiveTimerTick;
        }

        private void OnWindowClosed(object sender, EventArgs e)
        {
            _liveTimer.Stop();
            if (_trayIcon != null)
            {
                try { _trayIcon.Visible = false; _trayIcon.Dispose(); } catch { }
                _trayIcon = null;
            }
        }

        private void InitSystemTray()
        {
            try
            {
                _trayIcon = new System.Windows.Forms.NotifyIcon();
                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                _trayIcon.Icon = System.Drawing.Icon.ExtractAssociatedIcon(exePath);
                _trayIcon.Text = "Hardware Info — Windows 11";
                _trayIcon.Visible = true;
                _trayIcon.DoubleClick += delegate
                {
                    Dispatcher.Invoke(new Action(delegate { Show(); WindowState = WindowState.Normal; Activate(); }));
                };

                System.Windows.Forms.ContextMenuStrip menu = new System.Windows.Forms.ContextMenuStrip();
                menu.Items.Add("Open Hardware Info", null, delegate
                {
                    Dispatcher.Invoke(new Action(delegate { Show(); WindowState = WindowState.Normal; Activate(); }));
                });
                menu.Items.Add("Mini HUD", null, delegate
                {
                    Dispatcher.Invoke(new Action(delegate { OnOpenMiniHudClick(null, null); }));
                });
                menu.Items.Add("Copy Report", null, delegate
                {
                    Dispatcher.Invoke(new Action(delegate { OnCopyReportClick(null, null); }));
                });
                menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
                menu.Items.Add("Exit", null, delegate
                {
                    Dispatcher.Invoke(new Action(delegate { Close(); }));
                });
                _trayIcon.ContextMenuStrip = menu;
            }
            catch { }
        }

        private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F5)
            {
                OnRefreshClick(null, null);
                e.Handled = true;
                return;
            }
            if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                if (e.Key == Key.F) { _searchBox.Focus(); _searchBox.SelectAll(); e.Handled = true; }
                else if (e.Key == Key.E) { OnExportClick(null, null); e.Handled = true; }
                else if (e.Key == Key.M) { OnOpenMiniHudClick(null, null); e.Handled = true; }
                else if (e.Key == Key.P) { OnTogglePrivacyClick(null, null); e.Handled = true; }
                else if (e.Key == Key.L) { OnToggleLanguageClick(null, null); e.Handled = true; }
            }
        }

        private byte ComputeAlpha(int basePct, int offset)
        {
            if (_glassStyle == "Solid") return 255;
            int pct = Math.Max(30, Math.Min(96, basePct + offset));
            return (byte)Math.Round(pct * 2.55);
        }

        private Brush GetWindowBrush()
        {
            if (_glassStyle == "Solid") return CreateLinearGradient("#FF0B0E14", "#FF111622", 135);
            if (_glassStyle == "Aero")
            {
                // Classic Windows 7 Aero Glass: lighter frosted tint with bright glossy top sheen
                byte aTop = ComputeAlpha(_glassOpacity, -18);
                byte aBot = ComputeAlpha(_glassOpacity, -4);
                LinearGradientBrush g = new LinearGradientBrush();
                g.StartPoint = new Point(0, 0);
                g.EndPoint = new Point(1, 1);
                g.GradientStops.Add(new GradientStop(Color.FromArgb(aTop, 18, 28, 44), 0.0));
                g.GradientStops.Add(new GradientStop(Color.FromArgb(aBot, 10, 15, 24), 1.0));
                g.Freeze();
                return g;
            }
            // Acrylic (Win11)
            byte a = ComputeAlpha(_glassOpacity, 18);
            return new SolidColorBrush(Color.FromArgb(a, 11, 14, 20));
        }

        private Brush GetSidebarBrush()
        {
            if (_glassStyle == "Solid") return BrushFromHex("#FF10141D");
            if (_glassStyle == "Aero")
            {
                byte a = ComputeAlpha(_glassOpacity, -6);
                return new SolidColorBrush(Color.FromArgb(a, 14, 22, 34));
            }
            return new SolidColorBrush(Color.FromArgb(ComputeAlpha(_glassOpacity, 16), 16, 20, 29));
        }

        private Brush GetTopBarBrush()
        {
            if (_glassStyle == "Solid") return BrushFromHex("#FF0E121B");
            if (_glassStyle == "Aero")
            {
                // Iconic Win7 Aero glossy reflection gradient across top bar
                byte a1 = ComputeAlpha(_glassOpacity, -12);
                byte a2 = ComputeAlpha(_glassOpacity, -2);
                LinearGradientBrush g = new LinearGradientBrush();
                g.StartPoint = new Point(0, 0);
                g.EndPoint = new Point(0, 1);
                g.GradientStops.Add(new GradientStop(Color.FromArgb(a1, 34, 48, 70), 0.0));
                g.GradientStops.Add(new GradientStop(Color.FromArgb(a2, 12, 18, 28), 1.0));
                g.Freeze();
                return g;
            }
            return new SolidColorBrush(Color.FromArgb(ComputeAlpha(_glassOpacity, 16), 14, 18, 27));
        }

        private Brush GetCardBrush(bool hover = false)
        {
            if (_glassStyle == "Solid") return BrushFromHex(hover ? "#FF1D2433" : "#FF161B26");
            if (_glassStyle == "Aero")
            {
                byte a1 = ComputeAlpha(_glassOpacity, hover ? 8 : -2);
                byte a2 = ComputeAlpha(_glassOpacity, hover ? 16 : 8);
                LinearGradientBrush g = new LinearGradientBrush();
                g.StartPoint = new Point(0, 0);
                g.EndPoint = new Point(0, 1);
                g.GradientStops.Add(new GradientStop(Color.FromArgb(a1, 36, 48, 68), 0.0));
                g.GradientStops.Add(new GradientStop(Color.FromArgb(a2, 16, 22, 34), 1.0));
                g.Freeze();
                return g;
            }
            byte aa = ComputeAlpha(_glassOpacity, hover ? 18 : 10);
            return new SolidColorBrush(Color.FromArgb(aa, 22, 27, 38));
        }

        private Brush GetCardBorder(bool highlight = false)
        {
            if (_glassStyle == "Aero")
            {
                return highlight
                    ? new SolidColorBrush(Color.FromArgb(145, 255, 255, 255))
                    : new SolidColorBrush(Color.FromArgb(72, 255, 255, 255));
            }
            return highlight ? BrushFromHex("#664A628A") : BrushFromHex("#3A384660");
        }

        private void ApplyWindowIcon()
        {
            try
            {
                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                using (System.Drawing.Icon ico = System.Drawing.Icon.ExtractAssociatedIcon(exePath))
                {
                    if (ico != null)
                    {
                        _appIconSource = Imaging.CreateBitmapSourceFromHIcon(
                            ico.Handle,
                            Int32Rect.Empty,
                            System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                        Icon = _appIconSource;
                    }
                }
            }
            catch { }
        }

        private void ApplyModernScrollBarStyle()
        {
            const string xaml =
                "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ScrollBar'>" +
                "  <Setter Property='Width' Value='10'/>" +
                "  <Setter Property='Background' Value='Transparent'/>" +
                "  <Setter Property='Template'>" +
                "    <Setter.Value>" +
                "      <ControlTemplate TargetType='ScrollBar'>" +
                "        <Grid Background='Transparent' SnapsToDevicePixels='True'>" +
                "          <Track Name='PART_Track' IsDirectionReversed='True'>" +
                "            <Track.Thumb>" +
                "              <Thumb>" +
                "                <Thumb.Template>" +
                "                  <ControlTemplate TargetType='Thumb'>" +
                "                    <Border Name='bd' Background='#55FFFFFF' CornerRadius='3' Margin='2,2,2,2'/>" +
                "                    <ControlTemplate.Triggers>" +
                "                      <Trigger Property='IsMouseOver' Value='True'>" +
                "                        <Setter TargetName='bd' Property='Background' Value='#88FFFFFF'/>" +
                "                      </Trigger>" +
                "                      <Trigger Property='IsDragging' Value='True'>" +
                "                        <Setter TargetName='bd' Property='Background' Value='#FF60CDFF'/>" +
                "                      </Trigger>" +
                "                    </ControlTemplate.Triggers>" +
                "                  </ControlTemplate>" +
                "                </Thumb.Template>" +
                "              </Thumb>" +
                "            </Track.Thumb>" +
                "          </Track>" +
                "        </Grid>" +
                "      </ControlTemplate>" +
                "    </Setter.Value>" +
                "  </Setter>" +
                "</Style>";

            try
            {
                Style sbStyle = (Style)System.Windows.Markup.XamlReader.Parse(xaml);
                Resources.Add(typeof(ScrollBar), sbStyle);
            }
            catch { }
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            ApplyDwmBackdrop();
        }

        private void ApplyDwmBackdrop()
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                if (hwnd == IntPtr.Zero) return;

                int dark = 1;
                DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
                int round = 2;
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref round, sizeof(int));

                HwndSource source = HwndSource.FromHwnd(hwnd);
                if (_glassStyle == "Aero")
                {
                    if (source != null && source.CompositionTarget != null)
                        source.CompositionTarget.BackgroundColor = Colors.Transparent;
                    Background = Brushes.Transparent;

                    MARGINS m = new MARGINS { cxLeftWidth = -1, cxRightWidth = -1, cyTopHeight = -1, cyBottomHeight = -1 };
                    DwmExtendFrameIntoClientArea(hwnd, ref m);

                    int none = DWMSBT_NONE;
                    DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ref none, sizeof(int));

                    // Win7 Aero Glass frosted blur via SetWindowCompositionAttribute
                    byte blurAlpha = (byte)Math.Max(20, Math.Min(200, (int)((_glassOpacity - 30) * 2.2)));
                    uint abgr = ((uint)blurAlpha << 24) | 0x00241A10; // cool Aero blue-slate tint
                    SetAccentPolicy(hwnd, 4, abgr); // ACCENT_ENABLE_ACRYLICBLURBEHIND
                }
                else if (_glassStyle == "Acrylic")
                {
                    SetAccentPolicy(hwnd, 0, 0);
                    if (source != null && source.CompositionTarget != null)
                        source.CompositionTarget.BackgroundColor = Colors.Transparent;
                    Background = Brushes.Transparent;

                    MARGINS m = new MARGINS { cxLeftWidth = -1, cxRightWidth = -1, cyTopHeight = -1, cyBottomHeight = -1 };
                    DwmExtendFrameIntoClientArea(hwnd, ref m);

                    int backdrop = DWMSBT_TRANSIENTWINDOW;
                    DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int));
                }
                else
                {
                    SetAccentPolicy(hwnd, 0, 0);
                    int backdrop = DWMSBT_NONE;
                    DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int));

                    MARGINS m = new MARGINS { cxLeftWidth = 0, cxRightWidth = 0, cyTopHeight = 0, cyBottomHeight = 0 };
                    DwmExtendFrameIntoClientArea(hwnd, ref m);

                    int captionColor = 0x001D1410;
                    DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref captionColor, sizeof(int));

                    if (source != null && source.CompositionTarget != null)
                        source.CompositionTarget.BackgroundColor = Color.FromRgb(11, 14, 20);
                    Background = BrushFromHex("#FF0B0E14");
                }
            }
            catch { }
        }

        private static void SetAccentPolicy(IntPtr hwnd, int accentState, uint gradientColor)
        {
            try
            {
                ACCENTPOLICY policy = new ACCENTPOLICY
                {
                    AccentState = accentState,
                    AccentFlags = accentState > 0 ? 2 : 0,
                    GradientColor = gradientColor,
                    AnimationId = 0
                };
                int size = Marshal.SizeOf(policy);
                IntPtr ptr = Marshal.AllocHGlobal(size);
                try
                {
                    Marshal.StructureToPtr(policy, ptr, false);
                    WINCOMPATTRDATA data = new WINCOMPATTRDATA
                    {
                        Attribute = 19,
                        Data = ptr,
                        SizeOfData = size
                    };
                    SetWindowCompositionAttribute(hwnd, ref data);
                }
                finally
                {
                    Marshal.FreeHGlobal(ptr);
                }
            }
            catch { }
        }

        private void ApplySurfaceTheme()
        {
            if (_rootGrid != null) _rootGrid.Background = GetWindowBrush();
            if (_sidebarBorder != null)
            {
                _sidebarBorder.Background = GetSidebarBrush();
                _sidebarBorder.BorderBrush = GetCardBorder(false);
            }
            if (_topBar != null)
            {
                _topBar.Background = GetTopBarBrush();
                _topBar.BorderBrush = GetCardBorder(false);
            }
            if (_refreshBtn != null)
            {
                _refreshBtn.Background = _accentBrush;
                _refreshBtn.BorderBrush = _accentBrush;
            }
            UpdateNavHighlight();
            UpdateAccentDotHighlights();
        }

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            _telemetry.Sample();
            LoadHardwareAsync();
            _liveTimer.Start();
        }

        private void OnLiveTimerTick(object sender, EventArgs e)
        {
            _latestSample = _telemetry.Sample();
            PushHistory(_cpuHistory, _latestSample.CpuPercent);
            PushHistory(_gpuHistory, _latestSample.GpuPercent);
            PushHistory(_ramHistory, _latestSample.RamPercent);
            double netTotalKb = (_latestSample.NetDownBytesPerSec + _latestSample.NetUpBytesPerSec) / 1024.0;
            PushHistory(_netHistory, netTotalKb);
            UpdateLiveTelemetryWidgets();

            if (_trayIcon != null)
            {
                try
                {
                    string tip = string.Format("Hardware Info | CPU {0:0}% | GPU {1:0}% | RAM {2:0}%",
                        _latestSample.CpuPercent, _latestSample.GpuPercent, _latestSample.RamPercent);
                    _trayIcon.Text = tip.Length > 63 ? tip.Substring(0, 63) : tip;
                }
                catch { }
            }
        }

        private static void PushHistory(List<double> list, double value)
        {
            list.Add(value);
            if (list.Count > 30) list.RemoveAt(0);
        }

        private void UpdateLiveTelemetryWidgets()
        {
            if (_liveCpuVal != null)
            {
                _liveCpuVal.Text = string.Format("{0:0.0}%", _latestSample.CpuPercent);
                UpdateSparkline(_liveCpuLine, _cpuHistory, 100.0);
            }
            if (_liveGpuVal != null)
            {
                _liveGpuVal.Text = string.Format("{0:0.0}%", _latestSample.GpuPercent);
                if (_liveGpuSub != null)
                {
                    _liveGpuSub.Text = _latestSample.GpuVramUsedBytes > 0
                        ? ("VRAM: " + HardwareCollector.FormatBytes(_latestSample.GpuVramUsedBytes))
                        : "3D Engine";
                }
                UpdateSparkline(_liveGpuLine, _gpuHistory, 100.0);
            }
            if (_liveRamVal != null)
            {
                _liveRamVal.Text = string.Format("{0:0}%", _latestSample.RamPercent);
                if (_liveRamSub != null && _latestSample.RamTotalBytes > 0)
                {
                    _liveRamSub.Text = HardwareCollector.FormatBytes(_latestSample.RamUsedBytes) + " / " + HardwareCollector.FormatBytes(_latestSample.RamTotalBytes);
                }
                UpdateSparkline(_liveRamLine, _ramHistory, 100.0);
            }
            if (_liveNetVal != null)
            {
                _liveNetVal.Text = "↓ " + LiveTelemetrySampler.FormatRate(_latestSample.NetDownBytesPerSec);
                if (_liveNetSub != null)
                {
                    _liveNetSub.Text = "↑ " + LiveTelemetrySampler.FormatRate(_latestSample.NetUpBytesPerSec);
                }
                double maxNet = 50.0;
                foreach (double v in _netHistory) if (v > maxNet) maxNet = v;
                UpdateSparkline(_liveNetLine, _netHistory, maxNet);
            }
        }

        private static void UpdateSparkline(Polyline line, List<double> values, double maxVal)
        {
            if (line == null || values.Count == 0) return;
            double width = 220.0;
            double height = 38.0;
            PointCollection pts = new PointCollection();
            int count = values.Count;
            double step = count > 1 ? (width / (count - 1)) : width;
            for (int i = 0; i < count; i++)
            {
                double norm = maxVal > 0 ? Math.Max(0.0, Math.Min(1.0, values[i] / maxVal)) : 0.0;
                double x = i * step;
                double y = height - (norm * (height - 4.0)) - 2.0;
                pts.Add(new Point(x, y));
            }
            line.Points = pts;
        }

        private void BuildLayout()
        {
            _rootGrid = new Grid { Background = GetWindowBrush() };
            _rootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(252) });
            _rootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left Sidebar
            _sidebarBorder = new Border
            {
                Background = GetSidebarBrush(),
                BorderBrush = GetCardBorder(false),
                BorderThickness = new Thickness(0, 0, 1, 0),
                Padding = new Thickness(14, 16, 14, 14)
            };
            Grid.SetColumn(_sidebarBorder, 0);

            DockPanel sidebarDock = new DockPanel { LastChildFill = true };

            // Brand header
            StackPanel brandOuter = new StackPanel { Margin = new Thickness(6, 0, 6, 14) };
            StackPanel brandRow = new StackPanel { Orientation = Orientation.Horizontal };
            if (_appIconSource != null)
            {
                brandRow.Children.Add(new Image
                {
                    Source = _appIconSource,
                    Width = 28,
                    Height = 28,
                    Margin = new Thickness(0, 0, 10, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });
            }
            StackPanel brandText = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            brandText.Children.Add(new TextBlock
            {
                Text = Localization.T("BrandTitle"),
                FontFamily = DisplayFont,
                FontSize = 17,
                FontWeight = FontWeights.SemiBold,
                Foreground = TextPrimary
            });
            _machineNameText = new TextBlock
            {
                Text = Localization.T("PrivacyActive"),
                FontSize = 11.5,
                Foreground = GreenBrush,
                Margin = new Thickness(0, 1, 0, 0)
            };
            brandText.Children.Add(_machineNameText);
            brandRow.Children.Add(brandText);
            brandOuter.Children.Add(brandRow);
            DockPanel.SetDock(brandOuter, Dock.Top);
            sidebarDock.Children.Add(brandOuter);

            // Bottom stack: Appearance Controls (Opacity + Accent) + Footer Credits
            StackPanel bottomStack = new StackPanel { Margin = new Thickness(2, 8, 2, 0) };

            // Appearance Card
            Border appearCard = new Border
            {
                Background = BrushFromHex("#66141C2B"),
                BorderBrush = GetCardBorder(false),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(0, 0, 0, 8)
            };
            StackPanel appearPanel = new StackPanel();

            Grid opHead = new Grid();
            opHead.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            opHead.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _opacityLabelText = new TextBlock { Text = Localization.T("OpacityLabel"), FontSize = 11, Foreground = TextSecondary };
            _opacityValText = new TextBlock { Text = _glassOpacity + "%", FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = TextPrimary };
            Grid.SetColumn(_opacityValText, 1);
            opHead.Children.Add(_opacityLabelText);
            opHead.Children.Add(_opacityValText);
            appearPanel.Children.Add(opHead);

            _opacitySlider = new Slider
            {
                Minimum = 45,
                Maximum = 100,
                Value = _glassOpacity,
                IsSnapToTickEnabled = true,
                TickFrequency = 1,
                Margin = new Thickness(0, 3, 0, 6)
            };
            _opacitySlider.ValueChanged += OnOpacitySliderChanged;
            appearPanel.Children.Add(_opacitySlider);

            _accentLabelText = new TextBlock { Text = Localization.T("AccentLabel"), FontSize = 11, Foreground = TextSecondary, Margin = new Thickness(0, 0, 0, 5) };
            appearPanel.Children.Add(_accentLabelText);

            StackPanel dotsRow = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (KeyValuePair<string, string> kv in AccentPalette)
            {
                string key = kv.Key;
                Brush col = BrushFromHex(kv.Value);
                Border dot = new Border
                {
                    Width = 18,
                    Height = 18,
                    CornerRadius = new CornerRadius(9),
                    Background = col,
                    BorderThickness = new Thickness(2),
                    BorderBrush = Brushes.Transparent,
                    Margin = new Thickness(0, 0, 7, 0),
                    Cursor = Cursors.Hand,
                    ToolTip = key
                };
                dot.MouseLeftButtonUp += delegate
                {
                    _accentKey = key;
                    _accentBrush = col;
                    _settings.AccentKey = key;
                    _settings.Save();
                    ApplySurfaceTheme();
                    RenderActiveSection();
                };
                _accentDots[key] = dot;
                dotsRow.Children.Add(dot);
            }
            appearPanel.Children.Add(dotsRow);
            appearCard.Child = appearPanel;
            bottomStack.Children.Add(appearCard);

            // Footer credits card
            Border footerCard = new Border
            {
                Background = BrushFromHex("#66141C2B"),
                BorderBrush = GetCardBorder(false),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10, 8, 10, 8)
            };
            StackPanel footerPanel = new StackPanel();
            _statusText = new TextBlock { Text = Localization.T("Scanning"), FontSize = 10.5, Foreground = TextMuted, Margin = new Thickness(0, 0, 0, 6) };
            footerPanel.Children.Add(_statusText);
            footerPanel.Children.Add(new Border { Height = 1, Background = RowDivider, Margin = new Thickness(0, 0, 0, 6) });
            _createdByText = new TextBlock { Text = Localization.T("CreatedBy"), FontSize = 11, Foreground = TextSecondary, TextWrapping = TextWrapping.Wrap };
            footerPanel.Children.Add(_createdByText);

            StackPanel donateRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 0) };
            _supportLabelText = new TextBlock { Text = Localization.T("SupportLabel"), FontSize = 11, Foreground = TextMuted };
            donateRow.Children.Add(_supportLabelText);
            TextBlock donateLink = new TextBlock
            {
                Text = "Revolut.Me",
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = CyanBrush,
                Cursor = Cursors.Hand,
                ToolTip = "https://www.revolut.me/grouvya"
            };
            donateLink.MouseEnter += delegate { donateLink.TextDecorations = TextDecorations.Underline; };
            donateLink.MouseLeave += delegate { donateLink.TextDecorations = null; };
            donateLink.MouseLeftButtonUp += delegate { OpenTrustedHttpsUrl("https://www.revolut.me/grouvya"); };
            donateRow.Children.Add(donateLink);
            footerPanel.Children.Add(donateRow);
            footerCard.Child = footerPanel;
            bottomStack.Children.Add(footerCard);

            DockPanel.SetDock(bottomStack, Dock.Bottom);
            sidebarDock.Children.Add(bottomStack);

            // Navigation items (scrollable if window is short)
            ScrollViewer navScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
            StackPanel navPanel = new StackPanel();
            AddNavItem(navPanel, "Overview",    "NavOverview",    "\uE80F");
            AddNavItem(navPanel, "CPU",         "NavCpu",         "\uE950");
            AddNavItem(navPanel, "GPU",         "NavGpu",         "\uE7F4");
            AddNavItem(navPanel, "Memory",      "NavMemory",      "\uE964");
            AddNavItem(navPanel, "Storage",     "NavStorage",     "\uEDA2");
            AddNavItem(navPanel, "Motherboard", "NavMotherboard", "\uE7F8");
            AddNavItem(navPanel, "Network",     "NavNetwork",     "\uE839");
            AddNavItem(navPanel, "Peripherals", "NavPeripherals", "\uE767");
            AddNavItem(navPanel, "Processes",   "NavProcesses",   "\uE9D9");
            AddNavItem(navPanel, "Health",      "NavHealth",      "\uE95E");
            AddNavItem(navPanel, "Benchmark",   "NavBenchmark",   "\uEC4A");
            AddNavItem(navPanel, "OS",          "NavOs",          "\uE770");
            navScroll.Content = navPanel;
            sidebarDock.Children.Add(navScroll);

            _sidebarBorder.Child = sidebarDock;
            _rootGrid.Children.Add(_sidebarBorder);

            // Main Content Area
            DockPanel mainDock = new DockPanel { LastChildFill = true };
            Grid.SetColumn(mainDock, 1);

            // Top Header Bar
            _topBar = new Border
            {
                Background = GetTopBarBrush(),
                BorderBrush = GetCardBorder(false),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(24, 14, 24, 12)
            };
            DockPanel.SetDock(_topBar, Dock.Top);

            StackPanel topOuter = new StackPanel();

            Grid topGrid = new Grid();
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel titleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            _sectionTitle = new TextBlock
            {
                Text = Localization.T("TitleOverview"),
                FontFamily = DisplayFont,
                FontSize = 21,
                FontWeight = FontWeights.SemiBold,
                Foreground = TextPrimary
            };
            _sectionSubtitle = new TextBlock
            {
                Text = Localization.T("SubOverview"),
                FontSize = 12,
                Foreground = TextMuted,
                Margin = new Thickness(0, 2, 0, 0)
            };
            titleStack.Children.Add(_sectionTitle);
            titleStack.Children.Add(_sectionSubtitle);
            Grid.SetColumn(titleStack, 0);
            topGrid.Children.Add(titleStack);

            StackPanel actionPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(actionPanel, 1);

            _langBtn = CreateIconButton("\uE774", Localization.T("LangButton"), false, _accentBrush);
            _langBtn.Margin = new Thickness(0, 0, 6, 0);
            _langBtn.Click += OnToggleLanguageClick;

            _glassBtn = CreateIconButton("\uE706", Localization.T("GlassAero"), false, CyanBrush);
            _glassBtn.Margin = new Thickness(0, 0, 6, 0);
            _glassBtn.Click += OnCycleGlassClick;

            _hudBtn = CreateIconButton("\uE8A7", Localization.T("MiniHudBtn"), false, IndigoBrush);
            _hudBtn.Margin = new Thickness(0, 0, 6, 0);
            _hudBtn.Click += OnOpenMiniHudClick;

            _privacyBtn = CreateIconButton("\uE72E", Localization.T("PrivacyOn"), false, GreenBrush);
            _privacyBtn.Margin = new Thickness(0, 0, 6, 0);
            _privacyBtn.Click += OnTogglePrivacyClick;

            _exportBtn = CreateIconButton("\uE74E", Localization.T("ExportBtn"), false, PurpleBrush);
            _exportBtn.Margin = new Thickness(0, 0, 6, 0);
            _exportBtn.Click += OnExportClick;

            _copyBtn = CreateIconButton("\uE8C8", Localization.T("CopyReport"), false, TextSecondary);
            _copyBtn.Margin = new Thickness(0, 0, 6, 0);
            _copyBtn.Click += OnCopyReportClick;

            _refreshBtn = CreateIconButton("\uE72C", Localization.T("Refresh"), true, BrushFromHex("#FF0A1018"));
            _refreshBtn.Click += OnRefreshClick;

            actionPanel.Children.Add(_langBtn);
            actionPanel.Children.Add(_glassBtn);
            actionPanel.Children.Add(_hudBtn);
            actionPanel.Children.Add(_privacyBtn);
            actionPanel.Children.Add(_exportBtn);
            actionPanel.Children.Add(_copyBtn);
            actionPanel.Children.Add(_refreshBtn);
            topGrid.Children.Add(actionPanel);
            topOuter.Children.Add(topGrid);

            // Search Bar
            Border searchBorder = new Border
            {
                Background = BrushFromHex("#88121926"),
                BorderBrush = GetCardBorder(false),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(0, 10, 0, 0)
            };
            Grid searchGrid = new Grid();
            searchGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            searchGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            searchGrid.Children.Add(new TextBlock
            {
                Text = "\uE721",
                FontFamily = IconFont,
                FontSize = 13,
                Foreground = TextMuted,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            });

            Grid inputLayer = new Grid();
            _searchPlaceholder = new TextBlock
            {
                Text = Localization.T("SearchPlaceholder"),
                FontSize = 12.5,
                Foreground = TextMuted,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            _searchBox = new TextBox
            {
                FontSize = 12.5,
                Foreground = TextPrimary,
                CaretBrush = _accentBrush,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                VerticalAlignment = VerticalAlignment.Center
            };
            _searchBox.TextChanged += OnSearchTextChanged;
            inputLayer.Children.Add(_searchPlaceholder);
            inputLayer.Children.Add(_searchBox);
            Grid.SetColumn(inputLayer, 1);
            searchGrid.Children.Add(inputLayer);
            searchBorder.Child = searchGrid;
            topOuter.Children.Add(searchBorder);

            _topBar.Child = topOuter;
            mainDock.Children.Add(_topBar);

            ScrollViewer scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(24, 18, 20, 24)
            };
            _contentHost = new StackPanel();
            scroll.Content = _contentHost;
            mainDock.Children.Add(scroll);

            _rootGrid.Children.Add(mainDock);
            Content = _rootGrid;

            UpdateNavHighlight();
            UpdateAccentDotHighlights();
        }

        private void OnOpacitySliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_opacityValText == null) return;
            _glassOpacity = (int)Math.Round(e.NewValue);
            _opacityValText.Text = _glassOpacity + "%";
            _settings.GlassOpacity = _glassOpacity;
            _settings.Save();
            ApplyDwmBackdrop();
            ApplySurfaceTheme();
            RenderActiveSection();
        }

        private void UpdateAccentDotHighlights()
        {
            foreach (KeyValuePair<string, Border> kv in _accentDots)
            {
                kv.Value.BorderBrush = (kv.Key == _accentKey) ? Brushes.White : Brushes.Transparent;
            }
        }

        private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
        {
            _searchQuery = (_searchBox.Text ?? "").Trim();
            _searchPlaceholder.Visibility = _searchQuery.Length > 0 ? Visibility.Collapsed : Visibility.Visible;
            RenderActiveSection();
        }

        private void AddNavItem(StackPanel parent, string key, string labelKey, string glyph)
        {
            Border item = new Border
            {
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 8, 10, 8),
                Margin = new Thickness(0, 0, 0, 2),
                Cursor = Cursors.Hand,
                Background = Brushes.Transparent
            };

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(26) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border indicator = new Border
            {
                Width = 3,
                Height = 16,
                CornerRadius = new CornerRadius(2),
                Background = Brushes.Transparent,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(indicator, 0);
            grid.Children.Add(indicator);

            TextBlock icon = new TextBlock
            {
                Text = glyph,
                FontFamily = IconFont,
                FontSize = 14,
                Foreground = TextMuted,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            Grid.SetColumn(icon, 1);
            grid.Children.Add(icon);

            TextBlock txt = new TextBlock
            {
                Text = Localization.T(labelKey),
                Tag = labelKey,
                FontSize = 13,
                Foreground = TextSecondary,
                Margin = new Thickness(6, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(txt, 2);
            grid.Children.Add(txt);

            item.Child = grid;
            item.MouseEnter += delegate { if (_activeSection != key) item.Background = BrushFromHex("#33FFFFFF"); };
            item.MouseLeave += delegate { if (_activeSection != key) item.Background = Brushes.Transparent; };
            item.MouseLeftButtonUp += delegate
            {
                _activeSection = key;
                if (_searchBox.Text.Length > 0) _searchBox.Text = "";
                UpdateNavHighlight();
                RenderActiveSection();
            };

            _navItems[key] = item;
            _navIndicators[key] = indicator;
            _navIcons[key] = icon;
            _navLabels[key] = txt;
            parent.Children.Add(item);
        }

        private void ApplyLocalizedChrome()
        {
            Title = Localization.T("AppTitle");
            foreach (KeyValuePair<string, TextBlock> kv in _navLabels)
            {
                string labelKey = kv.Value.Tag as string;
                if (!string.IsNullOrEmpty(labelKey)) kv.Value.Text = Localization.T(labelKey);
            }

            SetIconButtonText(_langBtn, Localization.T("LangButton"), _accentBrush);
            _langBtn.ToolTip = Localization.T("LangTooltip");

            string glassLbl = _glassStyle == "Aero" ? Localization.T("GlassAero")
                : (_glassStyle == "Acrylic" ? Localization.T("GlassAcrylic") : Localization.T("GlassSolid"));
            SetIconButtonText(_glassBtn, glassLbl, _glassStyle == "Solid" ? TextMuted : CyanBrush);
            _glassBtn.ToolTip = Localization.T("GlassCycleTip");

            SetIconButtonText(_hudBtn, Localization.T("MiniHudBtn"), IndigoBrush);
            _hudBtn.ToolTip = Localization.T("MiniHudTip");

            SetIconButtonText(_privacyBtn, _privacyMode ? Localization.T("PrivacyOn") : Localization.T("PrivacyOff"), _privacyMode ? GreenBrush : AmberBrush);
            _privacyBtn.ToolTip = Localization.T("PrivacyTooltip");
            _privacyBtn.BorderBrush = _privacyMode ? GetCardBorder(false) : AmberBrush;

            SetIconButtonText(_exportBtn, Localization.T("ExportBtn"), PurpleBrush);
            _exportBtn.ToolTip = Localization.T("ExportTooltip");

            SetIconButtonText(_copyBtn, Localization.T("CopyReport"), TextSecondary);
            if (_refreshBtn.IsEnabled) SetIconButtonText(_refreshBtn, Localization.T("Refresh"));

            _searchPlaceholder.Text = Localization.T("SearchPlaceholder");
            _opacityLabelText.Text = Localization.T("OpacityLabel");
            _accentLabelText.Text = Localization.T("AccentLabel");

            _machineNameText.Text = _privacyMode ? Localization.T("PrivacyActive") : Environment.MachineName;
            _machineNameText.Foreground = _privacyMode ? GreenBrush : _accentBrush;

            _createdByText.Text = Localization.T("CreatedBy");
            _supportLabelText.Text = Localization.T("SupportLabel");

            _statusText.Text = _snapshot != null
                ? (Localization.T("UpdatedAt") + _snapshot.CollectedAt.ToString("HH:mm:ss"))
                : Localization.T("Scanning");
        }

        private void OnToggleLanguageClick(object sender, RoutedEventArgs e)
        {
            Localization.ToggleLanguage();
            _settings.UseGeorgian = Localization.IsGeorgian;
            _settings.Save();
            ApplyLocalizedChrome();
            RenderActiveSection();
        }

        private void OnCycleGlassClick(object sender, RoutedEventArgs e)
        {
            if (_glassStyle == "Aero") _glassStyle = "Acrylic";
            else if (_glassStyle == "Acrylic") _glassStyle = "Solid";
            else _glassStyle = "Aero";

            _settings.GlassStyle = _glassStyle;
            _settings.Save();
            ApplyDwmBackdrop();
            ApplySurfaceTheme();
            ApplyLocalizedChrome();
            RenderActiveSection();
        }

        private void OnOpenMiniHudClick(object sender, RoutedEventArgs e)
        {
            Hide();
            CompactHudWindow hud = new CompactHudWindow(_accentBrush, _glassOpacity, delegate
            {
                Show();
                Activate();
            });
            hud.Closed += delegate
            {
                if (!IsVisible)
                {
                    Show();
                    Activate();
                }
            };
            hud.Show();
        }

        private void OnTogglePrivacyClick(object sender, RoutedEventArgs e)
        {
            _privacyMode = !_privacyMode;
            _settings.PrivacyMode = _privacyMode;
            _settings.Save();
            ApplyLocalizedChrome();
            RenderActiveSection();
        }

        private void OnExportClick(object sender, RoutedEventArgs e)
        {
            if (_snapshot == null) return;
            try
            {
                SaveFileDialog dlg = new SaveFileDialog
                {
                    Title = Localization.T("ExportTooltip"),
                    FileName = "HardwareInfo_Specs_" + DateTime.Now.ToString("yyyyMMdd_HHmm"),
                    DefaultExt = ".png",
                    Filter = Localization.T("ExportFilter")
                };
                if (dlg.ShowDialog(this) == true)
                {
                    if (dlg.FileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                    {
                        SpecCardExporter.ExportPng(_snapshot, _lastBenchmark, _privacyMode, dlg.FileName);
                    }
                    else
                    {
                        ReportExporter.Export(_snapshot, _privacyMode, dlg.FileName);
                    }
                    SetIconButtonText(_exportBtn, Localization.T("Exported"), GreenBrush);
                    Task.Delay(1800).ContinueWith(delegate
                    {
                        Dispatcher.Invoke(new Action(delegate
                        {
                            SetIconButtonText(_exportBtn, Localization.T("ExportBtn"), PurpleBrush);
                        }));
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Localization.T("ExportFailed") + Environment.NewLine + ex.Message,
                    Localization.T("AppTitle"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateNavHighlight()
        {
            foreach (KeyValuePair<string, Border> kv in _navItems)
            {
                bool active = (kv.Key == _activeSection);
                kv.Value.Background = active ? BrushFromHex("#44FFFFFF") : Brushes.Transparent;
                _navIndicators[kv.Key].Background = active ? _accentBrush : Brushes.Transparent;
                _navIcons[kv.Key].Foreground = active ? _accentBrush : TextMuted;
                _navLabels[kv.Key].Foreground = active ? TextPrimary : TextSecondary;
                _navLabels[kv.Key].FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
            }
        }

        private Button CreateIconButton(string glyph, string text, bool primary, Brush iconBrush)
        {
            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal };
            TextBlock ico = new TextBlock
            {
                Text = glyph,
                FontFamily = IconFont,
                FontSize = 12,
                Foreground = iconBrush,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 5, 0)
            };
            TextBlock lbl = new TextBlock
            {
                Text = text,
                FontSize = 12,
                FontWeight = FontWeights.Medium,
                VerticalAlignment = VerticalAlignment.Center
            };
            sp.Children.Add(ico);
            sp.Children.Add(lbl);

            Button btn = new Button
            {
                Content = sp,
                Tag = new object[] { ico, lbl },
                Padding = new Thickness(9, 6, 9, 6),
                Cursor = Cursors.Hand,
                Foreground = primary ? BrushFromHex("#FF091018") : TextPrimary,
                Background = primary ? _accentBrush : BrushFromHex("#88161E2E"),
                BorderBrush = primary ? _accentBrush : GetCardBorder(false),
                BorderThickness = new Thickness(1)
            };

            ControlTemplate template = new ControlTemplate(typeof(Button));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(cp);

            template.VisualTree = border;
            btn.Template = template;

            btn.MouseEnter += delegate { if (btn.IsEnabled) btn.Opacity = 0.88; };
            btn.MouseLeave += delegate { btn.Opacity = 1.0; };
            return btn;
        }

        private static void SetIconButtonText(Button btn, string text, Brush iconBrush = null)
        {
            object[] parts = btn.Tag as object[];
            if (parts != null && parts.Length == 2)
            {
                TextBlock ico = parts[0] as TextBlock;
                TextBlock lbl = parts[1] as TextBlock;
                if (lbl != null) lbl.Text = text;
                if (ico != null && iconBrush != null) ico.Foreground = iconBrush;
            }
        }

        private static void OpenTrustedHttpsUrl(string url)
        {
            try
            {
                Uri parsed;
                if (!Uri.TryCreate(url, UriKind.Absolute, out parsed)) return;
                if (!string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)) return;
                if (!string.Equals(parsed.Host, "www.revolut.me", StringComparison.OrdinalIgnoreCase)) return;
                Process.Start(new ProcessStartInfo(parsed.AbsoluteUri) { UseShellExecute = true });
            }
            catch { }
        }

        private void OnRefreshClick(object sender, RoutedEventArgs e)
        {
            LoadHardwareAsync();
        }

        private void OnCopyReportClick(object sender, RoutedEventArgs e)
        {
            if (_snapshot == null) return;
            try
            {
                Clipboard.SetText(HardwareCollector.BuildTextSummary(_snapshot, _privacyMode));
                SetIconButtonText(_copyBtn, Localization.T("Copied"), GreenBrush);
                Task.Delay(1500).ContinueWith(delegate
                {
                    Dispatcher.Invoke(new Action(delegate
                    {
                        SetIconButtonText(_copyBtn, Localization.T("CopyReport"), TextSecondary);
                    }));
                });
            }
            catch { }
        }

        private void LoadHardwareAsync()
        {
            _refreshBtn.IsEnabled = false;
            SetIconButtonText(_refreshBtn, Localization.T("ScanningBtn"));
            _statusText.Text = Localization.T("QueryingSensors");

            if (_snapshot == null)
            {
                _contentHost.Children.Clear();
                _contentHost.Children.Add(new TextBlock
                {
                    Text = Localization.T("CollectingInfo"),
                    FontSize = 14,
                    Foreground = TextSecondary,
                    Margin = new Thickness(0, 12, 0, 0)
                });
            }

            Task.Factory.StartNew(new Func<HardwareSnapshot>(HardwareCollector.CollectAll))
                .ContinueWith(delegate(Task<HardwareSnapshot> t)
                {
                    Dispatcher.Invoke(new Action(delegate
                    {
                        _refreshBtn.IsEnabled = true;
                        SetIconButtonText(_refreshBtn, Localization.T("Refresh"));
                        if (t.Exception == null && t.Result != null)
                        {
                            _snapshot = t.Result;
                            _statusText.Text = Localization.T("UpdatedAt") + _snapshot.CollectedAt.ToString("HH:mm:ss");
                            RenderActiveSection();
                        }
                        else
                        {
                            _statusText.Text = Localization.T("ScanFailed");
                        }
                    }));
                });
        }

        private void RenderActiveSection()
        {
            _contentHost.Children.Clear();
            _liveCpuVal = null; _liveGpuVal = null; _liveGpuSub = null;
            _liveRamVal = null; _liveRamSub = null;
            _liveNetVal = null; _liveNetSub = null;
            _liveCpuLine = null; _liveGpuLine = null; _liveRamLine = null; _liveNetLine = null;

            if (_snapshot == null) return;

            if (!string.IsNullOrEmpty(_searchQuery))
            {
                _sectionTitle.Text = Localization.T("SearchResultsTitle");
                _sectionSubtitle.Text = Localization.T("SearchResultsSub") + " — \"" + _searchQuery + "\"";
                RenderSearchResults(_searchQuery);
                return;
            }

            switch (_activeSection)
            {
                case "Overview":
                    _sectionTitle.Text = Localization.T("TitleOverview");
                    _sectionSubtitle.Text = Localization.T("SubOverview");
                    RenderOverview();
                    break;
                case "CPU":
                    _sectionTitle.Text = Localization.T("TitleCpu");
                    _sectionSubtitle.Text = Localization.T("SubCpu");
                    RenderCpu();
                    break;
                case "GPU":
                    _sectionTitle.Text = Localization.T("TitleGpu");
                    _sectionSubtitle.Text = Localization.T("SubGpu");
                    RenderGpu();
                    break;
                case "Memory":
                    _sectionTitle.Text = Localization.T("TitleMemory");
                    _sectionSubtitle.Text = Localization.T("SubMemory");
                    RenderMemory();
                    break;
                case "Storage":
                    _sectionTitle.Text = Localization.T("TitleStorage");
                    _sectionSubtitle.Text = Localization.T("SubStorage");
                    RenderStorage();
                    break;
                case "Motherboard":
                    _sectionTitle.Text = Localization.T("TitleMotherboard");
                    _sectionSubtitle.Text = Localization.T("SubMotherboard");
                    RenderMotherboard();
                    break;
                case "Network":
                    _sectionTitle.Text = Localization.T("TitleNetwork");
                    _sectionSubtitle.Text = Localization.T("SubNetwork");
                    RenderNetwork();
                    break;
                case "Peripherals":
                    _sectionTitle.Text = Localization.T("TitlePeripherals");
                    _sectionSubtitle.Text = Localization.T("SubPeripherals");
                    RenderPeripherals();
                    break;
                case "Processes":
                    _sectionTitle.Text = Localization.T("TitleProcesses");
                    _sectionSubtitle.Text = Localization.T("SubProcesses");
                    RenderProcesses();
                    break;
                case "Health":
                    _sectionTitle.Text = Localization.T("TitleHealth");
                    _sectionSubtitle.Text = Localization.T("SubHealth");
                    RenderHealth();
                    break;
                case "Benchmark":
                    _sectionTitle.Text = Localization.T("TitleBenchmark");
                    _sectionSubtitle.Text = Localization.T("SubBenchmark");
                    RenderBenchmark();
                    break;
                case "OS":
                    _sectionTitle.Text = Localization.T("TitleOs");
                    _sectionSubtitle.Text = Localization.T("SubOs");
                    RenderOs();
                    break;
            }
        }

        private void RenderSearchResults(string query)
        {
            string q = query.ToLowerInvariant();
            List<KeyValuePair<string, string>> matches = new List<KeyValuePair<string, string>>();

            Action<string, string, string> check = delegate(string cat, string lbl, string val)
            {
                string safeVal = string.IsNullOrEmpty(val) ? "N/A" : val;
                if (cat.ToLowerInvariant().Contains(q) || lbl.ToLowerInvariant().Contains(q) || safeVal.ToLowerInvariant().Contains(q))
                    matches.Add(new KeyValuePair<string, string>(cat + " • " + lbl, safeVal));
            };

            check("CPU", "Model", _snapshot.Cpu.Name);
            check("CPU", Localization.T("LblSocket"), _snapshot.Cpu.Socket);
            check("CPU", Localization.T("LblMaxClock"), HardwareCollector.FormatClockMhz(_snapshot.Cpu.MaxClockMhz));
            foreach (GpuInfo g in _snapshot.Gpus)
            {
                check("GPU", g.Name, "VRAM: " + HardwareCollector.FormatBytes(g.VramBytes) + " • Driver " + g.DriverVersion);
            }
            foreach (MemoryModuleInfo m in _snapshot.Memory.Modules)
            {
                check("RAM", m.Slot, HardwareCollector.FormatBytes(m.CapacityBytes) + " " + m.MemoryType + " @ " + m.SpeedMhz + " MHz (" + m.Manufacturer + ")");
            }
            foreach (PhysicalDiskInfo d in _snapshot.PhysicalDisks)
            {
                check("Storage", d.Model, d.DriveKind + " • " + d.HealthStatus + " • " + HardwareCollector.FormatBytes(d.SizeBytes));
            }
            check("Motherboard", Localization.T("LblBoardProduct"), _snapshot.Motherboard.BoardManufacturer + " " + _snapshot.Motherboard.BoardProduct);
            check("BIOS", Localization.T("LblBiosVersion"), _snapshot.Motherboard.BiosVersion + " • " + _snapshot.Motherboard.FirmwareType + " • Secure Boot: " + _snapshot.Motherboard.SecureBoot);
            foreach (UsbDeviceInfo u in _snapshot.UsbDevices)
            {
                check("USB/BT", u.Category, u.Name + " (" + u.Manufacturer + ")");
            }
            check("OS", Localization.T("LblEdition"), _snapshot.Os.Caption + " " + _snapshot.Os.DisplayVersion + " Build " + _snapshot.Os.BuildNumber);

            if (matches.Count == 0)
            {
                _contentHost.Children.Add(CreateEmptyMessage(Localization.T("SearchNoMatches")));
                return;
            }

            Border card = CreateCard(Localization.T("SearchResultsTitle") + " (" + matches.Count + ")", "\uE721", _accentBrush);
            StackPanel body = (StackPanel)card.Tag;
            foreach (KeyValuePair<string, string> m in matches) AddRow(body, m.Key, m.Value);
            _contentHost.Children.Add(card);
        }

        private void RenderOverview()
        {
            Border hero = new Border
            {
                Background = GetCardBrush(true),
                BorderBrush = GetCardBorder(true),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(22, 16, 22, 16),
                Margin = new Thickness(0, 0, 0, 16),
                Effect = CreateCardShadow()
            };

            StackPanel heroStack = new StackPanel();
            heroStack.Children.Add(new TextBlock
            {
                Text = _snapshot.Os.Caption + " " + _snapshot.Os.DisplayVersion,
                FontFamily = DisplayFont,
                FontSize = 19,
                FontWeight = FontWeights.SemiBold,
                Foreground = TextPrimary
            });
            heroStack.Children.Add(new TextBlock
            {
                Text = string.Format("Build {0}  •  {1}  •  {2}: {3}",
                    _snapshot.Os.BuildNumber, _snapshot.Os.Architecture, Localization.T("LblUptime"), _snapshot.Os.Uptime),
                FontSize = 12.5,
                Foreground = TextSecondary,
                Margin = new Thickness(0, 4, 0, 12)
            });

            WrapPanel pills = new WrapPanel();
            pills.Children.Add(CreatePill(_snapshot.Cpu.PhysicalCores + "C / " + _snapshot.Cpu.LogicalProcessors + "T", _accentBrush));
            pills.Children.Add(CreatePill(HardwareCollector.FormatBytes(_snapshot.Memory.TotalBytes) + " RAM", GreenBrush));
            if (_snapshot.Gpus.Count > 0 && _snapshot.Gpus[0].VramBytes > 0)
                pills.Children.Add(CreatePill(HardwareCollector.FormatBytes(_snapshot.Gpus[0].VramBytes) + " VRAM", PurpleBrush));
            pills.Children.Add(CreatePill(_snapshot.Motherboard.FirmwareType, CyanBrush));
            bool sbOn = string.Equals(_snapshot.Motherboard.SecureBoot, "Enabled", StringComparison.OrdinalIgnoreCase);
            pills.Children.Add(CreatePill("Secure Boot: " + _snapshot.Motherboard.SecureBoot, sbOn ? GreenBrush : AmberBrush));
            heroStack.Children.Add(pills);
            hero.Child = heroStack;
            _contentHost.Children.Add(hero);

            // Live Sparklines Row (4 columns: CPU | GPU | RAM | Network)
            UniformGrid liveGrid = new UniformGrid { Columns = 4, Margin = new Thickness(0, 0, -12, 14) };
            TextBlock cpuSubTmp;
            liveGrid.Children.Add(CreateLiveSparklineCard(Localization.T("LiveCpu"), "\uE950", _accentBrush, out _liveCpuVal, out cpuSubTmp, out _liveCpuLine, false));
            cpuSubTmp.Text = _snapshot.Cpu.PhysicalCores + "C / " + _snapshot.Cpu.LogicalProcessors + "T";
            liveGrid.Children.Add(CreateLiveSparklineCard(Localization.T("LiveGpu"), "\uE7F4", PurpleBrush, out _liveGpuVal, out _liveGpuSub, out _liveGpuLine, false));
            liveGrid.Children.Add(CreateLiveSparklineCard(Localization.T("LiveRam"), "\uE964", GreenBrush, out _liveRamVal, out _liveRamSub, out _liveRamLine, false));
            liveGrid.Children.Add(CreateLiveSparklineCard(Localization.T("LiveNet"), "\uE839", CyanBrush, out _liveNetVal, out _liveNetSub, out _liveNetLine, true));
            _contentHost.Children.Add(liveGrid);
            UpdateLiveTelemetryWidgets();

            // Summary Cards
            UniformGrid cards = new UniformGrid { Columns = 2, Margin = new Thickness(0, 0, -12, 6) };
            cards.Children.Add(CreateSummaryCard("\uE950", Localization.T("CatCpu"), _snapshot.Cpu.Name,
                string.Format("{0}C / {1}T  •  Max {2}", _snapshot.Cpu.PhysicalCores, _snapshot.Cpu.LogicalProcessors, HardwareCollector.FormatClockMhz(_snapshot.Cpu.MaxClockMhz)),
                "CPU", _accentBrush));

            string gpuMain = _snapshot.Gpus.Count > 0 ? _snapshot.Gpus[0].Name : Localization.T("NoGpuDetected");
            string gpuSub = _snapshot.Gpus.Count > 0
                ? string.Format("VRAM: {0}  •  {1} {2}", HardwareCollector.FormatBytes(_snapshot.Gpus[0].VramBytes), Localization.T("LblDriverVersion"), _snapshot.Gpus[0].DriverVersion)
                : "N/A";
            cards.Children.Add(CreateSummaryCard("\uE7F4", Localization.T("CatGpu"), gpuMain, gpuSub, "GPU", PurpleBrush));

            cards.Children.Add(CreateSummaryCard("\uE964", Localization.T("CatMemory"),
                HardwareCollector.FormatBytes(_snapshot.Memory.TotalBytes) + " RAM",
                string.Format("{0}: {1} ({2}%)  •  {3} DIMM", Localization.T("LblUsedRam"), HardwareCollector.FormatBytes(_snapshot.Memory.UsedBytes), _snapshot.Memory.UsagePercent, _snapshot.Memory.Modules.Count),
                "Memory", GreenBrush));

            ulong totalDisk = 0;
            foreach (PhysicalDiskInfo d in _snapshot.PhysicalDisks) totalDisk += d.SizeBytes;
            cards.Children.Add(CreateSummaryCard("\uEDA2", Localization.T("CatStorage"),
                string.Format("{0} — {1}", _snapshot.PhysicalDisks.Count, HardwareCollector.FormatBytes(totalDisk)),
                _snapshot.Volumes.Count + Localization.T("MountedVolumes"), "Storage", AmberBrush));

            cards.Children.Add(CreateSummaryCard("\uE7F8", Localization.T("CatMotherboard"),
                (_snapshot.Motherboard.BoardManufacturer + " " + _snapshot.Motherboard.BoardProduct).Trim(),
                string.Format("BIOS {0}  •  {1}", _snapshot.Motherboard.BiosVersion, _snapshot.Motherboard.FirmwareType), "Motherboard", CyanBrush));

            int upNets = 0;
            foreach (NetworkAdapterInfo n in _snapshot.NetworkAdapters) if (string.Equals(n.Status, "Up", StringComparison.OrdinalIgnoreCase)) upNets++;
            cards.Children.Add(CreateSummaryCard("\uE839", Localization.T("CatNetwork"),
                upNets + Localization.T("ActiveNetAdapters"),
                _snapshot.NetworkAdapters.Count + Localization.T("TotalInterfaces"), "Network", IndigoBrush));

            _contentHost.Children.Add(cards);

            Border utilCard = CreateCard(Localization.T("UtilCardTitle"), "\uE9D9", _accentBrush);
            StackPanel utilBody = (StackPanel)utilCard.Tag;
            utilBody.Children.Add(CreateUsageBar(
                Localization.T("SystemRam"),
                string.Format("{0} / {1} ({2}%)", HardwareCollector.FormatBytes(_snapshot.Memory.UsedBytes), HardwareCollector.FormatBytes(_snapshot.Memory.TotalBytes), _snapshot.Memory.UsagePercent),
                _snapshot.Memory.UsagePercent));
            foreach (LogicalVolumeInfo vol in _snapshot.Volumes)
            {
                utilBody.Children.Add(CreateUsageBar(
                    string.Format("{0}{1} ({2})", Localization.T("DrivePrefix"), vol.DriveLetter, vol.VolumeLabel),
                    string.Format("{0} / {1} ({2}%)", HardwareCollector.FormatBytes(vol.UsedBytes), HardwareCollector.FormatBytes(vol.TotalBytes), vol.UsagePercent),
                    vol.UsagePercent));
            }
            _contentHost.Children.Add(utilCard);
        }

        private void RenderProcesses()
        {
            Border procCard = CreateCard(Localization.T("TopProcessesCard"), "\uE9D9", _accentBrush);
            StackPanel procBody = (StackPanel)procCard.Tag;
            foreach (ProcessSummaryInfo p in _snapshot.TopProcesses)
            {
                AddRow(procBody, p.Name + "  (PID " + p.Pid + ")", string.Format("{0:0.0} MB", p.MemoryMb), true);
            }
            _contentHost.Children.Add(procCard);

            Border startCard = CreateCard(Localization.T("StartupAppsCard"), "\uE7E8", AmberBrush);
            StackPanel startBody = (StackPanel)startCard.Tag;
            if (_snapshot.StartupApps.Count == 0)
            {
                startBody.Children.Add(CreateEmptyMessage(Localization.T("NoStartupApps")));
            }
            else
            {
                foreach (StartupAppInfo st in _snapshot.StartupApps)
                {
                    string cmd = _privacyMode ? ("[" + st.Scope + "] " + Localization.T("RedactedText")) : ("[" + st.Scope + "] " + st.Command);
                    AddRow(startBody, st.Name, cmd, true);
                }
            }
            _contentHost.Children.Add(startCard);
        }

        private void RenderBenchmark()
        {
            Border topCard = CreateCard(Localization.T("TitleBenchmark"), "\uEC4A", _accentBrush);
            StackPanel body = (StackPanel)topCard.Tag;

            body.Children.Add(new TextBlock
            {
                Text = Localization.T("BenchHint"),
                FontSize = 13,
                Foreground = TextSecondary,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 14)
            });

            Button runBtn = CreateIconButton("\uE768", _benchmarkRunning ? Localization.T("RunningBenchBtn") : Localization.T("RunBenchBtn"), true, BrushFromHex("#FF0A1018"));
            runBtn.IsEnabled = !_benchmarkRunning;
            runBtn.HorizontalAlignment = HorizontalAlignment.Left;
            runBtn.Click += delegate
            {
                _benchmarkRunning = true;
                RenderActiveSection();
                Task.Factory.StartNew(new Func<BenchmarkResult>(QuickBenchmark.Run))
                    .ContinueWith(delegate(Task<BenchmarkResult> t)
                    {
                        Dispatcher.Invoke(new Action(delegate
                        {
                            _benchmarkRunning = false;
                            if (t.Exception == null && t.Result != null) _lastBenchmark = t.Result;
                            RenderActiveSection();
                        }));
                    });
            };
            body.Children.Add(runBtn);
            _contentHost.Children.Add(topCard);

            if (_lastBenchmark != null)
            {
                UniformGrid scoreGrid = new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, -12, 14) };
                scoreGrid.Children.Add(CreateScoreCard(Localization.T("BenchSingle"), _lastBenchmark.SingleCoreScore.ToString("N0") + " pts", "1 Thread", _accentBrush));
                scoreGrid.Children.Add(CreateScoreCard(Localization.T("BenchMulti"), _lastBenchmark.MultiCoreScore.ToString("N0") + " pts", _lastBenchmark.LogicalCores + " Threads", GreenBrush));
                scoreGrid.Children.Add(CreateScoreCard(Localization.T("BenchMem"), string.Format("{0:0.0} GB/s", _lastBenchmark.MemoryBandwidthGbSec), "32 MB Buffer Copy", PurpleBrush));
                _contentHost.Children.Add(scoreGrid);
            }
        }

        private Border CreateScoreCard(string label, string bigVal, string sub, Brush accent)
        {
            Border card = new Border
            {
                Background = GetCardBrush(false),
                BorderBrush = GetCardBorder(true),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(18, 16, 18, 16),
                Margin = new Thickness(0, 0, 12, 0),
                Effect = CreateCardShadow()
            };
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = label, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = accent });
            sp.Children.Add(new TextBlock { Text = bigVal, FontFamily = DisplayFont, FontSize = 26, FontWeight = FontWeights.Bold, Foreground = TextPrimary, Margin = new Thickness(0, 6, 0, 4) });
            sp.Children.Add(new TextBlock { Text = sub, FontSize = 12, Foreground = TextSecondary });
            card.Child = sp;
            return card;
        }

        private Border CreateLiveSparklineCard(string title, string glyph, Brush accent, out TextBlock valueText, out TextBlock subText, out Polyline sparkLine, bool compactValue)
        {
            Border card = new Border
            {
                Background = GetCardBrush(false),
                BorderBrush = GetCardBorder(false),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(16, 13, 16, 12),
                Margin = new Thickness(0, 0, 12, 0),
                Effect = CreateCardShadow()
            };

            StackPanel sp = new StackPanel();
            StackPanel head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            head.Children.Add(new TextBlock { Text = glyph, FontFamily = IconFont, FontSize = 12, Foreground = accent, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
            head.Children.Add(new TextBlock { Text = title, FontSize = 10.5, FontWeight = FontWeights.SemiBold, Foreground = accent, VerticalAlignment = VerticalAlignment.Center });
            sp.Children.Add(head);

            valueText = new TextBlock { Text = "0%", FontFamily = DisplayFont, FontSize = compactValue ? 18 : 22, FontWeight = FontWeights.SemiBold, Foreground = TextPrimary };
            sp.Children.Add(valueText);

            subText = new TextBlock { Text = "", FontSize = 11.5, Foreground = TextSecondary, Margin = new Thickness(0, 2, 0, 8) };
            sp.Children.Add(subText);

            Canvas graphCanvas = new Canvas { Height = 38, ClipToBounds = true };
            sparkLine = new Polyline { Stroke = accent, StrokeThickness = 2.2, StrokeLineJoin = PenLineJoin.Round };
            graphCanvas.Children.Add(sparkLine);
            sp.Children.Add(graphCanvas);

            card.Child = sp;
            return card;
        }

        private void RenderPeripherals()
        {
            Border dispCard = CreateCard(Localization.T("ConnectedDisplays"), "\uE7F4", _accentBrush);
            StackPanel dispBody = (StackPanel)dispCard.Tag;
            if (_snapshot.Displays.Count == 0) dispBody.Children.Add(CreateEmptyMessage(Localization.T("NoDisplays")));
            else
            {
                for (int i = 0; i < _snapshot.Displays.Count; i++)
                {
                    DisplayInfo d = _snapshot.Displays[i];
                    string title = d.Name + (d.IsPrimary ? (" (" + Localization.T("LblPrimary") + ")") : "");
                    AddRow(dispBody, "Monitor #" + (i + 1), title);
                    AddRow(dispBody, Localization.T("LblResolution"), d.Resolution + " (" + d.BitsPerPixel + "-bit)");
                    AddRow(dispBody, Localization.T("LblWorkingArea"), d.WorkingArea);
                    AddRow(dispBody, Localization.T("LblDeviceName"), d.DeviceName, true);
                }
            }
            _contentHost.Children.Add(dispCard);

            Border audCard = CreateCard(Localization.T("AudioDevices"), "\uE767", PurpleBrush);
            StackPanel audBody = (StackPanel)audCard.Tag;
            if (_snapshot.AudioDevices.Count == 0) audBody.Children.Add(CreateEmptyMessage(Localization.T("NoAudio")));
            else foreach (AudioDeviceInfo a in _snapshot.AudioDevices) AddRow(audBody, a.Name, a.Manufacturer + "  •  " + a.Status);
            _contentHost.Children.Add(audCard);

            Border usbCard = CreateCard(Localization.T("UsbBtDevices"), "\uE88E", CyanBrush);
            StackPanel usbBody = (StackPanel)usbCard.Tag;
            if (_snapshot.UsbDevices.Count == 0) usbBody.Children.Add(CreateEmptyMessage(Localization.T("NoUsbDevices")));
            else foreach (UsbDeviceInfo u in _snapshot.UsbDevices) AddRow(usbBody, u.Name, u.Category + "  •  " + u.Manufacturer);
            _contentHost.Children.Add(usbCard);
        }

        private void RenderCpu()
        {
            CpuInfo c = _snapshot.Cpu;
            Border card = CreateCard(c.Name, "\uE950", _accentBrush);
            StackPanel body = (StackPanel)card.Tag;
            AddRow(body, Localization.T("LblManufacturer"), c.Manufacturer);
            AddRow(body, Localization.T("LblDescription"), c.Description);
            AddRow(body, Localization.T("LblArchitecture"), c.Architecture);
            AddRow(body, Localization.T("LblSocket"), c.Socket);
            AddRow(body, Localization.T("LblPhysicalCores"), c.PhysicalCores.ToString());
            AddRow(body, Localization.T("LblLogicalProcs"), c.LogicalProcessors.ToString());
            AddRow(body, Localization.T("LblMaxClock"), HardwareCollector.FormatClockMhz(c.MaxClockMhz));
            AddRow(body, Localization.T("LblCurrentClock"), HardwareCollector.FormatClockMhz(c.CurrentClockMhz));
            AddRow(body, Localization.T("LblL2Cache"), c.L2CacheKb > 0 ? (c.L2CacheKb + " KB") : "N/A");
            AddRow(body, Localization.T("LblL3Cache"), c.L3CacheKb > 0 ? (c.L3CacheKb + " KB") : "N/A");
            AddRow(body, Localization.T("LblVirtualization"), c.Virtualization);
            AddRow(body, Localization.T("LblCurrentLoad"), c.LoadPercentage + "%");
            AddRow(body, Localization.T("LblProcessorId"), HardwareCollector.Redact(c.ProcessorId, _privacyMode), true);
            _contentHost.Children.Add(card);
        }

        private void RenderGpu()
        {
            if (_snapshot.Gpus.Count == 0) { _contentHost.Children.Add(CreateEmptyMessage(Localization.T("NoGpuMsg"))); return; }
            for (int i = 0; i < _snapshot.Gpus.Count; i++)
            {
                GpuInfo g = _snapshot.Gpus[i];
                Border card = CreateCard("GPU #" + (i + 1) + " — " + g.Name, "\uE7F4", PurpleBrush);
                StackPanel body = (StackPanel)card.Tag;
                AddRow(body, Localization.T("LblManufacturer"), g.Manufacturer);
                AddRow(body, Localization.T("LblVideoProcessor"), g.VideoProcessor);
                AddRow(body, Localization.T("LblDedicatedVram"), g.VramBytes > 0 ? HardwareCollector.FormatBytes(g.VramBytes) : "Shared / N/A");
                AddRow(body, Localization.T("LblDriverVersion"), g.DriverVersion, true);
                AddRow(body, Localization.T("LblDriverDate"), g.DriverDate);
                AddRow(body, Localization.T("LblResolution"), g.Resolution);
                AddRow(body, Localization.T("LblRefreshRate"), g.RefreshRate);
                AddRow(body, Localization.T("LblStatus"), g.Status);
                _contentHost.Children.Add(card);
            }
        }

        private void RenderMemory()
        {
            MemoryInfo m = _snapshot.Memory;
            Border summaryCard = CreateCard(Localization.T("MemoryOverview"), "\uE964", GreenBrush);
            StackPanel sumBody = (StackPanel)summaryCard.Tag;
            sumBody.Children.Add(CreateUsageBar(
                Localization.T("PhysicalRamUsage"),
                string.Format("{0} / {1} ({2}%)", HardwareCollector.FormatBytes(m.UsedBytes), HardwareCollector.FormatBytes(m.TotalBytes), m.UsagePercent),
                m.UsagePercent));
            AddRow(sumBody, Localization.T("LblTotalRam"), HardwareCollector.FormatBytes(m.TotalBytes));
            AddRow(sumBody, Localization.T("LblAvailRam"), HardwareCollector.FormatBytes(m.AvailableBytes));
            AddRow(sumBody, Localization.T("LblUsedRam"), HardwareCollector.FormatBytes(m.UsedBytes));
            AddRow(sumBody, Localization.T("LblPopulatedSlots"), m.Modules.Count.ToString());
            _contentHost.Children.Add(summaryCard);

            for (int i = 0; i < m.Modules.Count; i++)
            {
                MemoryModuleInfo mod = m.Modules[i];
                Border modCard = CreateCard(Localization.T("SlotPrefix") + mod.Slot, "\uE964", _accentBrush);
                StackPanel modBody = (StackPanel)modCard.Tag;
                AddRow(modBody, Localization.T("LblCapacity"), HardwareCollector.FormatBytes(mod.CapacityBytes));
                AddRow(modBody, Localization.T("LblType"), mod.MemoryType);
                AddRow(modBody, Localization.T("LblSpeed"), mod.SpeedMhz > 0 ? (mod.SpeedMhz + " MHz") : "N/A");
                AddRow(modBody, Localization.T("LblFormFactor"), mod.FormFactor);
                AddRow(modBody, Localization.T("LblManufacturer"), mod.Manufacturer);
                AddRow(modBody, Localization.T("LblPartNumber"), mod.PartNumber, true);
                _contentHost.Children.Add(modCard);
            }
        }

        private void RenderStorage()
        {
            Border volCard = CreateCard(Localization.T("LogicalVolumes"), "\uEDA2", AmberBrush);
            StackPanel volBody = (StackPanel)volCard.Tag;
            if (_snapshot.Volumes.Count == 0) volBody.Children.Add(CreateEmptyMessage(Localization.T("NoVolumes")));
            else
            {
                foreach (LogicalVolumeInfo v in _snapshot.Volumes)
                {
                    volBody.Children.Add(CreateUsageBar(
                        string.Format("{0}  {1}  [{2}]", v.DriveLetter, v.VolumeLabel, v.FileSystem),
                        string.Format("{0} / {1} ({2}%)", HardwareCollector.FormatBytes(v.UsedBytes), HardwareCollector.FormatBytes(v.TotalBytes), v.UsagePercent),
                        v.UsagePercent));
                }
            }
            _contentHost.Children.Add(volCard);

            for (int i = 0; i < _snapshot.PhysicalDisks.Count; i++)
            {
                PhysicalDiskInfo d = _snapshot.PhysicalDisks[i];
                bool healthy = string.Equals(d.HealthStatus, "Healthy", StringComparison.OrdinalIgnoreCase);
                Border diskCard = CreateCard(Localization.T("PhysicalDiskPrefix") + i + " — " + d.Model, "\uEDA2", healthy ? GreenBrush : AmberBrush);
                StackPanel diskBody = (StackPanel)diskCard.Tag;
                AddRow(diskBody, Localization.T("LblDriveType"), d.DriveKind);
                AddRow(diskBody, Localization.T("LblBusType"), d.BusType);
                AddRow(diskBody, Localization.T("LblHealthStatus"), d.HealthStatus);
                AddRow(diskBody, Localization.T("LblCapacity"), HardwareCollector.FormatBytes(d.SizeBytes));
                AddRow(diskBody, Localization.T("LblPartitions"), d.Partitions.ToString());
                AddRow(diskBody, Localization.T("LblSerialNumber"), HardwareCollector.Redact(d.SerialNumber, _privacyMode), true);
                _contentHost.Children.Add(diskCard);
            }
        }

        private void RenderMotherboard()
        {
            MotherboardInfo mb = _snapshot.Motherboard;
            Border boardCard = CreateCard(Localization.T("MotherboardSystem"), "\uE7F8", CyanBrush);
            StackPanel boardBody = (StackPanel)boardCard.Tag;
            AddRow(boardBody, Localization.T("LblBoardMfg"), mb.BoardManufacturer);
            AddRow(boardBody, Localization.T("LblBoardProduct"), mb.BoardProduct);
            AddRow(boardBody, Localization.T("LblBoardVersion"), mb.BoardVersion);
            AddRow(boardBody, Localization.T("LblBoardSerial"), HardwareCollector.Redact(mb.BoardSerial, _privacyMode), true);
            AddRow(boardBody, Localization.T("LblSysMfg"), mb.SystemManufacturer);
            AddRow(boardBody, Localization.T("LblSysModel"), mb.SystemModel);
            _contentHost.Children.Add(boardCard);

            Border biosCard = CreateCard(Localization.T("BiosUefi"), "\uE72E", GreenBrush);
            StackPanel biosBody = (StackPanel)biosCard.Tag;
            AddRow(biosBody, Localization.T("LblBiosVendor"), mb.BiosManufacturer);
            AddRow(biosBody, Localization.T("LblBiosVersion"), mb.BiosVersion, true);
            AddRow(biosBody, Localization.T("LblReleaseDate"), mb.BiosReleaseDate);
            AddRow(biosBody, Localization.T("LblSmbios"), mb.SmbiosVersion);
            AddRow(biosBody, Localization.T("LblFirmwareMode"), mb.FirmwareType);
            AddRow(biosBody, Localization.T("LblSecureBoot"), mb.SecureBoot);
            _contentHost.Children.Add(biosCard);
        }

        private void RenderHealth()
        {
            HealthReadinessInfo h = _snapshot.Health;
            if (h == null) return;

            Border secCard = CreateCard(Localization.T("HealthSecurityCard"), "\uE72E", GreenBrush);
            StackPanel secBody = (StackPanel)secCard.Tag;
            AddRow(secBody, Localization.T("LblTpm"), h.TpmStatus);
            AddRow(secBody, Localization.T("LblSecureBoot"), h.SecureBootStatus);
            AddRow(secBody, Localization.T("LblHvci"), h.HvciStatus);
            AddRow(secBody, Localization.T("LblFirmwareMode"), _snapshot.Motherboard.FirmwareType);
            _contentHost.Children.Add(secCard);

            Border gameCard = CreateCard(Localization.T("HealthGamingCard"), "\uE7FC", _accentBrush);
            StackPanel gameBody = (StackPanel)gameCard.Tag;
            AddRow(gameBody, Localization.T("LblHags"), h.HagsStatus);
            AddRow(gameBody, Localization.T("LblGameMode"), h.GameModeStatus);
            AddRow(gameBody, Localization.T("LblRamSpeedCheck"), h.RamSpeedHint);
            AddRow(gameBody, Localization.T("LblPowerPlan"), _snapshot.Os.PowerPlan);
            _contentHost.Children.Add(gameCard);
        }

        private void RenderNetwork()
        {
            // DNS & Ping Latency Card
            Border pingCard = CreateCard(Localization.T("PingCardTitle"), "\uE701", _accentBrush);
            StackPanel pingBody = (StackPanel)pingCard.Tag;
            pingBody.Children.Add(new TextBlock
            {
                Text = Localization.T("PingHint"),
                FontSize = 12.5,
                Foreground = TextSecondary,
                Margin = new Thickness(0, 0, 0, 10)
            });

            Button pingBtn = CreateIconButton("\uE768", _pingRunning ? Localization.T("RunningPingBtn") : Localization.T("RunPingBtn"), true, BrushFromHex("#FF0A1018"));
            pingBtn.IsEnabled = !_pingRunning;
            pingBtn.HorizontalAlignment = HorizontalAlignment.Left;
            pingBtn.Margin = new Thickness(0, 0, 0, 10);
            pingBtn.Click += delegate
            {
                _pingRunning = true;
                RenderActiveSection();
                Task.Factory.StartNew(new Func<List<PingResultInfo>>(HardwareCollector.RunPingTests))
                    .ContinueWith(delegate(Task<List<PingResultInfo>> t)
                    {
                        Dispatcher.Invoke(new Action(delegate
                        {
                            _pingRunning = false;
                            if (t.Exception == null && t.Result != null) _pingResults = t.Result;
                            RenderActiveSection();
                        }));
                    });
            };
            pingBody.Children.Add(pingBtn);

            if (_pingResults != null)
            {
                foreach (PingResultInfo r in _pingResults)
                {
                    string val = r.Success ? (r.RoundtripMs + " ms") : "Timeout / Unreachable";
                    AddRow(pingBody, r.Label + " (" + r.Host + ")", val, true);
                }
            }
            _contentHost.Children.Add(pingCard);

            if (_snapshot.NetworkAdapters.Count == 0) { _contentHost.Children.Add(CreateEmptyMessage(Localization.T("NoNetwork"))); return; }
            foreach (NetworkAdapterInfo net in _snapshot.NetworkAdapters)
            {
                bool isUp = string.Equals(net.Status, "Up", StringComparison.OrdinalIgnoreCase);
                Border card = CreateCard(net.Name + "  •  " + net.Status, "\uE839", isUp ? GreenBrush : TextMuted);
                StackPanel body = (StackPanel)card.Tag;
                AddRow(body, Localization.T("LblDescription"), net.Description);
                AddRow(body, Localization.T("LblInterfaceType"), net.AdapterType);
                AddRow(body, Localization.T("LblLinkSpeed"), net.Speed);
                AddRow(body, Localization.T("LblMacAddress"), HardwareCollector.Redact(net.MacAddress, _privacyMode), true);
                AddRow(body, Localization.T("LblIPv4"), HardwareCollector.Redact(net.IPv4Addresses, _privacyMode), true);
                AddRow(body, Localization.T("LblIPv6"), HardwareCollector.Redact(net.IPv6Addresses, _privacyMode), true);
                AddRow(body, Localization.T("LblGateway"), HardwareCollector.Redact(net.Gateways, _privacyMode), true);
                AddRow(body, Localization.T("LblDns"), HardwareCollector.Redact(net.DnsServers, _privacyMode), true);
                _contentHost.Children.Add(card);
            }
        }

        private void RenderOs()
        {
            OsInfo os = _snapshot.Os;
            Border osCard = CreateCard(Localization.T("WindowsOs"), "\uE770", _accentBrush);
            StackPanel osBody = (StackPanel)osCard.Tag;
            AddRow(osBody, Localization.T("LblEdition"), os.Caption);
            AddRow(osBody, Localization.T("LblVersion"), os.DisplayVersion);
            AddRow(osBody, Localization.T("LblOsBuild"), os.BuildNumber, true);
            AddRow(osBody, Localization.T("LblArchitecture"), os.Architecture);
            AddRow(osBody, Localization.T("LblComputerName"), HardwareCollector.Redact(os.ComputerName, _privacyMode));
            AddRow(osBody, Localization.T("LblCurrentUser"), HardwareCollector.Redact(os.UserName, _privacyMode));
            AddRow(osBody, Localization.T("LblInstallDate"), os.InstallDate);
            AddRow(osBody, Localization.T("LblUptime"), os.Uptime);
            AddRow(osBody, Localization.T("LblPowerPlan"), os.PowerPlan);
            _contentHost.Children.Add(osCard);

            BatteryInfo bat = _snapshot.Battery;
            Border batCard = CreateCard(Localization.T("PowerBattery"), "\uE83F", GreenBrush);
            StackPanel batBody = (StackPanel)batCard.Tag;
            AddRow(batBody, Localization.T("LblBattery"), bat.Name);
            AddRow(batBody, Localization.T("LblStatus"), bat.Status);
            if (bat.HasBattery)
            {
                batBody.Children.Add(CreateUsageBar(Localization.T("BatteryCharge"), bat.ChargePercent + "%", bat.ChargePercent, true));
                AddRow(batBody, Localization.T("LblEstRuntime"), bat.EstimatedRuntime);
            }
            _contentHost.Children.Add(batCard);
        }

        private Border CreatePill(string text, Brush accent)
        {
            SolidColorBrush solid = accent as SolidColorBrush;
            Brush bg = solid != null
                ? new SolidColorBrush(Color.FromArgb(46, solid.Color.R, solid.Color.G, solid.Color.B))
                : BrushFromHex("#3322304A");

            return new Border
            {
                Background = bg,
                BorderBrush = solid != null
                    ? new SolidColorBrush(Color.FromArgb(110, solid.Color.R, solid.Color.G, solid.Color.B))
                    : GetCardBorder(true),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(10, 4, 10, 4),
                Margin = new Thickness(0, 0, 8, 6),
                Child = new TextBlock { Text = text, FontSize = 11.5, FontWeight = FontWeights.SemiBold, Foreground = accent }
            };
        }

        private Border CreateSummaryCard(string glyph, string category, string primary, string secondary, string targetSection, Brush accent)
        {
            Border card = new Border
            {
                Background = GetCardBrush(false),
                BorderBrush = GetCardBorder(false),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(16, 15, 16, 15),
                Margin = new Thickness(0, 0, 12, 12),
                Cursor = Cursors.Hand,
                Effect = CreateCardShadow()
            };

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            SolidColorBrush solid = accent as SolidColorBrush;
            Border iconBadge = new Border
            {
                Width = 40,
                Height = 40,
                CornerRadius = new CornerRadius(10),
                Background = solid != null
                    ? new SolidColorBrush(Color.FromArgb(38, solid.Color.R, solid.Color.G, solid.Color.B))
                    : BrushFromHex("#331D293D"),
                Margin = new Thickness(0, 0, 14, 0),
                VerticalAlignment = VerticalAlignment.Top,
                Child = new TextBlock
                {
                    Text = glyph,
                    FontFamily = IconFont,
                    FontSize = 18,
                    Foreground = accent,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            Grid.SetColumn(iconBadge, 0);
            grid.Children.Add(iconBadge);

            StackPanel sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(new TextBlock { Text = category, FontSize = 10.5, FontWeight = FontWeights.SemiBold, Foreground = accent, Margin = new Thickness(0, 0, 0, 4) });
            sp.Children.Add(new TextBlock { Text = primary, FontSize = 14.5, FontWeight = FontWeights.SemiBold, Foreground = TextPrimary, TextTrimming = TextTrimming.CharacterEllipsis });
            sp.Children.Add(new TextBlock { Text = secondary, FontSize = 12, Foreground = TextSecondary, Margin = new Thickness(0, 4, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis });
            Grid.SetColumn(sp, 1);
            grid.Children.Add(sp);

            card.Child = grid;
            card.MouseEnter += delegate { card.Background = GetCardBrush(true); card.BorderBrush = GetCardBorder(true); };
            card.MouseLeave += delegate { card.Background = GetCardBrush(false); card.BorderBrush = GetCardBorder(false); };
            card.MouseLeftButtonUp += delegate { _activeSection = targetSection; UpdateNavHighlight(); RenderActiveSection(); };
            return card;
        }

        private Border CreateCard(string title, string glyph, Brush accent)
        {
            Border card = new Border
            {
                Background = GetCardBrush(false),
                BorderBrush = GetCardBorder(false),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(20, 18, 20, 18),
                Margin = new Thickness(0, 0, 0, 16),
                Effect = CreateCardShadow()
            };

            StackPanel outer = new StackPanel();
            StackPanel headerRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) };
            headerRow.Children.Add(new TextBlock { Text = glyph, FontFamily = IconFont, FontSize = 16, Foreground = accent, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) });
            headerRow.Children.Add(new TextBlock { Text = title, FontFamily = DisplayFont, FontSize = 15.5, FontWeight = FontWeights.SemiBold, Foreground = TextPrimary, VerticalAlignment = VerticalAlignment.Center });
            outer.Children.Add(headerRow);

            StackPanel body = new StackPanel();
            outer.Children.Add(body);
            card.Child = outer;
            card.Tag = body;
            return card;
        }

        private void AddRow(StackPanel body, string label, string value, bool monospace = false)
        {
            Border rowBorder = new Border
            {
                BorderBrush = RowDivider,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(0, 8, 0, 8)
            };

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(215) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            TextBlock lbl = new TextBlock { Text = label, FontSize = 13, Foreground = TextSecondary, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(lbl, 0);
            grid.Children.Add(lbl);

            TextBox val = new TextBox
            {
                Text = string.IsNullOrEmpty(value) ? "N/A" : value,
                FontSize = 13,
                FontFamily = monospace ? MonoFont : UiFont,
                Foreground = TextPrimary,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                IsReadOnly = true,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center,
                Padding = new Thickness(0)
            };
            Grid.SetColumn(val, 1);
            grid.Children.Add(val);

            rowBorder.Child = grid;
            body.Children.Add(rowBorder);
        }

        private FrameworkElement CreateUsageBar(string title, string detail, int percent, bool invertColor = false)
        {
            int clamped = Math.Max(0, Math.Min(100, percent));
            Brush barColor = _accentBrush;
            if (invertColor) barColor = clamped <= 20 ? RedBrush : (clamped <= 40 ? AmberBrush : GreenBrush);
            else barColor = clamped >= 85 ? RedBrush : (clamped >= 70 ? AmberBrush : _accentBrush);

            StackPanel container = new StackPanel { Margin = new Thickness(0, 4, 0, 14) };
            Grid header = new Grid { Margin = new Thickness(0, 0, 0, 7) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.Children.Add(new TextBlock { Text = title, FontSize = 13, FontWeight = FontWeights.Medium, Foreground = TextPrimary });
            TextBlock detailText = new TextBlock { Text = detail, FontSize = 12, Foreground = TextSecondary };
            Grid.SetColumn(detailText, 1);
            header.Children.Add(detailText);
            container.Children.Add(header);

            Border track = new Border { Height = 8, CornerRadius = new CornerRadius(4), Background = BarTrack, ClipToBounds = true };
            Grid barGrid = new Grid();
            barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(1, clamped), GridUnitType.Star) });
            barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0, 100 - clamped), GridUnitType.Star) });
            Border fill = new Border { Background = barColor, CornerRadius = new CornerRadius(4) };
            Grid.SetColumn(fill, 0);
            barGrid.Children.Add(fill);
            track.Child = barGrid;
            container.Children.Add(track);
            return container;
        }

        private TextBlock CreateEmptyMessage(string msg)
        {
            return new TextBlock { Text = msg, FontSize = 13.5, Foreground = TextSecondary, Margin = new Thickness(0, 8, 0, 8) };
        }

        private static DropShadowEffect CreateCardShadow()
        {
            DropShadowEffect shadow = new DropShadowEffect { Color = Colors.Black, BlurRadius = 16, ShadowDepth = 4, Opacity = 0.25, Direction = 270 };
            shadow.Freeze();
            return shadow;
        }

        private static Brush BrushFromHex(string hex)
        {
            SolidColorBrush b = (SolidColorBrush)new BrushConverter().ConvertFromString(hex);
            b.Freeze();
            return b;
        }

        private static Brush CreateLinearGradient(string hexStart, string hexEnd, double angle)
        {
            Color c1 = (Color)ColorConverter.ConvertFromString(hexStart);
            Color c2 = (Color)ColorConverter.ConvertFromString(hexEnd);
            LinearGradientBrush g = new LinearGradientBrush(c1, c2, angle);
            g.Freeze();
            return g;
        }
    }
}
