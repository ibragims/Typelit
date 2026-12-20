namespace Typelit;

sealed record Status(string Key, Color Color, string Title, string Subtitle, Layout? Layout, IntPtr Hkl, string LayoutName, string Keyboard)
{
    public static Status Of(Core core)
    {
        Layout? layout = null;
        bool excluded = false;
        try { layout = core.CurrentLayout(out excluded); } catch { }
        var hkl = core.LastWindowHkl;
        var name = NameOf(hkl);
        var kb = KeyboardKinds.Of(hkl);
        var where = name + (kb.Length > 0 ? " · " + kb : "");

        if (excluded)
            return new("excl", Ui.Orange, L.T("Excluded app"), L.F("{0}.exe: Typelit stays silent here", core.LastWindowProcess), layout, hkl, name, kb);
        if (layout == null)
            return new("none", Ui.Blue, L.T("Normal typing"), where, null, hkl, name, kb);
        if (!core.Enabled)
            return new("off", Ui.Grey, L.T("Transliteration off"), L.F("{0}: turn on", core.Toggle.ToString()), layout, hkl, name, kb);
        return new("on:" + layout.FileName + kb, Ui.Accent, L.T("Transliteration on"), layout.Name + " · " + name, layout, hkl, name, kb);
    }

    public static string NameOf(IntPtr hkl)
    {
        foreach (InputLanguage l in InputLanguage.InstalledInputLanguages)
            if (l.Handle == hkl) return l.LayoutName;
        return L.T("Windows layout");
    }

    public string Tooltip => Key.StartsWith("on:") ? $"Typelit: {Layout!.Name}, {LayoutName}" : "Typelit: " + Title.ToLowerInvariant();
}
