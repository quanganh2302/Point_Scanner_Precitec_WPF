using System;
using System.Linq;
using System.Windows;
using System.Windows.Forms.Integration;
using System.Windows.Media;
using ZedGraph;
using System.Drawing;  // màu cho ZedGraph
using WinForms = System.Windows.Forms;

namespace PointScanner.Views.Sensor
{
    public partial class SpectrumWindow : Window
    {
        private LineItem _curve;

        public Action IsRawSpec;
        public Action IsFFTSpec;
        public Action IsConSpec;
        public Action RbChanged;
        public Action<int[]> SetupDwd;
        public Action ActiveLMA;

        private bool _isDetectionActive = false;

        public event Action<int, (double x1, double x2)> OnRectangleEdgeChanged;

        // Helper method để convert WPF Color sang System.Drawing.Color
        private System.Drawing.Color ConvertWpfColor(System.Windows.Media.Color wpfColor)
        {
            return System.Drawing.Color.FromArgb(wpfColor.A, wpfColor.R, wpfColor.G, wpfColor.B);
        }

        // Helper method để lấy màu từ WPF resources
        private System.Drawing.Color GetResourceColor(string resourceKey)
        {
            try
            {
                var resource = Application.Current.Resources[resourceKey];
                if (resource is SolidColorBrush brush)
                {
                    return ConvertWpfColor(brush.Color);
                }
                else if (resource is System.Windows.Media.Color color)
                {
                    return ConvertWpfColor(color);
                }
            }
            catch
            {
                // Fallback to default colors if resource not found
            }

            // Default fallback colors based on your theme
            switch (resourceKey)
            {
                case "Color.Text.Primary": return System.Drawing.Color.FromArgb(255, 212, 212, 212); // #FFD4D4D4
                case "Color.Bg.Primary": return System.Drawing.Color.FromArgb(255, 30, 30, 30); // #FF1E1E1E
                case "Color.Bg.Elevated": return System.Drawing.Color.FromArgb(255, 45, 45, 48); // #FF2D2D30
                case "Color.Brand.Primary": return System.Drawing.Color.FromArgb(255, 247, 105, 0); // #FFF76900
                case "Color.Danger": return System.Drawing.Color.FromArgb(255, 244, 71, 71); // #FFF44747
                case "Color.Border": return System.Drawing.Color.FromArgb(255, 42, 42, 42); // #FF2A2A2A
                case "Color.Info": return System.Drawing.Color.FromArgb(255, 79, 193, 255); // #FF4FC1FF
                default: return System.Drawing.Color.White;
            }
        }

        // Cached colors for performance
        private readonly System.Drawing.Color TextPrimaryColor;
        private readonly System.Drawing.Color BackgroundColor;
        private readonly System.Drawing.Color ElevatedBackgroundColor;
        private readonly System.Drawing.Color BrandColor;
        private readonly System.Drawing.Color DangerColor;
        private readonly System.Drawing.Color BorderColor;
        private readonly System.Drawing.Color InfoColor;
        private readonly System.Drawing.FontFamily CenturyGothic = new System.Drawing.FontFamily("Century Gothic");

