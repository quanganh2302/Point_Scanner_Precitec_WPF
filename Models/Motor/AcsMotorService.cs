using ACS.SPiiPlusNET;
using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Windows;

namespace Motion
{
    /// <summary>
    /// Lightweight wrapper around ACS SPiiPlusNET Api for 2-axis (or more) stage control.
    /// Thread-safe, UI-friendly, and reusable across WinForms/WPF.
    /// </summary>
    public sealed class AcsMotorService : IDisposable
    {
        private readonly Api _acs = new Api();
        private readonly object _sync = new object();
        private readonly System.Timers.Timer _monitorTimer;
        private readonly SynchronizationContext _ui; // optional UI sync for events

        private bool _disposed;
        private bool _connected;
        private int _axisCount = 0;
        private int _bufferCount = 0;

        /// <summary>Raise periodic status snapshots when monitoring is enabled.</summary>
        public event EventHandler<StatusSnapshotEventArgs> StatusUpdated;

        /// <summary>Forwarded from ACS PROGRAMEND.</summary>
        public event EventHandler<int> ProgramEnded;

        /// <summary>Forwarded from ACS PHYSICALMOTIONEND.</summary>
        public event EventHandler<int> PhysicalMotionEnded;

        public event EventHandler<string> Warning;  // subscribe from VM to show a message

        public event EventHandler<(int axisX, double x, int axisY, double y)> XYArrived;
        private void Notify(string msg)
        {
            try { PostEvent(() => Warning?.Invoke(this, msg)); }
            catch { /* swallow */ }
        }
        public bool IsAxisEnabled(int axis)
        {
            lock (_sync)
            {
                EnsureConnected();
                var ms = _acs.GetMotorState((Axis)axis);

                // Use the SDK’s enable bit. If the name differs in your SDK, search MotorStates for "ENABLE".
                return (ms & MotorStates.ACSC_MST_ENABLE) == MotorStates.ACSC_MST_ENABLE;
            }
        }

        private bool GuardEnabled(int axis, string opName)
        {
            if (!IsAxisEnabled(axis))
            {
                Notify($"Axis {axis} is DISABLED – cannot {opName}. Enable the axis first.");
                return false;
            }
            return true;
        }
        private bool Try(Action action, string op, int? axis = null)
        {
            try { action(); return true; }
            catch (ACS.SPiiPlusNET.ACSException ex)
            {
                var where = axis.HasValue ? $" on axis {axis}" : "";
                Notify($"{op}{where} failed: ACS {ex.ErrorCode}");
                return false;
            }
            catch (Exception ex)
            {
                var where = axis.HasValue ? $" on axis {axis}" : "";
                Notify($"{op}{where} failed: {ex.Message}");
                return false;
            }
        }

        private double[] TryReadVectorDouble(string varName, int start, int end)
        {
            try
            {
                var obj = _acs.ReadVariableAsVector(varName, ProgramBuffer.ACSC_NONE, start, end, -1, -1);
                if (obj is Array arr)
                {
                    var res = new double[arr.Length];
                    for (int i = 0; i < arr.Length; i++) res[i] = Convert.ToDouble(arr.GetValue(i));
                    return res;
                }
            }
            catch (ACS.SPiiPlusNET.ACSException ex) { Notify($"Read {varName}[{start}..{end}] failed: ACS {ex.ErrorCode}"); }
            catch (Exception ex) { Notify($"Read {varName}[{start}..{end}] failed: {ex.Message}"); }
            return null;
        }

        private int[] TryReadVectorInt(string varName, int start, int end)
        {
            try
            {
                var obj = _acs.ReadVariableAsVector(varName, ProgramBuffer.ACSC_NONE, start, end, -1, -1);
                if (obj is Array arr)
                {
                    var res = new int[arr.Length];
                    for (int i = 0; i < arr.Length; i++) res[i] = Convert.ToInt32(arr.GetValue(i));
                    return res;
                }
            }
            catch (ACS.SPiiPlusNET.ACSException ex) { Notify($"Read {varName}[{start}..{end}] failed: ACS {ex.ErrorCode}"); }
            catch (Exception ex) { Notify($"Read {varName}[{start}..{end}] failed: {ex.Message}"); }
            return null;
        }

