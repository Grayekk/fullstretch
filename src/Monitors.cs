using System.Runtime.InteropServices;
using System.Text;
using System.Windows;

namespace FullStretch;

/// <summary>Podłączony monitor. Id jest stałe dla sprzętu, Device (\\.\DISPLAYn) Windows potrafi przenumerować.</summary>
public record MonitorInfo(string Device, string Id, string Name, RECT Bounds, bool Primary)
{
    public string Description => $"{Name}, {Bounds.Width} × {Bounds.Height}{(Primary ? ", główny" : "")}";
    public string Label => Primary ? "Główny" : "";

    // Położenie na mapce w oknie programu.
    public double MapX { get; init; }
    public double MapY { get; init; }
    public double MapWidth { get; init; }
    public double MapHeight { get; init; }
}

public static class Monitors
{
    [DllImport("user32.dll")] static extern int GetDisplayConfigBufferSizes(uint flags, out uint paths, out uint modes);
    [DllImport("user32.dll")] static extern int QueryDisplayConfig(uint flags, ref uint paths, byte[] p, ref uint modes, byte[] m, IntPtr topology);
    [DllImport("user32.dll")] static extern int DisplayConfigGetDeviceInfo(byte[] packet);

    const uint ActivePaths = 2;
    const int PathSize = 72, ModeSize = 64;

    public static List<MonitorInfo> All(double mapWidth, double mapHeight)
    {
        var list = new List<MonitorInfo>();
        if (GetDisplayConfigBufferSizes(ActivePaths, out uint np, out uint nm) != 0) return list;
        var paths = new byte[np * PathSize];
        var modes = new byte[nm * ModeSize];
        if (QueryDisplayConfig(ActivePaths, ref np, paths, ref nm, modes, 0) != 0) return list;

        for (int i = 0; i < np; i++)
        {
            int p = i * PathSize; // źródło: adapter(8) id(4)…, cel od bajtu 20: adapter(8) id(4)…
            string device = Text(Ask(1, 84, paths, p), 20, 32);
            var target = Ask(2, 420, paths, p + 20);
            string name = Text(target, 36, 64), id = Text(target, 164, 128);
            if (device == "" || list.Any(m => m.Device == device)) continue; // klonowany ekran
            var b = Display.Bounds(device);
            list.Add(new(device, id == "" ? device : id, name == "" ? "Wbudowany ekran" : name, b, b.Left == 0 && b.Top == 0));
        }
        if (list.Count == 0) return list;

        int left = list.Min(m => m.Bounds.Left), top = list.Min(m => m.Bounds.Top);
        double w = list.Max(m => m.Bounds.Right) - left, h = list.Max(m => m.Bounds.Bottom) - top;
        double scale = Math.Min(mapWidth / w, mapHeight / h), offX = (mapWidth - w * scale) / 2, offY = (mapHeight - h * scale) / 2;
        return list.Select(m => m with
        {
            MapX = offX + (m.Bounds.Left - left) * scale,
            MapY = offY + (m.Bounds.Top - top) * scale,
            MapWidth = m.Bounds.Width * scale,
            MapHeight = m.Bounds.Height * scale,
        }).ToList();
    }

    static byte[] Ask(uint type, int size, byte[] paths, int at)
    {
        var packet = new byte[size];
        BitConverter.GetBytes(type).CopyTo(packet, 0);
        BitConverter.GetBytes(size).CopyTo(packet, 4);
        Array.Copy(paths, at, packet, 8, 12);
        return DisplayConfigGetDeviceInfo(packet) == 0 ? packet : new byte[size];
    }

    static string Text(byte[] b, int at, int chars)
    {
        string s = Encoding.Unicode.GetString(b, at, chars * 2);
        int end = s.IndexOf('\0');
        return end < 0 ? s : s[..end];
    }
}
