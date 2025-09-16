using System.Windows;

namespace PointScanner.Services.Interfaces
{
    public interface IWindowService
    {
        void Minimize(Window window);
        void ToggleMaximize(Window window);
        void Close(Window window);
    }
}
