using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using static FullStretch.Native;

namespace FullStretch;

public record Ratio(string Name, double Value)
{
    public override string ToString() => Name;
}

public partial class MainWindow : Window
{
    const int HotkeyId = 1;
    const int AutoStartAfter = 3; // sekundy na pierwszym planie, żeby ominąć ekrany startowe
    const string Hint = "Skrót Ctrl + Alt + F włącza i wyłącza tryb prosto z gry.";
    static readonly Ratio[] Ratios = [new("4:3", 4 / 3.0), new("5:4", 5 / 4.0), new("16:10", 1.6), new("16:9", 16 / 9.0)];

    readonly Settings settings = Settings.Load();
    readonly ObservableCollection<GameWindow> windows = [];
    readonly HashSet<IntPtr> autoDone = [];
    readonly DispatcherTimer idle = new() { Interval = TimeSpan.FromSeconds(1) };
    readonly bool ready;
    GameSession? session;
    IntPtr lastForeground;
    int foregroundSeconds;
    bool showing; // program sam ustawia kontrolki, nie użytkownik

    List<MonitorInfo> monitors = [];

    bool SavedTab => Tabs.SelectedIndex == 1;

    /// <summary>Program, którego dotyczą ustawienia po prawej (nazwa procesu).</summary>
    string? Key => SavedTab ? (Saved.SelectedItem as SavedApp)?.Key : (Windows.SelectedItem as GameWindow)?.Process;

    /// <summary>Otwarte okno tego programu; null, gdy zapisany program akurat nie działa.</summary>
    GameWindow? Selected => SavedTab ? windows.FirstOrDefault(w => w.Process == Key) : Windows.SelectedItem as GameWindow;

    public MainWindow()
    {
        InitializeComponent();
        ShowLook();
        VersionText.Text = $"v{typeof(App).Assembly.GetName().Version?.ToString(3)}";
        RatioBox.ItemsSource = Ratios;
        Windows.ItemsSource = windows;
        LoadMonitors();
        ShowProfile(settings.Last);
        ready = true;
        RefreshSaved();
        Say(Hint);
        RefreshWindows();
        // Jedna otwarta gra: nie ma czego wybierać.
        if (windows.Count(w => w.IsGame) == 1) Windows.SelectedItem = windows.First(w => w.IsGame);
        UpdateOptions();
        idle.Tick += (_, _) => { RefreshWindows(); AutoStart(); };
        idle.Start();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var handle = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(handle).AddHook((IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled) =>
        {
            if (msg == 0x007E /* WM_DISPLAYCHANGE */) Dispatcher.BeginInvoke(() => { LoadMonitors(); if (session == null) UpdateOptions(); });
            if (msg == 0x0312 /* WM_HOTKEY */ && w == HotkeyId) { handled = true; Dispatcher.BeginInvoke(Hotkey); }
            return 0;
        });
        if (!RegisterHotKey(handle, HotkeyId, 0x1 | 0x2 | 0x4000 /* Alt+Ctrl, bez powtarzania */, 'F'))
            Say("Skrót Ctrl + Alt + F zajmuje inny program. Używaj przycisku.", error: true);
        UpdateOptions();
    }

    void Say(string text, bool error = false)
    {
        Status.Text = text;
        Status.SetResourceReference(TextBlock.ForegroundProperty, error ? "Error" : "Muted");
    }

    // ---- wygląd ----

    void ShowLook()
    {
        Appearance.Apply(Resources, settings.Color, settings.Light);
        showing = true;
        ThemeBox.SelectedIndex = settings.Light ? 1 : 0;
        ColorBox.ItemsSource = null; // kółka mają inne odcienie w jasnym i ciemnym trybie
        ColorBox.ItemsSource = Appearance.Colors;
        ColorBox.SelectedItem = Appearance.Colors.FirstOrDefault(c => c.Key == settings.Color) ?? Appearance.Colors[1];
        showing = false;
    }

    void Look_Click(object s, RoutedEventArgs e) =>
        LookPanel.Visibility = LookPanel.IsVisible ? Visibility.Collapsed : Visibility.Visible;

    void LookPanel_KeyDown(object s, KeyEventArgs e)
    {
        if (e.Key != System.Windows.Input.Key.Escape) return;
        LookPanel.Visibility = Visibility.Collapsed;
        LookButton.Focus();
    }

