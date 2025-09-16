using System;
using System.Threading;
using System.Threading.Tasks;
using PointScanner.Services.Interfaces;

namespace PointScanner.Services.Motion
{
    public class AcsMotorServiceAdapter : IMotorService
    {
        private readonly global::Motion.AcsMotorService _inner;

        public AcsMotorServiceAdapter(global::Motion.AcsMotorService inner)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _inner.StatusUpdated += (s, e) => StatusUpdated?.Invoke(this, e);
            _inner.ProgramEnded += (s, e) => ProgramEnded?.Invoke(this, e);
            _inner.PhysicalMotionEnded += (s, e) => PhysicalMotionEnded?.Invoke(this, e);
            _inner.XYArrived += (s, e) => XYArrived?.Invoke(this, e);
        }

        public bool IsConnected => _inner.IsConnected;

        public event EventHandler<global::Motion.AcsMotorService.StatusSnapshotEventArgs> StatusUpdated;
        public event EventHandler<int> ProgramEnded;
        public event EventHandler<int> PhysicalMotionEnded;
        public event EventHandler<(int axisX, double x, int axisY, double y)> XYArrived;

        public void Connect(string ip, int port = 701) => _inner.Connect(ip, port);
        public void Disconnect() => _inner.Disconnect();
        public void StartMonitoring() => _inner.StartMonitoring();
        public void StopMonitoring() => _inner.StopMonitoring();

        public void Enable(params int[] axes) => _inner.Enable(axes);
        public void DisableAll() => _inner.DisableAll();
        public void Halt(params int[] axes) => _inner.Halt(axes);
        public void SetZero(int axis) => _inner.SetZero(axis);
        public void Commuited(params int[] axes) => _inner.Commuited(axes);

        public void MoveAbsolute(int axis, double target, double? velocity = null) => _inner.MoveAbsolute(axis, target, velocity);
        public Task<bool> MoveToXYAndWaitAsync(int axisX, double xTarget, int axisY, double yTarget, double? vX = null, double? vY = null, double posTol = 0.005, double velTol = 0.01, int settleMs = 150, int timeoutMs = 5000, CancellationToken ct = default)
            => _inner.MoveToXYAndWaitAsync(axisX, xTarget, axisY, yTarget, vX, vY, posTol, velTol, settleMs, timeoutMs, ct);

        public void Jog(int axis, double v) => _inner.Jog(axis, v);
        public void StopJog(int axis) => _inner.StopJog(axis);
        public void SetProfileImm(int axis, double? vel = null, double? acc = null, double? dec = null, double? kdec = null, double? jerk = null) => _inner.SetProfileImm(axis, vel, acc, dec, kdec, jerk);

        public void Dispose() => _inner.Dispose();
    }
}
