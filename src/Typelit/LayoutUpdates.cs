namespace Typelit;

public static class LayoutUpdates
{
    static readonly string[][] OldAzertyDefaults =
    {
        new[] { "ù=ь|ù", "²=ъ|²", "³=Ъ|³", "iù=й|" },
        new[] { "ù=ь|ù", "²=ʼ|²" },
    };

    public static bool ReplaceOldAzerty(string userFile, string bundledFile)
    {
        static string Key(Rule r) => $"{r.Source}={r.Result}|{r.EscapeResult}";
        var user = Layout.Load(userFile);
        var mine = user.Rules.Where(r => r.Keyboard == "AZERTY").Select(Key).OrderBy(k => k, StringComparer.Ordinal).ToList();
        if (!OldAzertyDefaults.Any(d => d.OrderBy(k => k, StringComparer.Ordinal).SequenceEqual(mine))) return false;

        var bundled = Layout.Load(bundledFile).Rules.Where(r => r.Keyboard == "AZERTY").ToList();
        if (bundled.Count == 0 || bundled.Select(Key).OrderBy(k => k, StringComparer.Ordinal).SequenceEqual(mine)) return false;

        var at = user.Rules.FindIndex(r => r.Keyboard == "AZERTY");
        user.Rules.RemoveAll(r => r.Keyboard == "AZERTY");
        user.Rules.InsertRange(Math.Min(at, user.Rules.Count),
            bundled.Select(r => new Rule { Source = r.Source, Result = r.Result, EscapeResult = r.EscapeResult, Keyboard = r.Keyboard }));
        File.Copy(userFile, userFile + ".bak", true);
        user.Save(userFile);
        return true;
    }

    static readonly (string Source, string Result)[] DroppedDefaults =
    {
        ("ye", "э"),
    };

    static readonly (string Source, string Result, string Keyboard)[] AddedDefaults =
    {
        ("1", "Ӏ", ""),
        ("&", "Ӏ", "AZERTY"),
    };

    public static bool AddNewDefaults(string userFile, string bundledFile)
    {
        var user = Layout.Load(userFile);
        var bundled = Layout.Load(bundledFile);
        bool changed = false;
        foreach (var (source, result, keyboard) in AddedDefaults)
        {
            var rule = bundled.Rules.FirstOrDefault(r => r.Source == source && r.Result == result && r.Keyboard == keyboard);
            if (rule == null || user.Rules.Any(r => r.Source == source && r.Keyboard == keyboard)) continue;
            var at = user.Rules.FindLastIndex(r => r.Keyboard == keyboard);
            user.Rules.Insert(at + 1, new Rule { Source = rule.Source, Result = rule.Result, EscapeResult = rule.EscapeResult, Keyboard = rule.Keyboard });
            changed = true;
        }
        if (user.Combos.Count == 0 && bundled.Combos.Count > 0)
        {
            user.Combos.AddRange(bundled.Combos);
            changed = true;
        }
        if (!changed) return false;
        File.Copy(userFile, userFile + ".bak", true);
        user.Save(userFile);
        return true;
    }

    static readonly (string Old, string New)[] RenamedDefaults =
    {
        ("Нохчийн · ГӀалгӀай", "ГӀалгӀай / Нохчийн"),
    };

    public static bool RenameDefault(string userFile, string bundledFile)
    {
        var user = Layout.Load(userFile);
        var bundledName = Layout.Load(bundledFile).Name;
        if (!RenamedDefaults.Any(r => r.Old == user.Name && r.New == bundledName)) return false;
        user.Name = bundledName;
        File.Copy(userFile, userFile + ".bak", true);
        user.Save(userFile);
        return true;
    }

    public static bool RemoveDroppedRules(string userFile, string bundledFile)
    {
        var user = Layout.Load(userFile);
        var bundled = Layout.Load(bundledFile).Rules.Select(r => r.Source).ToHashSet();
        var drop = DroppedDefaults.Where(d => !bundled.Contains(d.Source)).ToList();
        int removed = user.Rules.RemoveAll(r => r.Keyboard.Length == 0 && drop.Any(d => d.Source == r.Source && d.Result == r.Result));
        if (removed == 0) return false;
        File.Copy(userFile, userFile + ".bak", true);
        user.Save(userFile);
        return true;
    }

    public static bool AddKeyboardSections(string userFile, string bundledFile)
    {
        var user = Layout.Load(userFile);
        if (user.Rules.Any(r => r.Keyboard.Length > 0)) return false;
        var bundled = Layout.Load(bundledFile);
        var sectionRules = bundled.Rules.Where(r => r.Keyboard.Length > 0).ToList();
        if (sectionRules.Count == 0) return false;

        var moved = sectionRules.Select(r => Layout.Norm(r.Source)).ToHashSet();
        user.Rules.RemoveAll(r => moved.Contains(Layout.Norm(r.Source)));
        user.Rules.AddRange(sectionRules.Select(r => new Rule { Source = r.Source, Result = r.Result, EscapeResult = r.EscapeResult, Keyboard = r.Keyboard }));
        File.Copy(userFile, userFile + ".bak", true);
        user.Save(userFile);
        return true;
    }
}
