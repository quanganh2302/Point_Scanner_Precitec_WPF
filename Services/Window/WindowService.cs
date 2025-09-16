using System.Windows;
using PointScanner.Services.Interfaces;

namespace PointScanner.Services.Windowing
{
    public class WindowService : IWindowService
    {
        public void Minimize(Window window) => SystemCommands.MinimizeWindow(window);

        public void ToggleMaximize(Window window)
        {
            if (window.WindowState == WindowState.Maximized)
                SystemCommands.RestoreWindow(window);
            else
                SystemCommands.MaximizeWindow(window);
        }

        public void Close(Window window) => SystemCommands.CloseWindow(window);
    }
}