        public async Task<bool> MoveAbsAndWaitAsync(
    int axis,
    double target,
    double? velocity = null,
    double posTol = 0.005,     // position tolerance (units)
    double velTol = 0.01,      // velocity tolerance (units/s)
    int settleMs = 150,        // must stay within tolerance for this time
    int timeoutMs = 5000,
    CancellationToken ct = default)
        {
            lock (_sync)
            {
                EnsureConnected();
                if (!GuardEnabled(axis, $"move absolute to {target:0.###}")) return false;
                if (velocity.HasValue) _acs.SetVelocityImm((Axis)axis, velocity.Value);
                _acs.ToPoint(MotionFlags.ACSC_NONE, (Axis)axis, target);
            }

            var sw = Stopwatch.StartNew();
            var stableSince = (DateTime?)null;

            while (true)
            {
                ct.ThrowIfCancellationRequested();
                if (sw.ElapsedMilliseconds > timeoutMs)
                {
                    Halt(axis);
                    Notify($"MoveAbsAndWaitAsync timeout on axis {axis} to {target:0.###}");
                    return false;
                }

                double fpos, fvel;
                lock (_sync)
                {
                    EnsureConnected();
                    fpos = _acs.GetFPosition((Axis)axis);
                    fvel = Convert.ToDouble(_acs.ReadVariable("FVEL", ProgramBuffer.ACSC_NONE, axis, axis));
                }

                bool inPos = Math.Abs(fpos - target) <= posTol && Math.Abs(fvel) <= velTol;

                if (inPos)
                {
                    if (stableSince == null) stableSince = DateTime.UtcNow;
                    if ((DateTime.UtcNow - stableSince.Value).TotalMilliseconds >= settleMs)
                        return true;
                }
                else
                {
                    stableSince = null;
                }

                await Task.Delay(20, ct);
            }
        }

        public async Task<bool> MoveToXYAndWaitAsync(
    int axisX, double xTarget,
    int axisY, double yTarget,
    double? vX = null, double? vY = null,
    double posTol = 0.005, double velTol = 0.01,
    int settleMs = 150, int timeoutMs = 5000,
    CancellationToken ct = default)
        {
            // Fire both moves as a "simultaneous" step
            lock (_sync)
            {
                EnsureConnected();
                if (!GuardEnabled(axisX, $"move X to {xTarget:0.###}")) return false;
                if (!GuardEnabled(axisY, $"move Y to {yTarget:0.###}")) return false;

                if (vX.HasValue) _acs.SetVelocityImm((Axis)axisX, vX.Value);
                if (vY.HasValue) _acs.SetVelocityImm((Axis)axisY, vY.Value);

                _acs.ToPoint(MotionFlags.ACSC_NONE, (Axis)axisX, xTarget);
                _acs.ToPoint(MotionFlags.ACSC_NONE, (Axis)axisY, yTarget);
            }

            var sw = Stopwatch.StartNew();
            var stableSince = (DateTime?)null;

            while (true)
            {
                ct.ThrowIfCancellationRequested();
                if (sw.ElapsedMilliseconds > timeoutMs)
                {
                    Halt(axisX, axisY);
                    Notify($"MoveToXYAndWaitAsync timeout to ({xTarget:0.###}, {yTarget:0.###})");
                    return false;
                }

                double xPos, yPos, xVel, yVel;
                lock (_sync)
                {
                    EnsureConnected();
                    xPos = _acs.GetFPosition((Axis)axisX);
                    yPos = _acs.GetFPosition((Axis)axisY);
                    xVel = Convert.ToDouble(_acs.ReadVariable("FVEL", ProgramBuffer.ACSC_NONE, axisX, axisX));
                    yVel = Convert.ToDouble(_acs.ReadVariable("FVEL", ProgramBuffer.ACSC_NONE, axisY, axisY));
                }

                bool xOk = Math.Abs(xPos - xTarget) <= posTol && Math.Abs(xVel) <= velTol;
                bool yOk = Math.Abs(yPos - yTarget) <= posTol && Math.Abs(yVel) <= velTol;

                if (xOk && yOk)
                {
                    if (stableSince == null) stableSince = DateTime.UtcNow;
                    if ((DateTime.UtcNow - stableSince.Value).TotalMilliseconds >= settleMs)
                    {
                        // Optional event for your “flag”
                        PostEvent(() => XYArrived?.Invoke(this, (axisX, xTarget, axisY, yTarget)));
                        return true;
                    }
                }
                else
                {
                    stableSince = null;
                }

                await Task.Delay(20, ct);
            }
        }


