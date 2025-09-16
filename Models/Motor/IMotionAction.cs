using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace PointScanner.Models.Motor
{
    public interface IMotionAction
    {
        /// <summary>
        /// Called after the motor settles at a position.
        /// </summary>
        Task OnArrivedAsync(double x, double y, CancellationToken ct);

        /// <summary>
        /// Called in a sequence after arriving at each step.
        /// </summary>
        Task OnStepAsync(int index, int total, double x, double y, CancellationToken ct);
    }
}
