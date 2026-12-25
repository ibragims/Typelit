using System.Text.Json;

namespace Typelit;

/// <summary>
/// A translation of the interface, loaded from a file in the Lang folder.
/// </summary>
public sealed class UiLanguage
{
	public string Code { get; set; } = "";
	public string Name { get; set; } = "";
	public string English { get; set; } = "";
	public Dictionary<string, string> Strings { get; set; } = new();
}

/// <summary>
/// Translates the texts of the interface. The English text is the key.
/// </summary>
static class L
{
	static List<UiLanguage>? _languages;
	static UiLanguage? _current;
	
	static readonly JsonSerializerOptions Json = new()
	{
		PropertyNameCaseInsensitive = true,
		ReadCommentHandling = JsonCommentHandling.Skip,
		AllowTrailingCommas = true,
	};
	
	public static IReadOnlyList<UiLanguage> Languages => _languages ??= Load(Folders());
	
	public static string Language { get; private set; } = "en";
	
	public static event Action? Changed;
	
	/// <summary>
	/// Lists the folders with translations; a later folder replaces files of an earlier one.
	/// </summary>
	/// <returns>The program folder and then the settings folder.</returns>
	public static IEnumerable<string> Folders(){
		yield return Path.Combine(AppContext.BaseDirectory, "Lang");
		yield return Path.Combine(AppSettings.DataDir, "Lang");
	}
	
	/// <summary>
	/// Loads the translations from the given folders. Files without a name or texts are skipped, and files that cannot be read are added to the load errors.
	/// </summary>
	/// <param name="folders">Folders to search; those that do not exist are skipped.</param>
	/// <returns>English first and then the other languages by name.</returns>
	public static List<UiLanguage> Load(IEnumerable<string> folders){
		var found = new Dictionary<string, UiLanguage>(StringComparer.OrdinalIgnoreCase)
		{
			["en"] = new UiLanguage { Code = "en", Name = "English", English = "English" },
		};
		foreach(var folder in folders){
			if(!Directory.Exists(folder)) continue;
			foreach(var file in Directory.GetFiles(folder, "*.json")){
				var code = Path.GetFileNameWithoutExtension(file).ToLowerInvariant();
				if(code == "en") continue;
				try
				{
					var lang = JsonSerializer.Deserialize<UiLanguage>(File.ReadAllText(file), Json);
					if(lang == null || lang.Strings.Count == 0 || string.IsNullOrWhiteSpace(lang.Name)) continue;
					lang.Code = code;
					found[code] = lang;
				}
				catch(Exception ex){ LoadErrors.Add($"{file}: {ex.Message}"); }
			}
		}
		return found.Values.OrderBy(l =>(l.Code == "en") ? 0 : 1).ThenBy(l => l.Name, StringComparer.InvariantCultureIgnoreCase).ToList();
	}
	
	public static List<string> LoadErrors { get; } = new();
	
	/// <summary>
	/// Checks a language code.
	/// </summary>
	/// <param name="code">Code to check.</param>
	/// <returns>The code in lower case when the language exists, otherwise en.</returns>
	public static string Normalize(string? code) =>
		(code != null && Languages.Any(l => l.Code.Equals(code, StringComparison.OrdinalIgnoreCase))) ? code.ToLowerInvariant() : "en";
	
	/// <summary>
	/// Switches the interface to another language and reports the change.
	/// </summary>
	/// <param name="code">Language code; an unknown one gives English.</param>
	public static void Set(string? code){
		code = Normalize(code);
		var next =(code == "en") ? null : Languages.First(l => l.Code == code);
		if(code == Language && next == _current) return;
		Language = code;
		_current = next;
		Changed?.Invoke();
	}
	
	/// <summary>
	/// Translates a text.
	/// </summary>
	/// <param name="en">English text.</param>
	/// <returns>The translation, or the English text when there is none.</returns>
	public static string T(string en) =>
		(_current != null && _current.Strings.TryGetValue(en, out var text) && text.Length > 0) ? text : en;
	
	/// <summary>
	/// Translates a text and fills in its placeholders. A translation with broken placeholders is replaced by the English text.
	/// </summary>
	/// <param name="en">English text with numbered placeholders.</param>
	/// <param name="args">Values for the placeholders.</param>
	/// <returns>The finished text.</returns>
	public static string F(string en, params object[] args){
		try { return string.Format(T(en), args); }
		catch(FormatException){ return string.Format(en, args); }
	}
}