using System.Text;

namespace Typelit;

/// <summary>
/// One rule of a language: what is typed and which letter it gives.
/// </summary>
public sealed class Rule
{
	public string Source { get; set; } = "";
	public string Result { get; set; } = "";
	public string? EscapeResult { get; set; }
	public string Keyboard { get; set; } = "";
}

/// <summary>
/// A language that turns Latin letters into another alphabet, loaded from an .lzu file.
/// </summary>
public sealed class Layout
{
	public static readonly string[] Keyboards = { "AZERTY", "QWERTY", "QWERTZ" };
	const string Fallback = "QWERTY";
	
	public string Name { get; set; } = "";
	public string Code { get; set; } = "";
	public string FilePath { get; set; } = "";
	public bool ExactCase { get; set; }
	public List<(string Typed, string Letter)> Combos { get; } = new();
	public List<Rule> Rules { get; } = new();
	public string Keyboard { get; private set; } = "";
	public List<Rule> EffectiveRules { get; private set; } = new();
	
	Dictionary<string, Rule> _map = new();
	HashSet<string> _prefixes = new();
	int _maxLen = 1;
	readonly Dictionary<string, Layout> _variants = new();
	
	public string FileName => Path.GetFileName(FilePath);
	
	/// <summary>
	/// Converts letters to lower case and leaves other characters unchanged.
	/// </summary>
	/// <param name="s">Text to convert.</param>
	/// <returns>The converted text.</returns>
	public static string Norm(string s){
		var sb = new StringBuilder(s.Length);
		foreach(var c in s) sb.Append((char.IsLetter(c)) ? char.ToLowerInvariant(c) : c);
		return sb.ToString();
	}
	
	/// <summary>
	/// Chooses the keyboard section whose rules apply to a keyboard.
	/// </summary>
	/// <param name="keyboard">Keyboard kind, or an empty string when it is unknown.</param>
	/// <returns>The keyboard itself when it has rules of its own, otherwise QWERTY.</returns>
	public string SectionFor(string keyboard) =>
		(keyboard.Length > 0 && Rules.Any(r => r.Keyboard == keyboard)) ? keyboard : Fallback;
	
	/// <summary>
	/// Returns the variant of this language for a keyboard and remembers it until the rules change.
	/// </summary>
	/// <param name="keyboard">Keyboard kind; an unknown one gives the general variant.</param>
	/// <returns>The language with the rules for that keyboard in effect.</returns>
	public Layout ForKeyboard(string keyboard){
		keyboard =(Keyboards.Contains(keyboard)) ? keyboard : "";
		if(_variants.TryGetValue(keyboard, out var v)) return v;
		v = new Layout { Name = Name, Code = Code, FilePath = FilePath, ExactCase = ExactCase, Keyboard = keyboard };
		v.Rules.AddRange(Rules);
		v.Combos.AddRange(Combos);
		v.Rebuild();
		_variants[keyboard] = v;
		return v;
	}
	
	/// <summary>
	/// Recalculates the rules in effect and the lookup tables after the rules have changed. Rules for the keyboard win over general rules with the same letters.
	/// </summary>
	public void Rebuild(){
		_variants.Clear();
		var section = SectionFor(Keyboard);
		EffectiveRules = Rules.Where(r => r.Keyboard == section).Concat(Rules.Where(r => r.Keyboard.Length == 0)).Where(r => !string.IsNullOrEmpty(r.Source) && !string.IsNullOrEmpty(r.Result)).ToList();
		_map = new();
		_prefixes = new();
		_maxLen = 1;
		foreach(var r in EffectiveRules){
			var k = Key(r.Source);
			if(!_map.TryAdd(k, r)) continue;
			for(int i = 1; i <= k.Length; i++) _prefixes.Add(k[..i]);
			_maxLen = Math.Max(_maxLen, k.Length);
		}
		EffectiveRules = _map.Values.ToList();
	}
	
	/// <summary>
	/// Converts typed text to the form used in the lookup tables.
	/// </summary>
	/// <param name="s">Typed text.</param>
	/// <returns>The same text when case matters in this language, otherwise the text in lower case.</returns>
	string Key(string s) =>(ExactCase) ? s : Norm(s);
	
	/// <summary>
	/// Undoes the effect of Caps Lock when case matters in this language, so that a key gives the same letter with Caps Lock on and off.
	/// </summary>
	/// <param name="s">Typed text.</param>
	/// <param name="capsLock">Whether Caps Lock is on.</param>
	/// <returns>The text as it would be without Caps Lock, or the same text when case does not matter.</returns>
	string WithoutCaps(string s, bool capsLock) =>
		(ExactCase && capsLock) ? string.Concat(s.Select(c =>(char.IsUpper(c)) ? char.ToLowerInvariant(c) : char.ToUpperInvariant(c))) : s;
	
