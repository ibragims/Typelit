using System.Text.Json;
using Microsoft.Win32;

namespace Typelit;

/// <summary>
/// The settings of Typelit as stored in settings.json.
/// </summary>
public sealed class AppSettings
{
	public Dictionary<string, string> Bindings { get; set; } = new();
	public string ToggleHotkey { get; set; } = "Ctrl+Alt+K";
	public string ConvertHotkey { get; set; } = "Ctrl+Alt+Shift+K";
	public string SwitchHotkey { get; set; } = "Ctrl+Alt+L";
	public string AddWordHotkey { get; set; } = "Ctrl+Alt+D";
	public List<string>? QuickLanguages { get; set; }
	public bool UseEscape { get; set; } = true;
	public bool LearnFromEscape { get; set; } = true;
	public Dictionary<string, List<string>> Learned { get; set; } = new();
	public bool CursorHint { get; set; } = true;
	public List<string> SpellCheck { get; set; } = new();
	public Dictionary<string, List<string>> OwnWords { get; set; } = new();
	public bool SwitchSound { get; set; }
	public bool CheckUpdates { get; set; } = true;
	public DateTime LastUpdateCheck { get; set; }
	public List<string> Exclusions { get; set; } = new();
	public bool FirstRunDone { get; set; }
	public string UiLanguage { get; set; } = "en";

	/// <summary>
	/// Copies the settings together with their lists, so that changes to the copy leave the original alone.
	/// </summary>
	/// <returns>The copy.</returns>
	public AppSettings Clone() => new()
	{
		Bindings = new(Bindings),
		ToggleHotkey = ToggleHotkey,
		ConvertHotkey = ConvertHotkey,
		SwitchHotkey = SwitchHotkey,
		AddWordHotkey = AddWordHotkey,
		QuickLanguages =(QuickLanguages == null) ? null : new(QuickLanguages),
		UseEscape = UseEscape,
		LearnFromEscape = LearnFromEscape,
		Learned = CopyWords(Learned),
		CursorHint = CursorHint,
		SpellCheck = new(SpellCheck),
		OwnWords = CopyWords(OwnWords),
		SwitchSound = SwitchSound,
		CheckUpdates = CheckUpdates,
		LastUpdateCheck = LastUpdateCheck,
		Exclusions = new(Exclusions),
		FirstRunDone = FirstRunDone,
		UiLanguage = UiLanguage,
	};

	/// <summary>
	/// Copies lists of words together with the words in them.
	/// </summary>
	/// <param name="words">Lists to copy.</param>
	/// <returns>The copy, whose keys do not depend on case.</returns>
	public static Dictionary<string, List<string>> CopyWords(Dictionary<string, List<string>> words) =>
		words.ToDictionary(kv => kv.Key, kv => new List<string>(kv.Value), StringComparer.OrdinalIgnoreCase);

	/// <summary>
	/// Lists the languages that the quick switch key goes through. Without a choice by the user these are the languages in use and Russian.
	/// </summary>
	/// <param name="available">File names of the languages that exist.</param>
	/// <returns>File names of the chosen languages that exist, without duplicates.</returns>
	public List<string> QuickList(ICollection<string> available) =>
		(QuickLanguages ?? Bindings.Values.Append("russian.lzu").ToList()).Where(f => available.Contains(f)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

	static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

#if STORE
	static string DefaultDataDir => StoreApp.DataDir;
#else
	static string DefaultDataDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Typelit");
#endif
	public static string DataDir =>(Environment.GetEnvironmentVariable("TYPELIT_DATA") is { Length: > 0 } d) ? d : DefaultDataDir;
	public static string LayoutsDir => Path.Combine(DataDir, "Layouts");
	static string FilePath => Path.Combine(DataDir, "settings.json");

	public static bool Exists => File.Exists(FilePath);

	/// <summary>
	/// Replaces missing values with the default ones, drops empty entries and joins stored words of the same language, so that a damaged or hand-made file cannot break the program.
	/// </summary>
	public void Normalize(){
		var defaults = new AppSettings();
		Bindings =(Bindings ?? new()).Where(kv => !string.IsNullOrWhiteSpace(kv.Value)).ToDictionary(kv => kv.Key, kv => kv.Value);
		ToggleHotkey ??= defaults.ToggleHotkey;
		ConvertHotkey ??= defaults.ConvertHotkey;
		SwitchHotkey ??= defaults.SwitchHotkey;
		AddWordHotkey ??= defaults.AddWordHotkey;
		QuickLanguages = QuickLanguages?.Where(f => !string.IsNullOrWhiteSpace(f)).ToList();
		Learned = JoinWords(Learned);
		OwnWords = JoinWords(OwnWords);
		SpellCheck =(SpellCheck ?? new()).Where(id => !string.IsNullOrWhiteSpace(id)).ToList();
		Exclusions =(Exclusions ?? new()).Where(e => !string.IsNullOrWhiteSpace(e)).ToList();
		UiLanguage ??= defaults.UiLanguage;
	}

	/// <summary>
	/// Joins lists of words whose keys differ only in case and drops empty and repeated words.
	/// </summary>
	/// <param name="words">Lists as read from a file, or null when there are none.</param>
	/// <returns>The repaired lists.</returns>
	static Dictionary<string, List<string>> JoinWords(Dictionary<string, List<string>>? words) =>
		(words ?? new()).GroupBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.SelectMany(kv => kv.Value ?? new()).Where(w => !string.IsNullOrWhiteSpace(w)).Distinct(StringComparer.OrdinalIgnoreCase).ToList(), StringComparer.OrdinalIgnoreCase);

