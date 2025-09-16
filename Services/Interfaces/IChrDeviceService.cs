using System;
using System.Threading;
using System.Threading.Tasks;
using CHRocodileLib;
using PointScanner.Models.Sensor;

namespace PointScanner.Services.Sensor
{
    /// <summary>
    /// Interface cho CHR Device Service
    /// Abstraction layer cho CHRocodileLib
    /// </summary>
    public interface IChrDeviceService : IDisposable
    {
        #region Connection Properties
        bool IsConnected { get; }
        string? Endpoint { get; }
        DeviceType DeviceType { get; }
        #endregion

        #region Events
        event EventHandler<bool> ConnectionStatusChanged;
        event EventHandler<string> ErrorOccurred;
        event EventHandler<Data> DataReceived;
        event EventHandler<Response> ResponseReceived;
        event EventHandler<SensorParameter> ParametersUpdated;
        #endregion

        #region Real-time Device Parameters
        int MeasuringMethod { get; }
        float ScanRate { get; }
        int DataAverage { get; }
        int SpectrumAverage { get; }
        int MedianWidth { get; }
        float MedianPercent { get; } // Tính toán từ MedianWidth
        int NumberOfPeaks { get; }
        int PeakOrdering { get; } // Default value
        float LampIntensity { get; }
        float ConfocalDetectionThreshold { get; }
        float InterferometricQualityThreshold { get; }
        string FirmwareVersion { get; }
        int[] OutputSignals { get; }
        long SampleCount { get; }
        #endregion

        #region Connection Management
        Task ConnectAsync(string ip, DeviceType deviceType, CancellationToken ct = default);
        void Disconnect();
        Task<bool> TestConnectionAsync();
        #endregion

        #region Command Execution
        void ExecuteCommandAsync(CmdID commandId, params object[] parameters);
        Response ExecuteCommandSync(CmdID commandId, params object[] parameters);
        void ExecuteStringCommandAsync(string command);
        Task<SensorParameter> GetAllParametersAsync();
        Task<bool> SetParameterAsync(CmdID commandId, object value);
        #endregion

        #region Utility Methods
        void SetOutputSignals();
        byte[] DownloadSpectrum(SpecType specType = SpecType.Raw);
        #endregion

        #region Direct Access (for advanced scenarios)
        SynchronousConnection? Sync { get; }
        AsynchronousConnection? Async { get; }
        #endregion
    }
}