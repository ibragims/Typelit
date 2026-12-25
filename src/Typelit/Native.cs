using System.Runtime.InteropServices;
using System.Text;

namespace Typelit;

/// <summary>
/// Windows functions, structures and constants that Typelit uses, with helpers around them.
/// </summary>
static class Native
{
	public const int WH_KEYBOARD_LL = 13, WH_MOUSE_LL = 14;
	public const int WM_KEYDOWN = 0x0100, WM_SYSKEYDOWN = 0x0104;
	public const int WM_LBUTTONDOWN = 0x0201, WM_RBUTTONDOWN = 0x0204, WM_MBUTTONDOWN = 0x0207;
	
	public const uint VK_BACK = 0x08, VK_SHIFT = 0x10, VK_CONTROL = 0x11, VK_MENU = 0x12,
		VK_CAPITAL = 0x14, VK_ESCAPE = 0x1B, VK_NUMPAD0 = 0x60, VK_DIVIDE = 0x6F, VK_LSHIFT = 0xA0, VK_RSHIFT = 0xA1,
		VK_LCONTROL = 0xA2, VK_RCONTROL = 0xA3, VK_LMENU = 0xA4, VK_RMENU = 0xA5, VK_LWIN = 0x5B, VK_RWIN = 0x5C, VK_LEFT = 0x25, VK_RIGHT = 0x27;
	
	public const uint INPUT_KEYBOARD = 1, KEYEVENTF_EXTENDEDKEY = 0x0001, KEYEVENTF_KEYUP = 0x0002, KEYEVENTF_UNICODE = 0x0004;
	public const uint SPI_GETTHREADLOCALINPUTSETTINGS = 0x104E, SPI_SETTHREADLOCALINPUTSETTINGS = 0x104F;
	public const uint SPIF_UPDATEINIFILE = 1, SPIF_SENDCHANGE = 2;
	
	public static readonly IntPtr OurMarker = new(0x4B524C4B);
	
