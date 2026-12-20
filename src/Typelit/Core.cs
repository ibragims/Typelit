using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using static Typelit.Native;

namespace Typelit;

sealed class Core : IDisposable
{
    public AppSettings Settings { get; private set; }
    public Dictionary<string, Layout> Layouts { get; } = new(StringComparer.OrdinalIgnoreCase);

    public bool Enabled { get; private set; } = true;

    public event Action? StateChanged;
    public event Action? ConvertSelectionRequested;
    public event Action? Toggled;
    public event Action<string, Layout>? LanguageSwitched;

    readonly TypingEngine _engine = new();
    readonly HookProc _kbProc, _msProc;
    IntPtr _kbHook, _msHook;

    bool _lshift, _rshift, _lctrl, _rctrl, _lalt, _ralt, _lwin, _rwin, _caps;
    readonly HashSet<uint> _swallowedUps = new();

    IntPtr _lastHwnd;
    bool _lastExcluded;
    readonly Dictionary<uint, string> _procNames = new();
    readonly uint _ownPid = (uint)Environment.ProcessId;

    public Core(AppSettings settings)
    {
        Settings = settings;
        _engine.Learn += OnLearn;
        _kbProc = KeyboardProc;
        _msProc = MouseProc;
        _caps = (GetKeyState((int)VK_CAPITAL) & 1) != 0;
        ParseHotkeys();
        ReloadLayouts();
    }

    public void Start()
    {
        var mod = GetModuleHandle(null);
        _kbHook = SetWindowsHookEx(WH_KEYBOARD_LL, _kbProc, mod, 0);
        _msHook = SetWindowsHookEx(WH_MOUSE_LL, _msProc, mod, 0);
        if (_kbHook == IntPtr.Zero) throw new InvalidOperationException(L.F("Could not install the keyboard hook, error {0}", Marshal.GetLastWin32Error()));
    }

    public void Dispose()
    {
        if (_kbHook != IntPtr.Zero) UnhookWindowsHookEx(_kbHook);
        if (_msHook != IntPtr.Zero) UnhookWindowsHookEx(_msHook);
        _kbHook = _msHook = IntPtr.Zero;
    }

    Hotkey _toggle, _convert, _switch;

    public Hotkey Toggle => _toggle;
    public Hotkey Convert => _convert;
    public Hotkey Switch => _switch;

    public void ApplySettings(AppSettings s)
    {
        Settings = s;
        ParseHotkeys();
        ResetEngine();
        _lastHwnd = IntPtr.Zero;
        StateChanged?.Invoke();
    }

    public event Action? PendingChanged;

    void ResetEngine()
    {
        bool had = _engine.PendingSource.Length > 0;
        _engine.Reset();
        if (had) PendingChanged?.Invoke();
    }

    public string Pending => _engine.PendingSource;

    public IReadOnlyList<(string More, string Result)> Continuations() => _engine.Continuations();

    static readonly HashSet<string> NoWords = new();

    void UseLayout(Layout layout)
    {
        _engine.SetLayout(layout);
        _engine.Learned = Settings.LearnFromEscape && Settings.Learned.TryGetValue(layout.FileName, out var words)
            ? words.ToHashSet(StringComparer.OrdinalIgnoreCase)
            : NoWords;
    }

    void OnLearn(string word)
    {
        if (!Settings.LearnFromEscape || _engine.Layout is not { } layout || word.Length < 2) return;
        if (!Settings.Learned.TryGetValue(layout.FileName, out var words))
            Settings.Learned[layout.FileName] = words = new List<string>();
        if (words.Contains(word, StringComparer.OrdinalIgnoreCase)) return;
        words.Add(word);
        _engine.Learned = words.ToHashSet(StringComparer.OrdinalIgnoreCase);
        try { Settings.Save(); } catch (Exception ex) { Log.Error("save learned", ex); }
        Log.Write($"learned: {word} ({layout.FileName})");
    }

    void ParseHotkeys()
    {
        _toggle = Hotkey.Parse(Settings.ToggleHotkey);
        _convert = Hotkey.Parse(Settings.ConvertHotkey);
        _switch = Hotkey.Parse(Settings.SwitchHotkey);
    }

