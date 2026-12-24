namespace Typelit;

/// <summary>
/// What Typelit is doing in the active window, ready to be shown.
/// </summary>
/// <param name="Key">Short identifier that changes together with the tray icon.</param>
/// <param name="Color">Colour of the status.</param>
/// <param name="Title">Main text.</param>
/// <param name="Subtitle">Explanation under the main text.</param>
/// <param name="Layout">Language in use, or null for normal typing.</param>
/// <param name="Hkl">Windows layout of the window.</param>
/// <param name="LayoutName">Name of that Windows layout.</param>
/// <param name="Keyboard">Keyboard kind, or an empty string when it is unknown.</param>
sealed record Status(string Key, Color Color, string Title, string Subtitle, Layout? Layout, IntPtr Hkl, string LayoutName, string Keyboard){
	/// <summary>
	/// Describes the current status.
	/// </summary>
	/// <param name="core">Running core to ask.</param>
	/// <returns>The status of the last active window.</returns>
	public static Status Of(Core core){
		Layout? layout = null;
		bool excluded = false;
		try { layout = core.CurrentLayout(out excluded); }
		catch { }
		var hkl = core.LastWindowHkl;
		var name = NameOf(hkl);
		var kb = KeyboardKinds.Of(hkl);
		var where = name +((kb.Length > 0) ? " · " + kb : "");

		if(excluded)
			return new("excl", Ui.Orange, L.T("Excluded app"), L.F("{0}.exe: Typelit stays silent here", core.LastWindowProcess), layout, hkl, name, kb);
		if(layout == null)
			return new("none", Ui.Blue, L.T("Normal typing"), where, null, hkl, name, kb);
		if(!core.Enabled)
			return new("off", Ui.Grey, L.T("Transliteration off"), L.F("{0}: turn on", core.Toggle.ToString()), layout, hkl, name, kb);
		return new("on:" + layout.FileName + kb, Ui.Accent, L.T("Transliteration on"), layout.Name + " · " + name, layout, hkl, name, kb);
	}

	/// <summary>
	/// Finds the name of a Windows layout.
	/// </summary>
	/// <param name="hkl">Windows layout to name.</param>
	/// <returns>The name, or a general description when the layout is not installed.</returns>
	public static string NameOf(IntPtr hkl){
		foreach(InputLanguage l in InputLanguage.InstalledInputLanguages)
			if(l.Handle == hkl) return l.LayoutName;
		return L.T("Windows layout");
	}

	public string Tooltip =>(Key.StartsWith("on:")) ? $"Typelit: {Layout!.Name}, {LayoutName}" : "Typelit: " + Title.ToLowerInvariant();
}