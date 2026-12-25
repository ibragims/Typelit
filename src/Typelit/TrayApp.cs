using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Typelit;

/// <summary>
/// Runs Typelit from the tray: shows the icon, the hints and the windows.
/// </summary>
sealed class TrayApp : ApplicationContext
{
	readonly Core _core;
	readonly NotifyIcon _tray;
	readonly ContextMenuStrip _menu = new() { Font = Ui.F(9.5f), ShowImageMargin = false };
	readonly System.Windows.Forms.Timer _timer;
	readonly Dictionary<string, Icon> _icons = new();
	readonly Control _ui = new();
	string _shownKey = "";
	SettingsForm? _settingsForm;
	bool _converting;
	readonly HintWindow _hint = new();
	readonly System.Windows.Forms.Timer _hintTimer = new() { Interval = 4000 };
	bool _hintQueued;
	readonly HintWindow _spelling = new();
	readonly System.Windows.Forms.Timer _spellingTimer = new() { Interval = 6000 };
	readonly Dictionary<string, Task<SpellChecker>> _checkers = new();
	int _spellingTurn;
	readonly ChoiceWindow _choices = new();
	(IntPtr Window, string Before, string After) _selection;
	bool? _wasOn;
	IntPtr _lastFg;
	
	/// <summary>
	/// Shows the tray icon and starts following the core, the theme and the interface language.
	/// </summary>
	/// <param name="core">Running core to show and control.</param>
	public TrayApp(Core core){
		_core = core;
		_ui.CreateControl();
		
		FillMenu();
		_tray = new NotifyIcon { Visible = true, Text = "Typelit", ContextMenuStrip = _menu };
		_tray.MouseUp +=(_, e) => { if(e.Button == MouseButtons.Left) ShowSettings(); };
		
		_core.StateChanged += UpdateIcon;
		_core.StateChanged +=() => _ui.BeginInvoke(() => { if(_settingsForm is { IsDisposed: false } form) form.TakeLanguages(); });
		_core.ConvertSelectionRequested += RequestConvert;
		_core.PendingChanged += QueueHint;
		_core.LanguageSwitched +=layout => _ui.BeginInvoke(() => OnLanguageSwitched(layout));
		_core.StateChanged +=() => _ui.BeginInvoke(LoadCheckers);
		_core.WordTyped += CheckWord;
		_core.CaretMoved += HideSpelling;
		_core.CaretMoved += HideChoices;
		_core.SuggestRequested += RequestSuggest;
		_choices.VisibleChanged +=(_, _) => _core.ListKey =(_choices.Visible) ? _choices.Press : null;
		_choices.Chosen +=word => _ui.BeginInvoke(() => Insert(word));
		Dictionaries.Changed += OnDictionaryChanged;
		_hintTimer.Tick +=(_, _) => HideHint();
		_spellingTimer.Tick +=(_, _) => HideSpelling();
		LoadCheckers();
		L.Changed += OnLanguageChanged;
		Microsoft.Win32.SystemEvents.UserPreferenceChanged += OnPreferenceChanged;
		
		_timer = new System.Windows.Forms.Timer { Interval = 200 };
		_timer.Tick +=(_, _) => UpdateIcon();
		_timer.Start();
		UpdateIcon();
		
		_tray.BalloonTipClicked +=(_, _) => { if(_updateUrl != null) Updates.Open(_updateUrl); };
		_tray.BalloonTipClosed +=(_, _) => _updateUrl = null;
		if(Updates.Enabled) _ui.BeginInvoke(WatchUpdates);
	}
	
	string? _updateUrl;
	
	/// <summary>
	/// Checks every hour whether it is time to look for a new version, for as long as Typelit runs.
	/// </summary>
	async void WatchUpdates(){
		await Task.Delay(TimeSpan.FromSeconds(30));
		while(!_ui.IsDisposed){
			await AutoCheckUpdates();
			await Task.Delay(TimeSpan.FromHours(1));
		}
	}
	