	/// <summary>
	/// Tells whether a rule starts with the typed text or equals it.
	/// </summary>
	/// <param name="src">Typed text.</param>
	/// <param name="capsLock">Whether Caps Lock is on.</param>
	/// <returns>True when the text is, or can still become, a combination.</returns>
	public bool IsPrefix(string src, bool capsLock = false) => _prefixes.Contains(Key(WithoutCaps(src, capsLock))) ||(ExactCase && _prefixes.Contains(Norm(src)));
	
	/// <summary>
	/// Finds the rule for a complete combination. When case matters and there is no exact match, the lower-case rule is used.
	/// </summary>
	/// <param name="src">Typed combination.</param>
	/// <param name="capsLock">Whether Caps Lock is on.</param>
	/// <returns>The rule, or null when there is none.</returns>
	public Rule? Find(string src, bool capsLock = false) =>
		(_map.TryGetValue(Key(WithoutCaps(src, capsLock)), out var r)) ? r : (ExactCase && _map.TryGetValue(Norm(src), out r)) ? r : null;
	
	/// <summary>
	/// Converts Latin text to the alphabet of this language, always taking the longest matching combination.
	/// </summary>
	/// <param name="src">Text to convert.</param>
	/// <param name="capsLock">Whether Caps Lock is on. It also gives capitals for combinations that start with a sign, and does not change the letters when case matters.</param>
	/// <returns>The converted text; characters without a rule stay as they are.</returns>
	public string Translate(string src, bool capsLock = false){
		var sb = new StringBuilder();
		int i = 0;
		while(i < src.Length){
			bool matched = false;
			for(int len = Math.Min(_maxLen, src.Length - i); len >= 1; len--){
				var piece = src.Substring(i, len);
				var rule = Find(piece, capsLock);
				if(rule == null) continue;
				sb.Append((ExactCase) ? rule.Result : ApplyCase(rule.Result, piece, capsLock));
				i += len;
				matched = true;
				break;
			}
			if(!matched){ sb.Append(src[i]); i++; }
		}
		return sb.ToString();
	}
	
	/// <summary>
	/// Gives a letter the case of the combination that was typed for it. The Armenian և has no capital of its own and becomes Եվ or ԵՎ, and the palochka Ӏ stays a capital, as it is written in every word.
	/// </summary>
	/// <param name="result">Letter or letters from the rule.</param>
	/// <param name="piece">Combination as it was typed.</param>
	/// <param name="capsLock">Whether Caps Lock is on. It makes all letters of the result capitals when a single key gives several letters, and changes the case when the combination starts with a sign.</param>
	/// <returns>The result in the matching case.</returns>
	public static string ApplyCase(string result, string piece, bool capsLock){
		if(result.Length == 0) return result;
		char first = piece[0];
		if(char.IsLetter(first)){
			if(char.IsUpper(first)){
				bool allUpper =(piece.Length > 1 || capsLock) && piece.All(c => !char.IsLetter(c) || char.IsUpper(c));
				if(result == "և") return(allUpper) ? "ԵՎ" : "Եվ";
				return(allUpper) ? result.ToUpperInvariant() : char.ToUpperInvariant(result[0]) + result[1..];
			}
			return result;
		}
		if(capsLock && result.Length == 1 && char.IsLetter(result[0]) && result != "Ӏ")
			return(char.IsUpper(result[0])) ? result.ToLowerInvariant() : result.ToUpperInvariant();
		return result;
	}
	
	/// <summary>
	/// Converts text in the alphabet of this language back to Latin letters, using the shortest combination for each letter.
	/// </summary>
	/// <param name="text">Text to convert.</param>
	/// <returns>The Latin text; characters without a rule stay as they are.</returns>
	public string Reverse(string text){
		var back = new Dictionary<string, string>();
		foreach(var r in EffectiveRules){
			if(!back.TryGetValue(r.Result, out var cur) || r.Source.Length < cur.Length)
				back[r.Result] = r.Source;
		}
		var sb = new StringBuilder();
		foreach(var c in text){
			var s = c.ToString();
			if(back.TryGetValue(s, out var src)){ sb.Append(src); continue; }
			if(ExactCase){ sb.Append(c); continue; }
			var lower = char.ToLowerInvariant(c).ToString();
			if(lower != s && back.TryGetValue(lower, out src) && src.Length > 0 && char.IsLetter(src[0])){
				sb.Append(char.ToUpperInvariant(src[0])).Append(src[1..]);
				continue;
			}
			sb.Append(c);
		}
		return sb.ToString();
	}
	