        /// <summary>
        /// Create the service. If you pass a SynchronizationContext (e.g. from UI thread),
        /// events will be marshaled back onto that context.
        /// </summary>
        public AcsMotorService(SynchronizationContext uiContext = null, int monitorIntervalMs = 50)
        {
            _ui = uiContext ?? SynchronizationContext.Current;
            _monitorTimer = new System.Timers.Timer(monitorIntervalMs);
            _monitorTimer.Elapsed += OnMonitorTimer;

            // Hook ACS events once; we forward them as .NET events
            _acs.PROGRAMEND += OnProgramEnd;
            _acs.PHYSICALMOTIONEND += OnPhysicalMotionEnd;
        }

        public bool IsConnected
        {
            get { lock (_sync) return _connected; }
        }

        public int AxisCount
        {
            get { lock (_sync) return _axisCount; }
        }

        #region Connection

        public void Connect(string ip, int port = 701)
        {
            lock (_sync)
            {
                ThrowIfDisposed();

                if (_connected) return;

                _acs.OpenCommEthernetTCP(ip, port);

                // Query counts
                _axisCount = int.Parse(_acs.Transaction("?SYSINFO(13)").Trim());
                _bufferCount = int.Parse(_acs.Transaction("?SYSINFO(10)").Trim());

                _connected = true;
            }
        }

        public void Disconnect()
        {
            lock (_sync)
            {
                if (!_connected) return;

                try { _monitorTimer.Stop(); } catch { /* ignore */ }
                try { _acs.CloseComm(); } catch { /* ignore */ }

                _connected = false;
                _axisCount = 0;
                _bufferCount = 0;
            }
        }

        /// <summary>Lightweight heartbeat; throws if disconnected or lost.</summary>
        public void Heartbeat()
        {
            lock (_sync)
            {
                EnsureConnected();
                _acs.Transaction("?SYSINFO(13)");
            }
        }

        #endregion

        #region Monitoring

        public void StartMonitoring()
        {
            lock (_sync)
            {
                EnsureConnected();
                if (!_monitorTimer.Enabled) _monitorTimer.Start();
            }
        }

        public void StopMonitoring()
        {
            _monitorTimer.Stop();
        }

        private void OnMonitorTimer(object s, ElapsedEventArgs e)
        {
            try
            {
                var snap = ReadSnapshotUnsafe();
                PostEvent(() => StatusUpdated?.Invoke(this, new StatusSnapshotEventArgs(snap)));
            }
            catch (ACS.SPiiPlusNET.ACSException ex)
            {
                _monitorTimer.Stop();
                Notify($"Monitor stopped (ACS {ex.ErrorCode}). Controller may be disconnected.");
            }
            catch (Exception ex)
            {
                _monitorTimer.Stop();
                Notify($"Monitor stopped: {ex.Message}");
            }
        }


