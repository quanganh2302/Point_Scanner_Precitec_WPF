using System.Windows;
using System.Windows.Controls;

namespace PointScanner.Views.Motor
{
    public partial class ControlAxes : UserControl
    {
        public ControlAxes()
        {
            InitializeComponent();
        }

        public Button UpButton => BtnUp;
        public Button RightButton => BtnRight;
        public Button DownButton => BtnDown;
        public Button LeftButton => BtnLeft;
        public Button CenterButton => BtnCenter;
    }
}
