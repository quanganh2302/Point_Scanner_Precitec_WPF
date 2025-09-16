using MaterialDesignThemes.Wpf;
using System.Windows;
using System.Windows.Media;

namespace PointScanner.Helpers
{
    public static class ThemeHelper
    {
        /// <summary>
        /// Applies custom theme using colors from application resources
        /// </summary>
        public static void ApplyCustomTheme()
        {
            var paletteHelper = new PaletteHelper();
            var theme = new Theme();

            // Get colors from application resources
            var app = Application.Current;

            // Primary color from your Colors.xaml
            if (app.Resources["Color.Brand.Primary"] is Color primaryColor)
            {
                theme.SetPrimaryColor(primaryColor);
            }

            // Optional: Secondary color from resources
            if (app.Resources["Color.Info"] is Color secondaryColor)
            {
                theme.SetSecondaryColor(secondaryColor);
            }
            else
            {
                theme.SetSecondaryColor(Colors.Lime);
            }

            // Set base theme
            theme.SetBaseTheme(BaseTheme.Dark);

            // Apply theme
            paletteHelper.SetTheme(theme);
        }

        /// <summary>
        /// Change primary color dynamically
        /// </summary>
        /// <param name="colorResourceKey">Key of color resource (e.g., "Color.Brand.Primary")</param>
        public static void ChangePrimaryColor(string colorResourceKey)
        {
            var app = Application.Current;
            if (app.Resources[colorResourceKey] is Color newColor)
            {
                var paletteHelper = new PaletteHelper();
                var theme = paletteHelper.GetTheme();
                theme.SetPrimaryColor(newColor);
                paletteHelper.SetTheme(theme);
            }
        }
    }
}