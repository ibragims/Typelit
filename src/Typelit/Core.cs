using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using static Typelit.Native;

namespace Typelit;

/// <summary>
/// Listens to the keyboard and the mouse, turns typed letters into the chosen alphabet and handles the key combinations.
/// </summary>
sealed class Core : IDisposable
{
	public AppSettings Settings { get; private set; }
	public Dictionary<string, Layout> Layouts { get; } = new(StringComparer.OrdinalIgnoreCase);
	
	public bool Enabled { get; private set; } = true;
	
	public event Action? StateChanged;
	public event Action? ConvertSelectionRequested;
	public event Action<Layout>? LanguageSwitched;
	
	readonly TypingEngine _engine = new();
	readonly WordTracker _typed = new();
	readonly HookProc _kbProc, _msProc;
	IntPtr _kbHook, _msHook;
	
	bool _lshift, _rshift, _lctrl, _rctrl, _lalt, _ralt, _lwin, _rwin, _caps;
	readonly HashSet<uint> _swallowedUps = new();
	uint _heldHotkey;
	
	IntPtr _lastHwnd;
	bool _lastExcluded;
	(IntPtr Hwnd, uint Pid, string Name) _named;
	readonly uint _ownPid =(uint)Environment.ProcessId;
	
	/// <summary>
	/// Prepares the core and loads the languages. Listening starts with Start.
	/// </summary>
	/// <param name="settings">Settings to use.</param>
	public Core(AppSettings settings){
		Settings = settings;
		_engine.Learn += OnLearn;
		_kbProc = KeyboardProc;
		_msProc = MouseProc;
		ParseHotkeys();
		ReloadLayouts();
	}
	
	/// <summary>
	/// Starts listening to the keyboard and the mouse.
	/// </summary>
	/// <exception cref="InvalidOperationException">Windows did not install the keyboard hook.</exception>
	public void Start(){
		var mod = GetModuleHandle(null);
		_kbHook = SetWindowsHookEx(WH_KEYBOARD_LL, _kbProc, mod, 0);
		_msHook = SetWindowsHookEx(WH_MOUSE_LL, _msProc, mod, 0);
		if(_kbHook == IntPtr.Zero) throw new InvalidOperationException(L.F("Could not install the keyboard hook, error {0}", Marshal.GetLastWin32Error()));
	}
	
	/// <summary>
	/// Stops listening to the keyboard and the mouse.
	/// </summary>
	public void Dispose(){
		if(_kbHook != IntPtr.Zero) UnhookWindowsHookEx(_kbHook);
		if(_msHook != IntPtr.Zero) UnhookWindowsHookEx(_msHook);
		_kbHook = _msHook = IntPtr.Zero;
	}
	
	Hotkey _toggle, _convert, _switch, _suggest;
	
	public Hotkey Toggle => _toggle;
	
	/// <summary>
	/// Switches to new settings at once.
	/// </summary>
	/// <param name="s">Settings to use; the core keeps this object.</param>
	public void ApplySettings(AppSettings s){
		Settings = s;
		ParseHotkeys();
		ResetEngine();
		_lastHwnd = IntPtr.Zero;
		StateChanged?.Invoke();
	}
	
	public event Action? PendingChanged;
	
	/// <summary>
	/// Reports a word that has just been finished together with its language.
	/// </summary>
	public event Action<Layout, string>? WordTyped;
	
	public event Action? CaretMoved;
	public event Action? SuggestRequested;
	
	/// <summary>
	/// Receives the key presses while a list of words is open. It gets the virtual key code and whether Ctrl, Alt or a Windows key is held, and returns whether to hide the key press.
	/// </summary>
	public Func<uint, bool, bool>? ListKey { get; set; }
	
	/// <summary>
	/// Leaves the word at the caret out of the spelling check, because Typelit has just inserted it.
	/// </summary>
	public void SkipWord(){
		DropCombination();
		_typed.SkipWord();
	}
	
	/// <summary>
	/// Drops the unfinished combination and the word being typed, because the caret may be somewhere else.
	/// </summary>
	void ResetEngine(){
		DropCombination();
		_typed.Clear();
		CaretMoved?.Invoke();
	}
	