    void Look_Changed(object s, SelectionChangedEventArgs e)
    {
        if (showing || !ready || ColorBox.SelectedItem is not AccentColor color) return;
        bool themeChanged = settings.Light != (ThemeBox.SelectedIndex == 1);
        settings.Color = color.Key;
        settings.Light = ThemeBox.SelectedIndex == 1;
        settings.Save();
        if (themeChanged) ShowLook(); else Appearance.Apply(Resources, settings.Color, settings.Light);
    }

    // ---- lista okien ----

    void RefreshWindows()
    {
        var open = new HashSet<IntPtr>();
        EnumWindows((h, _) => { if (GameWindow.IsListable(h)) open.Add(h); return true; }, 0);
        for (int i = windows.Count - 1; i >= 0; i--)
            if (!open.Remove(windows[i].Handle)) windows.RemoveAt(i);
            else windows[i].Title = Native.Title(windows[i].Handle);
        foreach (var h in open)
            if (GameWindow.From(h) is { } w)
            {
                int at = 0;
                while (at < windows.Count && Order(windows[at]) <= Order(w)) at++;
                windows.Insert(at, w);
            }
        foreach (var w in windows)
            w.Subtitle = settings.Games.ContainsKey(w.Process) ? $"{w.Process}, zapisane" : w.Process;
        autoDone.RemoveWhere(h => !IsWindow(h));
        ShowEmpty();
        // Zapisana gra mogła się właśnie włączyć albo wyłączyć.
        if (ready && SavedTab) UpdateButtons();
    }

    // Najpierw rozpoznane gry, potem programy już wcześniej używane, potem reszta.
    int Order(GameWindow w) => w.IsGame ? 0 : settings.Games.ContainsKey(w.Process) ? 1 : 2;

    void RefreshSaved()
    {
        string? key = (Saved.SelectedItem as SavedApp)?.Key;
        var list = settings.Games.Select(g => new SavedApp(g.Key, g.Value)).OrderBy(a => a.Title, StringComparer.CurrentCultureIgnoreCase).ToList();
        showing = true;
        Saved.ItemsSource = list;
        Saved.SelectedItem = list.FirstOrDefault(a => a.Key == key);
        showing = false;
        ShowEmpty();
    }

