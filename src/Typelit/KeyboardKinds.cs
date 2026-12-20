using System.Runtime.InteropServices;
using System.Text;

namespace Typelit;

static class KeyboardKinds
{
    const uint ScanQ = 0x10, ScanY = 0x15, MAPVK_VSC_TO_VK = 1;
    static readonly Dictionary<IntPtr, string> Cache = new();

    [DllImport("user32.dll")] static extern uint MapVirtualKeyEx(uint code, uint mapType, IntPtr hkl);

    public static string Of(IntPtr hkl)
    {
        lock (Cache)
        {
            if (Cache.TryGetValue(hkl, out var kind)) return kind;
            kind = Detect(hkl);
            Cache[hkl] = kind;
            return kind;
        }
    }

    static string Detect(IntPtr hkl)
    {
        var q = CharAt(ScanQ, hkl);
        if (q == 'a') return "AZERTY";
        if (q != 'q') return "";
        return CharAt(ScanY, hkl) == 'z' ? "QWERTZ" : "QWERTY";
    }

    static char? CharAt(uint scan, IntPtr hkl)
    {
        var vk = MapVirtualKeyEx(scan, MAPVK_VSC_TO_VK, hkl);
        if (vk == 0) return null;
        var buf = new StringBuilder(8);
        int r = Native.ToUnicodeEx(vk, scan, new byte[256], buf, buf.Capacity, 4, hkl);
        return r == 1 ? char.ToLowerInvariant(buf[0]) : null;
    }
}