	/// <summary>
	/// Drops the unfinished combination and reports that it is gone.
	/// </summary>
	void DropCombination(){
		bool had = _engine.PendingSource.Length > 0;
		_engine.Reset();
		if(had) PendingChanged?.Invoke();
	}
	
	public string Pending => _engine.PendingSource;
	
	/// <summary>
	/// Lists what the unfinished combination can still become.
	/// </summary>
	/// <returns>Pairs of the letters still to type and the resulting letter.</returns>
	public IReadOnlyList<(string More, string Result)> Continuations() => _engine.Continuations();
	
	static readonly HashSet<string> NoWords = new();
	
	/// <summary>
	/// Gives the engine a language and the words learned for it.
	/// </summary>
	/// <param name="layout">Language to use.</param>
	void UseLayout(Layout layout){
		_engine.SetLayout(layout);
		_engine.Learned =(Settings.LearnFromEscape && Settings.Learned.TryGetValue(layout.FileName, out var words)) ? words.ToHashSet(StringComparer.OrdinalIgnoreCase) : NoWords;
	}
	
	/// <summary>
	/// Stores a word in which the user undid a combination, when learning is on.
	/// </summary>
	/// <param name="word">The word up to and including the combination, in lower case.</param>
	void OnLearn(string word){
		if(!Settings.LearnFromEscape || _engine.Layout is not { } layout || word.Length < 2) return;
		if(!Settings.Learned.TryGetValue(layout.FileName, out var words))
			Settings.Learned[layout.FileName] = words = new List<string>();
		if(words.Contains(word, StringComparer.OrdinalIgnoreCase)) return;
		words.Add(word);
		_engine.Learned = words.ToHashSet(StringComparer.OrdinalIgnoreCase);
		try { Settings.Save(); }
		catch(Exception ex){ Log.Error("save learned", ex); }
		Log.Write($"learned a word ({layout.FileName})");
	}
	
	/// <summary>
	/// Reads the key combinations from the settings.
	/// </summary>
	void ParseHotkeys(){
		_toggle = Hotkey.Parse(Settings.ToggleHotkey);
		_convert = Hotkey.Parse(Settings.ConvertHotkey);
		_switch = Hotkey.Parse(Settings.SwitchHotkey);
		_suggest = Hotkey.Parse(Settings.WordsHotkey);
	}
	
	/// <summary>
	/// Turns transliteration on or off for all windows.
	/// </summary>
	/// <param name="on">Whether transliteration is on.</param>
	public void SetEnabled(bool on){
		Enabled = on;
		ResetEngine();
		StateChanged?.Invoke();
	}
	
	/// <summary>
	/// Loads all languages from the settings folder again. A file that cannot be read is logged and skipped.
	/// </summary>
	public void ReloadLayouts(){
		Layouts.Clear();
		if(!Directory.Exists(AppSettings.LayoutsDir)) return;
		foreach(var f in Directory.GetFiles(AppSettings.LayoutsDir, "*.lzu")){
			try { var l = Layout.Load(f); Layouts[l.FileName] = l; }
			catch(Exception ex){ Log.Error("layout " + f, ex); }
		}
		_engine.SetLayout(null);
	}
	
	/// <summary>
	/// Finds the language chosen for a Windows layout.
	/// </summary>
	/// <param name="hkl">Windows layout.</param>
	/// <returns>The language for the keyboard of that layout, or null when none is chosen.</returns>
	public Layout? LayoutFor(IntPtr hkl) =>
		(Settings.Bindings.TryGetValue(HklKey(hkl), out var file) && Layouts.TryGetValue(file, out var l)) ? l.ForKeyboard(KeyboardKinds.Of(hkl)) : null;
	
	public Layout? LastActiveLayout { get; private set; }
	
	/// <summary>
	/// Lists the languages that the switch key goes through, or all languages when fewer than two are chosen.
	/// </summary>
	/// <returns>File names sorted by the name of the language.</returns>
	public List<string> QuickCycle(){
		var list = Settings.QuickList(Layouts.Keys);
		if(list.Count < 2) list = Layouts.Keys.ToList();
		return list.OrderBy(f => Layouts[f].Name, StringComparer.CurrentCultureIgnoreCase).ToList();
	}
	
