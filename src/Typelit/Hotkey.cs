namespace Typelit;

public readonly record struct Hotkey(bool Ctrl, bool Alt, bool Shift, bool Win, Keys Key)
{
    public static readonly Hotkey None = default;

    public bool IsSet => Key != Keys.None;

    public bool Matches(uint vk, bool ctrl, bool alt, bool shift, bool win) =>
        IsSet && (uint)Key == vk && Ctrl == ctrl && Alt == alt && Shift == shift && Win == win;

    public static bool IsModifier(Keys k) => k is Keys.ControlKey or Keys.LControlKey or Keys.RControlKey
        or Keys.ShiftKey or Keys.LShiftKey or Keys.RShiftKey or Keys.Menu or Keys.LMenu or Keys.RMenu or Keys.LWin or Keys.RWin;

    public static bool Allowed(Hotkey h) =>
        h.IsSet && !IsModifier(h.Key) && (h.Ctrl || h.Alt || h.Win || h.Key is >= Keys.F1 and <= Keys.F24 or Keys.Scroll or Keys.Pause);

    public override string ToString()
    {
        if (!IsSet) return "";
        var parts = new List<string>();
        if (Ctrl) parts.Add("Ctrl");
        if (Alt) parts.Add("Alt");
        if (Shift) parts.Add("Shift");
        if (Win) parts.Add("Win");
        parts.Add(KeyName(Key));
        return string.Join("+", parts);
    }

    static string KeyName(Keys k) => k switch
    {
        >= Keys.D0 and <= Keys.D9 => ((char)('0' + (k - Keys.D0))).ToString(),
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

    public static Hotkey Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return None;
        bool ctrl = false, alt = false, shift = false, win = false;
        Keys key = Keys.None;
        var parts = text.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        foreach (var p in parts)
        {
            switch (p.ToLowerInvariant())
            {
                case "ctrl": ctrl = true; continue;
                case "alt": alt = true; continue;
                case "shift": shift = true; continue;
                case "win": win = true; continue;
            }
            key = ParseKey(p);
        }
        if (text.EndsWith("++")) key = Keys.Oemplus;
        var h = new Hotkey(ctrl, alt, shift, win, key);
        return Allowed(h) ? h : None;
    }

    static Keys ParseKey(string p)
    {
        if (p.Length == 1 && char.IsDigit(p[0])) return Keys.D0 + (p[0] - '0');
        if (p.Equals("Scroll Lock", StringComparison.OrdinalIgnoreCase)) return Keys.Scroll;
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
            "\\" => Keys.OemBackslash,
            _ => Keys.None,
        };
        if (symbol != Keys.None) return symbol;
        return Enum.TryParse<Keys>(p, true, out var k) ? k : Keys.None;
    }
}