	/// <summary>
	/// Looks for a new version when the user allows it and the last check was at least a day ago, and announces it at the tray.
	/// </summary>
	/// <returns>A task that completes when the check is done.</returns>
	async Task AutoCheckUpdates(){
		if(!_core.Settings.CheckUpdates || DateTime.Now - _core.Settings.LastUpdateCheck < TimeSpan.FromDays(1)) return;
		try
		{
			var r = await Updates.LatestAsync();
			var s = _core.Settings;
			s.LastUpdateCheck = DateTime.Now;
			s.Save();
			if(r == null || !Updates.IsNewer(r.Version)) return;
			_updateUrl = r.Url;
			ShowBalloon(L.F("Typelit {0} is available. Click here to open the download page.", r.Version));
		}
		catch(Exception ex){ Log.Error("update check", ex); }
	}
	
	/// <summary>
	/// Shows a notification at the tray icon.
	/// </summary>
	/// <param name="text">Text of the notification.</param>
	/// <param name="icon">Picture next to the text.</param>
	public void ShowBalloon(string text, ToolTipIcon icon = ToolTipIcon.Info) =>
		_tray.ShowBalloonTip(5000, "Typelit", text, icon);
	
	/// <summary>
	/// Fills the menu of the tray icon in the current interface language.
	/// </summary>
	void FillMenu(){
		_menu.Items.Clear();
		_menu.Items.Add(L.T("Open settings")).Click +=(_, _) => ShowSettings();
		_menu.Items.Add(L.T("Exit")).Click +=(_, _) => _ui.BeginInvoke(Exit);
	}
	
	/// <summary>
	/// Ends Typelit.
	/// </summary>
	public void Exit() => ExitThread();
	
	/// <summary>
	/// Reopens the settings in the new colours when Windows switches between light and dark.
	/// </summary>
	/// <param name="sender">Source of the event.</param>
	/// <param name="e">The event data.</param>
	void OnPreferenceChanged(object? sender, Microsoft.Win32.UserPreferenceChangedEventArgs e){
		if(e.Category != Microsoft.Win32.UserPreferenceCategory.General) return;
		_ui.BeginInvoke(() =>
		{
			if(!Ui.RefreshTheme()) return;
			if(_settingsForm is not { IsDisposed: false } old) return;
			ReopenSettings(old, old.CurrentPage);
		});
	}
	
	/// <summary>
	/// Updates the icon and its menu and reopens the settings after the interface language has changed.
	/// </summary>
	void OnLanguageChanged(){
		_shownKey = "";
		UpdateIcon();
		FillMenu();
		CheatSheetForm.CloseOpen();
		if(_settingsForm is not { IsDisposed: false } old) return;
		ReopenSettings(old, 3);
	}
	
	/// <summary>
	/// Replaces the settings window with a new one at the same place, which stays maximized or minimized.
	/// </summary>
	/// <param name="old">Window to replace.</param>
	/// <param name="page">Page to show.</param>
	void ReopenSettings(SettingsForm old, int page){
		var state = old.WindowState;
		var bounds =(state == FormWindowState.Normal) ? old.Bounds : old.RestoreBounds;
		old.Close();
		ShowSettings(page);
		if(_settingsForm == null) return;
		_settingsForm.StartPosition = FormStartPosition.Manual;
		_settingsForm.Bounds = bounds;
		_settingsForm.WindowState = state;
	}
	
	/// <summary>
	/// Brings the tray icon and its tooltip up to date and plays a sound when transliteration turned on or off in the same window.
	/// </summary>
	void UpdateIcon(){
		var st = Status.Of(_core);
		var fg = Native.GetForegroundWindow();
		bool on = st.Key.StartsWith("on:");
		if(_wasOn is { } was && was != on && fg == _lastFg && _core.Settings.SwitchSound) Sounds.Play(on);
		_wasOn = on;
		_lastFg = fg;
		if(_choices.Visible && fg != _selection.Window) _choices.Hide();
		if(st.Key == _shownKey) return;
		_shownKey = st.Key;
		_tray.Icon = GetIcon((st.Key.StartsWith("on:")) ? "on" : st.Key, st.Color);
		var tip = st.Tooltip;
		_tray.Text =(tip.Length > 63) ? tip[..63] : tip;
	}
	
	/// <summary>
	/// Returns the tray icon for a status and remembers it.
	/// </summary>
	/// <param name="key">Identifier of the status.</param>
	/// <param name="back">Colour of the status.</param>
	/// <returns>The shared icon.</returns>
	Icon GetIcon(string key, Color back){
		if(_icons.TryGetValue(key, out var ic)) return ic;
		int size = SystemInformation.SmallIconSize.Width;
		ic =((Brand.NameOf(back) is { } name) ? Brand.TrayIcon(name, size) : null) ?? MakeIcon(back, size);
		_icons[key] = ic;
		return ic;
	}
	
