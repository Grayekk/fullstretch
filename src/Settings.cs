using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FullStretch;

public record Profile(
    string Ratio = "4:3", int Width = 0, int Height = 0, bool Bars = false, bool LockCursor = false, bool Auto = false,
    string? Monitor = null, string? Name = null, string? Path = null)
{
    // Monitor: stałe Id monitora albo null = tam, gdzie jest okno gry.

    /// <summary>Same ustawienia obrazu, bez danych programu; do porównywania.</summary>
    [JsonIgnore] public Profile Options => this with { Name = null, Path = null };

    [JsonIgnore] public string Summary => Bars ? $"Czarne pasy {Ratio}" : $"Rozciągnięty {Ratio}, {Width} × {Height}";
}

/// <summary>Ostatnie ustawienia oraz osobne ustawienia dla każdej używanej gry (klucz: nazwa procesu).</summary>
public class Settings
{
    static readonly string Root = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    static readonly string FilePath = Path.Combine(Root, "FullStretch", "settings.json");

    public Profile Last { get; set; } = new();
    public string Color { get; set; } = "orange";
    public bool Light { get; set; }
    public Dictionary<string, Profile> Games { get; set; } = [];

    public static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath)) return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { }
        return new();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
