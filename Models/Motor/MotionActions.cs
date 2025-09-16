using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Threading;
using ACS.SPiiPlusNET;

namespace PointScanner.Models.Motor
{
    public class MotionActions : IMotionAction
    {
        public async Task OnArrivedAsync(double x, double y, CancellationToken ct)
        {
            // Example: toggle IO output
            Debug.WriteLine($"[Custom] Arrived at ({x},{y})");
            await Task.Delay(200, ct); // simulate trigger
        }

        public async Task OnStepAsync(int index, int total, double x, double y, CancellationToken ct)
        {
            // Example: log or sensor wait
            Debug.WriteLine($"[Custom] Step {index + 1}/{total} at ({x},{y})");
            // Example: wait for a sensor bit (replace with your real check)
            await Task.Delay(500, ct);
        }
    }
}
