using System.Runtime.InteropServices;
using System.Windows.Threading;
using static FullStretch.Native;

namespace FullStretch;

public class NeedsAdminException : Exception;

/// <summary>
/// Trzyma jedno okno gry „przypięte" jako pełny ekran i pilnuje, żeby tak zostało.
/// resolution != null: monitor zmienia rozdzielczość, obraz jest rozciągnięty.
/// resolution == null: rozdzielczość zostaje, okno ma proporcje ratio na czarnym tle.
/// </summary>
public class GameSession
{
    const long FrameStyles = WS_CAPTION | WS_THICKFRAME;
    const long FrameExStyles = WS_EX_DLGMODALFRAME | WS_EX_WINDOWEDGE | WS_EX_CLIENTEDGE | WS_EX_STATICEDGE;
    const int MaxFixesInRow = 40; // ok. 8 s walki z oknem, które samo się przestawia

    readonly IntPtr game;
    readonly string device;
    readonly double ratio;
    readonly Resolution? resolution;
    readonly bool lockCursor;
    readonly long oldStyle, oldExStyle;
    readonly bool wasMaximized;
    WINDOWPLACEMENT oldPlacement;
    RECT oldRect;
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(200) };
    readonly Backdrop? backdrop;
    readonly WindowLayout layout;
    // Częściej niż główny zegar, żeby nie przegapić krótkiego wciśnięcia klawisza.
    readonly DispatcherTimer keys = new() { Interval = TimeSpan.FromMilliseconds(30) };
    bool released; // kursor puszczony klawiszem Windows, do kliknięcia w grę
    bool modeSet, busy, clipped, ended;
    int fixesInRow;

    public event Action<string>? Ended;
    public event Action<string>? Warning;

    public GameSession(IntPtr game, string device, double ratio, Resolution? resolution, bool lockCursor)
    {
        this.game = game;
        this.ratio = ratio;
        this.resolution = resolution;
        this.lockCursor = lockCursor;
        this.device = device;
        oldStyle = GetWindowLongPtr(game, GWL_STYLE);
        oldExStyle = GetWindowLongPtr(game, GWL_EXSTYLE);
        oldPlacement.Length = Marshal.SizeOf<WINDOWPLACEMENT>();
        GetWindowPlacement(game, ref oldPlacement);
        layout = new WindowLayout(game);
        wasMaximized = IsZoomed(game);
        if (resolution == null) backdrop = new Backdrop();
        timer.Tick += (_, _) => Tick();
        keys.Tick += (_, _) => WatchKeys();
    }

    public void Start()
    {
        // Najpierw sprawdzamy dostęp do okna, żeby nie mrugać ekranem na darmo.
        SetLastError0();
        if (SetWindowLongPtr(game, GWL_STYLE, (IntPtr)oldStyle) == 0 && Marshal.GetLastPInvokeError() == ERROR_ACCESS_DENIED)
            throw new NeedsAdminException();

        if (IsIconic(game)) ShowWindow(game, SW_RESTORE);
        if (IsZoomed(game)) ShowWindow(game, SW_SHOWNORMAL);
        GetWindowRect(game, out oldRect);

        if (!EnterMode())
            throw new InvalidOperationException($"Sterownik odrzucił rozdzielczość {resolution}. Wybierz inną.");
        SetForegroundWindow(game);
        Tick();
        timer.Start();
        if (lockCursor)
        {
            WindowsKeyPressed(); // kasuje wciśnięcia sprzed startu
            keys.Start();
        }
    }

    static void SetLastError0() => Marshal.SetLastSystemError(0);

    bool EnterMode()
    {
        if (modeSet || resolution == null) return true;
        busy = true;
        layout.BeforeChange();
        try { return modeSet = Display.Set(device, resolution); }
        finally { busy = false; }
    }

    void LeaveMode(bool closing = false)
    {
        if (!modeSet) return;
        modeSet = false;
        busy = true;
        layout.BeforeRestore();
        try { Display.Restore(device); }
        finally { busy = false; }
        layout.AfterRestore(closing);
    }

    RECT Target()
    {
        var b = Display.Bounds(device);
        return resolution != null ? b : Fit(b, ratio);
    }

    /// <summary>Największy prostokąt o danych proporcjach na środku monitora.</summary>
    public static RECT Fit(RECT b, double ratio)
    {
        int w = Math.Min(b.Width, (int)Math.Round(b.Height * ratio));
        int h = Math.Min(b.Height, (int)Math.Round(w / ratio));
        return new RECT(b.Left + (b.Width - w) / 2, b.Top + (b.Height - h) / 2, w, h);
    }

    void Tick()
    {
        if (busy || ended) return;
        if (!IsWindow(game)) { End("Gra została zamknięta. Pulpit wrócił do normy."); return; }

        // Zminimalizowana gra: oddajemy normalny pulpit do czasu powrotu.
        if (IsIconic(game))
        {
            Unclip();
            backdrop?.Hide();
            LeaveMode();
            return;
        }
        if (!modeSet && !EnterMode()) { End("Nie udało się wrócić do rozdzielczości gry."); return; }

        if (modeSet) layout.Watch();
        var target = Target();
        KeepFrame(target);
        if (backdrop != null) KeepBackdrop();

        KeepCursor(target);
    }

    void KeepCursor(RECT target)
    {
        if (lockCursor && !released && GetForegroundWindow() == game) { ClipCursor(ref target); clipped = true; }
        else Unclip();
    }

    // Najniższy bit: klawisz wciśnięto od poprzedniego sprawdzenia.
    static bool WindowsKeyPressed() => (GetAsyncKeyState(0x5B) | GetAsyncKeyState(0x5C)) != 0;

    void WatchKeys()
    {
        if (busy || ended) return;
        if (WindowsKeyPressed()) { released = true; Unclip(); return; }
        if (!released || GetForegroundWindow() != game) return;
        bool click = GetAsyncKeyState(0x01) < 0 || GetAsyncKeyState(0x02) < 0;
        var target = Target();
        if (click && GetCursorPos(out var p) && p.X >= target.Left && p.X < target.Right && p.Y >= target.Top && p.Y < target.Bottom)
        {
            released = false;
            KeepCursor(target);
        }
    }

    void KeepFrame(RECT target)
    {
        long style = GetWindowLongPtr(game, GWL_STYLE), ex = GetWindowLongPtr(game, GWL_EXSTYLE);
        bool framed = (style & FrameStyles) != 0;
        GetWindowRect(game, out var now);
        if (!framed && now.Same(target)) { fixesInRow = 0; return; }

        if (fixesInRow > MaxFixesInRow) return;
        if (++fixesInRow > MaxFixesInRow)
        {
            Warning?.Invoke("Gra sama zmienia rozmiar okna i nie daje się przypiąć. Ustaw w niej tryb okienkowy.");
            return;
        }
        if (framed)
        {
            SetWindowLongPtr(game, GWL_STYLE, (IntPtr)(style & ~FrameStyles));
            SetWindowLongPtr(game, GWL_EXSTYLE, (IntPtr)(ex & ~FrameExStyles));
        }
        SetWindowPos(game, 0, target.Left, target.Top, target.Width, target.Height,
            SWP_NOZORDER | SWP_NOOWNERZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED | SWP_ASYNCWINDOWPOS);
    }

    // Okno z pasami nie zakrywa całego monitora, więc Windows nie schowa sam paska zadań:
    // gra i tło muszą być „zawsze na wierzchu", dopóki użytkownik nie przejdzie do innego okna na tym monitorze.
    void KeepBackdrop()
    {
        const uint keep = SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_NOOWNERZORDER | SWP_ASYNCWINDOWPOS;
        var fg = GetForegroundWindow();
        bool onTop = fg == game || fg == 0 || MonitorOf(fg) != device;
        bool isTop = (GetWindowLongPtr(game, GWL_EXSTYLE) & WS_EX_TOPMOST) != 0;
        if (onTop && !isTop) SetWindowPos(game, HWND_TOPMOST, 0, 0, 0, 0, keep);
        if (!onTop && isTop)
        {
            SetWindowPos(game, HWND_NOTOPMOST, 0, 0, 0, 0, keep);
            if ((GetWindowLongPtr(fg, GWL_EXSTYLE) & WS_EX_TOPMOST) == 0) SetWindowPos(game, fg, 0, 0, 0, 0, keep);
        }
        backdrop!.PlaceBehind(game, Display.Bounds(device));
    }

    void Unclip()
    {
        if (clipped) ClipCursor(IntPtr.Zero);
        clipped = false;
    }

    public void Stop(bool closing = false) => End("Wyłączone. Okno i pulpit wróciły do normy.", closing);

    void End(string message, bool closing = false)
    {
        if (ended) return;
        ended = true;
        timer.Stop();
        keys.Stop();
        Unclip();
        backdrop?.Close();
        LeaveMode(closing);
        if (IsWindow(game))
        {
            SetWindowLongPtr(game, GWL_STYLE, (IntPtr)oldStyle);
            SetWindowLongPtr(game, GWL_EXSTYLE, (IntPtr)oldExStyle);
            if ((oldExStyle & WS_EX_TOPMOST) == 0)
                SetWindowPos(game, HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            if (IsIconic(game))
            {
                oldPlacement.ShowCmd = SW_SHOWMINIMIZED;
                SetWindowPlacement(game, ref oldPlacement);
            }
            else if (oldRect.Width > 0)
            {
                // SetWindowPlacement liczy względem paska zadań i przesuwa okno, dlatego wprost podajemy położenie.
                SetWindowPos(game, 0, oldRect.Left, oldRect.Top, oldRect.Width, oldRect.Height, SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
                if (wasMaximized) ShowWindow(game, SW_MAXIMIZE);
            }
        }
        Ended?.Invoke(message);
    }
}
