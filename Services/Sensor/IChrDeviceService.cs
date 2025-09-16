using System;
using System.Threading;
using System.Threading.Tasks;
using CHRocodileLib;
namespace PointScanner.Services.Sensor
{
    public interface IChrDeviceService : IDisposable
    {
        bool IsConnected { get; }
        string? Endpoint { get; }
        DeviceType DeviceType { get; }
        event EventHandler<bool> ConnectionStatusChanged;
        event EventHandler<string> ErrorOccurred;
        Task ConnectAsync(string ip, DeviceType deviceType, CancellationToken ct = default);
        void Disconnect();
        SynchronousConnection? Sync { get; }
        AsynchronousConnection? Async { get; }
    }
    public sealed class ChrDeviceService : IChrDeviceService
    {
        public bool IsConnected { get; private set; }
        public string? Endpoint { get; private set; }
        public DeviceType DeviceType { get; private set; }
        public SynchronousConnection? Sync { get; private set; }
        public AsynchronousConnection? Async { get; private set; }
        public event EventHandler<bool> ConnectionStatusChanged;
        public event EventHandler<string> ErrorOccurred;
        public async Task ConnectAsync(string ip, DeviceType deviceType, CancellationToken ct = default)
        {
            if (IsConnected) return;
            try
            {
                // Follow the exact pattern from demo
                Async = new AsynchronousConnection(ip, deviceType);
                Async.AutomaticMode = true;
                Sync = new SynchronousConnection(ip, deviceType);
                // Test connection with a simple command
                var response = Sync.Exec(CmdID.FirmwareVersion);
                Endpoint = ip;
                DeviceType = deviceType;
                IsConnected = true;
                ConnectionStatusChanged?.Invoke(this, true);
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                Disconnect();
                ErrorOccurred?.Invoke(this, ex.Message);
                throw new InvalidOperationException($"CHR connection failed: {ex.Message}", ex);
            }
        }
        public void Disconnect()
        {
            try
            {
                if (Async != null)
                {
                    Async.AutomaticMode = false;
                    Async.Close();
                }
            }
            catch { }
            try { Sync?.Close(); } catch { }
            Sync = null;
            Async = null;
            IsConnected = false;
            Endpoint = null;
            ConnectionStatusChanged?.Invoke(this, false);
        }
        public void Dispose() => Disconnect();
    }
}