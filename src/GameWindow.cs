using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static FullStretch.Native;

namespace FullStretch;

/// <summary>Pozycja na liście: otwarte okno z ikoną programu.</summary>
public class GameWindow : INotifyPropertyChanged
{
    static readonly string[] GameFolders =
    [
        @"\steamapps\common\", @"\epic games\", @"\riot games\", @"\xboxgames\", @"\gog games\", @"\gog galaxy\games\",
        @"\ubisoft game launcher\games\", @"\ea games\", @"\origin games\", @"\rockstar games\", @"\roblox\", @"\battlestate games\",
    ];
    static readonly string[] NotGames = ["launcher", "riotclient", "riot client", "wallpaper", "crash", "installer", "robloxstudio"];
    static readonly Dictionary<string, ImageSource?> Icons = [];

    string title, subtitle;

    public IntPtr Handle { get; }
    public string Process { get; }
    public string Path { get; }
    public bool IsGame { get; }
    public ImageSource? Icon { get; }
    public string Initial => Process[..1].ToUpperInvariant();
    public Visibility GameBadge => IsGame ? Visibility.Visible : Visibility.Collapsed;
    public string Title
    {
        get => title;
        set { if (title != value) { title = value; PropertyChanged?.Invoke(this, new(nameof(Title))); } }
    }
    public string Subtitle
    {
        get => subtitle;
        set { if (subtitle != value) { subtitle = value; PropertyChanged?.Invoke(this, new(nameof(Subtitle))); } }
    }

    /// <summary>Nazwa na listę zapisanych: tytuł gry albo nazwa programu (tytuł przeglądarki to tylko otwarta karta).</summary>
    public string AppName
    {
        get
        {
            if (IsGame) return Title;
            try { if (FileVersionInfo.GetVersionInfo(Path).FileDescription?.Trim() is { Length: > 0 } d) return d; }
            catch (Exception e) when (e is System.IO.IOException or ArgumentException) { }
            return Process;
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    GameWindow(IntPtr h, string title)
    {
        Handle = h;
        this.title = title;
        string path = Path = ExePath(h);
        Process = path == "" ? "nieznany program" : System.IO.Path.GetFileNameWithoutExtension(path);
        IsGame = GameFolders.Any(f => path.Contains(f, StringComparison.OrdinalIgnoreCase))
            && !NotGames.Any(n => path.Contains(n, StringComparison.OrdinalIgnoreCase) && Process.Contains(n, StringComparison.OrdinalIgnoreCase));
        Icon = IconFor(h, path);
        subtitle = Process;
    }

    /// <summary>Zwraca null dla okien, których nie ma sensu pokazywać (systemowe, ukryte, własne).</summary>
    public static GameWindow? From(IntPtr h) => IsListable(h) ? new GameWindow(h, Native.Title(h)) : null;

    public static bool IsListable(IntPtr h)
    {
        if (h == 0 || !IsWindowVisible(h) || GetWindow(h, 4 /* owner */) != 0 || IsCloaked(h)) return false;
        if (((long)GetWindowLongPtr(h, GWL_EXSTYLE) & WS_EX_TOOLWINDOW) != 0) return false;
        GetWindowThreadProcessId(h, out uint pid);
        return pid != Environment.ProcessId && Native.Title(h) is not ("" or "Program Manager");
    }

    public static ImageSource? IconFor(IntPtr window, string path)
    {
        if (path != "" && Icons.TryGetValue(path, out var known) && known != null) return known;
        var icon = LoadIcon(window, path);
        if (path != "") Icons[path] = icon;
        return icon;
    }

    static ImageSource? LoadIcon(IntPtr window, string path)
    {
        if (path != "" && SHDefExtractIconW(path, 0, 0, out var icon, 0, 64) == 0 && icon != 0)
        {
            try { return ToImage(icon); }
            finally { DestroyIcon(icon); }
        }
        // Program bez ikony w pliku exe: pytamy samo okno. Tych uchwytów nie wolno zwalniać.
        SendMessageTimeout(window, 0x7F /* WM_GETICON */, 1, 0, 2 /* abort if hung */, 100, out var own);
        if (own == 0) own = GetClassLongPtr(window, -14);
        return own == 0 ? null : ToImage(own);
    }

    static BitmapSource? ToImage(IntPtr icon)
    {
        try
        {
            var image = Imaging.CreateBitmapSourceFromHIcon(icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            image.Freeze();
            return image;
        }
        catch (Exception e) when (e is System.Runtime.InteropServices.COMException or ArgumentException) { return null; }
    }
}

/// <summary>Pozycja na liście zapisanych programów.</summary>
public record SavedApp(string Key, Profile Profile)
{
    public string Title => string.IsNullOrWhiteSpace(Profile.Name) ? Key : Profile.Name;
    public string Initial => Key[..1].ToUpperInvariant();
    public string Subtitle => Profile.Summary + (Profile.Auto ? ", włącza się sam" : "");
    public string DeleteName => $"Usuń ustawienia: {Title}";
    public ImageSource? Icon => GameWindow.IconFor(0, Profile.Path ?? "");
}