	/// <summary>
	/// Reads the settings from disk. A file that another program is using is tried again for two seconds, and a damaged file is kept as a .bad copy.
	/// </summary>
	/// <returns>The stored settings, or the default ones when there are none or the file is damaged.</returns>
	/// <exception cref="IOException">Another program keeps the file in use.</exception>
	/// <exception cref="UnauthorizedAccessException">Windows does not allow reading the file.</exception>
	public static AppSettings Load(){
		for(int attempt = 1; ; attempt++){
			try
			{
				if(!File.Exists(FilePath)) return new AppSettings();
				var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), Json) ?? new AppSettings();
				settings.Normalize();
				return settings;
			}
			catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){
				if(attempt == 20) throw;
				Thread.Sleep(100);
			}
			catch(Exception ex){
				Log.Error("settings load", ex);
				try { File.Copy(FilePath, FilePath + ".bad", true); }
				catch { }
				return new AppSettings();
			}
		}
	}

	/// <summary>
	/// Writes the settings to disk and creates the settings folder when needed. The old file is replaced only after the new one is complete.
	/// </summary>
	public void Save(){
		Directory.CreateDirectory(DataDir);
		var temp = FilePath + ".tmp";
		using(var file = File.Create(temp)){
			JsonSerializer.Serialize(file, this, Json);
			file.Flush(true);
		}
		File.Move(temp, FilePath, true);
	}

#if STORE
	public static bool Autostart
	{
		get => StoreApp.Autostart;
		set => StoreApp.Autostart = value;
	}
#else
	const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
	const string RunName = "Typelit";

	public static bool Autostart
	{
		get
		{
			using var k = Registry.CurrentUser.OpenSubKey(RunKey);
			return k?.GetValue(RunName) is string;
		}
		set
		{
			using var k = Registry.CurrentUser.CreateSubKey(RunKey);
			if(value) k.SetValue(RunName, $"\"{Environment.ProcessPath}\"");
			else k.DeleteValue(RunName, false);
		}
	}
#endif
}

/// <summary>
/// Tells whether the installer has set up starting with administrator rights.
/// </summary>
static class AdminStart
{
	public const string TaskName = "Typelit";

#if STORE
	public static bool Installed => false;
#else
	public static bool Installed
	{
		get
		{
			try
			{
				using var k = Registry.LocalMachine.OpenSubKey(@"Software\IbraGims\Typelit");
				return k?.GetValue("AdminStart") is int v && v == 1;
			}
			catch { return false; }
		}
	}
#endif
}

/// <summary>
/// Writes the log file in the settings folder.
/// </summary>
static class Log
{
	/// <summary>
	/// Logs an error with its details.
	/// </summary>
	/// <param name="where">What the program was doing.</param>
	/// <param name="ex">Error to log.</param>
	public static void Error(string where, Exception ex) => Write($"ERROR {where}: {ex}");

	/// <summary>
	/// Adds a line with the current time to the log, starting a new log once it is over a million bytes. Failures are ignored.
	/// </summary>
	/// <param name="line">Text to log.</param>
	public static void Write(string line){
		try
		{
			Directory.CreateDirectory(AppSettings.DataDir);
			var path = Path.Combine(AppSettings.DataDir, "log.txt");
			if(File.Exists(path) && new FileInfo(path).Length > 1_000_000) File.Delete(path);
			File.AppendAllText(path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {line}{Environment.NewLine}");
		}
		catch { }
	}
}