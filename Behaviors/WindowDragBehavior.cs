using System;
using System.Windows;
using System.Windows.Input;

namespace PointScanner.Behaviors
{
    public static class WindowDragBehavior
    {
        public static readonly DependencyProperty EnableDragProperty =
            DependencyProperty.RegisterAttached(
                "EnableDrag",
                typeof(bool),
                typeof(WindowDragBehavior),
                new PropertyMetadata(false, OnEnableDragChanged));

        public static void SetEnableDrag(DependencyObject element, bool value) =>
            element.SetValue(EnableDragProperty, value);
        public static bool GetEnableDrag(DependencyObject element) =>
            (bool)element.GetValue(EnableDragProperty);

        private static void OnEnableDragChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var fe = d as FrameworkElement;
            if (fe == null) return;

            if ((bool)e.NewValue)
            {
                fe.MouseLeftButtonDown += OnMouseLeftButtonDown;
            }
            else
            {
                fe.MouseLeftButtonDown -= OnMouseLeftButtonDown;
            }
        }

        private static void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var fe = sender as FrameworkElement;
            var window = Window.GetWindow(fe);
            if (window == null) return;

            // Double-click: Maximize/Restore
            if (e.ClickCount == 2)
            {
                if (window.WindowState == WindowState.Maximized)
                    SystemCommands.RestoreWindow(window);
                else
                    SystemCommands.MaximizeWindow(window);
                return;
            }

            try
            {
                window.DragMove();
            }
            catch (InvalidOperationException) { /* ignore if mouse released */ }
        }
    }
}