	/// <summary>
	/// Draws an icon with the letter of Typelit on a rounded square.
	/// </summary>
	/// <param name="back">Colour of the square.</param>
	/// <param name="size">Width and height in pixels.</param>
	/// <returns>A new icon.</returns>
	public static Icon MakeIcon(Color back, int size){
		using var bmp = new Bitmap(size, size);
		using(var g = Graphics.FromImage(bmp)){
			g.SmoothingMode = SmoothingMode.AntiAlias;
			g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
			g.Clear(Color.Transparent);
			using var path = RoundedRect(new RectangleF(0, 0, size - 1, size - 1), size / 5f);
			using var brush = new SolidBrush(back);
			g.FillPath(brush, path);
			using var font = new Font("Segoe UI", size * 0.6f, FontStyle.Bold, GraphicsUnit.Pixel);
			using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
			g.DrawString(Ui.Logo, font, Brushes.White, new RectangleF(0, 1, size, size), sf);
		}
		var h = bmp.GetHicon();
		try
		{
			using var borrowed = Icon.FromHandle(h);
			return(Icon)borrowed.Clone();
		}
		finally { Native.DestroyIcon(h); }
	}
	
	/// <summary>
	/// Creates the outline of a rectangle with rounded corners.
	/// </summary>
	/// <param name="r">The rectangle.</param>
	/// <param name="rad">Radius of the corners.</param>
	/// <returns>A new outline.</returns>
	static GraphicsPath RoundedRect(RectangleF r, float rad){
		var p = new GraphicsPath();
		float d = rad * 2;
		p.AddArc(r.X, r.Y, d, d, 180, 90);
		p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
		p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
		p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
		p.CloseFigure();
		return p;
	}
	
	public SettingsForm? SettingsWindow => _settingsForm;
	
	/// <summary>
	/// Opens the settings window, or brings the open one to the front.
	/// </summary>
	/// <param name="tab">Page to show in a new window.</param>
	public void ShowSettings(int tab = 3){
		if(_settingsForm is { IsDisposed: false }){
			if(_settingsForm.WindowState == FormWindowState.Minimized) _settingsForm.WindowState = FormWindowState.Normal;
			_settingsForm.Activate();
			return;
		}
		_settingsForm = new SettingsForm(_core, tab, Exit);
		_settingsForm.Show();
		_settingsForm.Activate();
	}
	
	/// <summary>
	/// Schedules an update of the hint outside the keyboard hook, at most one at a time.
	/// </summary>
	void QueueHint(){
		if(_hintQueued) return;
		_hintQueued = true;
		_ui.BeginInvoke(() =>
		{
			_hintQueued = false;
			UpdateHint();
		});
	}
	
	/// <summary>
	/// Shows next to the caret what the unfinished combination can still become, or hides the hint when there is nothing to show.
	/// </summary>
	void UpdateHint(){
		if(!_core.Settings.CursorHint || _core.Pending.Length == 0){ HideHint(); return; }
		var more = _core.Continuations();
		if(more.Count == 0){ HideHint(); return; }
		var caret = Caret.Find();
		if(caret == null){ HideHint(); return; }
		var text = string.Join("   ", more.Select(m => $"{_core.Pending}{m.More} → {m.Result}"));
		_hint.ShowText(text, caret.Value);
		_hintTimer.Stop();
		_hintTimer.Interval = 4000;
		_hintTimer.Start();
	}
	
	/// <summary>
	/// Saves a language chosen with the switch key and shows its name next to the caret or the mouse.
	/// </summary>
	/// <param name="layout">The new language.</param>
	void OnLanguageSwitched(Layout layout){
		try { _core.Settings.Save(); }
		catch(Exception ex){ Log.Error("save settings", ex); }
		if(_core.Settings.SwitchSound) Sounds.Play(true);
		var caret = Caret.Find() ?? new Rectangle(Cursor.Position, new Size(1, Ui.S(18)));
		_hint.ShowText(layout.Name, caret);
		_hintTimer.Stop();
		_hintTimer.Interval = 1500;
		_hintTimer.Start();
		UpdateIcon();
	}
	
