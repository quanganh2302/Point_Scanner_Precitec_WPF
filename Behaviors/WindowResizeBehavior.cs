using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace PointScanner.Behaviors
{
    public static class WindowResizeBehavior
    {
        public static readonly DependencyProperty EnableResizeProperty =
            DependencyProperty.RegisterAttached(
                "EnableResize", typeof(bool), typeof(WindowResizeBehavior),
                new PropertyMetadata(false, OnEnableResizeChanged));

        public static void SetEnableResize(DependencyObject d, bool v) => d.SetValue(EnableResizeProperty, v);
        public static bool GetEnableResize(DependencyObject d) => (bool)d.GetValue(EnableResizeProperty);

        public static readonly DependencyProperty EdgeThicknessProperty =
            DependencyProperty.RegisterAttached(
                "EdgeThickness", typeof(double), typeof(WindowResizeBehavior),
                new PropertyMetadata(1.0));

        public static void SetEdgeThickness(DependencyObject d, double v) => d.SetValue(EdgeThicknessProperty, v);
        public static double GetEdgeThickness(DependencyObject d) => (double)d.GetValue(EdgeThicknessProperty);

        private static void OnEnableResizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is FrameworkElement fe)
            {
                if ((bool)e.NewValue)
                {
                    fe.PreviewMouseMove += OnPreviewMouseMove;
                    fe.PreviewMouseLeftButtonDown += OnPreviewMouseLeftButtonDown;
                    fe.MouseLeave += OnMouseLeave;
                }
                else
                {
                    fe.PreviewMouseMove -= OnPreviewMouseMove;
                    fe.PreviewMouseLeftButtonDown -= OnPreviewMouseLeftButtonDown;
                    fe.MouseLeave -= OnMouseLeave;
                }
            }
        }

        private static void OnMouseLeave(object sender, MouseEventArgs e) => Mouse.OverrideCursor = null;

        private static void OnPreviewMouseMove(object sender, MouseEventArgs e)
        {
            var fe = (FrameworkElement)sender;
            var w = Window.GetWindow(fe);
            if (w == null || w.WindowState == WindowState.Maximized) { Mouse.OverrideCursor = null; return; }

            var dir = HitTest(w, e.GetPosition(w), GetEdgeThickness(fe));
            Mouse.OverrideCursor = dir switch
            {
                ResizeDir.Left or ResizeDir.Right => Cursors.SizeWE,
                ResizeDir.Top or ResizeDir.Bottom => Cursors.SizeNS,
                ResizeDir.TopLeft or ResizeDir.BottomRight => Cursors.SizeNWSE,
                ResizeDir.TopRight or ResizeDir.BottomLeft => Cursors.SizeNESW,
                _ => null
            };
        }

        private static void OnPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var fe = (FrameworkElement)sender;
            var w = Window.GetWindow(fe);
            if (w == null || w.WindowState == WindowState.Maximized) return;

            var dir = HitTest(w, e.GetPosition(w), GetEdgeThickness(fe));
            if (dir == ResizeDir.None) return;

            var hwnd = new WindowInteropHelper(w).Handle;
            if (hwnd == IntPtr.Zero) return;

            ReleaseCapture();
            SendMessage(hwnd, WM_SYSCOMMAND, (IntPtr)(SC_SIZE + MapToWmsz(dir)), IntPtr.Zero);
            e.Handled = true;
        }

        private static ResizeDir HitTest(Window w, Point p, double edge)
        {
            double W = w.ActualWidth, H = w.ActualHeight;
            bool left = p.X <= edge, right = p.X >= W - edge;
            bool top = p.Y <= edge, bottom = p.Y >= H - edge;

            if (left && top) return ResizeDir.TopLeft;
            if (right && top) return ResizeDir.TopRight;
            if (left && bottom) return ResizeDir.BottomLeft;
            if (right && bottom) return ResizeDir.BottomRight;
            if (left) return ResizeDir.Left;
            if (right) return ResizeDir.Right;
            if (top) return ResizeDir.Top;
            if (bottom) return ResizeDir.Bottom;
            return ResizeDir.None;
        }

        private enum ResizeDir { None, Left, Right, Top, Bottom, TopLeft, TopRight, BottomLeft, BottomRight }

        private static int MapToWmsz(ResizeDir d) => d switch
        {
            ResizeDir.Left => 1,            // WMSZ_LEFT
            ResizeDir.Right => 2,           // WMSZ_RIGHT
            ResizeDir.Top => 3,             // WMSZ_TOP
            ResizeDir.TopLeft => 4,         // WMSZ_TOPLEFT
            ResizeDir.TopRight => 5,        // WMSZ_TOPRIGHT
            ResizeDir.Bottom => 6,          // WMSZ_BOTTOM
            ResizeDir.BottomLeft => 7,      // WMSZ_BOTTOMLEFT
            ResizeDir.BottomRight => 8,     // WMSZ_BOTTOMRIGHT
            _ => 0
        };

        private const int WM_SYSCOMMAND = 0x0112;
        private const int SC_SIZE = 0xF000;

        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
    }
}
