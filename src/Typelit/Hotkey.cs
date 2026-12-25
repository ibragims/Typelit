namespace Typelit;

/// <summary>
/// A key combination that controls Typelit.
/// </summary>
/// <param name="Ctrl">Whether Ctrl must be held.</param>
/// <param name="Alt">Whether Alt must be held.</param>
/// <param name="Shift">Whether Shift must be held.</param>
/// <param name="Win">Whether the Windows key must be held.</param>
/// <param name="Key">Main key, or no key when the combination is not set.</param>
public readonly record struct Hotkey(bool Ctrl, bool Alt, bool Shift, bool Win, Keys Key){
	public static readonly Hotkey None = default;
	
	public bool IsSet => Key != Keys.None;
	
	/// <summary>
	/// Tells whether a key press is exactly this combination. Both keys that can carry the backslash count as the same key.
	/// </summary>
	/// <param name="vk">Virtual key code of the pressed key.</param>
	/// <param name="ctrl">Whether Ctrl is held.</param>
	/// <param name="alt">Whether Alt is held.</param>
	/// <param name="shift">Whether Shift is held.</param>
	/// <param name="win">Whether the Windows key is held.</param>
	/// <returns>True when the combination is set and the press matches it.</returns>
	public bool Matches(uint vk, bool ctrl, bool alt, bool shift, bool win) =>
		IsSet && OneBackslash(Key) == OneBackslash((Keys)vk) && Ctrl == ctrl && Alt == alt && Shift == shift && Win == win;
	
	/// <summary>
	/// Replaces the additional backslash key of European keyboards with the ordinary one, because both have the same name in the settings.
	/// </summary>
	/// <param name="k">Key to replace.</param>
	/// <returns>The ordinary backslash key for either of them, otherwise the same key.</returns>
	static Keys OneBackslash(Keys k) =>(k == Keys.OemBackslash) ? Keys.OemPipe : k;
	
	/// <summary>
	/// Tells whether a key only modifies other keys.
	/// </summary>
	/// <param name="k">Key to check.</param>
	/// <returns>True for Ctrl, Shift, Alt and the Windows key, left or right.</returns>
	public static bool IsModifier(Keys k) => k is Keys.ControlKey or Keys.LControlKey or Keys.RControlKey
		or Keys.ShiftKey or Keys.LShiftKey or Keys.RShiftKey or Keys.Menu or Keys.LMenu or Keys.RMenu or Keys.LWin or Keys.RWin;
	
	/// <summary>
	/// Tells whether a combination can be used without getting in the way of typing.
	/// </summary>
	/// <param name="h">Combination to check.</param>
	/// <returns>True when it has a main key and either Ctrl, Alt or Win, or a key that types nothing, such as F1.</returns>
	public static bool Allowed(Hotkey h) =>
		h.IsSet && !IsModifier(h.Key) &&(h.Ctrl || h.Alt || h.Win || h.Key is >= Keys.F1 and <= Keys.F24 or Keys.Scroll or Keys.Pause);
	
	/// <summary>
	/// Writes the combination in the form that settings store and windows show.
	/// </summary>
	/// <returns>Text such as Ctrl+Alt+K, or an empty string when the combination is not set.</returns>
	public override string ToString(){
		if(!IsSet) return "";
		var parts = new List<string>();
		if(Ctrl) parts.Add("Ctrl");
		if(Alt) parts.Add("Alt");
		if(Shift) parts.Add("Shift");
		if(Win) parts.Add("Win");
		parts.Add(KeyName(Key));
		return string.Join("+", parts);
	}
	
	/// <summary>
	/// Names a key the way it is written in a combination.
	/// </summary>
	/// <param name="k">Key to name.</param>
	/// <returns>The character on the key or its name.</returns>
	static string KeyName(Keys k) => k switch
	{
		>= Keys.D0 and <= Keys.D9 =>((char)('0' +(k - Keys.D0))).ToString(),
		Keys.Scroll => "Scroll Lock",
		Keys.Pause => "Pause",
		Keys.Oemtilde => "`",
		Keys.OemMinus => "-",
		Keys.Oemplus => "=",
		Keys.OemOpenBrackets => "[",
		Keys.OemCloseBrackets => "]",
		Keys.OemSemicolon => ";",
		Keys.OemQuotes => "'",
		Keys.Oemcomma => ",",
		Keys.OemPeriod => ".",
		Keys.OemQuestion => "/",
		Keys.OemBackslash or Keys.OemPipe => "\\",
		_ => k.ToString(),
	};
	
	/// <summary>
	/// Reads a combination from its text form.
	/// </summary>
	/// <param name="text">Text such as Ctrl+Alt+K.</param>
	/// <returns>The combination, or an unset one when the text is empty or not allowed as a combination.</returns>
	public static Hotkey Parse(string? text){
		if(string.IsNullOrWhiteSpace(text)) return None;
		bool ctrl = false, alt = false, shift = false, win = false;
		Keys key = Keys.None;
		var parts = text.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
		foreach(var p in parts){
			switch(p.ToLowerInvariant()){
				case "ctrl": ctrl = true; continue;
				case "alt": alt = true; continue;
				case "shift": shift = true; continue;
				case "win": win = true; continue;
			}
			key = ParseKey(p);
		}
		if(text.EndsWith("++")) key = Keys.Oemplus;
		var h = new Hotkey(ctrl, alt, shift, win, key);
		return(Allowed(h)) ? h : None;
	}
	
	/// <summary>
	/// Reads the main key of a combination from its name.
	/// </summary>
	/// <param name="p">Character on the key or its name.</param>
	/// <returns>The key, or no key when the name is unknown.</returns>
	static Keys ParseKey(string p){
		if(p.Length == 1 && char.IsDigit(p[0])) return Keys.D0 +(p[0] - '0');
		if(p.Equals("Scroll Lock", StringComparison.OrdinalIgnoreCase)) return Keys.Scroll;
		var symbol = p switch
		{
			"`" => Keys.Oemtilde,
			"-" => Keys.OemMinus,
			"=" => Keys.Oemplus,
			"[" => Keys.OemOpenBrackets,
			"]" => Keys.OemCloseBrackets,
			";" => Keys.OemSemicolon,
			"'" => Keys.OemQuotes,
			"," => Keys.Oemcomma,
			"." => Keys.OemPeriod,
			"/" => Keys.OemQuestion,
			"\\" => Keys.OemPipe,
			_ => Keys.None,
		};
		if(symbol != Keys.None) return symbol;
		return(Enum.TryParse<Keys>(p, true, out var k)) ? k : Keys.None;
	}
}