	/// <summary>
	/// Hides the hint.
	/// </summary>
	void HideHint(){
		_hintTimer.Stop();
		if(_hint.Visible) _hint.Hide();
	}
	
	/// <summary>
	/// Starts reading the dictionaries that were turned on and lets go of the others.
	/// </summary>
	void LoadCheckers(){
		foreach(var info in Dictionaries.Known){
			var path = Dictionaries.PathOf(info.Id);
			if(!_core.Settings.SpellCheck.Contains(info.Id) || !File.Exists(path)) _checkers.Remove(info.Id);
			else if(!_checkers.ContainsKey(info.Id)) _checkers[info.Id] = Task.Run(() => SpellChecker.Load(path, info.Partial));
		}
	}
	
	/// <summary>
	/// Reads a dictionary again after its file has changed.
	/// </summary>
	/// <param name="id">Identifier of the dictionary.</param>
	void OnDictionaryChanged(string id) => _ui.BeginInvoke(() =>
	{
		_checkers.Remove(id);
		LoadCheckers();
	});
	
	/// <summary>
	/// Finds the dictionary that belongs to a language.
	/// </summary>
	/// <param name="layout">Language to look up.</param>
	/// <returns>The dictionary, or null when there is none for the language.</returns>
	static DictionaryInfo? DictionaryOf(Layout layout) => Dictionaries.Known.FirstOrDefault(d => d.Layout.Equals(layout.FileName, StringComparison.OrdinalIgnoreCase));
	
	/// <summary>
	/// Finds the checker for a language.
	/// </summary>
	/// <param name="layout">Language to look up.</param>
	/// <returns>The checker, which may still be loading, or null when no dictionary is turned on for the language.</returns>
	Task<SpellChecker>? CheckerOf(Layout layout) =>(DictionaryOf(layout) is { } info) ? _checkers.GetValueOrDefault(info.Id) : null;
	
	/// <summary>
	/// Checks a finished word outside the keyboard hook and shows the right spelling when the dictionary does not know it.
	/// </summary>
	/// <param name="layout">Language of the word.</param>
	/// <param name="word">The finished word.</param>
	void CheckWord(Layout layout, string word){
		if(DictionaryOf(layout) is not { } info || CheckerOf(layout) is not { } loading) return;
		int turn = ++_spellingTurn;
		_ui.BeginInvoke(async() =>
		{
			try
			{
				var found = await Task.Run(async() =>
				{
					var checker = await loading;
					return(checker.Knows(word)) ? null : checker.Suggest(word, 3);
				});
				if(found != null && turn == _spellingTurn &&(found.Count > 0 || !info.Partial)) ShowSpelling(word, found);
			}
			catch(Exception ex){ Log.Error("spelling", ex); }
		});
	}
	
	/// <summary>
	/// Shows the right spellings of an unknown word above the caret, except in a password field.
	/// </summary>
	/// <param name="word">The unknown word.</param>
	/// <param name="found">Its likely spellings, which can be empty.</param>
	void ShowSpelling(string word, List<string> found){
		if(Caret.Find() is not { } caret || Caret.InPasswordField()) return;
		ShowSpellingText((found.Count > 0) ? $"{word} → {string.Join(" · ", found)}" : L.F("{0}: not in the dictionary", word), caret);
	}
	
	/// <summary>
	/// Shows a text about spelling above the caret for a few seconds.
	/// </summary>
	/// <param name="text">Text to show.</param>
	/// <param name="caret">Caret in screen coordinates.</param>
	void ShowSpellingText(string text, Rectangle caret){
		_spelling.ShowText(text, caret, true);
		_spellingTimer.Stop();
		_spellingTimer.Start();
	}
	
	/// <summary>
	/// Hides the spelling hint and drops a check that is still running.
	/// </summary>
	void HideSpelling(){
		_spellingTurn++;
		_spellingTimer.Stop();
		if(_spelling.Visible) _spelling.Hide();
	}
	
	/// <summary>
	/// Starts converting the selected text unless a conversion is still running.
	/// </summary>
	void RequestConvert(){
		if(_converting) return;
		_converting = true;
		_ui.BeginInvoke(async() =>
		{
			try { await SelectionConverter.ConvertAsync(_core); }
			catch(Exception ex){ Log.Error("convert selection", ex); }
			finally { _converting = false; }
		});
	}
	