    public void SetEnabled(bool on)
    {
        Enabled = on;
        ResetEngine();
        StateChanged?.Invoke();
    }

    public void ReloadLayouts()
    {
        Layouts.Clear();
        if (!Directory.Exists(AppSettings.LayoutsDir)) return;
        foreach (var f in Directory.GetFiles(AppSettings.LayoutsDir, "*.lzu"))
        {
            try { var l = Layout.Load(f); Layouts[l.FileName] = l; }
            catch (Exception ex) { Log.Error("layout " + f, ex); }
        }
        _engine.SetLayout(null);
    }

    public Layout? LayoutFor(IntPtr hkl) =>
        Settings.Bindings.TryGetValue(HklKey(hkl), out var file) && Layouts.TryGetValue(file, out var l)
            ? l.ForKeyboard(KeyboardKinds.Of(hkl))
            : null;

    public Layout? LastActiveLayout { get; private set; }

    public List<string> QuickCycle()
    {
        var list = Settings.QuickList(Layouts.Keys);
        if (list.Count < 2) list = Layouts.Keys.ToList();
        return list.OrderBy(f => Layouts[f].Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    void SwitchLanguage(IntPtr hkl)
    {
        var key = HklKey(hkl);
        var cycle = QuickCycle();
        if (cycle.Count == 0) return;
        var current = Settings.Bindings.TryGetValue(key, out var f) ? f : "";
        int i = cycle.FindIndex(x => x.Equals(current, StringComparison.OrdinalIgnoreCase));
        var next = cycle[(i + 1) % cycle.Count];
        Settings.Bindings[key] = next;
        ResetEngine();
        _engine.SetLayout(null);
        LastActiveLayout = Layouts[next];
        Log.Write($"switched {key} to {next}");
        LanguageSwitched?.Invoke(key, Layouts[next]);
        StateChanged?.Invoke();
    }

    public string ProcessName(uint pid)
    {
        if (_procNames.TryGetValue(pid, out var n)) return n;
        try
        {
            using var p = Process.GetProcessById((int)pid);
            n = p.ProcessName;
        }
        catch { n = ""; }
        if (_procNames.Count > 500) _procNames.Clear();
        _procNames[pid] = n;
        return n;
    }

    public bool IsExcluded(uint pid)
    {
        if (pid == _ownPid) return true;
        var name = ProcessName(pid);
        return Settings.Exclusions.Any(e => string.Equals(e.Replace(".exe", "", StringComparison.OrdinalIgnoreCase), name, StringComparison.OrdinalIgnoreCase));
    }

    public IntPtr LastWindowHkl { get; private set; }
    public bool LastWindowExcluded { get; private set; }
    public string LastWindowProcess { get; private set; } = "";

    static readonly string[] ShellClasses =
        { "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "NotifyIconOverflowWindow", "TopLevelWindowForOverflowXamlIsland", "XamlExplorerHostIslandWindow" };

    public Layout? CurrentLayout(out bool excluded)
    {
        var hkl = ForegroundLayout(out var hwnd, out var pid);
        if (pid != _ownPid && !ShellClasses.Contains(ClassName(hwnd)))
        {
            LastWindowHkl = hkl;
            LastWindowExcluded = IsExcluded(pid);
            LastWindowProcess = ProcessName(pid);
        }
        if (LastWindowHkl == IntPtr.Zero) LastWindowHkl = hkl;
        excluded = LastWindowExcluded;
        var layout = LayoutFor(LastWindowHkl);
        if (layout != null && !excluded) LastActiveLayout = layout;
        return layout;
    }

    IntPtr MouseProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int msg = wParam.ToInt32();
            if (msg is WM_LBUTTONDOWN or WM_RBUTTONDOWN or WM_MBUTTONDOWN) ResetEngine();
        }
        return CallNextHookEx(_msHook, nCode, wParam, lParam);
    }

    IntPtr KeyboardProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode < 0) return CallNextHookEx(_kbHook, nCode, wParam, lParam);
        try
        {
            if (HandleKey(wParam.ToInt32(), Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam)))
                return (IntPtr)1;
        }
        catch (Exception ex) { Log.Error("hook", ex); ResetEngine(); }
        return CallNextHookEx(_kbHook, nCode, wParam, lParam);
    }

    bool HandleKey(int msg, KBDLLHOOKSTRUCT k)
    {
        if (k.dwExtraInfo == OurMarker) return false;
        bool down = msg is WM_KEYDOWN or WM_SYSKEYDOWN;
        uint vk = k.vkCode;

        switch (vk)
        {
            case VK_LSHIFT: _lshift = down; return false;
            case VK_RSHIFT: _rshift = down; return false;
            case VK_LCONTROL: _lctrl = down; return false;
            case VK_RCONTROL: _rctrl = down; return false;
            case VK_LMENU: _lalt = down; return false;
            case VK_RMENU: _ralt = down; return false;
            case VK_LWIN: _lwin = down; return false;
            case VK_RWIN: _rwin = down; return false;
            case VK_SHIFT or VK_CONTROL or VK_MENU: return false;
        }

        if (!down) return _swallowedUps.Remove(vk);

        bool shift = _lshift || _rshift;
        bool ctrl = _lctrl || _rctrl, alt = _lalt || _ralt, win = _lwin || _rwin;
        bool altGr = _ralt && !_lalt;

        if (vk == VK_CAPITAL) { _caps = !_caps; return false; }

        var hkl = ForegroundLayout(out var hwnd, out var pid);
        if (hwnd != _lastHwnd)
        {
            _lastHwnd = hwnd;
            ResetEngine();
            _lastExcluded = IsExcluded(pid);
        }

        var layout = _lastExcluded ? null : LayoutFor(hkl);
        if (layout == null) { _engine.SetLayout(null); return false; }
        LastActiveLayout = layout;

        if (!altGr && _convert.Matches(vk, ctrl, alt, shift, win))
        {
            _swallowedUps.Add(vk);
            ConvertSelectionRequested?.Invoke();
            return true;
        }
        if (!altGr && _toggle.Matches(vk, ctrl, alt, shift, win))
        {
            _swallowedUps.Add(vk);
            SetEnabled(!Enabled);
            Toggled?.Invoke();
            return true;
        }
        if (!altGr && _switch.Matches(vk, ctrl, alt, shift, win))
        {
            _swallowedUps.Add(vk);
            SwitchLanguage(hkl);
            return true;
        }

        if (!Enabled) return false;
        UseLayout(layout);

        if (ctrl || alt || win) { ResetEngine(); return false; }

        if (vk == VK_ESCAPE)
        {
            if (!Settings.UseEscape) { ResetEngine(); return false; }
            return Apply(_engine.OnEscape(), vk);
        }

        if (vk is >= VK_NUMPAD0 and <= VK_DIVIDE) { ResetEngine(); return false; }

        var ch = CharFor(vk, k.scanCode, shift, hkl);
        if (ch == null) { ResetEngine(); return false; }
        return Apply(_engine.OnChar(ch.Value, _caps), vk);
    }

    bool Apply(EngineAction a, uint vk)
    {
        PendingChanged?.Invoke();
        if (!a.Swallow) return false;
        SendText(a.Backspaces, a.Text);
        _swallowedUps.Add(vk);
        return true;
    }

    readonly byte[] _state = new byte[256];
    readonly StringBuilder _buf = new(8);

    char? CharFor(uint vk, uint scan, bool shift, IntPtr hkl)
    {
        var c = CharFor(vk, scan, shift, _caps, hkl);
        if (_caps && !shift && c is { } ch && !char.IsLetter(ch) &&
            CharFor(vk, scan, false, false, hkl) is { } plain && char.IsLetter(plain))
            return char.ToUpperInvariant(plain);
        return c;
    }

    char? CharFor(uint vk, uint scan, bool shift, bool caps, IntPtr hkl)
    {
        Array.Clear(_state);
        if (shift) { _state[VK_SHIFT] = 0x80; _state[VK_LSHIFT] = 0x80; }
        if (caps) _state[VK_CAPITAL] = 0x01;
        _buf.Clear();
        int r = ToUnicodeEx(vk, scan, _state, _buf, _buf.Capacity, 4, hkl);
        if (r != 1) return null;
        char c = _buf[0];
        return char.IsControl(c) ? null : c;
    }
}
