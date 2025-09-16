using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace PointScanner.Behaviors
{
    public static class Hover
    {
        public static readonly DependencyProperty ForegroundProperty =
            DependencyProperty.RegisterAttached(
                "Foreground", typeof(System.Windows.Media.Brush),
                typeof(Hover), new PropertyMetadata(null));

        public static void SetForeground(DependencyObject d, System.Windows.Media.Brush? value) =>
            d.SetValue(ForegroundProperty, value);
        public static System.Windows.Media.Brush? GetForeground(DependencyObject d) =>
            (System.Windows.Media.Brush?)d.GetValue(ForegroundProperty);
    }
}
