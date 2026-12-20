using System.Text.Json;

namespace Typelit;

static class SettingsTransfer
{
    public sealed class Package
    {
        public int Format { get; set; } = 1;
        public string Version { get; set; } = "";
        public AppSettings Settings { get; set; } = new();
        public Dictionary<string, string> Languages { get; set; } = new();
    }

    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static void Export(string path, AppSettings settings)
    {
        var package = new Package { Version = Ui.Version, Settings = settings.Clone() };
        package.Settings.SkippedVersion = "";
        if (Directory.Exists(AppSettings.LayoutsDir))
            foreach (var f in Directory.GetFiles(AppSettings.LayoutsDir, "*.lzu"))
                package.Languages[Path.GetFileName(f)] = File.ReadAllText(f);
        File.WriteAllText(path, JsonSerializer.Serialize(package, Json));
    }

    public static Package Read(string path)
    {
        var package = JsonSerializer.Deserialize<Package>(File.ReadAllText(path), Json) ?? throw new InvalidDataException("empty");
        if (package.Format != 1) throw new InvalidDataException("format " + package.Format);
        foreach (var name in package.Languages.Keys)
            if (name != Path.GetFileName(name) || !name.EndsWith(".lzu", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException(name);
        return package;
    }

    public static void Apply(Package package)
    {
        Directory.CreateDirectory(AppSettings.LayoutsDir);
        foreach (var (name, text) in package.Languages)
        {
            var dest = Path.Combine(AppSettings.LayoutsDir, name);
            if (File.Exists(dest))
            {
                if (File.ReadAllText(dest) == text) continue;
                File.Copy(dest, dest + ".bak", true);
            }
            File.WriteAllText(dest, text, new System.Text.UTF8Encoding(true));
        }
        package.Settings.Save();
    }
}