        private StatusSnapshot ReadSnapshotUnsafe()
        {
            lock (_sync)
            {
                EnsureConnected();

                int axes = Math.Max(_axisCount, 1);
                var items = new AxisStatus[axes];

                for (int ax = 0; ax < axes; ax++)
                {
                    var axisEnum = (Axis)ax;
                    var mState = _acs.GetMotorState(axisEnum);

                    // robust enable detection from flags
                    bool isEnabled = (mState & MotorStates.ACSC_MST_ENABLE) == MotorStates.ACSC_MST_ENABLE;

                    double rpos = _acs.GetRPosition(axisEnum);
                    double fpos = _acs.GetFPosition(axisEnum);
                    double pe = Convert.ToDouble(_acs.ReadVariable("PE", ProgramBuffer.ACSC_NONE, ax, ax));
                    double fvel = Convert.ToDouble(_acs.ReadVariable("FVEL", ProgramBuffer.ACSC_NONE, ax, ax));

                    items[ax] = new AxisStatus
                    {
                        AxisNo = ax,
                        IsEnabled = isEnabled,
                        MotorState = mState,
                        RPos = rpos,
                        FPos = fpos,
                        FollowingError = pe,
                        FVel = fvel
                    };

                }

                // Fault vector for all axes (same as before)
                int[] faults = new int[axes];
                var obj = _acs.ReadVariableAsVector("FAULT", ProgramBuffer.ACSC_NONE, 0, axes - 1, -1, -1);
                if (obj is Array arr)
                {
                    for (int i = 0; i < axes; i++)
                        faults[i] = Convert.ToInt32(arr.GetValue(i));
                }

                // IO
                int inputs = _acs.GetInputPort(0);
                int outputs = _acs.GetOutputPort(0);

                // Program state for buffer 0 (use existing enum values; no STOP constant in your SDK)
                var pstate = _acs.GetProgramState(ProgramBuffer.ACSC_BUFFER_0);

                return new StatusSnapshot
                {
                    Timestamp = DateTime.UtcNow,
                    Axis = items,
                    FaultsByAxis = faults,
                    Inputs = inputs,
                    Outputs = outputs,
                    ProgramState0 = pstate
                };
            }
        }


        #endregion

        #region Motion & Profile

        /// <summary>
        /// Performs commutation on the given axes (default: axis 0 and 2).
        /// </summary>
        public void Commuited(params int[] axes)
        {
            lock (_sync)
            {
                EnsureConnected();

                // Default to 0 and 1 if nothing passed
                if (axes == null || axes.Length == 0)
                    axes = new[] { 0, 1 };

                foreach (var axis in axes)
                {
                    try
                    {
                        string result = _acs.Transaction($"COMMUT {axis}");

                        // Optional: handle/process result if needed
                    }
                    catch (ACS.SPiiPlusNET.ACSException ex)
                    {
                        // Handle or log ACS-specific errors
                        string errorMsg = $"?{ex.ErrorCode}";
                        System.Diagnostics.Debug.WriteLine($"Commutation error for axis {axis}: {errorMsg}");
                    }
                }
            }
        }



        public void Enable(params int[] axes)
        {
            lock (_sync)
            {
                EnsureConnected();
                if (axes == null || axes.Length == 0)
                {
                    // enable all discovered axes
                    for (int ax = 0; ax < _axisCount; ax++) _acs.Enable((Axis)ax);
                }
                else
                {
                    foreach (int ax in axes) _acs.Enable((Axis)ax);
                }
            }
        }

        public void DisableAll()
        {
            lock (_sync)
            {
                EnsureConnected();
                _acs.DisableAll();
            }
        }

        public void Commutate(params int[] axes)
        {
            lock (_sync)
            {
                EnsureConnected();
                foreach (var ax in (axes?.Length > 0 ? axes : Enumerable.Range(0, _axisCount)))
                {
                    _acs.Transaction($"COMMUT {ax}");
                }
            }
        }

