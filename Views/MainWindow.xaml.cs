using CHRocodileLib;
using PointScanner.ViewModels;
using PointScanner.ViewModels.Motor;
using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using PointScanner.Views.Sensor;

namespace PointScanner
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow() : this(new MainViewModel())
        {
        }

        public MainWindow(MainViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel ?? throw new ArgumentNullException(nameof(viewModel));

            this.Closed += (_, __) =>
            {
                try
                {
                    Debug.WriteLine("MainWindow closing, disposing ViewModel...");
                    (DataContext as IDisposable)?.Dispose();
                    Debug.WriteLine("ViewModel disposed successfully");
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error disposing ViewModel: {ex.Message}");
                }
            };
        }

        private void OnAxisPanelLoaded(object sender, RoutedEventArgs e)
        {
            var vm = DataContext as MainViewModel;
            if (vm == null)
            {
                Debug.WriteLine("MainViewModel not found in DataContext");
                return;
            }

            const int AxisY = 0, AxisX = 1, AxisZ = 2;
            var m = vm.Motor;
            var pad = AxisPanel;

            Debug.WriteLine("Setting up axis panel jog controls...");

            // === XY jog ===
            pad.UpButton.PreviewMouseDown += (s, _) => { (s as UIElement)?.CaptureMouse(); m.StartJog(AxisY, -m.JogSpeed); };
            pad.UpButton.PreviewMouseUp += (s, _) => { m.StopJog(AxisY); (s as UIElement)?.ReleaseMouseCapture(); };
            pad.RightButton.PreviewMouseDown += (s, _) => { (s as UIElement)?.CaptureMouse(); m.StartJog(AxisX, +m.JogSpeed); };
            pad.RightButton.PreviewMouseUp += (s, _) => { m.StopJog(AxisX); (s as UIElement)?.ReleaseMouseCapture(); };
            pad.DownButton.PreviewMouseDown += (s, _) => { (s as UIElement)?.CaptureMouse(); m.StartJog(AxisY, +m.JogSpeed); };
            pad.DownButton.PreviewMouseUp += (s, _) => { m.StopJog(AxisY); (s as UIElement)?.ReleaseMouseCapture(); };
            pad.LeftButton.PreviewMouseDown += (s, _) => { (s as UIElement)?.CaptureMouse(); m.StartJog(AxisX, -m.JogSpeed); };
            pad.LeftButton.PreviewMouseUp += (s, _) => { m.StopJog(AxisX); (s as UIElement)?.ReleaseMouseCapture(); };

            // === Z jog ===
            pad.ZUpButton.PreviewMouseDown += (s, _) => { (s as UIElement)?.CaptureMouse(); m.StartJog(AxisZ, +m.JogSpeed); };
            pad.ZUpButton.PreviewMouseUp += (s, _) => { m.StopJog(AxisZ); (s as UIElement)?.ReleaseMouseCapture(); };
            pad.ZDownButton.PreviewMouseDown += (s, _) => { (s as UIElement)?.CaptureMouse(); m.StartJog(AxisZ, -m.JogSpeed); };
            pad.ZDownButton.PreviewMouseUp += (s, _) => { m.StopJog(AxisZ); (s as UIElement)?.ReleaseMouseCapture(); };

            // Z Home: tuỳ bạn map sang lệnh tương ứng
            // pad.ZHomeButton.Click += (s, _) => { m.HomeAxis(AxisZ); };

            Debug.WriteLine("Axis panel controls setup completed");
        }

        private SpectrumWindow _spectrum;

        private void OpenSpectrumWindow(object sender, RoutedEventArgs e)
        {
            if (_spectrum == null || !_spectrum.IsLoaded)
            {
                _spectrum = new SpectrumWindow();
                var owner = Window.GetWindow(this);
                if (owner != null) _spectrum.Owner = owner;

                _spectrum.Closed += (_, __) => _spectrum = null;
                _spectrum.Show(); // hoặc ShowDialog() nếu muốn modal
            }
            else
            {
                if (_spectrum.WindowState == WindowState.Minimized)
                    _spectrum.WindowState = WindowState.Normal;
                _spectrum.Activate();
            }
        }
    }
}