	/// <summary>
	/// Starts looking up the selected word unless the selection is still being read or converted.
	/// </summary>
	void RequestSuggest(){
		if(_converting) return;
		_converting = true;
		_ui.BeginInvoke(async() =>
		{
			try { await SuggestAsync(); }
			catch(Exception ex){ Log.Error("words for the selection", ex); }
			finally { _converting = false; }
		});
	}
	
	/// <summary>
	/// Shows the words of the dictionary that the selected word can be replaced with, also when it is spelled correctly, or tells why there are none.
	/// </summary>
	/// <returns>A task that completes when the list or the message is on the screen.</returns>
	async Task SuggestAsync(){
		HideSpelling();
		var layout = _core.CurrentLayout(out bool excluded);
		if(layout == null || excluded) return;
		var window = Native.GetForegroundWindow();
		if(await SelectionConverter.ReadAsync() is not { } text || Native.GetForegroundWindow() != window) return;
		var caret = Caret.Find() ?? new Rectangle(Cursor.Position, new Size(1, Ui.S(18)));
		if(CheckerOf(layout) is not { } loading){ ShowSpellingText(L.F("{0}: no dictionary is turned on", layout.Name), caret); return; }
		if(WordTracker.Single(text) is not { } found){ ShowSpellingText(L.T("Select one word first"), caret); return; }
		var(known, words) = await Task.Run(async() =>
		{
			var checker = await loading;
			return(checker.Knows(found.Word), checker.Suggest(found.Word, 5, true));
		});
		if(Native.GetForegroundWindow() != window) return;
		var correct = L.F("{0}: spelled correctly", found.Word);
		if(words.Count == 0) ShowSpellingText((known) ? correct : L.F("{0}: not in the dictionary", found.Word), caret);
		else
		{
			_selection =(window, found.Before, found.After);
			_choices.ShowWords(words, caret,(known) ? correct : "");
		}
	}
	
	/// <summary>
	/// Closes the list of words when the caret may have moved, but not for a click in the list itself.
	/// </summary>
	void HideChoices(){
		if(_choices.Visible && !_choices.Bounds.Contains(Cursor.Position)) _choices.Hide();
	}
	
	/// <summary>
	/// Types the chosen word over the selected one, with the spaces and signs that were selected around it.
	/// </summary>
	/// <param name="word">The chosen word.</param>
	void Insert(string word){
		if(Native.GetForegroundWindow() != _selection.Window) return;
		Native.SendText(0, _selection.Before + word + _selection.After);
		_core.SkipWord();
	}
	
	/// <summary>
	/// Closes the windows, removes the tray icon and frees everything before Typelit ends.
	/// </summary>
	protected override void ExitThreadCore(){
		L.Changed -= OnLanguageChanged;
		Dictionaries.Changed -= OnDictionaryChanged;
		Microsoft.Win32.SystemEvents.UserPreferenceChanged -= OnPreferenceChanged;
		_timer.Stop();
		_timer.Dispose();
		_hintTimer.Dispose();
		_hint.Dispose();
		_spellingTimer.Dispose();
		_spelling.Dispose();
		_choices.Dispose();
		_settingsForm?.Close();
		CheatSheetForm.CloseOpen();
		_core.Dispose();
		_tray.Visible = false;
		_tray.Dispose();
		_menu.Dispose();
		foreach(var i in _icons.Values) i.Dispose();
		_icons.Clear();
		_ui.Dispose();
		base.ExitThreadCore();
	}
}

