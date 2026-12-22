using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using static FullStretch.Native;

namespace FullStretch;

/// <summary>Czarne tło pod oknem gry w trybie z pasami.</summary>
public class Backdrop : Window
{
    readonly IntPtr handle;

    public Backdrop()
    {
        ThemeMode = ThemeMode.None;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        Background = Brushes.Black;
        ShowInTaskbar = false;
        ShowActivated = false;
        Title = "FullStretch (tło)";
        handle = new WindowInteropHelper(this).EnsureHandle();
        SetWindowLongPtr(handle, GWL_EXSTYLE, GetWindowLongPtr(handle, GWL_EXSTYLE) | (IntPtr)(WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE));
    }

    public void PlaceBehind(IntPtr game, RECT b)
    {
        if (!IsVisible) Show();
        SetWindowPos(handle, game, b.Left, b.Top, b.Width, b.Height, SWP_NOACTIVATE | SWP_NOOWNERZORDER);
    }
}
