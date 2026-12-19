using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace HardwareInfoApp
{
    public class CompactHudWindow : Window
    {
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

        [DllImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WINCOMPATTRDATA data);

        [DllImport("dwmapi.dll", PreserveSig = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private readonly LiveTelemetrySampler _sampler = new LiveTelemetrySampler();
        private readonly DispatcherTimer _timer = new DispatcherTimer();
        private readonly Action _onExpand;
        private readonly Brush _accent;
        private readonly int _opacityPercent;
        private bool _expanding;

        private TextBlock _cpuText;
        private TextBlock _ramText;
        private TextBlock _netText;

        public CompactHudWindow(Brush accent, int opacityPercent, Action onExpand)
        {
            _accent = accent;
            _opacityPercent = Math.Max(45, Math.Min(95, opacityPercent));
            _onExpand = onExpand;

            Title = "Hardware Info HUD";
            Width = 400;
            Height = 54;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            Topmost = true;
            ShowInTaskbar = true;
            AllowsTransparency = false;
            Background = Brushes.Transparent;
            Left = SystemParameters.WorkArea.Right - 420;
            Top = 18;

            SourceInitialized += OnSourceInitialized;
            Loaded += OnLoaded;
            Closed += delegate { _timer.Stop(); };

            BuildHud();

            _timer.Interval = TimeSpan.FromMilliseconds(1200);
            _timer.Tick += OnTick;
        }

        private void TriggerExpand()
        {
            if (_expanding) return;
            _expanding = true;
            _timer.Stop();
            Close();
            if (_onExpand != null) _onExpand();
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                int dark = 1;
                DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int));
                int round = 2;
                DwmSetWindowAttribute(hwnd, 33, ref round, sizeof(int));

                HwndSource src = HwndSource.FromHwnd(hwnd);
                if (src != null && src.CompositionTarget != null)
                {
                    src.CompositionTarget.BackgroundColor = Colors.Transparent;
                }

                byte alpha = (byte)Math.Round(_opacityPercent * 2.55);
                uint abgr = ((uint)alpha << 24) | 0x001B140E;
                ACCENTPOLICY policy = new ACCENTPOLICY
                {
                    AccentState = 4,
                    AccentFlags = 2,
                    GradientColor = abgr,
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

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            _sampler.Sample();
            _timer.Start();
            OnTick(null, EventArgs.Empty);
        }

        private void OnTick(object sender, EventArgs e)
        {
            LiveSample s = _sampler.Sample();
            _cpuText.Text = string.Format("CPU {0:0.0}%", s.CpuPercent);
            _ramText.Text = string.Format("RAM {0:0}%", s.RamPercent);
            _netText.Text = "↓ " + LiveTelemetrySampler.FormatRate(s.NetDownBytesPerSec);
        }

        private void BuildHud()
        {
            Border outer = new Border
            {
                Background = new LinearGradientBrush(
                    Color.FromArgb(46, 255, 255, 255),
                    Color.FromArgb(14, 16, 22, 34),
                    90),
                BorderBrush = new SolidColorBrush(Color.FromArgb(95, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(14, 8, 12, 8)
            };

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Dedicated drag area (left side) so clicking the Expand button NEVER triggers DragMove()
            Border dragArea = new Border
            {
                Background = Brushes.Transparent,
                Cursor = Cursors.SizeAll
            };
            dragArea.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs ev)
            {
                if (ev.ClickCount == 2)
                {
                    TriggerExpand();
                    return;
                }
                if (ev.ButtonState == MouseButtonState.Pressed)
                {
                    try { DragMove(); } catch { }
                }
            };

            StackPanel metrics = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            _cpuText = new TextBlock
            {
                Text = "CPU 0.0%",
                FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = _accent,
                Margin = new Thickness(0, 0, 14, 0)
            };
            _ramText = new TextBlock
            {
                Text = "RAM 0%",
                FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(52, 211, 153)),
                Margin = new Thickness(0, 0, 14, 0)
            };
            _netText = new TextBlock
            {
                Text = "↓ 0 B/s",
                FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"),
                FontSize = 12.5,
                FontWeight = FontWeights.Medium,
                Foreground = new SolidColorBrush(Color.FromRgb(248, 250, 252))
            };
            metrics.Children.Add(_cpuText);
            metrics.Children.Add(_ramText);
            metrics.Children.Add(_netText);
            dragArea.Child = metrics;
            Grid.SetColumn(dragArea, 0);
            grid.Children.Add(dragArea);

            // Real WPF Button for Expand (never swallowed by DragMove)
            Button expandBtn = new Button
            {
                Content = new TextBlock
                {
                    Text = "\uE740",
                    FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
                    FontSize = 13,
                    Foreground = Brushes.White
                },
                Background = new SolidColorBrush(Color.FromArgb(65, 255, 255, 255)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(115, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(9, 5, 9, 5),
                Cursor = Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = "Expand Hardware Info"
            };
            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            bd.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            bd.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            bd.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;
            expandBtn.Template = tpl;
            expandBtn.Click += delegate { TriggerExpand(); };

            Grid.SetColumn(expandBtn, 1);
            grid.Children.Add(expandBtn);

            outer.Child = grid;
            Content = outer;
        }
    }
}
