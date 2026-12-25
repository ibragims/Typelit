using System.Security.Cryptography;
using System.Text;

namespace Typelit;

/// <summary>
/// Gives the user the languages that come with Typelit and later corrections to them.
/// </summary>
static class BundledLanguages
{
	const string Shared = "chechen-ingush.lzu";
	
	static readonly HashSet<string> Outdated = new()
	{
		"F0A0A13CA77AFEC89AE75B4DBC3CFCDA11298864FE962D964A038892EBB5E4E2",
		"254DCAE1D56448858F7D37BF05A2F9A3FFD17070D56C5687C04419ED064AC036",
		"E0133F1AA3FAD4C2C9C9DC6AD5BFBED95A338A6D84089BCFF3B4E925308A794A",
		"C024630A145029005948C786F7445BDFA17326C8D6902A668001969AD82732C9",
	};
	
	/// <summary>
	/// Copies the bundled languages that the user does not have yet to the settings folder and replaces the ones that are unchanged copies of an older release. A file that the user has edited is left alone, and a file that cannot be copied is logged and skipped.
	/// </summary>
	/// <param name="bundled">Folder with the languages that come with Typelit.</param>
	public static void Prepare(string bundled){
		Directory.CreateDirectory(AppSettings.LayoutsDir);
		if(!Directory.Exists(bundled)) return;
		foreach(var source in Directory.GetFiles(bundled, "*.lzu").Where(f => Path.GetFileName(f) != Shared)){
			var target = Path.Combine(AppSettings.LayoutsDir, Path.GetFileName(source));
			try
			{
				if(File.Exists(target) && !Outdated.Contains(Fingerprint(target))) continue;
				File.Copy(source, target + ".tmp", true);
				File.Move(target + ".tmp", target, true);
			}
			catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){ Log.Error("language " + target, ex); }
		}
	}
	
	/// <summary>
	/// Replaces the former common language for Ingush and Chechen with Chechen when the interface is in Chechen and with Ingush otherwise, and saves the settings. The common language stays when the user has added rules to it. A failure is logged.
	/// </summary>
	/// <param name="settings">Settings in which the language is replaced.</param>
	public static void ReplaceShared(AppSettings settings){
		var old = Path.Combine(AppSettings.LayoutsDir, Shared);
		if(!File.Exists(old)) return;
		var next =(settings.UiLanguage == "ce") ? "chechen.lzu" : "ingush.lzu";
		try
		{
			if(RulesOf(old).Except(RulesOf(Path.Combine(AppSettings.LayoutsDir, next))).Any()) return;
			foreach(var key in settings.Bindings.Where(b => b.Value.Equals(Shared, StringComparison.OrdinalIgnoreCase)).Select(b => b.Key).ToList()) settings.Bindings[key] = next;
			settings.QuickLanguages = settings.QuickLanguages?.Select(f =>(f.Equals(Shared, StringComparison.OrdinalIgnoreCase)) ? next : f).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
			if(settings.Learned.Remove(Shared, out var words)) settings.Learned[next] = words.Concat(settings.Learned.GetValueOrDefault(next) ?? new()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
			settings.Save();
			File.Delete(old);
		}
		catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){ Log.Error("language " + old, ex); }
	}
	
	/// <summary>
	/// Reads the rules of a language file in a form that can be compared.
	/// </summary>
	/// <param name="path">Path of the file.</param>
	/// <returns>Keyboard, typed text, letter and result after Escape of each rule.</returns>
	static IEnumerable<(string, string, string, string?)> RulesOf(string path) => Layout.Load(path).Rules.Select(r =>(r.Keyboard, r.Source, r.Result, r.EscapeResult));
	
	/// <summary>
	/// Calculates the fingerprint of a language file by which an older release is recognized. When a bundled language changes, the fingerprint of its previous version belongs in the list of outdated ones.
	/// </summary>
	/// <param name="path">Path of the file.</param>
	/// <returns>SHA-256 of the text, regardless of the kind of line endings.</returns>
	public static string Fingerprint(string path) =>
		Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(File.ReadAllText(path).Replace("\r\n", "\n"))));
}