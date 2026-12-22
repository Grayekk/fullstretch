using System.Runtime.InteropServices;

namespace FullStretch;

public record Resolution(int Width, int Height, int Hz)
{
    public override string ToString() => $"{Width} × {Height}  ({Hz} Hz)";
}

/// <summary>Odczyt i tymczasowa zmiana rozdzielczości pojedynczego monitora.</summary>
public static class Display
{
    const uint DM_FIXEDOUTPUT = 0x20000000, DM_BPP = 0x40000, DM_WIDTH = 0x80000, DM_HEIGHT = 0x100000, DM_FREQ = 0x400000;
    const uint STRETCH = 1;
    // Zmiana tymczasowa: nie trafia do rejestru, więc Windows cofa ją też po awarii programu.
    const uint CDS_FULLSCREEN = 4, CDS_TEST = 2;

    static readonly HashSet<string> changed = [];

    static DEVMODE NewMode() => new() { Size = (ushort)Marshal.SizeOf<DEVMODE>() };

    static DEVMODE Current(string device)
    {
        var m = NewMode();
        Native.EnumDisplaySettingsW(device, -1, ref m);
        return m;
    }

    public static RECT Bounds(string device)
    {
        var m = Current(device);
        return new RECT(m.X, m.Y, (int)m.Width, (int)m.Height);
    }

    static List<DEVMODE> Modes(string device)
    {
        var list = new List<DEVMODE>();
        var m = NewMode();
        for (int i = 0; Native.EnumDisplaySettingsW(device, i, ref m); i++)
            if (m.BitsPerPel == 32) list.Add(m);
        return list;
    }

    // Najwyższe odświeżanie nieprzekraczające obecnego (tolerancja na 59/60 itp.).
    static DEVMODE Best(IEnumerable<DEVMODE> modes, uint currentHz) => modes
        .OrderByDescending(m => m.Frequency <= currentHz + 1)
        .ThenByDescending(m => m.Frequency)
        .ThenByDescending(m => m.FixedOutput == STRETCH)
        .First();

    public static List<Resolution> Resolutions(string device, double ratio)
    {
        uint hz = Current(device).Frequency;
        return Modes(device)
            .Where(m => m.Height >= 480 && Math.Abs((double)m.Width / m.Height / ratio - 1) < 0.01)
            .GroupBy(m => (m.Width, m.Height))
            .Select(g => new Resolution((int)g.Key.Width, (int)g.Key.Height, (int)Best(g, hz).Frequency))
            .OrderByDescending(r => r.Height)
            .ToList();
    }

    /// <summary>Ustawia rozdzielczość z rozciąganiem na cały ekran. Zwraca false, gdy sterownik odmówi.</summary>
    public static bool Set(string device, Resolution r)
    {
        // Monitor już tak działa: przełączanie tylko mrugnęłoby ekranem.
        var now = Current(device);
        if (now.Width == r.Width && now.Height == r.Height && now.Frequency == r.Hz) return true;

        var candidates = Modes(device).Where(m => m.Width == r.Width && m.Height == r.Height && m.Frequency == r.Hz).ToList();
        if (candidates.Count == 0) return false;
        var mode = Best(candidates, (uint)r.Hz);
        mode.Fields = DM_WIDTH | DM_HEIGHT | DM_BPP | DM_FREQ;
        if (mode.FixedOutput == STRETCH) mode.Fields |= DM_FIXEDOUTPUT;
        if (Native.ChangeDisplaySettingsExW(device, ref mode, 0, CDS_TEST, 0) != 0) return false;
        if (Native.ChangeDisplaySettingsExW(device, ref mode, 0, CDS_FULLSCREEN, 0) != 0) return false;
        changed.Add(device);
        return true;
    }

    public static void Restore(string device)
    {
        if (changed.Remove(device)) Native.ChangeDisplaySettingsExW(device, IntPtr.Zero, 0, 0, 0);
    }

    /// <summary>Awaryjnie: wszystkie monitory wracają do ustawień zapisanych w Windows.</summary>
    public static void RestoreAll()
    {
        changed.Clear();
        Native.ChangeDisplaySettingsExW(null, IntPtr.Zero, 0, 0, 0);
    }
}