        public void Halt(params int[] axes)
        {
            lock (_sync)
            {
                EnsureConnected();
                foreach (var ax in (axes?.Length > 0 ? axes : Enumerable.Range(0, _axisCount)))
                {
                    _acs.Halt((Axis)ax);
                }
            }
        }

        public void SetZero(int axis)
        {
            lock (_sync)
            {
                EnsureConnected();
                _acs.SetFPosition((Axis)axis, 0.0);
            }
        }

        public void MoveAbsolute(int axis, double target, double? velocity = null)
        {
            lock (_sync)
            {
                EnsureConnected();
                if (!GuardEnabled(axis, $"move absolute to {target:0.###}")) return;

                try
                {
                    if (velocity.HasValue) _acs.SetVelocityImm((Axis)axis, velocity.Value);
                    _acs.ToPoint(MotionFlags.ACSC_NONE, (Axis)axis, target); // absolute = no RELATIVE flag
                }
                catch (ACS.SPiiPlusNET.ACSException ex) { Notify($"MoveAbs failed on axis {axis}: ACS {ex.ErrorCode}"); }
                catch (Exception ex) { Notify($"MoveAbs failed on axis {axis}: {ex.Message}"); }
            }
        }

        public void MoveRelative(int axis, double delta, double? velocity = null)
        {
            lock (_sync)
            {
                EnsureConnected();
                if (!GuardEnabled(axis, $"move relative by {delta:0.###}")) return;

                try
                {
                    if (velocity.HasValue) _acs.SetVelocityImm((Axis)axis, velocity.Value);
                    _acs.ToPoint(MotionFlags.ACSC_AMF_RELATIVE, (Axis)axis, delta);
                }
                catch (ACS.SPiiPlusNET.ACSException ex) { Notify($"MoveRel failed on axis {axis}: ACS {ex.ErrorCode}"); }
                catch (Exception ex) { Notify($"MoveRel failed on axis {axis}: {ex.Message}"); }
            }
        }

        public void Jog(int axis, double v)
        {
            lock (_sync)
            {
                EnsureConnected();
                if (!GuardEnabled(axis, $"jog at {v:0.###}")) return;
                Try(() => _acs.Jog(MotionFlags.ACSC_AMF_VELOCITY, (Axis)axis, v), "Jog", axis);
            }
        }


        public void StopJog(int axis)
        {
            lock (_sync)
            {
                EnsureConnected();
                // stopping is safe even if disabled, but we’ll guard anyway
                if (!IsAxisEnabled(axis)) { Notify($"Axis {axis} is disabled – nothing to stop."); return; }

                try { _acs.Halt((Axis)axis); }
                catch (ACS.SPiiPlusNET.ACSException ex) { Notify($"Halt failed on axis {axis}: ACS {ex.ErrorCode}"); }
                catch (Exception ex) { Notify($"Halt failed on axis {axis}: {ex.Message}"); }
            }
        }


        public void JogForward(int axis, double speed)
        {
            Jog(axis, Math.Abs(speed));
        }

        public void JogReverse(int axis, double speed)
        {
            Jog(axis, -Math.Abs(speed));
        }


        public void SetProfileImm(int axis, double? vel = null, double? acc = null, double? dec = null, double? kdec = null, double? jerk = null)
        {
            lock (_sync)
            {
                EnsureConnected();
                if (!GuardEnabled(axis, "set profile")) return;

                try
                {
                    var ax = (Axis)axis;
                    if (vel.HasValue) _acs.SetVelocityImm(ax, vel.Value);
                    if (acc.HasValue) _acs.SetAccelerationImm(ax, acc.Value);
                    if (dec.HasValue) _acs.SetDecelerationImm(ax, dec.Value);
                    if (kdec.HasValue) _acs.SetKillDecelerationImm(ax, kdec.Value);
                    if (jerk.HasValue) _acs.SetJerkImm(ax, jerk.Value);
                }
                catch (ACS.SPiiPlusNET.ACSException ex) { Notify($"SetProfile failed on axis {axis}: ACS {ex.ErrorCode}"); }
                catch (Exception ex) { Notify($"SetProfile failed on axis {axis}: {ex.Message}"); }
            }
        }