	/// <summary>
	/// Gives a Windows layout the next language and reports the change. The first switch fixes the list of languages in the settings, because the switch itself changes the languages in use that the list comes from.
	/// </summary>
	/// <param name="hkl">Windows layout to change.</param>
	void SwitchLanguage(IntPtr hkl){
		var key = HklKey(hkl);
		Settings.QuickLanguages ??= Settings.QuickList(Layouts.Keys);
		var cycle = QuickCycle();
		if(cycle.Count == 0) return;
		var current =(Settings.Bindings.TryGetValue(key, out var f)) ? f : "";
		int i = cycle.FindIndex(x => x.Equals(current, StringComparison.OrdinalIgnoreCase));
		var next = cycle[(i + 1) % cycle.Count];
		Settings.Bindings[key] = next;
		ResetEngine();
		_engine.SetLayout(null);
		LastActiveLayout = Layouts[next];
		Log.Write($"switched {key} to {next}");
		LanguageSwitched?.Invoke(Layouts[next]);
		StateChanged?.Invoke();
	}
	
	/// <summary>
	/// Finds the name of the program that a window belongs to. The name is remembered only until another window is asked about, because Windows gives the identifiers of closed programs to new ones.
	/// </summary>
	/// <param name="hwnd">Window of the program.</param>
	/// <param name="pid">Process identifier.</param>
	/// <returns>The name without extension, or an empty string when it cannot be read.</returns>
	public string ProcessName(IntPtr hwnd, uint pid){
		if(_named.Hwnd == hwnd && _named.Pid == pid) return _named.Name;
		try
		{
			using var p = Process.GetProcessById((int)pid);
			_named =(hwnd, pid, p.ProcessName);
			return _named.Name;
		}
		catch { return ""; }
	}
	
	/// <summary>
	/// Tells whether Typelit must stay silent in a window.
	/// </summary>
	/// <param name="hwnd">Window to check.</param>
	/// <param name="pid">Identifier of the process that the window belongs to.</param>
	/// <returns>True for Typelit itself and for programs in the list of exclusions.</returns>
	public bool IsExcluded(IntPtr hwnd, uint pid){
		if(pid == _ownPid) return true;
		var name = ProcessName(hwnd, pid);
		return Settings.Exclusions.Any(e => string.Equals(e.Replace(".exe", "", StringComparison.OrdinalIgnoreCase), name, StringComparison.OrdinalIgnoreCase));
	}
	
	public IntPtr LastWindowHkl { get; private set; }
	public bool LastWindowExcluded { get; private set; }
	public string LastWindowProcess { get; private set; } = "";
	
	static readonly string[] ShellClasses =
		{ "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "NotifyIconOverflowWindow", "TopLevelWindowForOverflowXamlIsland", "XamlExplorerHostIslandWindow" };
	
	/// <summary>
	/// Finds the language of the last active window, passing over Typelit itself and the taskbar.
	/// </summary>
	/// <param name="excluded">Receives whether that window belongs to an excluded program.</param>
	/// <returns>The language, or null for normal typing.</returns>
	public Layout? CurrentLayout(out bool excluded){
		var hkl = ForegroundLayout(out var hwnd, out var pid);
		if(pid != _ownPid && !ShellClasses.Contains(ClassName(hwnd))){
			LastWindowHkl = hkl;
			LastWindowExcluded = IsExcluded(hwnd, pid);
			LastWindowProcess = ProcessName(hwnd, pid);
		}
		if(LastWindowHkl == IntPtr.Zero) LastWindowHkl = hkl;
		excluded = LastWindowExcluded;
		var layout = LayoutFor(LastWindowHkl);
		if(layout != null && !excluded) LastActiveLayout = layout;
		return layout;
	}
	
	/// <summary>
	/// Drops the unfinished combination on a mouse click, because the caret may have moved.
	/// </summary>
	/// <param name="nCode">Hook code; a negative one must only be passed on.</param>
	/// <param name="wParam">Mouse message.</param>
	/// <param name="lParam">Address of the event data.</param>
	/// <returns>The result of the next hook.</returns>
	IntPtr MouseProc(int nCode, IntPtr wParam, IntPtr lParam){
		if(nCode >= 0){
			int msg = wParam.ToInt32();
			if(msg is WM_LBUTTONDOWN or WM_RBUTTONDOWN or WM_MBUTTONDOWN) ResetEngine();
		}
		return CallNextHookEx(_msHook, nCode, wParam, lParam);
	}
	
	/// <summary>
	/// Receives every key press from Windows and hides those that Typelit handles.
	/// </summary>
	/// <param name="nCode">Hook code; a negative one must only be passed on.</param>
	/// <param name="wParam">Keyboard message.</param>
	/// <param name="lParam">Address of the event data.</param>
	/// <returns>One to hide the key press, otherwise the result of the next hook.</returns>
	IntPtr KeyboardProc(int nCode, IntPtr wParam, IntPtr lParam){
		if(nCode < 0) return CallNextHookEx(_kbHook, nCode, wParam, lParam);
		try
		{
			if(HandleKey(wParam.ToInt32(), Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam)))
				return(IntPtr)1;
		}
		catch(Exception ex){ Log.Error("hook", ex); ResetEngine(); }
		return CallNextHookEx(_kbHook, nCode, wParam, lParam);
	}
	
