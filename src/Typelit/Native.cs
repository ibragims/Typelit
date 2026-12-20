using System.Runtime.InteropServices;
using System.Text;

namespace Typelit;

static class Native
{
    public const int WH_KEYBOARD_LL = 13, WH_MOUSE_LL = 14;
    public const int WM_KEYDOWN = 0x0100, WM_KEYUP = 0x0101, WM_SYSKEYDOWN = 0x0104, WM_SYSKEYUP = 0x0105;
    public const int WM_LBUTTONDOWN = 0x0201, WM_RBUTTONDOWN = 0x0204, WM_MBUTTONDOWN = 0x0207;

    public const uint VK_BACK = 0x08, VK_TAB = 0x09, VK_RETURN = 0x0D, VK_SHIFT = 0x10, VK_CONTROL = 0x11, VK_MENU = 0x12,
        VK_CAPITAL = 0x14, VK_ESCAPE = 0x1B, VK_NUMPAD0 = 0x60, VK_DIVIDE = 0x6F, VK_SCROLL = 0x91, VK_LSHIFT = 0xA0, VK_RSHIFT = 0xA1,
        VK_LCONTROL = 0xA2, VK_RCONTROL = 0xA3, VK_LMENU = 0xA4, VK_RMENU = 0xA5, VK_LWIN = 0x5B, VK_RWIN = 0x5C;

    public const uint INPUT_KEYBOARD = 1, KEYEVENTF_KEYUP = 0x0002, KEYEVENTF_UNICODE = 0x0004;
    public const uint SPI_GETTHREADLOCALINPUTSETTINGS = 0x104E, SPI_SETTHREADLOCALINPUTSETTINGS = 0x104F;
    public const uint SPIF_UPDATEINIFILE = 1, SPIF_SENDCHANGE = 2;

    public static readonly IntPtr OurMarker = new(0x4B524C4B);

    public delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    public struct KBDLLHOOKSTRUCT { public uint vkCode, scanCode, flags, time; public IntPtr dwExtraInfo; }

    [StructLayout(LayoutKind.Sequential)]
    public struct MSLLHOOKSTRUCT { public int x, y; public uint mouseData, flags, time; public IntPtr dwExtraInfo; }

    [StructLayout(LayoutKind.Sequential)]
    public struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr dwExtraInfo; }

    [StructLayout(LayoutKind.Sequential)]
    public struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo; }

    [StructLayout(LayoutKind.Explicit)]
    public struct InputUnion { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }

    [StructLayout(LayoutKind.Sequential)]
    public struct INPUT { public uint type; public InputUnion u; }

    [DllImport("user32.dll", SetLastError = true)]
    public static extern IntPtr SetWindowsHookEx(int idHook, HookProc fn, IntPtr hMod, uint threadId);
    [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr hhk);
    [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll")] public static extern IntPtr GetModuleHandle(string? name);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern uint SendInput(uint count, INPUT[] inputs, int size);

    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll")] public static extern IntPtr GetKeyboardLayout(uint threadId);
    [DllImport("user32.dll")] public static extern short GetKeyState(int vk);
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int ToUnicodeEx(uint vk, uint scan, byte[] state, StringBuilder buf, int bufSize, uint flags, IntPtr hkl);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool SystemParametersInfo(uint action, uint uiParam, ref int pvParam, uint winIni);
    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool SystemParametersInfo(uint action, uint uiParam, IntPtr pvParam, uint winIni);

    [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr hIcon);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetClassName(IntPtr hWnd, StringBuilder buf, int max);
    public static string ClassName(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return "";
        var sb = new StringBuilder(128);
        return GetClassName(hwnd, sb, sb.Capacity) > 0 ? sb.ToString() : "";
    }

    [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] public static extern int SetWindowTheme(IntPtr hwnd, string? app, string? idList);
    [DllImport("user32.dll")] public static extern bool ReleaseCapture();
    [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    public static IntPtr ForegroundLayout(out IntPtr hwnd, out uint pid)
    {
        hwnd = GetForegroundWindow();
        var tid = GetWindowThreadProcessId(hwnd, out pid);
        return GetKeyboardLayout(tid);
    }

    public static string HklKey(IntPtr hkl) => ((ulong)hkl.ToInt64()).ToString("X");

    public static HashSet<string>? UserLanguageTags()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Control Panel\International\User Profile");
            return key?.GetValue("Languages") is string[] { Length: > 0 } tags ? tags.ToHashSet(StringComparer.OrdinalIgnoreCase) : null;
        }
        catch { return null; }
    }

    public static bool IsUserLayout(IntPtr hkl, HashSet<string>? tags)
    {
        if (tags == null) return true;
        try { return tags.Contains(new System.Globalization.CultureInfo((int)((ulong)hkl.ToInt64() & 0xFFFF)).Name); }
        catch { return true; }
    }

    public static List<InputLanguage> UserLayouts()
    {
        var all = InputLanguage.InstalledInputLanguages.Cast<InputLanguage>().ToList();
        var tags = UserLanguageTags();
        var mine = all.Where(l => IsUserLayout(l.Handle, tags)).ToList();
        return mine.Count > 0 ? mine : all;
    }

    static INPUT Key(ushort vk, ushort scan, uint flags) => new()
    {
        type = INPUT_KEYBOARD,
        u = new InputUnion { ki = new KEYBDINPUT { wVk = vk, wScan = scan, dwFlags = flags, dwExtraInfo = OurMarker } }
    };

    public static void SendText(int backspaces, string text)
    {
        var list = new List<INPUT>(backspaces * 2 + text.Length * 2);
        for (int i = 0; i < backspaces; i++)
        {
            list.Add(Key((ushort)VK_BACK, 0, 0));
            list.Add(Key((ushort)VK_BACK, 0, KEYEVENTF_KEYUP));
        }
        foreach (var ch in text)
        {
            list.Add(Key(0, ch, KEYEVENTF_UNICODE));
            list.Add(Key(0, ch, KEYEVENTF_UNICODE | KEYEVENTF_KEYUP));
        }
        if (list.Count > 0) SendInput((uint)list.Count, list.ToArray(), Marshal.SizeOf<INPUT>());
    }

    public static void SendCtrlKey(ushort vk)
    {
        var arr = new[]
        {
            Key((ushort)VK_CONTROL, 0, 0), Key(vk, 0, 0), Key(vk, 0, KEYEVENTF_KEYUP), Key((ushort)VK_CONTROL, 0, KEYEVENTF_KEYUP)
        };
        SendInput((uint)arr.Length, arr, Marshal.SizeOf<INPUT>());
    }

    public static bool PerAppInputEnabled
    {
        get { int v = 0; SystemParametersInfo(SPI_GETTHREADLOCALINPUTSETTINGS, 0, ref v, 0); return v != 0; }
        set => SystemParametersInfo(SPI_SETTHREADLOCALINPUTSETTINGS, 0, value ? 1 : 0, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
    }
}
