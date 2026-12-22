using System.Windows.Threading;
using static FullStretch.Native;

namespace FullStretch;

/// <summary>
/// Zmiana rozdzielczości potrafi poprzestawiać okna na innych monitorach.
/// Po powrocie odkładamy je na miejsce, ale tylko te, których użytkownik sam w międzyczasie nie ruszył.
/// </summary>
public class WindowLayout(IntPtr game)
{
    static readonly TimeSpan Settle = TimeSpan.FromSeconds(1.5);
    Dictionary<IntPtr, RECT> before = [], during = [];
    readonly List<IntPtr> untouched = [];
    DateTime changedAt;

    Dictionary<IntPtr, RECT> Capture()
    {
        var map = new Dictionary<IntPtr, RECT>();
        EnumWindows((h, _) =>
        {
            if (h != game && IsWindowVisible(h) && !IsIconic(h) && !IsZoomed(h) && !IsCloaked(h)
                && (GetWindowLongPtr(h, GWL_EXSTYLE) & (IntPtr)WS_EX_TOOLWINDOW) == 0
                && Title(h) is not ("" or "Program Manager") && GetWindowRect(h, out var r)) map[h] = r;
            return true;
        }, 0);
        return map;
    }

    public void BeforeChange() { before = Capture(); during = []; changedAt = DateTime.UtcNow; }

    /// <summary>Zapamiętuje układ, gdy Windows skończy przestawiać okna po zmianie rozdzielczości.</summary>
    public void Watch()
    {
        if (during.Count == 0 && DateTime.UtcNow - changedAt > Settle) during = Capture();
    }

    public void BeforeRestore()
    {
        var now = Capture();
        untouched.Clear();
        foreach (var (h, r) in now)
            if (before.ContainsKey(h) && (!during.TryGetValue(h, out var d) || d.Same(r))) untouched.Add(h);
    }

    public void AfterRestore(bool closing)
    {
        if (closing) { Thread.Sleep(600); PutBack(); return; }
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) };
        t.Tick += (_, _) => { t.Stop(); PutBack(); };
        t.Start();
    }

    void PutBack()
    {
        foreach (var h in untouched)
        {
            if (!IsWindow(h) || IsIconic(h) || IsZoomed(h) || !GetWindowRect(h, out var r)) continue;
            var b = before[h];
            if (!r.Same(b)) SetWindowPos(h, 0, b.Left, b.Top, b.Width, b.Height, SWP_NOZORDER | SWP_NOACTIVATE | SWP_NOOWNERZORDER | SWP_ASYNCWINDOWPOS);
        }
        untouched.Clear();
    }
}