    void ShowEmpty()
    {
        EmptyText.Text = SavedTab
            ? "Nic tu jeszcze nie ma. Wybierz okno z listy „Otwarte”, ustaw obraz i kliknij „Zapisz”."
            : "Brak otwartych okien. Uruchom grę, a pojawi się tutaj sama.";
        EmptyText.Visibility = (SavedTab ? settings.Games.Count : windows.Count) == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    // ---- monitory ----

    void LoadMonitors()
    {
        var pinned = (MonitorMap.SelectedItem as MonitorInfo)?.Id;
        monitors = Monitors.All(MonitorMap.Width, MonitorMap.Height);
        showing = true;
        MonitorMap.ItemsSource = monitors;
        MonitorMap.SelectedItem = monitors.FirstOrDefault(m => m.Id == pinned);
        showing = false;
    }

    /// <summary>Monitor, na którym obraz zostanie pokazany: przypięty albo ten z oknem gry.</summary>
    MonitorInfo? TargetMonitor()
    {
        if (FollowCheck.IsChecked != true && MonitorMap.SelectedItem is MonitorInfo pinned) return pinned;
        string device = MonitorOf(Selected?.Handle ?? new WindowInteropHelper(this).Handle);
        return monitors.FirstOrDefault(m => m.Device == device) ?? monitors.FirstOrDefault(m => m.Primary);
    }

    void Monitor_Changed(object s, SelectionChangedEventArgs e)
    {
        if (showing || !ready || MonitorMap.SelectedItem == null) return;
        if (FollowCheck.IsChecked == true) FollowCheck.IsChecked = false; // wywoła UpdateOptions
        else UpdateOptions();
    }

    // ---- ustawienia ----

    void ShowProfile(Profile p)
    {
        showing = true;
        RatioBox.SelectedItem = Ratios.FirstOrDefault(r => r.Name == p.Ratio) ?? Ratios[0];
        BarsRadio.IsChecked = p.Bars;
        StretchRadio.IsChecked = !p.Bars;
        CursorCheck.IsChecked = p.LockCursor;
        AutoCheck.IsChecked = p.Auto;
        var monitor = monitors.FirstOrDefault(m => m.Id == p.Monitor);
        FollowCheck.IsChecked = monitor == null;
        if (monitor != null) MonitorMap.SelectedItem = monitor;
        showing = false;
        UpdateOptions(p);
        if (p.Monitor != null && monitor == null) Say("Zapisany monitor jest odłączony. Obraz pojawi się tam, gdzie jest gra.", error: true);
    }

    Profile ReadProfile()
    {
        var r = ResolutionBox.SelectedItem as Resolution;
        return new(((Ratio)RatioBox.SelectedItem).Name, r?.Width ?? 0, r?.Height ?? 0,
            BarsRadio.IsChecked == true, CursorCheck.IsChecked == true, AutoCheck.IsChecked == true,
            FollowCheck.IsChecked == true ? null : (MonitorMap.SelectedItem as MonitorInfo)?.Id);
    }

    void SaveProfile()
    {
        if (Key is not { } key) return;
        var old = settings.Games.GetValueOrDefault(key);
        var open = Selected;
        settings.Games[key] = ReadProfile() with { Name = open?.AppName ?? old?.Name, Path = open?.Path ?? old?.Path };
        // Autostart ma zadziałać od następnego uruchomienia gry, a nie zaraz po zapisaniu.
        foreach (var w in windows.Where(w => w.Process == key)) autoDone.Add(w.Handle);
        SaveLast();
        RefreshSaved();
        RefreshWindows();
        UpdateButtons();
    }

    void SaveLast()
    {
        settings.Last = ReadProfile() with { Auto = false, Monitor = null };
        settings.Save();
    }

    void UpdateOptions(Profile? wanted = null)
    {
        if (!ready || showing || RatioBox.SelectedItem is not Ratio ratio) return;
        bool bars = BarsRadio.IsChecked == true;
        var monitor = TargetMonitor();
        if (monitor == null) return;

        showing = true;
        MonitorMap.SelectedItem = monitor;
        var list = Display.Resolutions(monitor.Device, ratio.Value);
        var previous = ResolutionBox.SelectedItem as Resolution;
        int width = wanted?.Width ?? previous?.Width ?? settings.Last.Width, height = wanted?.Height ?? previous?.Height ?? settings.Last.Height;
        ResolutionBox.ItemsSource = list;
        ResolutionBox.SelectedItem = list.FirstOrDefault(r => r.Width == width && r.Height == height) ?? list.FirstOrDefault();
        showing = false;

        MonitorText.Text = monitor.Description;
        ResolutionBox.Visibility = bars ? Visibility.Collapsed : Visibility.Visible;
        BarsText.Visibility = bars ? Visibility.Visible : Visibility.Collapsed;
        var fit = GameSession.Fit(monitor.Bounds, ratio.Value);
        BarsText.Text = $"{fit.Width} × {fit.Height}";
        if (!bars && list.Count == 0) Say($"Ten monitor nie ma rozdzielczości {ratio}. Wybierz inny monitor albo czarne pasy.", error: true);
        else Say(Hint);
        UpdateButtons();
    }

    void UpdateButtons()
    {
        bool possible = BarsRadio.IsChecked == true || ResolutionBox.SelectedItem != null;
        StartButton.IsEnabled = Selected != null && possible;
        StartButton.Content = Key == null ? "Wybierz program z listy" : Selected == null ? "Program nie jest włączony" : "Uruchom";
        AutoCheck.IsEnabled = Key != null;
        var saved = Key is { } key ? settings.Games.GetValueOrDefault(key) : null;
        bool same = saved != null && saved.Options == ReadProfile();
        SaveButton.IsEnabled = Key != null && possible && !same;
        SaveButton.Content = same ? "Zapisane" : saved != null ? "Zapisz zmiany" : "Zapisz";
    }

    void List_SelectionChanged(object s, SelectionChangedEventArgs e)
    {
        if (!ready || showing || (s == Saved) != SavedTab) return;
        LoadSelected();
    }

    void Tabs_SelectionChanged(object s, SelectionChangedEventArgs e)
    {
        if (!ready) return;
        Windows.Visibility = SavedTab ? Visibility.Collapsed : Visibility.Visible;
        Saved.Visibility = SavedTab ? Visibility.Visible : Visibility.Collapsed;
        ShowEmpty();
        LoadSelected();
    }

    void LoadSelected()
    {
        AdminButton.Visibility = Visibility.Collapsed;
        MainButtons.Visibility = Visibility.Visible;
        if (Key is { } key && settings.Games.TryGetValue(key, out var p)) ShowProfile(p);
        else ShowProfile(ReadProfile() with { Auto = false });
    }

    void Option_Changed(object s, RoutedEventArgs e) => UpdateOptions();
    void Detail_Changed(object s, RoutedEventArgs e) { if (ready && !showing) UpdateButtons(); }

    void Save_Click(object s, RoutedEventArgs e)
    {
        SaveProfile();
        Say("Zapisane. Te ustawienia wczytają się same, gdy wybierzesz ten program.");
    }

    void Delete_Click(object s, RoutedEventArgs e)
    {
        if ((s as FrameworkElement)?.DataContext is not SavedApp app) return;
        settings.Games.Remove(app.Key);
        settings.Save();
        RefreshSaved();
        RefreshWindows();
        LoadSelected();
        Say($"Usunięto ustawienia: {app.Title}.");
    }

    void Rescue_Click(object s, RoutedEventArgs e)
    {
        session?.Stop();
        Display.RestoreAll();
        Say("Monitory wróciły do ustawień z Windows.");
    }

    // ---- włączanie i wyłączanie ----

    void Start_Click(object s, RoutedEventArgs e) { if (session == null && Selected is { } w) StartSession(w); }
    void Stop_Click(object s, RoutedEventArgs e) => session?.Stop();

    void Hotkey()
    {
        if (session != null) { session.Stop(); return; }
        RefreshWindows();
        if (windows.FirstOrDefault(w => w.Handle == GetForegroundWindow()) is { } active) Pick(active);
        if (Selected is { } target) StartSession(target);
    }

    void AutoStart()
    {
        var fg = GetForegroundWindow();
        foregroundSeconds = fg == lastForeground ? foregroundSeconds + 1 : 0;
        lastForeground = fg;
        if (session != null || foregroundSeconds < AutoStartAfter || autoDone.Contains(fg)) return;
        if (windows.FirstOrDefault(w => w.Handle == fg) is not { } game) return;
        if (!settings.Games.TryGetValue(game.Process, out var p) || !p.Auto) return;
        if (!GetWindowRect(fg, out var r) || r.Width < 640 || r.Height < 480) return;
        Pick(game);
        ShowProfile(p); // zapisane ustawienia, nie przypadkowe zmiany w oknie
        StartSession(game);
    }

    void Pick(GameWindow w)
    {
        Tabs.SelectedIndex = 0;
        Windows.SelectedItem = w;
    }

    void StartSession(GameWindow w)
    {
        if (!IsWindow(w.Handle)) { RefreshWindows(); return; }
        if (!StartButton.IsEnabled || TargetMonitor() is not { } monitor) return;
        var profile = ReadProfile();
        var ratio = (Ratio)RatioBox.SelectedItem;
        var resolution = profile.Bars ? null : ResolutionBox.SelectedItem as Resolution;
        // Pierwsze uruchomienie zapamiętuje ustawienia; zapisanych nie nadpisujemy bez kliknięcia „Zapisz”.
        if (settings.Games.ContainsKey(w.Process)) SaveLast(); else SaveProfile();
        autoDone.Add(w.Handle);

        var started = new GameSession(w.Handle, monitor.Device, ratio.Value, resolution, profile.LockCursor);
        started.Ended += OnEnded;
        started.Warning += t => { ActiveWarning.Text = t; ActiveWarning.Visibility = Visibility.Visible; };
        session = started;
        ActiveIcon.Content = w;
        ActiveTitle.Text = w.Title;
        ActiveInfo.Text = resolution != null
            ? $"Rozciągnięty obraz {ratio}, {resolution.Width} × {resolution.Height} przy {resolution.Hz} Hz"
            : $"Obraz {ratio} z czarnymi pasami";
        ActiveInfo.Text += $"\nMonitor: {monitor.Name}";
        if (profile.LockCursor) ActiveInfo.Text += "\nKlawisz Windows uwalnia kursor, kliknięcie w grę blokuje go znowu.";
        ActiveWarning.Visibility = Visibility.Collapsed;
        ShowActive(true);
        try { started.Start(); }
        catch (NeedsAdminException)
        {
            started.Stop();
            Say("Ta gra działa jako administrator, więc FullStretch też musi.", error: true);
            AdminButton.Visibility = Visibility.Visible;
            MainButtons.Visibility = Visibility.Collapsed;
        }
        catch (InvalidOperationException ex)
        {
            started.Stop();
            Say(ex.Message, error: true);
        }
    }

    void ShowActive(bool on)
    {
        ActivePanel.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        Options.Visibility = on ? Visibility.Collapsed : Visibility.Visible;
    }

    void OnEnded(string message)
    {
        session = null;
        ShowActive(false);
        RefreshWindows();
        Say(message);
    }

    void Admin_Click(object s, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = true, Verb = "runas" });
            Close();
        }
        catch (Win32Exception) { Say("Anulowano uruchamianie jako administrator.", error: true); }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        idle.Stop();
        session?.Stop(closing: true);
        SaveLast();
        base.OnClosing(e);
    }
}
