using System.Text.Json;

namespace Typelit;

/// <summary>
/// Saves the settings and languages to one file and restores them from it.
/// </summary>
static class SettingsTransfer
{
	/// <summary>
	/// Contents of an exported settings file.
	/// </summary>
	public sealed class Package
	{
		public int Format { get; set; } = 1;
		public string Version { get; set; } = "";
		public AppSettings Settings { get; set; } = new();
		public Dictionary<string, string> Languages { get; set; } = new();
	}

	static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

	/// <summary>
	/// Writes the settings and all language files to one file.
	/// </summary>
	/// <param name="path">Path of the file, which is replaced when it exists.</param>
	/// <param name="settings">Settings to export.</param>
	public static void Export(string path, AppSettings settings){
		var package = new Package { Version = Ui.Version, Settings = settings.Clone() };
		package.Settings.SkippedVersion = "";
		if(Directory.Exists(AppSettings.LayoutsDir))
			foreach(var f in Directory.GetFiles(AppSettings.LayoutsDir, "*.lzu"))
				package.Languages[Path.GetFileName(f)] = File.ReadAllText(f);
		File.WriteAllText(path, JsonSerializer.Serialize(package, Json));
	}

	/// <summary>
	/// Reads an exported file, checks its format and its language files and repairs its settings.
	/// </summary>
	/// <param name="path">Path of the file.</param>
	/// <returns>The checked contents.</returns>
	/// <exception cref="InvalidDataException">The file has no settings, has an unknown format or contains a language file without text or with a name that is not a plain .lzu file name.</exception>
	/// <exception cref="JsonException">The file is not valid JSON.</exception>
	public static Package Read(string path){
		var package = JsonSerializer.Deserialize<Package>(File.ReadAllText(path), Json);
		if(package?.Settings == null) throw new InvalidDataException("empty");
		if(package.Format != 1) throw new InvalidDataException("format " + package.Format);
		package.Languages ??= new();
		foreach(var(name, text) in package.Languages)
			if(name != Path.GetFileName(name) || !name.EndsWith(".lzu", StringComparison.OrdinalIgnoreCase) || text == null)
				throw new InvalidDataException(name);
		package.Settings.Normalize();
		return package;
	}

	/// <summary>
	/// Writes the languages and settings from an exported file to the settings folder. A language file with other contents is kept as a .bak copy.
	/// </summary>
	/// <param name="package">Checked contents of an exported file.</param>
	public static void Apply(Package package){
		Directory.CreateDirectory(AppSettings.LayoutsDir);
		foreach(var(name, text) in package.Languages){
			var dest = Path.Combine(AppSettings.LayoutsDir, name);
			if(File.Exists(dest)){
				if(File.ReadAllText(dest) == text) continue;
				File.Copy(dest, dest + ".bak", true);
			}
			File.WriteAllText(dest, text, new System.Text.UTF8Encoding(true));
		}
		package.Settings.Save();
	}
}