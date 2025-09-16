using System;
using System.Threading;
using PointScanner.Services.Interfaces;
using PointScanner.Services.Motion;
using PointScanner.Services.Sensor;          // ChrDeviceService
using PointScanner.ViewModels.Controls;      // TitleBarViewModel
using PointScanner.ViewModels.Motor;         // MotorViewModel

namespace PointScanner.ViewModels
{
    public class MainViewModel : IDisposable
    {
        public TitleBarViewModel TitleBar { get; }
        public MotorViewModel Motor { get; }
        public ConnectViewModel SensorConnect { get; }   // <= thêm

        // Không DI
        public MainViewModel() : this(
            new AcsMotorServiceAdapter(
                new global::Motion.AcsMotorService(SynchronizationContext.Current, monitorIntervalMs: 50)),
            new TitleBarViewModel(),
            new ChrDeviceService() /* sensor service */)
        { }

        // Có DI
        public MainViewModel(IMotorService motorService, TitleBarViewModel? titleBar = null, IChrDeviceService? sensorService = null)
        {
            TitleBar = titleBar ?? new TitleBarViewModel();
            Motor = new MotorViewModel(motorService);

            var svc = sensorService ?? new ChrDeviceService();
            SensorConnect = new ConnectViewModel(svc)
            {
                IpAddress = "192.168.170.2",
                SelectedDeviceTypeText = "CHR2"
            };
        }

        public void Dispose()
        {
            Motor?.Dispose();
        }
    }
}