        public AxisStatus ReadAxisStatus(int axis)
        {
            lock (_sync)
            {
                EnsureConnected();
                var ax = (Axis)axis;
                return new AxisStatus
                {
                    AxisNo = axis,
                    MotorState = _acs.GetMotorState(ax),
                    RPos = _acs.GetRPosition(ax),
                    FPos = _acs.GetFPosition(ax),
                    FollowingError = Convert.ToDouble(_acs.ReadVariable("PE", ProgramBuffer.ACSC_NONE, axis, axis)),
                    FVel = Convert.ToDouble(_acs.ReadVariable("FVEL", ProgramBuffer.ACSC_NONE, axis, axis))
                };
            }
        }

        public int ReadInputs() { lock (_sync) { EnsureConnected(); return _acs.GetInputPort(0); } }
        public int ReadOutputs() { lock (_sync) { EnsureConnected(); return _acs.GetOutputPort(0); } }
        public void WriteOutputs(int mask, bool on)
        {
            lock (_sync)
            {
                EnsureConnected();
                int current = _acs.GetOutputPort(0);
                int next = on ? (current | mask) : (current & ~mask);
                _acs.SetOutputPort(0, next);
            }
        }

        #endregion

        #region ACS event forwarding

        private void OnProgramEnd(BufferMasks bufferMask)
        {
            // Find buffer index from bit
            int bit = 1, idx = 0;
            for (; idx < 32; idx++, bit <<= 1)
                if ((int)bufferMask == bit) break;

            PostEvent(() => ProgramEnded?.Invoke(this, idx));
        }

        private void OnPhysicalMotionEnd(AxisMasks axisMask)
        {
            int bit = 1, idx = 0;
            for (; idx < 64; idx++, bit <<= 1)
                if ((int)axisMask == bit) break;

            PostEvent(() => PhysicalMotionEnded?.Invoke(this, idx));
        }

        #endregion

        #region Helpers / Dispose

        private void PostEvent(Action action)
        {
            try
            {
                if (_ui != null) _ui.Post(_ => action(), null);
                else action();
            }
            catch { /* swallow event errors */ }
        }

        private void EnsureConnected()
        {
            if (!_connected) throw new InvalidOperationException("ACS not connected.");
        }

        private void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(AcsMotorService));
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            try { _monitorTimer.Stop(); _monitorTimer.Dispose(); } catch { }
            try { Disconnect(); } catch { }
            try
            {
                _acs.PROGRAMEND -= OnProgramEnd;
                _acs.PHYSICALMOTIONEND -= OnPhysicalMotionEnd;
            }
            catch { }
        }

        #endregion

        #region DTOs

        public sealed class StatusSnapshot
        {
            public DateTime Timestamp { get; set; }
            public AxisStatus[] Axis { get; set; } = Array.Empty<AxisStatus>();
            public int[] FaultsByAxis { get; set; } = Array.Empty<int>();
            public int Inputs { get; set; }
            public int Outputs { get; set; }
            public ProgramStates ProgramState0 { get; set; }
        }

        public sealed class AxisStatus
        {
            public int AxisNo { get; set; }
            public bool IsEnabled { get; set; }
            public MotorStates MotorState { get; set; }
            public double RPos { get; set; }
            public double FPos { get; set; }
            public double FollowingError { get; set; }
            public double FVel { get; set; }
        }


        public sealed class StatusSnapshotEventArgs : EventArgs
        {
            public StatusSnapshot Snapshot { get; }
            public StatusSnapshotEventArgs(StatusSnapshot snapshot) => Snapshot = snapshot;
        }

        #endregion

    }
}
