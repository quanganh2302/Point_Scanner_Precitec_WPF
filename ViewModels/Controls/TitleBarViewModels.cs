using System.Windows;
using System.Windows.Input;
using PointScanner.Commands;
using PointScanner.Services.Interfaces;
using PointScanner.Services.Windowing;

namespace PointScanner.ViewModels.Controls
{
    public class TitleBarViewModel
    {
        private readonly IWindowService _win;

        public TitleBarViewModel() : this(new WindowService()) { }

        public TitleBarViewModel(IWindowService win)
        {
            _win = win;
            MinimizeCommand = new RelayCommand(w => { var wd = w as Window; if (wd != null) _win.Minimize(wd); });
            ToggleMaximizeCommand = new RelayCommand(w => { var wd = w as Window; if (wd != null) _win.ToggleMaximize(wd); });
            CloseCommand = new RelayCommand(w => { var wd = w as Window; if (wd != null) _win.Close(wd); });
        }

        public ICommand MinimizeCommand { get; }
        public ICommand ToggleMaximizeCommand { get; }
        public ICommand CloseCommand { get; }
    }
}
