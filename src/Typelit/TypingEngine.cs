namespace Typelit;

/// <summary>
/// What to do with a key press in the active window.
/// </summary>
/// <param name="Swallow">Whether the key press must not reach the window.</param>
/// <param name="Backspaces">Number of characters to delete before the caret.</param>
/// <param name="Text">Text to insert in their place.</param>
public readonly record struct EngineAction(bool Swallow, int Backspaces, string Text){
	public static readonly EngineAction Pass = new(false, 0, "");
}

/// <summary>
/// Follows the letters as they are typed and decides how the text in the active window must change.
/// </summary>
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
	
	/// <summary>
	/// Switches to another language and drops the unfinished combination when it differs from the current one.
	/// </summary>
	/// <param name="layout">Language to use, or null to stay out of the typing.</param>
	public void SetLayout(Layout? layout){
		if(!ReferenceEquals(layout, Layout)) Reset();
		Layout = layout;
	}
	
	/// <summary>
	/// Forgets the unfinished combination and the word before it.
	/// </summary>
	public void Reset(){ _src = ""; _out = ""; _before = ""; }
	
	/// <summary>
	/// Lists what the unfinished combination can still become, shortest first and without combinations switched off for this word.
	/// </summary>
	/// <returns>Up to four pairs of the letters still to type and the resulting letter.</returns>
	public IReadOnlyList<(string More, string Result)> Continuations(){
		if(Layout == null || _src.Length == 0) return Array.Empty<(string, string)>();
		return Layout.EffectiveRules.Where(r => r.Source.Length > _src.Length && r.Source.StartsWith(_src,(Layout.ExactCase) ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase)).Where(r => !Learned.Contains(_before.ToLowerInvariant() + r.Source.ToLowerInvariant())).OrderBy(r => r.Source.Length).ThenBy(r => r.Source, StringComparer.Ordinal).Select(r =>(r.Source[_src.Length..], r.Result)).Take(4).ToList();
	}
	
	/// <summary>
	/// Tells whether the user has switched off a combination in the current word.
	/// </summary>
	/// <param name="src">Combination to check.</param>
	/// <returns>True when the word up to and including the combination is among the learned words.</returns>
	bool Blocked(string src) => Learned.Count > 0 && Learned.Contains((_before + src).ToLowerInvariant());
	
	/// <summary>
	/// Handles a typed character: extends the unfinished combination, starts a new one or lets the character through.
	/// </summary>
	/// <param name="c">Typed character.</param>
	/// <param name="capsLock">Whether Caps Lock is on.</param>
	/// <returns>The change to make in the active window.</returns>
	public EngineAction OnChar(char c, bool capsLock){
		if(Layout == null){ Reset(); return EngineAction.Pass; }
		_caps = capsLock;
		var s2 = _src + c;
		if(_src.Length > 0 && Layout.IsPrefix(s2, capsLock) && !Blocked(s2)) return Replace(s2);
		
		var before =(char.IsLetter(c) || Layout.IsPrefix(c.ToString(), capsLock)) ? _before + _src : "";
		Reset();
		_before = before;
		var one = c.ToString();
		if(!Layout.IsPrefix(one, capsLock)){
			_before =(char.IsLetter(c)) ? _before + c : "";
			return EngineAction.Pass;
		}
		return Replace(one);
	}
	
	/// <summary>
	/// Makes the given text the unfinished combination and works out the smallest change to the letters already on the screen.
	/// </summary>
	/// <param name="newSrc">Latin letters of the combination.</param>
	/// <returns>The change to make in the active window.</returns>
	EngineAction Replace(string newSrc){
		var newOut = Layout!.Translate(newSrc, _caps);
		int common = 0;
		while(common < _out.Length && common < newOut.Length && _out[common] == newOut[common]) common++;
		var action = new EngineAction(true, _out.Length - common, newOut[common..]);
		_src = newSrc;
		_out = newOut;
		return action;
	}
	
	/// <summary>
	/// Handles Escape: undoes the unfinished combination. A single key gives the text that its rule sets for Escape, or else the key itself, and the letters of a longer combination are converted one by one and reported as learned.
	/// </summary>
	/// <returns>The change to make in the active window, or no change when there is nothing to undo.</returns>
	public EngineAction OnEscape(){
		if(Layout == null || _src.Length == 0){ Reset(); return EngineAction.Pass; }
		string text;
		if(_src.Length == 1){
			var rule = Layout.Find(_src, _caps);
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