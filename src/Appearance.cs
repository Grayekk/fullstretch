using System.Windows;
using System.Windows.Media;

namespace FullStretch;

/// <summary>
/// Kolor aplikacji. Fill to tło przycisków, Strong to obramowania i napisy.
/// W jasnym trybie Strong jest ciemniejszy, bo np. żółta ramka na białym byłaby niewidoczna.
/// </summary>
public record AccentColor(string Key, string DarkName, string LightName, string Dark, string LightFill, string LightStrong)
{
    public string Name => Appearance.Light ? LightName : DarkName;
    public Color Fill => Appearance.Parse(Appearance.Light ? LightFill : Dark);
    public Color Strong => Appearance.Parse(Appearance.Light ? LightStrong : Dark);
    public Brush Swatch => new SolidColorBrush(Fill);
    public Brush Check => new SolidColorBrush(Appearance.TextOn(Fill));
}

public static class Appearance
{
    public static readonly AccentColor[] Colors =
    [
        new("red", "Czerwony", "Czerwony", "#FF6B6B", "#D93636", "#B3261E"),
        new("orange", "Pomarańczowy", "Pomarańczowy", "#FF7F4A", "#F07A3C", "#A83C0C"),
        new("yellow", "Żółty", "Żółty", "#FFD23F", "#F2C200", "#7A5C00"),
        new("green", "Zielony", "Zielony", "#3DD68C", "#35BF7C", "#0B6E40"),
        new("blue", "Niebieski", "Niebieski", "#4DA3FF", "#1F6FD6", "#1B5FBD"),
        new("indigo", "Indygo", "Indygo", "#8C93FF", "#4A50D0", "#4046C2"),
        new("violet", "Fioletowy", "Fioletowy", "#C58AFF", "#8A3CD0", "#7A2FC0"),
        // Biały na jasnym tle byłby niewidoczny, więc w jasnym trybie zamienia się w czarny.
        new("white", "Biały", "Czarny", "#F5F2F6", "#2A2630", "#2A2630"),
    ];

    public static bool Light { get; private set; }

    public static Color Parse(string hex) => (Color)ColorConverter.ConvertFromString(hex);

    public static void Apply(ResourceDictionary r, string key, bool light)
    {
        Light = light;
        Application.Current.ThemeMode = light ? ThemeMode.Light : ThemeMode.Dark;
        var accent = Colors.FirstOrDefault(c => c.Key == key) ?? Colors[1];
        var panel = Parse(light ? "#FFFFFF" : "#1D1A1F");

        void Set(string name, Color c) { var b = new SolidColorBrush(c); b.Freeze(); r[name] = b; }
        Set("Bg", Parse(light ? "#F1EFF3" : "#151316"));
        Set("Panel", panel);
        Set("Control", Parse(light ? "#E9E6EC" : "#29252C"));
        Set("ControlHover", Parse(light ? "#DCD7E0" : "#342F38"));
        Set("Line", Parse(light ? "#A79FAE" : "#4A434F"));
        Set("Text", Parse(light ? "#1C191F" : "#F5F2F6"));
        Set("Muted", Parse(light ? "#5C5463" : "#B3AAB8"));
        Set("Error", Parse(light ? "#B3261E" : "#FFA294"));
        Set("Accent", accent.Fill);
        Set("AccentStrong", accent.Strong);
        Set("AccentHover", Mix(accent.Fill, TextOn(accent.Fill) == System.Windows.Media.Colors.White ? System.Windows.Media.Colors.Black : System.Windows.Media.Colors.White, 0.15));
        Set("AccentSoft", Mix(panel, accent.Fill, light ? 0.12 : 0.15));
        Set("OnAccent", TextOn(accent.Fill));
    }

    static Color Mix(Color a, Color b, double t) => Color.FromRgb(
        (byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));

    /// <summary>Ciemny albo biały napis, zależnie od tego, co lepiej widać na danym kolorze.</summary>
    public static Color TextOn(Color c)
    {
        static double L(byte v) { double s = v / 255.0; return s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4); }
        double lum = 0.2126 * L(c.R) + 0.7152 * L(c.G) + 0.0722 * L(c.B);
        return 1.05 / (lum + 0.05) >= (lum + 0.05) / 0.056 ? System.Windows.Media.Colors.White : Parse("#1A1216");
    }
}
