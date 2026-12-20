namespace Typelit;

public readonly record struct EngineAction(bool Swallow, int Backspaces, string Text)
{
    public static readonly EngineAction Pass = new(false, 0, "");
}

public sealed class TypingEngine
{
    string _src = "";
    string _out = "";
    string _before = "";
    bool _caps;

    public ISet<string> Learned { get; set; } = new HashSet<string>();
    public event Action<string>? Learn;

    public Layout? Layout { get; private set; }
    public string PendingSource => _src;

    public void SetLayout(Layout? layout)
    {
        if (!ReferenceEquals(layout, Layout)) Reset();
        Layout = layout;
    }

    public void Reset() { _src = ""; _out = ""; _before = ""; }

    public IReadOnlyList<(string More, string Result)> Continuations()
    {
        if (Layout == null || _src.Length == 0) return Array.Empty<(string, string)>();
        return Layout.EffectiveRules
            .Where(r => r.Source.Length > _src.Length && r.Source.StartsWith(_src, Layout.ExactCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase))
            .Where(r => !Learned.Contains(_before.ToLowerInvariant() + r.Source.ToLowerInvariant()))
            .OrderBy(r => r.Source.Length).ThenBy(r => r.Source, StringComparer.Ordinal)
            .Select(r => (r.Source[_src.Length..], r.Result))
            .Take(4)
            .ToList();
    }

    bool Blocked(string src) => Learned.Count > 0 && Learned.Contains((_before + src).ToLowerInvariant());

    public EngineAction OnChar(char c, bool capsLock)
    {
        if (Layout == null) { Reset(); return EngineAction.Pass; }
        _caps = capsLock;
        var s2 = _src + c;
        if (_src.Length > 0 && Layout.IsPrefix(s2) && !Blocked(s2)) return Replace(s2);

        var before = char.IsLetter(c) || Layout.IsPrefix(c.ToString()) ? _before + _src : "";
        Reset();
        _before = before;
        var one = c.ToString();
        if (!Layout.IsPrefix(one))
        {
            _before = char.IsLetter(c) ? _before + c : "";
            return EngineAction.Pass;
        }
        return Replace(one);
    }

    EngineAction Replace(string newSrc)
    {
        var newOut = Layout!.Translate(newSrc, _caps);
        int common = 0;
        while (common < _out.Length && common < newOut.Length && _out[common] == newOut[common]) common++;
        var action = new EngineAction(true, _out.Length - common, newOut[common..]);
        _src = newSrc;
        _out = newOut;
        return action;
    }

    public EngineAction OnEscape()
    {
        if (Layout == null || _src.Length == 0) { Reset(); return EngineAction.Pass; }
        string text;
        if (_src.Length == 1)
        {
            var rule = Layout.Find(_src);
            text = rule?.EscapeResult ?? _src;
        }
        else
        {
            text = string.Concat(_src.Select(ch => Layout.Translate(ch.ToString(), _caps)));
            Learn?.Invoke((_before + _src).ToLowerInvariant());
        }
        var action = new EngineAction(true, _out.Length, text);
        Reset();
        return action;
    }
}