        public SpectrumWindow()
        {
            InitializeComponent();

            // Cache colors from WPF resources
            TextPrimaryColor = GetResourceColor("Color.Text.Primary");
            BackgroundColor = GetResourceColor("Color.Bg.Primary");
            ElevatedBackgroundColor = GetResourceColor("Color.Bg.Elevated");
            BrandColor = GetResourceColor("Color.Brand.Primary");
            DangerColor = GetResourceColor("Color.Danger");
            BorderColor = GetResourceColor("Color.Border");
            InfoColor = GetResourceColor("Color.Info");

            Loaded += OnLoaded;
            Closed += OnClosed;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            // Cho WinForms control lấp đầy host
            graph.Dock = WinForms.DockStyle.Fill;

            // Cấu hình pane với theme colors
            var pane = graph.GraphPane;
            pane.Title.Text = "Spectrum";
            pane.XAxis.Title.Text = "Wavelength (index)";
            pane.YAxis.Title.Text = "Intensity (a.u.)";

            // Apply theme colors instead of hardcoded colors
            pane.Chart.Fill = new Fill(ElevatedBackgroundColor);
            pane.Fill = new Fill(BackgroundColor);

            // Title styling with theme colors
            pane.Title.FontSpec.FontColor = TextPrimaryColor;
            pane.Title.FontSpec.IsBold = true;
            pane.Title.FontSpec.Family = CenturyGothic.Name;

            // Axis title colors
            pane.XAxis.Title.FontSpec.FontColor = TextPrimaryColor;
            pane.YAxis.Title.FontSpec.FontColor = TextPrimaryColor;
            pane.XAxis.Scale.FontSpec.FontColor = TextPrimaryColor;
            pane.YAxis.Scale.FontSpec.FontColor = TextPrimaryColor;

            // Grid and axis colors
            pane.XAxis.Color = BorderColor;
            pane.YAxis.Color = BorderColor;
            pane.XAxis.MajorGrid.Color = BorderColor;
            pane.YAxis.MajorGrid.Color = BorderColor;
            pane.XAxis.MinorGrid.Color = BorderColor;
            pane.YAxis.MinorGrid.Color = BorderColor;
            pane.XAxis.MajorTic.Color = TextPrimaryColor;
            pane.YAxis.MajorTic.Color = TextPrimaryColor;
            pane.XAxis.MinorTic.Color = TextPrimaryColor;
            pane.YAxis.MinorTic.Color = TextPrimaryColor;

            // Enhanced styling settings
            pane.YAxis.Scale.Min = 0;
            pane.XAxis.Scale.Min = 0;
            pane.XAxis.Scale.MaxAuto = true;
            pane.YAxis.Scale.MajorStep = 2000;
            pane.XAxis.Scale.MajorStep = 200;
            pane.YAxis.Scale.Format = "N0";

            // Scale font setup
            pane.XAxis.Scale.FontSpec.Size = 12;
            pane.XAxis.Scale.FontSpec.Family = CenturyGothic.Name;
            pane.YAxis.Scale.FontSpec.Size = 12;
            pane.YAxis.Scale.FontSpec.Family = CenturyGothic.Name;

            // Tick positioning
            pane.YAxis.MajorTic.IsOpposite = false;
            pane.YAxis.MinorTic.IsOpposite = false;
            pane.XAxis.MajorTic.IsOpposite = false;
            pane.XAxis.MinorTic.IsOpposite = false;

            pane.YAxis.Scale.MagAuto = false;
            pane.XAxis.Scale.MagAuto = false;
            pane.IsFontsScaled = false;

            // Hide chart border
            pane.Chart.Border.IsVisible = false;

            // Tạo curve trống ban đầu với brand color thay vì DeepSkyBlue
            var x = new double[0];
            var y = new double[0];
            _curve = pane.AddCurve("Raw", x, y, BrandColor, SymbolType.None);
            _curve.Line.Width = 2;

            // Enable mouse interactions
            graph.IsEnableWheelZoom = false;
            graph.DoubleClick += Graph_DoubleClick;

            graph.AxisChange();
            graph.Invalidate();

            // Demo dữ liệu mẫu (bạn có thể bỏ nếu không cần)
            DemoData();
        }

        private void OnClosed(object? sender, EventArgs e)
        {
            // Dọn WinForms resources
            try { graph?.Dispose(); } catch { /* ignore */ }
            try { (windowsFormsHost1 as WindowsFormsHost)?.Dispose(); } catch { /* ignore */ }
        }

        private void DemoData()
        {
            // Vẽ 1024 điểm sin có nhiễu nhẹ
            int n = 1024;
            var xs = Enumerable.Range(0, n).Select(i => (double)i).ToArray();
            var ys = xs.Select(i => Math.Sin(i / 40.0) + 0.15 * Math.Sin(i / 5.0)).ToArray();
            UpdateSpectrum(xs, ys, "Demo");
        }

        /// <summary>
        /// Cập nhật phổ. Gọi hàm này từ nơi bạn nhận dữ liệu thật.
        /// </summary>
        public void UpdateSpectrum(double[] x, double[] y, string? label = null)
        {
            if (_curve == null) return;

            // Cập nhật điểm
            _curve.Clear();
            _curve.Label.Text = string.IsNullOrWhiteSpace(label) ? "Raw" : label;
            for (int i = 0; i < Math.Min(x.Length, y.Length); i++)
                _curve.AddPoint(x[i], y[i]);

            graph.AxisChange();
            graph.Invalidate();
        }

        /// <summary>
        /// Overload nhanh nếu bạn chỉ có mảng y (x = 0..n-1).
        /// </summary>
        public void UpdateSpectrum(double[] y, string? label = null)
        {
            var x = Enumerable.Range(0, y.Length).Select(i => (double)i).ToArray();
            UpdateSpectrum(x, y, label);
        }

        /// <summary>
        /// Cập nhật màu curve theo theme
        /// </summary>
        public void UpdateCurveColor(string colorResourceKey)
        {
            if (_curve != null)
            {
                _curve.Line.Color = GetResourceColor(colorResourceKey);
                graph?.Invalidate();
            }
        }

        /// <summary>
        /// Set curve color to specific predefined theme colors
        /// </summary>
        public void SetCurveColorToBrand() => UpdateCurveColor("Color.Brand.Primary");
        public void SetCurveColorToDanger() => UpdateCurveColor("Color.Danger");
        public void SetCurveColorToInfo() => UpdateCurveColor("Color.Info");

        // Event handler cho graph
        private void Graph_DoubleClick(object sender, EventArgs e)
        {
            // Implement double click logic here
            // Có thể reset zoom hoặc thực hiện action khác
            graph?.ZoomOutAll(graph.GraphPane);
            graph?.Invalidate();
        }
    }
}