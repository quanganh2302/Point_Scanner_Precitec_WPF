using System.Windows;
using System.Windows.Controls;

namespace PointScanner.Views.Motor
{
    public partial class ControlAxisPanel : UserControl
    {
        public ControlAxisPanel()
        {
            InitializeComponent();
        }

        // XY via ControlAxes
        public Button UpButton => Pad.UpButton;
        public Button RightButton => Pad.RightButton;
        public Button DownButton => Pad.DownButton;
        public Button LeftButton => Pad.LeftButton;
        public Button CenterButton => Pad.CenterButton;

        // Z
        public Button ZUpButton => BtnZUp;
        public Button ZHomeButton => BtnZHome;
        public Button ZDownButton => BtnZDown;

        public ControlAxes AxisPad => Pad;
    }
}