/// <summary>
/// Reads and converts the selected text of the active window by way of the clipboard.
/// </summary>
static class SelectionConverter
{
	/// <summary>
	/// Copies the selected text, converts it to or from the current alphabet, pastes the result and restores the clipboard. Nothing happens while a modifier key stays held or when the clipboard cannot be saved first, and something that is copied meanwhile stays on the clipboard.
	/// </summary>
	/// <param name="core">Running core that knows the current language.</param>
	/// <returns>A task that completes when the clipboard has been restored.</returns>
	public static async Task ConvertAsync(Core core){
		if(!await KeysReleasedAsync()) return;
		var layout = core.CurrentLayout(out bool excluded);
		if(layout == null || excluded) return;
		
		if(SaveClipboard() is not { } saved || !TryClipboard(Clipboard.Clear)){
			Log.Write("convert selection: the clipboard could not be saved");
			return;
		}
		
		var text = await CopyAsync();
		if(text.Length > 0){
			int latin = text.Count(c => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z');
			int other = text.Count(c => char.IsLetter(c) && c > '\u024F');
			var converted =(latin >= other) ? layout.Translate(text) : layout.Reverse(text);
			if(TryClipboard(() => Clipboard.SetText(converted))){
				Native.SendCtrlKey((ushort)'V');
				await Task.Delay(700);
				var left = converted;
				TryClipboard(() => left = Clipboard.GetText());
				if(left != converted) return;
			}
		}
		
		Restore(saved);
	}
	
	/// <summary>
	/// Copies the selected text and restores the clipboard at once.
	/// </summary>
	/// <returns>The text, which is empty when nothing is selected, or null when a modifier key stays held or the clipboard cannot be saved first.</returns>
	public static async Task<string?> ReadAsync(){
		if(!await KeysReleasedAsync()) return null;
		if(SaveClipboard() is not { } saved || !TryClipboard(Clipboard.Clear)){
			Log.Write("read selection: the clipboard could not be saved");
			return null;
		}
		var text = await CopyAsync();
		Restore(saved);
		return text;
	}
	
	/// <summary>
	/// Waits for a moment until the modifier keys of the key combination are released.
	/// </summary>
	/// <returns>True when no modifier key is held any more.</returns>
	static async Task<bool> KeysReleasedAsync(){
		for(int i = 0; i < 40 && AnyModifierDown(); i++) await Task.Delay(25);
		return !AnyModifierDown();
	}
	
	/// <summary>
	/// Copies the selected text to the empty clipboard.
	/// </summary>
	/// <returns>The text, or an empty string when nothing arrives.</returns>
	static async Task<string> CopyAsync(){
		Native.SendCtrlKey((ushort)'C');
		var text = "";
		for(int i = 0; i < 20 && text.Length == 0; i++){
			await Task.Delay(30);
			TryClipboard(() => text = Clipboard.GetText());
		}
		return text;
	}
	
	/// <summary>
	/// Puts the saved contents back on the clipboard.
	/// </summary>
	/// <param name="saved">Copy made before the clipboard was used.</param>
	static void Restore(DataObject saved){
		bool restored = TryClipboard(() => { if(saved.GetFormats().Length > 0) Clipboard.SetDataObject(saved, true); else Clipboard.Clear(); });
		if(!restored) Log.Write("selection: the clipboard could not be restored");
	}
	
	/// <summary>
	/// Copies the contents of the clipboard in every format that can be read.
	/// </summary>
	/// <returns>The copy, which has no formats when the clipboard is empty, or null when the contents cannot be read.</returns>
	static DataObject? SaveClipboard(){
		var copy = new DataObject();
		int formats = 0;
		bool read = TryClipboard(() =>
		{
			if(Clipboard.GetDataObject() is not { } current) return;
			var names = current.GetFormats(false);
			formats = names.Length;
			foreach(var format in names){
				try
				{
					if(current.GetData(format, false) is { } data) copy.SetData(format, false, data);
				}
				catch { }
			}
		});
		return(read &&(formats == 0 || copy.GetFormats().Length > 0)) ? copy : null;
	}
	
	/// <summary>
	/// Tells whether Shift, Ctrl, Alt or a Windows key is held.
	/// </summary>
	/// <returns>True while at least one of them is held.</returns>
	static bool AnyModifierDown() =>
		new[] { 0x10, 0x11, 0x12, 0x5B, 0x5C }.Any(vk =>(Native.GetAsyncKeyState(vk) & 0x8000) != 0);
	
	/// <summary>
	/// Works with the clipboard and tries again when another program is using it.
	/// </summary>
	/// <param name="work">Work to do.</param>
	/// <returns>True when the work succeeded.</returns>
	static bool TryClipboard(Action work){
		for(int i = 0; i < 5; i++){
			try { work(); return true; }
			catch(System.Runtime.InteropServices.ExternalException){ Thread.Sleep(30); }
			catch(Exception ex){ Log.Error("clipboard", ex); return false; }
		}
		return false;
	}
}