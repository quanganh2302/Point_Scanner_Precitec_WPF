using System;
using System.Threading;
using System.Threading.Tasks;

namespace PointScanner.Services.Interfaces
{
    public interface IMotorService : IDisposable
    {
        bool IsConnected { get; }

        event EventHandler<global::Motion.AcsMotorService.StatusSnapshotEventArgs> StatusUpdated;
        event EventHandler<int> ProgramEnded;
        event EventHandler<int> PhysicalMotionEnded;
        event EventHandler<(int axisX, double x, int axisY, double y)> XYArrived;

        void Connect(string ip, int port = 701);
        void Disconnect();
        void StartMonitoring();
        void StopMonitoring();

        void Enable(params int[] axes);
        void DisableAll();
        void Halt(params int[] axes);
        void SetZero(int axis);
        void Commuited(params int[] axes);

        void MoveAbsolute(int axis, double target, double? velocity = null);
        Task<bool> MoveToXYAndWaitAsync(int axisX, double xTarget,
                                        int axisY, double yTarget,
                                        double? vX = null, double? vY = null,
                                        double posTol = 0.005, double velTol = 0.01,
                                        int settleMs = 150, int timeoutMs = 5000,
                                        CancellationToken ct = default);

        void Jog(int axis, double v);
        void StopJog(int axis);
        void SetProfileImm(int axis, double? vel = null, double? acc = null, double? dec = null, double? kdec = null, double? jerk = null);
    }
}