	/// <summary>
	/// Loads a language from an .lzu file. Lines that are not valid rules are skipped, a result may contain spaces, text after // at the end of a rule is ignored, and a missing name or code is derived from the file name or the name.
	/// </summary>
	/// <param name="path">Path of the file.</param>
	/// <returns>The loaded language, ready to use.</returns>
	public static Layout Load(string path){
		var layout = new Layout { FilePath = path };
		string section = "";
		foreach(var raw in File.ReadAllLines(path, Encoding.UTF8)){
			var line = raw.Trim();
			if(line.Length == 0 || line.StartsWith("//")) continue;
			if(line.StartsWith("#Name ", StringComparison.OrdinalIgnoreCase)){ layout.Name = line[6..].Trim(); continue; }
			if(line.StartsWith("#Code ", StringComparison.OrdinalIgnoreCase)){ layout.Code = line[6..].Trim(); continue; }
			if(line.StartsWith("#Case ", StringComparison.OrdinalIgnoreCase)){ layout.ExactCase = line[6..].Trim().Equals("exact", StringComparison.OrdinalIgnoreCase); continue; }
			if(line.StartsWith("#Combos ", StringComparison.OrdinalIgnoreCase)){
				foreach(var pair in line[8..].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
					if(pair.IndexOf('=') is > 0 and var at && at < pair.Length - 1) layout.Combos.Add((pair[..at], pair[(at + 1)..]));
				continue;
			}
			if(line.Length > 2 && line[0] == '[' && line[^1] == ']'){
				var name = line[1..^1].Trim().ToUpperInvariant();
				section =(Keyboards.Contains(name)) ? name : "";
				continue;
			}
			var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
			if(parts.Length < 3 || parts[1] != "=") continue;
			var rest = parts.Skip(3).TakeWhile(p => !p.StartsWith("//")).ToList();
			var rule = new Rule { Source = parts[0], Result = string.Join(' ', rest.TakeWhile(p => p != "|").Prepend(parts[2])), Keyboard = section };
			var escape = string.Join(' ', rest.SkipWhile(p => p != "|").Skip(1));
			if(escape.Length > 0) rule.EscapeResult = escape;
			layout.Rules.Add(rule);
		}
		if(string.IsNullOrWhiteSpace(layout.Name)) layout.Name = Path.GetFileNameWithoutExtension(path);
		if(string.IsNullOrWhiteSpace(layout.Code))
			layout.Code = new string(layout.Name.Where(char.IsLetter).Take(2).ToArray()).ToUpperInvariant();
		layout.Rebuild();
		return layout;
	}
	
	/// <summary>
	/// Writes the language to an .lzu file and makes that file its own.
	/// </summary>
	/// <param name="path">Path of the file, which is replaced when it exists.</param>
	public void Save(string path){
		var sb = new StringBuilder();
		sb.AppendLine("// Typelit — язык транслитерации");
		sb.AppendLine("// Формат:  латиница = буква   или   латиница = буква | что получится после Escape");
		sb.AppendLine("// Заглавные буквы работают сами: zh = ж даёт и Zh = Ж.");
		sb.AppendLine("// Правила под заголовком [AZERTY], [QWERTY] или [QWERTZ] действуют только на такой клавиатуре.");
		sb.AppendLine($"#Name {Name}");
		sb.AppendLine($"#Code {Code}");
		if(ExactCase) sb.AppendLine("#Case exact");
		if(Combos.Count > 0) sb.AppendLine("#Combos " + string.Join(" ", Combos.Select(c => $"{c.Typed}={c.Letter}")));
		foreach(var section in new[] { "" }.Concat(Keyboards)){
			var rules = Rules.Where(r => r.Keyboard == section && !string.IsNullOrWhiteSpace(r.Source) && !string.IsNullOrWhiteSpace(r.Result)).ToList();
			if(rules.Count == 0) continue;
			sb.AppendLine();
			if(section.Length > 0) sb.AppendLine($"[{section}]");
			foreach(var r in rules){
				sb.Append(r.Source.Trim()).Append(" = ").Append(r.Result.Trim());
				if(!string.IsNullOrWhiteSpace(r.EscapeResult)) sb.Append(" | ").Append(r.EscapeResult.Trim());
				sb.AppendLine();
			}
		}
		File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
		FilePath = path;
		Rebuild();
	}
}