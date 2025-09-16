using CHRocodileLib;
using PointScanner.Services.Sensor;
using System;
using System.Threading.Tasks;
using System.Windows.Input;
using PointScanner.Helpers.Sensor;
using PointScanner.Commands.Sensor;

public class ConnectViewModel : ObservableObject
{
    private readonly IChrDeviceService _device;

    public ConnectViewModel(IChrDeviceService device)
    {
        _device = device;
        _device.ConnectionStatusChanged += OnConnectionStatusChanged;
        _device.ErrorOccurred += OnErrorOccurred;

        ToggleConnectCommand = new RelayCommand(async _ => await ToggleConnectAsync(), _ => !IsBusy);
    }

    private string _ip = "192.168.170.2";
    public string IpAddress { get => _ip; set => SetProperty(ref _ip, value); }

    private string _selectedDeviceTypeText = "CHR2";
    public string SelectedDeviceTypeText { get => _selectedDeviceTypeText; set => SetProperty(ref _selectedDeviceTypeText, value); }

    private bool _isConnected;
    public bool IsConnected
    {
        get => _isConnected;
        private set
        {
            SetProperty(ref _isConnected, value);
            (ToggleConnectCommand as RelayCommand)?.RaiseCanExecuteChanged();
        }
    }

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            SetProperty(ref _isBusy, value);
            (ToggleConnectCommand as RelayCommand)?.RaiseCanExecuteChanged();
        }
    }

    private string _statusMessage = "Ready";
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public ICommand ToggleConnectCommand { get; }

    private async Task ToggleConnectAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        StatusMessage = IsConnected ? "Disconnecting..." : "Connecting...";

        try
        {
            if (!IsConnected)
            {
                var dt = MapDeviceType(SelectedDeviceTypeText);
                await _device.ConnectAsync(IpAddress.Trim(), dt);
                StatusMessage = "Connected";
            }
            else
            {
                _device.Disconnect();
                StatusMessage = "Disconnected";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Connection failed: {ex.Message}";
            System.Windows.MessageBox.Show(
                $"Sensor connection failed:\n\n{ex.Message}",
                "CHR Connection Error",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void OnConnectionStatusChanged(object sender, bool isConnected)
    {
        IsConnected = isConnected;
    }

    private void OnErrorOccurred(object sender, string error)
    {
        StatusMessage = $"Error: {error}";
    }

    private static DeviceType MapDeviceType(string text) =>
        (text ?? "").Trim().ToUpperInvariant() switch
        {
            "CHR2" => DeviceType.Chr2,
            "CHRC" => DeviceType.ChrCMini,
            "CLS" => DeviceType.MultiChannel,
            _ => DeviceType.Chr1
        };
}