using PointScanner.Commands;         
using PointScanner.Helpers;           // ObservableObject
using PointScanner.Models.Motor;      // IMotionAction
using PointScanner.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace PointScanner.ViewModels.Motor
{
    public class MotorViewModel : ObservableObject, IDisposable
    {
        private readonly IMotorService _motor;

        private const int AxisY = 0;
        private const int AxisX = 1;

        public MotorViewModel(IMotorService motor)
        {
            _motor = motor ?? throw new ArgumentNullException(nameof(motor));

            // Jog
            JogXCWCommand = new RelayCommand(_ => _motor.Jog(AxisX, +JogSpeed));
            JogXCCWCommand = new RelayCommand(_ => _motor.Jog(AxisX, -JogSpeed));
            StopJogXCommand = new RelayCommand(_ => _motor.StopJog(AxisX));
            JogYCWCommand = new RelayCommand(_ => _motor.Jog(AxisY, +JogSpeed));
            JogYCCWCommand = new RelayCommand(_ => _motor.Jog(AxisY, -JogSpeed));
            StopJogYCommand = new RelayCommand(_ => _motor.StopJog(AxisY));

            // Connect / monitor / axes
            ConnectCommand = new RelayCommand(_ => Connect());
            ToggleConnectCommand = new RelayCommand(_ => ToggleConnect());
            StartMonitorCommand = new RelayCommand(_ => { if (_motor.IsConnected) _motor.StartMonitoring(); });
            EnableAxesCommand = new RelayCommand(_ => { if (_motor.IsConnected) _motor.Enable(AxisY, AxisX); });
            DisableAllCommand = new RelayCommand(_ => { if (_motor.IsConnected) _motor.DisableAll(); });
            ToggleAxesCommand = new RelayCommand(_ => ToggleAxes());

            // Zero / halt / commutate
            SetZeroXCommand = new RelayCommand(_ => { if (_motor.IsConnected) _motor.SetZero(AxisX); });
            SetZeroYCommand = new RelayCommand(_ => { if (_motor.IsConnected) _motor.SetZero(AxisY); });
            HaltAllCommand = new RelayCommand(_ => { if (_motor.IsConnected) _motor.Halt(AxisY, AxisX); });
            CommuitedCommand = new RelayCommand(_ => { if (_motor.IsConnected) _motor.Commuited(); });

            // Absolute move
            MoveAbsXCommand = new RelayCommand(_ => { if (_motor.IsConnected) _motor.MoveAbsolute(AxisX, TargetX, VelX); });
            MoveAbsYCommand = new RelayCommand(_ => { if (_motor.IsConnected) _motor.MoveAbsolute(AxisY, TargetY, VelY); });
            GoToOnceCommand = new RelayCommand(_ =>
            {
                // Move both axes to TargetX, TargetY using current velocities
                if (_motor.IsConnected && AreAxesEnabled)
                {
                    _motor.MoveAbsolute(AxisX, TargetX, VelX);
                    _motor.MoveAbsolute(AxisY, TargetY, VelY);
                    LastArrivedNote = $"Moving to ({TargetX:0.###}, {TargetY:0.###})";
                }
                else
                {
                    LastArrivedNote = "Axes not enabled or not connected.";
                }
            });
            MoveToOriginCommand = new RelayCommand(async _ =>
            {
                if (_motor.IsConnected && AreAxesEnabled && !IsMovingToOrigin)
                {
                    IsMovingToOrigin = true;
                    LastArrivedNote = "Moving to origin (0,0)...";
                    _runCts = new CancellationTokenSource();
                    try
                    {
                        bool ok = await GoToAsync(0, 0, null, PerStepTimeoutMs, externalCt: _runCts.Token);
                        LastArrivedNote = ok ? "Arrived at origin." : "Move canceled or failed.";
                    }
                    finally
                    {
                        IsMovingToOrigin = false;
                        _runCts?.Dispose();
                        _runCts = null;
                    }
                }
            });

            CancelMoveToOriginCommand = new RelayCommand(_ =>
            {
                if (!IsMovingToOrigin || _runCts == null) return;

                LastArrivedNote = "Canceling move to origin...";
                try
                {
                    if (_motor?.IsConnected == true)
                    {
                        _motor.Halt(AxisY, AxisX);
                    }
                }
                catch { }
                _runCts.Cancel();
            });


            // Commit profile
            CommitVelCommand = new RelayCommand(p =>
            {
                var which = p as string;
                if (which == "X") LastArrivedNote = $"ABS VelX set: {VelX:0.###}";
                else if (which == "Y") LastArrivedNote = $"ABS VelY set: {VelY:0.###}";
            });
            CommitAccDecCommand = new RelayCommand(p =>
            {
                if (!_motor.IsConnected) { LastArrivedNote = "Not connected."; return; }
                var which = p as string;
                if (which == "Acc:X") { _motor.SetProfileImm(AxisX, acc: AccX); LastArrivedNote = $"Acc X = {AccX:0.###}"; }
                else if (which == "Acc:Y") { _motor.SetProfileImm(AxisY, acc: AccY); LastArrivedNote = $"Acc Y = {AccY:0.###}"; }
                else if (which == "Dec:X") { _motor.SetProfileImm(AxisX, dec: DecX); LastArrivedNote = $"Dec X = {DecX:0.###}"; }
                else if (which == "Dec:Y") { _motor.SetProfileImm(AxisY, dec: DecY); LastArrivedNote = $"Dec Y = {DecY:0.###}"; }
            });

            // Status + arrived
            _motor.StatusUpdated += OnStatusUpdated;
            _motor.XYArrived += (_, data) =>
            {
                LastArrivedOk = true;
                LastArrivedNote = $"Arrived XY ({data.x:0.###}, {data.y:0.###})";
            };
        }

        // ===== Bindables =====
        private double _jogSpeed = 10.0;
        public double JogSpeed { get => _jogSpeed; set => SetField(ref _jogSpeed, value); }
        public double MinJogSpeed { get; } = 0.0;
        public double MaxJogSpeed { get; } = 200;
        public double JogTick { get; } = 1.0;

        public double MinAbsVel { get; } = 1;
        public double MaxAbsVel { get; } = 500;
        private double _velX = 20, _velY = 20;
        public double VelX { get => _velX; set => SetField(ref _velX, Clamp(value, MinAbsVel, MaxAbsVel)); }
        public double VelY { get => _velY; set => SetField(ref _velY, Clamp(value, MinAbsVel, MaxAbsVel)); }

        public double MinAccDec { get; } = 1;
        public double MaxAccDec { get; } = 5000;
        private double _accX = 1000, _accY = 1000, _decX = 1000, _decY = 1000;
        public double AccX { get => _accX; set => SetField(ref _accX, Clamp(value, MinAccDec, MaxAccDec)); }
        public double AccY { get => _accY; set => SetField(ref _accY, Clamp(value, MinAccDec, MaxAccDec)); }
        public double DecX { get => _decX; set => SetField(ref _decX, Clamp(value, MinAccDec, MaxAccDec)); }
        public double DecY { get => _decY; set => SetField(ref _decY, Clamp(value, MinAccDec, MaxAccDec)); }
        private static double Clamp(double v, double min, double max) => v < min ? min : (v > max ? max : v);

        private CancellationTokenSource _runCts;

        private bool _lastArrivedOk; public bool LastArrivedOk { get => _lastArrivedOk; set => SetField(ref _lastArrivedOk, value); }
        private string _lastArrivedNote; public string LastArrivedNote { get => _lastArrivedNote; set => SetField(ref _lastArrivedNote, value); }

        public double TargetX { get; set; }
        public double TargetY { get; set; }

        // Status-bindable fields
        private string _xRPos = "0.0000"; public string XRPos { get => _xRPos; set => SetField(ref _xRPos, value); }
        private string _xFPos = "0.0000"; public string XFPos { get => _xFPos; set => SetField(ref _xFPos, value); }
        private string _xPE = "0.0000"; public string XPE { get => _xPE; set => SetField(ref _xPE, value); }
        private string _xFVel = "0.0000"; public string XFVel { get => _xFVel; set => SetField(ref _xFVel, value); }
        private string _yRPos = "0.0000"; public string YRPos { get => _yRPos; set => SetField(ref _yRPos, value); }
        private string _yFPos = "0.0000"; public string YFPos { get => _yFPos; set => SetField(ref _yFPos, value); }
        private string _yPE = "0.0000"; public string YPE { get => _yPE; set => SetField(ref _yPE, value); }
        private string _yFVel = "0.0000"; public string YFVel { get => _yFVel; set => SetField(ref _yFVel, value); }

        private bool _isConnected; public bool IsConnected { get => _isConnected; set => SetField(ref _isConnected, value); }
        private bool _xEnabled; public bool XEnabled { get => _xEnabled; set => SetField(ref _xEnabled, value); }
        private bool _yEnabled; public bool YEnabled { get => _yEnabled; set => SetField(ref _yEnabled, value); }

        private bool _areAxesEnabled; public bool AreAxesEnabled { get => _areAxesEnabled; set => SetField(ref _areAxesEnabled, value); }

        public int PerStepTimeoutMs { get; set; } = 5000;
        private bool _isMovingToOrigin;
        public bool IsMovingToOrigin
        {
            get => _isMovingToOrigin;
            set => SetField(ref _isMovingToOrigin, value);
        }


        // Commands
        public ICommand MoveToOriginCommand { get; }
        public ICommand CancelMoveToOriginCommand { get; }
        public ICommand JogXCWCommand { get; }
        public ICommand JogXCCWCommand { get; }
        public ICommand StopJogXCommand { get; }
        public ICommand JogYCWCommand { get; }
        public ICommand JogYCCWCommand { get; }
        public ICommand StopJogYCommand { get; }
        public ICommand GoToOnceCommand { get; }
        public ICommand RunSequenceCommand { get; }
        public ICommand CancelSequenceCommand { get; }
        public ICommand CommitVelCommand { get; }
        public ICommand CommitAccDecCommand { get; }
        public ICommand ConnectCommand { get; }
        public ICommand StartMonitorCommand { get; }
        public ICommand EnableAxesCommand { get; }
        public ICommand DisableAllCommand { get; }
        public ICommand SetZeroXCommand { get; }
        public ICommand SetZeroYCommand { get; }
        public ICommand MoveAbsXCommand { get; }
        public ICommand MoveAbsYCommand { get; }
        public ICommand HaltAllCommand { get; }
        public ICommand CommuitedCommand { get; }
        public ICommand ToggleAxesCommand { get; }
        public ICommand ToggleConnectCommand { get; }

        public IMotionAction MotionAction { get; set; }

        private void Connect()
        {
            try
            {
                _motor.Connect("10.0.0.100", 701);
                IsConnected = true;
                _motor.StartMonitoring();
            }
            catch (Exception ex)
            {
                IsConnected = false;
                System.Diagnostics.Debug.WriteLine(ex);
            }
        }

        private void ToggleConnect()
        {
            if (IsConnected) Disconnect();
            else Connect();
        }

        private void Disconnect()
        {
            try
            {
                if (_motor?.IsConnected == true)
                {
                    _motor.Halt(AxisY, AxisX);
                    _motor.DisableAll();
                    _motor.Disconnect();
                }

                IsConnected = false;
                AreAxesEnabled = false;
                XEnabled = YEnabled = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void OnStatusUpdated(object s, global::Motion.AcsMotorService.StatusSnapshotEventArgs e)
        {
            var axX = Array.Find(e.Snapshot.Axis, a => a.AxisNo == AxisX);
            var axY = Array.Find(e.Snapshot.Axis, a => a.AxisNo == AxisY);

            if (axX != null)
            {
                XEnabled = axX.IsEnabled;
                XRPos = axX.RPos.ToString("0.0000", CultureInfo.InvariantCulture);
                XFPos = axX.FPos.ToString("0.0000", CultureInfo.InvariantCulture);
                XFVel = axX.FVel.ToString("0.0000", CultureInfo.InvariantCulture);
                XPE = axX.FollowingError.ToString("0.0000", CultureInfo.InvariantCulture);
            }
            if (axY != null)
            {
                YEnabled = axY.IsEnabled;
                YRPos = axY.RPos.ToString("0.0000", CultureInfo.InvariantCulture);
                YFPos = axY.FPos.ToString("0.0000", CultureInfo.InvariantCulture);
                YFVel = axY.FVel.ToString("0.0000", CultureInfo.InvariantCulture);
                YPE = axY.FollowingError.ToString("0.0000", CultureInfo.InvariantCulture);
            }

            AreAxesEnabled = (axX?.IsEnabled == true) && (axY?.IsEnabled == true);
            IsConnected = true; // có status là còn link
        }

        public async Task<bool> GoToAsync(
            double x, double y,
            Func<CancellationToken, Task> onArrived = null,
            int timeoutMs = 5000,
            double? vX = null, double? vY = null,
            CancellationToken externalCt = default)
        {
            if (!_motor.IsConnected) return false;

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(externalCt);
            try
            {
                LastArrivedOk = false;
                LastArrivedNote = string.Format(CultureInfo.InvariantCulture, "Moving to ({0:0.###}, {1:0.###})…", x, y);

                bool ok = await _motor.MoveToXYAndWaitAsync(
                    AxisX, x, AxisY, y,
                    vX ?? VelX, vY ?? VelY,
                    0.005, 0.01, 150, timeoutMs, cts.Token);

                LastArrivedOk = ok;
                LastArrivedNote = ok ? $"Arrived ({x:0.###}, {y:0.###})"
                                     : $"Timeout moving to ({x:0.###}, {y:0.###})";

                if (ok && onArrived != null) await onArrived(cts.Token);
                return ok;
            }
            catch (OperationCanceledException) { LastArrivedOk = false; LastArrivedNote = "Move canceled."; return false; }
            catch (Exception ex) { LastArrivedOk = false; LastArrivedNote = "Error: " + ex.Message; return false; }
        }

        public async Task<bool> RunSequenceAsync(
            IReadOnlyList<(double x, double y)> positions,
            Func<int, CancellationToken, Task> perPointAction,
            int perStepTimeoutMs = 5000,
            CancellationToken externalCt = default)
        {
            if (positions == null || positions.Count == 0) return true;

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(externalCt);
            for (int i = 0; i < positions.Count; i++)
            {
                var p = positions[i];
                bool reached = await GoToAsync(p.x, p.y, null, perStepTimeoutMs, externalCt: cts.Token);
                if (!reached)
                {
                    LastArrivedOk = false;
                    LastArrivedNote = string.Format(CultureInfo.InvariantCulture,
                        "Step {0}/{1}: timeout to ({2:0.###}, {3:0.###}). Sequence aborted.",
                        i + 1, positions.Count, p.x, p.y);
                    return false;
                }

                using var stepCts = new CancellationTokenSource(perStepTimeoutMs);
                using var linked = CancellationTokenSource.CreateLinkedTokenSource(cts.Token, stepCts.Token);
                if (perPointAction != null) await perPointAction(i, linked.Token);
            }

            LastArrivedOk = true;
            LastArrivedNote = string.Format(CultureInfo.InvariantCulture, "Sequence complete: {0} point(s).", positions.Count);
            return true;
        }
        // Jog helpers for code-behind / behaviors
        public void StartJog(int axis, double signedSpeed)
        {
            if (_motor?.IsConnected == true)
                _motor.Jog(axis, signedSpeed);
        }

        public void StopJog(int axis)
        {
            if (_motor?.IsConnected == true)
                _motor.StopJog(axis);
        }

        private static List<(double x, double y)> ParseSequencePoints(string text)
        {
            var list = new List<(double x, double y)>();
            if (string.IsNullOrWhiteSpace(text)) return list;

            var lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines)
            {
                var parts = line.Trim().Split(new[] { ',', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2 &&
                    double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var x) &&
                    double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var y))
                {
                    list.Add((x, y));
                }
            }
            return list;
        }

        private void ToggleAxes()
        {
            if (!_motor.IsConnected) return;
            try { if (AreAxesEnabled) _motor.DisableAll(); else _motor.Enable(AxisY, AxisX); }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        public void Dispose() => _motor?.Dispose();
    }
}