	/// <summary>
	/// Reads Caps Lock from Windows and forgets the modifier keys that are no longer held. Windows does not report keys pressed or released on the lock screen, in administrator prompts and in windows with higher rights.
	/// </summary>
	void ReadKeyState(){
		_caps =(GetKeyState((int)VK_CAPITAL) & 1) != 0;
		_lshift &= GetAsyncKeyState((int)VK_LSHIFT) < 0;
		_rshift &= GetAsyncKeyState((int)VK_RSHIFT) < 0;
		_lctrl &= GetAsyncKeyState((int)VK_LCONTROL) < 0;
		_rctrl &= GetAsyncKeyState((int)VK_RCONTROL) < 0;
		_lalt &= GetAsyncKeyState((int)VK_LMENU) < 0;
		_ralt &= GetAsyncKeyState((int)VK_RMENU) < 0;
		_lwin &= GetAsyncKeyState((int)VK_LWIN) < 0;
		_rwin &= GetAsyncKeyState((int)VK_RWIN) < 0;
	}
	
	/// <summary>
	/// Decides what to do with a key press: follows the modifier keys, runs the key combinations and passes characters to the engine. A combination runs once, however long its key is held.
	/// </summary>
	/// <param name="msg">Keyboard message.</param>
	/// <param name="k">Event data.</param>
	/// <returns>True when the key press must not reach the window.</returns>
	bool HandleKey(int msg, KBDLLHOOKSTRUCT k){
		if(k.dwExtraInfo == OurMarker) return false;
		bool down = msg is WM_KEYDOWN or WM_SYSKEYDOWN;
		uint vk = k.vkCode;
		if(down && vk == _heldHotkey) return true;
		if(down || vk == _heldHotkey) _heldHotkey = 0;
		
		switch(vk){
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
		
		if(!down) return _swallowedUps.Remove(vk);
		if(vk == VK_CAPITAL) return false;
		
		ReadKeyState();
		bool shift = _lshift || _rshift;
		bool ctrl = _lctrl || _rctrl, alt = _lalt || _ralt, win = _lwin || _rwin;
		bool altGr = _ralt && !_lalt;
		if(ListKey?.Invoke(vk, ctrl || alt || win) == true){
			HoldHotkey(vk);
			return true;
		}
		
		var hkl = ForegroundLayout(out var hwnd, out var pid);
		if(hwnd != _lastHwnd){
			_lastHwnd = hwnd;
			ResetEngine();
			_lastExcluded = IsExcluded(hwnd, pid);
		}
		
		var layout =(_lastExcluded) ? null : LayoutFor(hkl);
		if(layout == null){ _engine.SetLayout(null); _typed.Clear(); return false; }
		LastActiveLayout = layout;
		
		if(!altGr && _convert.Matches(vk, ctrl, alt, shift, win)){
			HoldHotkey(vk);
			ConvertSelectionRequested?.Invoke();
			return true;
		}
		if(!altGr && _toggle.Matches(vk, ctrl, alt, shift, win)){
			HoldHotkey(vk);
			SetEnabled(!Enabled);
			return true;
		}
		if(!altGr && _switch.Matches(vk, ctrl, alt, shift, win)){
			HoldHotkey(vk);
			SwitchLanguage(hkl);
			return true;
		}
		if(!altGr && _suggest.Matches(vk, ctrl, alt, shift, win)){
			HoldHotkey(vk);
			SuggestRequested?.Invoke();
			return true;
		}
		
		if(!Enabled) return false;
		UseLayout(layout);
		
		if(ctrl || alt || win){ ResetEngine(); return false; }
		
		if(vk == VK_ESCAPE){
			if(!Settings.UseEscape){ ResetEngine(); return false; }
			var undo = _engine.OnEscape();
			if(undo.Swallow) _typed.Type(undo.Backspaces, undo.Text);
			else ResetEngine();
			return Apply(undo, vk);
		}
		
		if(vk is >= VK_NUMPAD0 and <= VK_DIVIDE){ ResetEngine(); _typed.SkipWord(); return false; }
		if(vk == VK_BACK){ DropCombination(); _typed.Backspace(); return false; }
		
		var ch = CharFor(vk, k.scanCode, shift, hkl);
		if(ch == null){ ResetEngine(); return false; }
		var change = _engine.OnChar(ch.Value, _caps);
		var word = _typed.Type(change.Backspaces,(change.Swallow) ? change.Text : ch.Value.ToString());
		bool hidden = Apply(change, vk);
		if(word != null) WordTyped?.Invoke(layout, word);
		return hidden;
	}
	
	/// <summary>
	/// Remembers the main key of a combination that has just run, so that its repeats and its release stay hidden.
	/// </summary>
	/// <param name="vk">Virtual key code of the key.</param>
	void HoldHotkey(uint vk){
		_heldHotkey = vk;
		_swallowedUps.Add(vk);
	}
	
	/// <summary>
	/// Carries out a decision of the engine in the active window.
	/// </summary>
	/// <param name="a">Change to make.</param>
	/// <param name="vk">Virtual key code of the key, whose release is hidden as well.</param>
	/// <returns>True when the key press must not reach the window.</returns>
	bool Apply(EngineAction a, uint vk){
		PendingChanged?.Invoke();
		if(!a.Swallow) return false;
		SendText(a.Backspaces, a.Text);
		_swallowedUps.Add(vk);
		return true;
	}
	
	readonly byte[] _state = new byte[256];
	readonly StringBuilder _buf = new(8);
	
	/// <summary>
	/// Finds the character that a key types. With Caps Lock on, a letter key that would type a sign gives its capital letter.
	/// </summary>
	/// <param name="vk">Virtual key code.</param>
	/// <param name="scan">Scan code.</param>
	/// <param name="shift">Whether Shift is held.</param>
	/// <param name="hkl">Windows layout to use.</param>
	/// <returns>The character, or null when the key does not type exactly one visible character.</returns>
	char? CharFor(uint vk, uint scan, bool shift, IntPtr hkl){
		var c = CharFor(vk, scan, shift, _caps, hkl);
		if(_caps && !shift && c is { } ch && !char.IsLetter(ch) && CharFor(vk, scan, false, false, hkl) is { } plain && char.IsLetter(plain))
			return char.ToUpperInvariant(plain);
		return c;
	}
	
	/// <summary>
	/// Asks Windows which character a key types with the given modifiers.
	/// </summary>
	/// <param name="vk">Virtual key code.</param>
	/// <param name="scan">Scan code.</param>
	/// <param name="shift">Whether Shift is held.</param>
	/// <param name="caps">Whether Caps Lock is on.</param>
	/// <param name="hkl">Windows layout to use.</param>
	/// <returns>The character, or null when the key does not type exactly one visible character.</returns>
	char? CharFor(uint vk, uint scan, bool shift, bool caps, IntPtr hkl){
		Array.Clear(_state);
		if(shift){ _state[VK_SHIFT] = 0x80; _state[VK_LSHIFT] = 0x80; }
		if(caps) _state[VK_CAPITAL] = 0x01;
		_buf.Clear();
		int r = ToUnicodeEx(vk, scan, _state, _buf, _buf.Capacity, 4, hkl);
		if(r != 1) return null;
		char c = _buf[0];
		return(char.IsControl(c)) ? null : c;
	}
}