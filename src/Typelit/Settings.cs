using System.Text.Json;
using Microsoft.Win32;

namespace Typelit;

public sealed class AppSettings
{
    public Dictionary<string, string> Bindings { get; set; } = new();
    public string ToggleHotkey { get; set; } = "Ctrl+Alt+K";
    public string ConvertHotkey { get; set; } = "Ctrl+Alt+Shift+K";
    public string SwitchHotkey { get; set; } = "Ctrl+Alt+L";
    public List<string>? QuickLanguages { get; set; }
    public bool UseEscape { get; set; } = true;
    public bool LearnFromEscape { get; set; } = true;
    public Dictionary<string, List<string>> Learned { get; set; } = new();
    public bool CursorHint { get; set; } = true;
    public bool SwitchSound { get; set; }
    public bool CheckUpdates { get; set; } = true;
    public string SkippedVersion { get; set; } = "";
    public DateTime LastUpdateCheck { get; set; }
    public List<string> Exclusions { get; set; } = new();
    public bool FirstRunDone { get; set; }
    public string UiLanguage { get; set; } = "en";

    public AppSettings Clone() => new()
    {
        Bindings = new(Bindings),
        ToggleHotkey = ToggleHotkey,
        ConvertHotkey = ConvertHotkey,
        SwitchHotkey = SwitchHotkey,
        QuickLanguages = QuickLanguages == null ? null : new(QuickLanguages),
        UseEscape = UseEscape,
        LearnFromEscape = LearnFromEscape,
        Learned = Learned.ToDictionary(kv => kv.Key, kv => new List<string>(kv.Value), StringComparer.OrdinalIgnoreCase),
        CursorHint = CursorHint,
        SwitchSound = SwitchSound,
        CheckUpdates = CheckUpdates,
        SkippedVersion = SkippedVersion,
        LastUpdateCheck = LastUpdateCheck,
        Exclusions = new(Exclusions),
        FirstRunDone = FirstRunDone,
        UiLanguage = UiLanguage,
    };

    public List<string> QuickList(ICollection<string> available) =>
        (QuickLanguages ?? Bindings.Values.Append("russian.lzu").ToList())
            .Where(f => available.Contains(f))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

#if STORE
	static string DefaultDataDir => StoreApp.DataDir;
#else
	static string DefaultDataDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Typelit");
#endif
    public static string DataDir => Environment.GetEnvironmentVariable("TYPELIT_DATA") is { Length: > 0 } d ? d : DefaultDataDir;
    public static string LayoutsDir => Path.Combine(DataDir, "Layouts");
    static string FilePath => Path.Combine(DataDir, "settings.json");

    public static bool Exists => File.Exists(FilePath);

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), Json) ?? new AppSettings();
        }
        catch (Exception ex)
        {
            Log.Error("settings load", ex);
            try { File.Copy(FilePath, FilePath + ".bad", true); } catch { }
        }
        return new AppSettings();
    }

    public void Save()
    {
        Directory.CreateDirectory(DataDir);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, Json));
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
            if (value) k.SetValue(RunName, $"\"{Environment.ProcessPath}\"");
            else k.DeleteValue(RunName, false);
        }
    }
#endif
}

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

static class Log
{
    public static void Error(string where, Exception ex) => Write($"ERROR {where}: {ex}");

    public static void Write(string line)
    {
        try
        {
            Directory.CreateDirectory(AppSettings.DataDir);
            var path = Path.Combine(AppSettings.DataDir, "log.txt");
            if (File.Exists(path) && new FileInfo(path).Length > 1_000_000) File.Delete(path);
            File.AppendAllText(path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {line}{Environment.NewLine}");
        }
        catch { }
    }
}