	/// <summary>
	/// Receives the events of a Windows hook.
	/// </summary>
	/// <param name="nCode">Hook code; a negative one must only be passed on.</param>
	/// <param name="wParam">Message identifier.</param>
	/// <param name="lParam">Address of the event data.</param>
	/// <returns>A non-zero value to hide the event, otherwise the result of the next hook.</returns>
	public delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);
	
	/// <summary>
	/// Native data of a keyboard hook event.
	/// </summary>
	[StructLayout(LayoutKind.Sequential)]
	public struct KBDLLHOOKSTRUCT { public uint vkCode, scanCode, flags, time; public IntPtr dwExtraInfo; }
	
	/// <summary>
	/// Native data of a simulated key event.
	/// </summary>
	[StructLayout(LayoutKind.Sequential)]
	public struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr dwExtraInfo; }
	
	/// <summary>
	/// Native data of a simulated mouse event. It is needed to give the union its full size.
	/// </summary>
	[StructLayout(LayoutKind.Sequential)]
	public struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo; }
	
	/// <summary>
	/// Native union of the event types that SendInput accepts.
	/// </summary>
	[StructLayout(LayoutKind.Explicit)]
	public struct InputUnion { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
	
	/// <summary>
	/// Native simulated input event.
	/// </summary>
	[StructLayout(LayoutKind.Sequential)]
	public struct INPUT { public uint type; public InputUnion u; }
	
	/// <summary>
	/// Installs a Windows hook.
	/// </summary>
	/// <param name="idHook">Type of the hook.</param>
	/// <param name="fn">Method that receives the events.</param>
	/// <param name="hMod">Module that contains the method.</param>
	/// <param name="threadId">Thread to watch, or zero for all threads.</param>
	/// <returns>Handle of the hook, or zero on failure.</returns>
	[DllImport("user32.dll", SetLastError = true)]
	public static extern IntPtr SetWindowsHookEx(int idHook, HookProc fn, IntPtr hMod, uint threadId);
	
	/// <summary>
	/// Removes a Windows hook.
	/// </summary>
	/// <param name="hhk">Handle of the hook.</param>
	/// <returns>True when the hook was removed.</returns>
	[DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr hhk);
	
	/// <summary>
	/// Passes an event on to the next hook.
	/// </summary>
	/// <param name="hhk">Handle of the current hook.</param>
	/// <param name="nCode">Hook code.</param>
	/// <param name="wParam">Message identifier.</param>
	/// <param name="lParam">Address of the event data.</param>
	/// <returns>The result of the next hook.</returns>
	[DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
	
	/// <summary>
	/// Finds a module loaded in this process.
	/// </summary>
	/// <param name="name">Name of the module, or null for the program itself.</param>
	/// <returns>Handle of the module, or zero when it is not loaded.</returns>
	[DllImport("kernel32.dll")] public static extern IntPtr GetModuleHandle(string? name);
	
	/// <summary>
	/// Simulates keyboard and mouse events.
	/// </summary>
	/// <param name="count">Number of events.</param>
	/// <param name="inputs">Events to send in order.</param>
	/// <param name="size">Size of one event in bytes.</param>
	/// <returns>Number of events that were sent.</returns>
	[DllImport("user32.dll", SetLastError = true)]
	public static extern uint SendInput(uint count, INPUT[] inputs, int size);
	
	/// <summary>
	/// Native description of the windows and the caret of a thread.
	/// </summary>
	[StructLayout(LayoutKind.Sequential)]
	struct GUITHREADINFO { public int cbSize, flags; public IntPtr hwndActive, hwndFocus, hwndCapture, hwndMenuOwner, hwndMoveSize, hwndCaret; public int left, top, right, bottom; }
	
	/// <summary>
	/// Reads which windows of a thread are active and focused.
	/// </summary>
	/// <param name="threadId">Thread to ask about.</param>
	/// <param name="info">Structure to fill; its size field must be set.</param>
	/// <returns>True when the information was read.</returns>
	[DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint threadId, ref GUITHREADINFO info);
	
	/// <summary>
	/// Finds the active window.
	/// </summary>
	/// <returns>Handle of the window, or zero when there is none.</returns>
	[DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
	
	/// <summary>
	/// Finds the thread and the process that a window belongs to.
	/// </summary>
	/// <param name="hWnd">Window to ask about.</param>
	/// <param name="pid">Receives the process identifier.</param>
	/// <returns>The thread identifier.</returns>
	[DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
	
	/// <summary>
	/// Finds the Windows layout of a thread.
	/// </summary>
	/// <param name="threadId">Thread to ask about.</param>
	/// <returns>Handle of the layout.</returns>
	[DllImport("user32.dll")] public static extern IntPtr GetKeyboardLayout(uint threadId);
	
	/// <summary>
	/// Reads the state of a key as of the last handled message.
	/// </summary>
	/// <param name="vk">Virtual key code.</param>
	/// <returns>Bit flags: the highest bit for a held key, the lowest for a key that is switched on.</returns>
	[DllImport("user32.dll")] public static extern short GetKeyState(int vk);
	
	/// <summary>
	/// Reads the state of a key at this moment.
	/// </summary>
	/// <param name="vk">Virtual key code.</param>
	/// <returns>A value whose highest bit is set while the key is held.</returns>
	[DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);
	
	/// <summary>
	/// Finds the characters that a key types.
	/// </summary>
	/// <param name="vk">Virtual key code.</param>
	/// <param name="scan">Scan code.</param>
	/// <param name="state">State of all 256 keys.</param>
	/// <param name="buf">Receives the characters.</param>
	/// <param name="bufSize">Size of the buffer.</param>
	/// <param name="flags">Options; 4 leaves the keyboard state of Windows unchanged.</param>
	/// <param name="hkl">Windows layout to use.</param>
	/// <returns>Number of characters, zero for none, or a negative value for a dead key.</returns>
	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	public static extern int ToUnicodeEx(uint vk, uint scan, byte[] state, StringBuilder buf, int bufSize, uint flags, IntPtr hkl);
	
	/// <summary>
	/// Reads a Windows setting.
	/// </summary>
	/// <param name="action">Setting to read.</param>
	/// <param name="uiParam">Extra value, depending on the setting.</param>
	/// <param name="pvParam">Receives the setting.</param>
	/// <param name="winIni">Whether to store and announce a change.</param>
	/// <returns>True on success.</returns>
	[DllImport("user32.dll", SetLastError = true)]
	public static extern bool SystemParametersInfo(uint action, uint uiParam, ref int pvParam, uint winIni);
	
	/// <summary>
	/// Changes a Windows setting.
	/// </summary>
	/// <param name="action">Setting to change.</param>
	/// <param name="uiParam">Extra value, depending on the setting.</param>
	/// <param name="pvParam">New value.</param>
	/// <param name="winIni">Whether to store and announce the change.</param>
	/// <returns>True on success.</returns>
	[DllImport("user32.dll", SetLastError = true)]
	public static extern bool SystemParametersInfo(uint action, uint uiParam, IntPtr pvParam, uint winIni);
	
	/// <summary>
	/// Frees an icon created by Windows.
	/// </summary>
	/// <param name="hIcon">Handle of the icon.</param>
	/// <returns>True when the icon was freed.</returns>
	[DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr hIcon);
	
	/// <summary>
	/// Reads the class name of a window.
	/// </summary>
	/// <param name="hWnd">Window to ask about.</param>
	/// <param name="buf">Receives the name.</param>
	/// <param name="max">Size of the buffer.</param>
	/// <returns>Length of the name, or zero on failure.</returns>
	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	static extern int GetClassName(IntPtr hWnd, StringBuilder buf, int max);
	
	/// <summary>
	/// Returns the class name of a window.
	/// </summary>
	/// <param name="hwnd">Window to ask about.</param>
	/// <returns>The name, or an empty string when it cannot be read.</returns>
	public static string ClassName(IntPtr hwnd){
		if(hwnd == IntPtr.Zero) return "";
		var sb = new StringBuilder(128);
		return(GetClassName(hwnd, sb, sb.Capacity) > 0) ? sb.ToString() : "";
	}
	
	/// <summary>
	/// Changes how Windows draws the frame of a window.
	/// </summary>
	/// <param name="hwnd">Window to change.</param>
	/// <param name="attr">Attribute to change.</param>
	/// <param name="value">New value.</param>
	/// <param name="size">Size of the value in bytes.</param>
	/// <returns>Zero on success, otherwise an error code.</returns>
	[DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
	
	/// <summary>
	/// Gives a control another visual style.
	/// </summary>
	/// <param name="hwnd">Control to change.</param>
	/// <param name="app">Name of the style, or null for the default one.</param>
	/// <param name="idList">Classes to use instead of the default ones, or null.</param>
	/// <returns>Zero on success, otherwise an error code.</returns>
	[DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] public static extern int SetWindowTheme(IntPtr hwnd, string? app, string? idList);
	
	/// <summary>
	/// Releases the mouse from the window that has captured it.
	/// </summary>
	/// <returns>True on success.</returns>
	[DllImport("user32.dll")] public static extern bool ReleaseCapture();
	
	/// <summary>
	/// Sends a message to a window and waits until it is handled.
	/// </summary>
	/// <param name="hWnd">Window that receives the message.</param>
	/// <param name="msg">Message identifier.</param>
	/// <param name="wParam">First value of the message.</param>
	/// <param name="lParam">Second value of the message.</param>
	/// <returns>Result of the message.</returns>
	[DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
	
	/// <summary>
	/// Finds the active window and its Windows layout.
	/// </summary>
	/// <param name="hwnd">Receives the window.</param>
	/// <param name="pid">Receives the process identifier of the window.</param>
	/// <returns>Handle of the Windows layout.</returns>
	public static IntPtr ForegroundLayout(out IntPtr hwnd, out uint pid){
		hwnd = GetForegroundWindow();
		var tid = GetWindowThreadProcessId(hwnd, out pid);
		return GetKeyboardLayout(tid);
	}
	
	/// <summary>
	/// Writes a Windows layout in the form used as a key in the settings.
	/// </summary>
	/// <param name="hkl">Windows layout.</param>
	/// <returns>The handle as a hexadecimal number.</returns>
	public static string HklKey(IntPtr hkl) =>((ulong)hkl.ToInt64()).ToString("X");
	
	/// <summary>
	/// Reads the languages that the user has added in the Windows settings.
	/// </summary>
	/// <returns>Language tags such as en-US, or null when the list cannot be read.</returns>
	public static HashSet<string>? UserLanguageTags(){
		try
		{
			using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Control Panel\International\User Profile");
			return(key?.GetValue("Languages") is string[] { Length: > 0 } tags) ? tags.ToHashSet(StringComparer.OrdinalIgnoreCase) : null;
		}
		catch { return null; }
	}
	
	/// <summary>
	/// Tells whether a Windows layout belongs to a language in the user's list.
	/// </summary>
	/// <param name="hkl">Windows layout to check.</param>
	/// <param name="tags">Language tags of the user, or null when they are unknown.</param>
	/// <returns>True when the language is in the list, or when that cannot be determined.</returns>
	public static bool IsUserLayout(IntPtr hkl, HashSet<string>? tags){
		if(tags == null) return true;
		try { return tags.Contains(new System.Globalization.CultureInfo((int)((ulong)hkl.ToInt64() & 0xFFFF)).Name); }
		catch { return true; }
	}
	
	/// <summary>
	/// Lists the Windows layouts that the user can switch to.
	/// </summary>
	/// <returns>Layouts of the user's languages, or all installed layouts when none of them match.</returns>
	public static List<InputLanguage> UserLayouts(){
		var all = InputLanguage.InstalledInputLanguages.Cast<InputLanguage>().ToList();
		var tags = UserLanguageTags();
		var mine = all.Where(l => IsUserLayout(l.Handle, tags)).ToList();
		return(mine.Count > 0) ? mine : all;
	}
	
	/// <summary>
	/// Creates a simulated key event with the mark by which Typelit recognizes its own input.
	/// </summary>
	/// <param name="vk">Virtual key code, or zero for a character.</param>
	/// <param name="scan">Scan code or Unicode character.</param>
	/// <param name="flags">Event flags.</param>
	/// <returns>The event.</returns>
	static INPUT Key(ushort vk, ushort scan, uint flags) => new()
	{
		type = INPUT_KEYBOARD,
		u = new InputUnion { ki = new KEYBDINPUT { wVk = vk, wScan = scan, dwFlags = flags, dwExtraInfo = OurMarker } }
	};
	
	/// <summary>
	/// Replaces the letters before the caret in the active window. Windows 11 Notepad can turn several letters sent after a Backspace into copies of the last one, so there the new letters go in first and the old ones are deleted behind them.
	/// </summary>
	/// <param name="backspaces">Number of letters to delete before the caret.</param>
	/// <param name="text">Text to insert in their place.</param>
	public static void SendText(int backspaces, string text){
		var list = new List<INPUT>();
		if(backspaces > 0 && text.Length > 1 && FocusedClassName() == "RichEditD2DPT"){
			var steps = new System.Globalization.StringInfo(text).LengthInTextElements;
			var heldShifts = new[] { VK_LSHIFT, VK_RSHIFT }.Where(vk => GetAsyncKeyState((int)vk) < 0).ToList();
			AddText(list, text);
			foreach(var vk in heldShifts) list.Add(Key((ushort)vk, 0, KEYEVENTF_KEYUP));
			AddPresses(list, VK_LEFT, steps, KEYEVENTF_EXTENDEDKEY);
			AddPresses(list, VK_BACK, backspaces);
			AddPresses(list, VK_RIGHT, steps, KEYEVENTF_EXTENDEDKEY);
			foreach(var vk in heldShifts) list.Add(Key((ushort)vk, 0, 0));
		}
		else
		{
			AddPresses(list, VK_BACK, backspaces);
			AddText(list, text);
		}
		if(list.Count > 0) SendInput((uint)list.Count, list.ToArray(), Marshal.SizeOf<INPUT>());
	}
	
	/// <summary>
	/// Adds repeated presses of one key.
	/// </summary>
	/// <param name="list">Events to extend.</param>
	/// <param name="vk">Virtual key code.</param>
	/// <param name="count">Number of presses.</param>
	/// <param name="flags">Extra event flags of the key.</param>
	static void AddPresses(List<INPUT> list, uint vk, int count, uint flags = 0){
		for(int i = 0; i < count; i++){
			list.Add(Key((ushort)vk, 0, flags));
			list.Add(Key((ushort)vk, 0, flags | KEYEVENTF_KEYUP));
		}
	}
	
	/// <summary>
	/// Adds the presses that type a text as Unicode characters.
	/// </summary>
	/// <param name="list">Events to extend.</param>
	/// <param name="text">Text to type.</param>
	static void AddText(List<INPUT> list, string text){
		foreach(var ch in text){
			list.Add(Key(0, ch, KEYEVENTF_UNICODE));
			list.Add(Key(0, ch, KEYEVENTF_UNICODE | KEYEVENTF_KEYUP));
		}
	}
	
	/// <summary>
	/// Finds the class name of the control that has the keyboard focus in the active window.
	/// </summary>
	/// <returns>The class name, or an empty string when Windows does not report the control.</returns>
	static string FocusedClassName(){
		var info = new GUITHREADINFO { cbSize = Marshal.SizeOf<GUITHREADINFO>() };
		return(GetGUIThreadInfo(GetWindowThreadProcessId(GetForegroundWindow(), out _), ref info)) ? ClassName(info.hwndFocus) : "";
	}
	
	/// <summary>
	/// Presses and releases a key together with Ctrl in the active window.
	/// </summary>
	/// <param name="vk">Virtual key code.</param>
	public static void SendCtrlKey(ushort vk){
		var arr = new[]
		{
			Key((ushort)VK_CONTROL, 0, 0), Key(vk, 0, 0), Key(vk, 0, KEYEVENTF_KEYUP), Key((ushort)VK_CONTROL, 0, KEYEVENTF_KEYUP)
		};
		SendInput((uint)arr.Length, arr, Marshal.SizeOf<INPUT>());
	}
	
	public static bool PerAppInputEnabled
	{
		get { int v = 0; SystemParametersInfo(SPI_GETTHREADLOCALINPUTSETTINGS, 0, ref v, 0); return v != 0; }
		set => SystemParametersInfo(SPI_SETTHREADLOCALINPUTSETTINGS, 0,(value) ? 1 : 0, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
	}
}