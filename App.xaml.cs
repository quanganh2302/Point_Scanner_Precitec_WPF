using PointScanner.Helpers;
using System.Windows;

namespace PointScanner
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            // Apply custom theme using colors from resources
            ThemeHelper.ApplyCustomTheme();

            base.OnStartup(e);
        }
    }
}