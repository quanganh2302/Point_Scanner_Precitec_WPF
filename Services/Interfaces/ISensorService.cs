using CHRocodileLib;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace PointScanner.Services
{
    /// <summary>
    /// Interface for CHR sensor service - based EXACTLY on Winform implementation
    /// Only uses actual CmdIDs from CHRocodileLib
    /// </summary>
    public interface ISensorService : IDisposable
    {
        #region Connection Properties

        /// <summary>
        /// Current connection status
        /// </summary>
        bool IsConnected { get; }

        /// <summary>
        /// Firmware version of connected device
        /// </summary>
        string FirmwareVersion { get; }

        /// <summary>
        /// Last error message
        /// </summary>
        string LastError { get; }

        #endregion

        #region Connection Methods

        /// <summary>
        /// Connect to sensor device
        /// </summary>
        /// <param name="connectionString">Connection string (IP address)</param>
        /// <param name="deviceType">Device type from CHRocodileLib</param>
        /// <returns>True if connection successful</returns>
        Task<bool> ConnectAsync(string connectionString, DeviceType deviceType);

        /// <summary>
        /// Disconnect from sensor device
        /// </summary>
        Task DisconnectAsync();

        #endregion

        #region Parameter Methods

        /// <summary>
        /// Send command to sensor and get response - based on Winform implementation
        /// </summary>
        /// <param name="command">Command string</param>
        /// <returns>Response string from sensor</returns>
        Task<string> SendCommandAsync(string command);

        #endregion

        #region Events

        /// <summary>
        /// Fired when connection status changes
        /// </summary>
        event EventHandler<bool> ConnectionStatusChanged;

        /// <summary>
        /// Fired when parameters are updated from device
        /// </summary>
        event EventHandler<SensorParameter> ParametersUpdated;

        /// <summary>
        /// Fired when an error occurs
        /// </summary>
        event EventHandler<string> ErrorOccurred;

        /// <summary>
        /// Fired when data is received from device
        /// </summary>
        event EventHandler<string> DataReceived;

        #endregion
    }

    /// <summary>
    /// Sensor parameter model - EXACTLY from Winform GenCmdCbFct function
    /// Only contains parameters that have actual CmdID responses
    /// </summary>
    public class SensorParameter
    {
        #region Real Parameters from GenCmdCbFct responses

        /// <summary>
        /// Measuring Method (CmdID.MeasuringMethod)
        /// 0 = Confocal, 1 = Interferometric, 2 = Thickness
        /// </summary>
        public int MeasuringMethod { get; set; }

        /// <summary>
        /// Scan Rate (CmdID.ScanRate)
        /// </summary>
        public float ScanRate { get; set; }

        /// <summary>
        /// Data Average (CmdID.DataAverage)
        /// </summary>
        public int DataAverage { get; set; }

        /// <summary>
        /// Spectrum Average (CmdID.SpectrumAverage)
        /// </summary>
        public int SpectrumAverage { get; set; }

        /// <summary>
        /// Median Width from MedianWidthEx (CmdID.MedianWidthEx param 0)
        /// </summary>
        public int MedianWidth { get; set; }

        /// <summary>
        /// Median Percent from MedianWidthEx (CmdID.MedianWidthEx param 1)
        /// </summary>
        public float MedianPercent { get; set; }

        /// <summary>
        /// Output Signals (CmdID.OutputSignals)
        /// </summary>
        public int[] OutputSignals { get; set; } = Array.Empty<int>();

        /// <summary>
        /// Number of Peaks (CmdID.NumberOfPeaks)
        /// </summary>
        public int NumberOfPeaks { get; set; }

        /// <summary>
        /// Lamp Intensity (CmdID.LampIntensity)
        /// </summary>
        public float LampIntensity { get; set; }

        /// <summary>
        /// Full Scale (CmdID.FullScale)
        /// </summary>
        public int FullScale { get; set; }

        #endregion

        #region Interferometer Specific Parameters

        /// <summary>
        /// Peak Ordering (CmdID.PeakOrdering)
        /// 0 = Peak Quality Descending, 1 = Peak Position Ascending, 2 = Peak Position Descending
        /// </summary>
        public int PeakOrdering { get; set; }

        /// <summary>
        /// Light Source Auto Adapt (CmdID.LightSourceAutoAdapt)
        /// 0 = Off, 1 = On
        /// </summary>
        public int LightSourceAutoAdapt { get; set; }

        /// <summary>
        /// Light Source Auto Adapt Threshold (from CmdID.LightSourceAutoAdapt param 1)
        /// </summary>
        public float LightSourceAutoAdaptThreshold { get; set; }

        /// <summary>
        /// Refractive Indices (CmdID.RefractiveIndices)
        /// </summary>
        public string RefractiveIndices { get; set; } = string.Empty;

        /// <summary>
        /// Abbe Numbers (CmdID.AbbeNumbers) 
        /// </summary>
        public string AbbeNumbers { get; set; } = string.Empty;

        /// <summary>
        /// Refractive Index Tables (CmdID.RefractiveIndexTables)
        /// </summary>
        public string RefractiveIndexTables { get; set; } = string.Empty;

        /// <summary>
        /// Interferometric Quality Threshold (CmdID.InterferometricQualityThreshold)
        /// </summary>
        public float InterferometricQualityThreshold { get; set; }

        #endregion

        #region Confocal Specific Parameters

        /// <summary>
        /// Optical Probe (CmdID.OpticalProbe)
        /// 0-4 corresponding to different probe types
        /// </summary>
        public int OpticalProbe { get; set; }

        /// <summary>
        /// Confocal Detection Threshold (CmdID.ConfocalDetectionThreshold)
        /// </summary>
        public float ConfocalDetectionThreshold { get; set; }

        #endregion

        #region Additional Parameters from code

        /// <summary>
        /// Firmware Version (CmdID.FirmwareVersion)
        /// </summary>
        public string FirmwareVersion { get; set; } = string.Empty;

        /// <summary>
        /// Detection Window (CmdID.DetectionWindow)
        /// </summary>
        public int[] DetectionWindow { get; set; } = Array.Empty<int>();

        /// <summary>
        /// Detection Window Active (CmdID.DetectionWindowActive)
        /// </summary>
        public bool DetectionWindowActive { get; set; }

        #endregion

        #region Derived Properties for UI Display

        /// <summary>
        /// Measuring Mode as string for display
        /// </summary>
        public string MeasuringMode
        {
            get
            {
                return MeasuringMethod switch
                {
                    0 => "Confocal",
                    1 => "Interferometric",
                    2 => "Thickness",
                    _ => "Unknown"
                };
            }
        }

        /// <summary>
        /// Selected Data Output as string for display
        /// </summary>
        public string SelectedDataOutput
        {
            get
            {
                if (OutputSignals == null || OutputSignals.Length == 0)
                    return "None";
                return string.Join(",", OutputSignals);
            }
        }

        /// <summary>
        /// Peak Count for display (same as NumberOfPeaks)
        /// </summary>
        public int PeakCount => NumberOfPeaks;

        /// <summary>
        /// Peak Ordering as string for UI
        /// </summary>
        public string PeakOrderingText
        {
            get
            {
                return PeakOrdering switch
                {
                    0 => "Peak Quality Descending",
                    1 => "Peak Position Ascending",
                    2 => "Peak Position Descending",
                    _ => "Unknown"
                };
            }
        }

        /// <summary>
        /// Selected Probe Index for UI compatibility
        /// </summary>
        public int SelectedProbeIndex => OpticalProbe;

        /// <summary>
        /// Auto Adapt LED for UI compatibility
        /// </summary>
        public bool AutoAdaptLED => LightSourceAutoAdapt == 1;

        /// <summary>
        /// CCD Exposure Level for UI compatibility
        /// </summary>
        public float CCDExposureLevel => LightSourceAutoAdaptThreshold;

        #endregion

        #region Placeholder Properties for UI Compatibility

        /// <summary>
        /// Refractive Index - placeholder, use RefractiveIndices string instead
        /// </summary>
        public float RefractiveIndex { get; set; } = 0.0f;

        /// <summary>
        /// Abbe Number - placeholder, use AbbeNumbers string instead
        /// </summary>
        public float AbbeNumber { get; set; } = 0.0f;

        /// <summary>
        /// Refractive Index Table - placeholder, use RefractiveIndexTables string instead
        /// </summary>
        public float RefractiveIndexTable { get; set; } = 0.0f;

        /// <summary>
        /// Peak Detection Threshold - maps to ConfocalDetectionThreshold
        /// </summary>
        public float PeakDetectionThreshold => ConfocalDetectionThreshold;

        /// <summary>
        /// Quality Threshold - maps to InterferometricQualityThreshold
        /// </summary>
        public float QualityThreshold => InterferometricQualityThreshold;

        #endregion

        #region Metadata

        /// <summary>
        /// Timestamp when parameters were retrieved
        /// </summary>
        public DateTime Timestamp { get; set; } = DateTime.Now;

        /// <summary>
        /// Device type that provided these parameters
        /// </summary>
        public string DeviceType { get; set; } = string.Empty;

        #endregion

        #region Helper Methods

        /// <summary>
        /// Create parameter object from device responses - exactly like GenCmdCbFct
        /// </summary>
        public static SensorParameter FromDeviceResponses()
        {
            return new SensorParameter
            {
                Timestamp = DateTime.Now
            };
        }

        /// <summary>
        /// Update parameter from Response - mimics GenCmdCbFct switch logic
        /// INCLUDES device type checking for Confocal vs Interferometer
        /// </summary>
        public void UpdateFromResponse(CmdID cmdId, Response response)
        {
            // Determine device type first
            bool isConfocal = (MeasuringMethod == 0);
            bool isInterfero = (MeasuringMethod == 1);

            switch (cmdId)
            {
                case CmdID.FirmwareVersion:
                    FirmwareVersion = response.ToString().Replace("VER (U) ", "");
                    break;

                case CmdID.MeasuringMethod:
                    MeasuringMethod = response.GetParam<int>(0);
                    // Update device type flags
                    isConfocal = (MeasuringMethod == 0);
                    isInterfero = (MeasuringMethod == 1);
                    DeviceType = isConfocal ? "Confocal" : isInterfero ? "Interferometer" : "Unknown";
                    break;

                case CmdID.ScanRate:
                    ScanRate = response.GetParam<float>(0);
                    break;

                case CmdID.DataAverage:
                    DataAverage = response.GetParam<int>(0);
                    break;

                case CmdID.SpectrumAverage:
                    SpectrumAverage = response.GetParam<int>(0);
                    break;

                case CmdID.MedianWidthEx:
                    MedianWidth = response.GetParam<int>(0);
                    MedianPercent = response.GetParam<float>(1);
                    break;

                case CmdID.OutputSignals:
                    if (response.ParamCount > 0)
                        OutputSignals = response.GetParam<int[]>(0);
                    else
                        OutputSignals = Array.Empty<int>();
                    break;

                case CmdID.FullScale:
                    FullScale = response.GetParam<int>(0);
                    break;

                case CmdID.NumberOfPeaks:
                    NumberOfPeaks = response.GetParam<int>(0);
                    break;

                case CmdID.LampIntensity:
                    LampIntensity = response.GetParam<float>(0);
                    break;

                // INTERFEROMETER SPECIFIC PARAMETERS
                case CmdID.PeakOrdering when isInterfero:
                    PeakOrdering = response.GetParam<int>(0);
                    break;

                case CmdID.LightSourceAutoAdapt when isInterfero:
                    LightSourceAutoAdapt = response.GetParam<int>(0);
                    if (response.ParamCount > 1)
                        LightSourceAutoAdaptThreshold = response.GetParam<float>(1);
                    break;

                case CmdID.RefractiveIndices when isInterfero:
                    RefractiveIndices = response.ToString();
                    break;

                case CmdID.AbbeNumbers when isInterfero:
                    AbbeNumbers = response.ToString();
                    break;

                case CmdID.RefractiveIndexTables when isInterfero:
                    RefractiveIndexTables = response.ToString();
                    break;

                case CmdID.InterferometricQualityThreshold when isInterfero:
                    InterferometricQualityThreshold = response.GetParam<float>(0);
                    break;

                case CmdID.DetectionWindow when isInterfero:
                    // Parse detection window from response string
                    string input = response.ToString();
                    int start = input.IndexOf('[');
                    int end = input.IndexOf(']');
                    if (start >= 0 && end > start)
                    {
                        string content = input.Substring(start + 1, end - start - 1);
                        DetectionWindow = content
                            .Split(new char[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries)
                            .Select(s => int.Parse(s))
                            .ToArray();
                    }
                    break;

                case CmdID.DetectionWindowActive when isInterfero:
                    DetectionWindowActive = response.GetParam<int>(0) == 1;
                    break;

                // CONFOCAL SPECIFIC PARAMETERS  
                case CmdID.OpticalProbe when isConfocal:
                    OpticalProbe = response.GetParam<int>(0);
                    break;

                case CmdID.ConfocalDetectionThreshold when isConfocal:
                    ConfocalDetectionThreshold = response.GetParam<float>(0);
                    break;

                // Log attempts to set wrong parameters for device type
                case CmdID.PeakOrdering when isConfocal:
                case CmdID.LightSourceAutoAdapt when isConfocal:
                case CmdID.RefractiveIndices when isConfocal:
                case CmdID.AbbeNumbers when isConfocal:
                case CmdID.RefractiveIndexTables when isConfocal:
                case CmdID.InterferometricQualityThreshold when isConfocal:
                case CmdID.DetectionWindow when isConfocal:
                case CmdID.DetectionWindowActive when isConfocal:
                    System.Diagnostics.Debug.WriteLine($"Warning: {cmdId} not available for Confocal device");
                    break;

                case CmdID.OpticalProbe when isInterfero:
                case CmdID.ConfocalDetectionThreshold when isInterfero:
                    System.Diagnostics.Debug.WriteLine($"Warning: {cmdId} not available for Interferometer device");
                    break;
            }

            Timestamp = DateTime.Now;
        }

        /// <summary>
        /// Get summary string of actual parameters
        /// </summary>
        public override string ToString()
        {
            return $"SensorParameters[{MeasuringMode}]: ScanRate={ScanRate:F1}Hz, " +
                   $"SpectrumAvg={SpectrumAverage}, MedianWidth={MedianWidth}, " +
                   $"LampIntensity={LampIntensity:F1}, DataAvg={DataAverage}, Peaks={NumberOfPeaks}";
        }

        #endregion
    }
}