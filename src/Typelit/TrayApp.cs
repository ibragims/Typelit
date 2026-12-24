using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Typelit;

/// <summary>
/// Runs Typelit from the tray: shows the icon, the panel, the hints and the windows.
/// </summary>
sealed class TrayApp : ApplicationContext
{
	readonly Core _core;
	readonly NotifyIcon _tray;
	readonly System.Windows.Forms.Timer _timer;
	readonly Dictionary<string, Icon> _icons = new();
	readonly Control _ui = new();
	string _shownKey = "";
	SettingsForm? _settingsForm;
	TrayFlyout? _flyout;
	DateTime _flyoutClosed;
	bool _converting;
	readonly HintWindow _hint = new();
	readonly System.Windows.Forms.Timer _hintTimer = new() { Interval = 4000 };
	bool _hintQueued;
	bool? _wasOn;
	IntPtr _lastFg;

	/// <summary>
	/// Shows the tray icon and starts following the core, the theme and the interface language.
	/// </summary>
	/// <param name="core">Running core to show and control.</param>
	public TrayApp(Core core){
		_core = core;
		_ui.CreateControl();

		_tray = new NotifyIcon { Visible = true, Text = "Typelit" };
		_tray.MouseUp +=(_, e) => { if(e.Button is MouseButtons.Left or MouseButtons.Right) ToggleFlyout(); };

		_core.StateChanged += UpdateIcon;
		_core.StateChanged +=() => _ui.BeginInvoke(() => { if(_settingsForm is { IsDisposed: false } form) form.TakeLanguages(); });
		_core.ConvertSelectionRequested += RequestConvert;
		_core.PendingChanged += QueueHint;
		_core.LanguageSwitched +=layout => _ui.BeginInvoke(() => OnLanguageSwitched(layout));
		_hintTimer.Tick +=(_, _) => HideHint();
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
			if(r == null || !Updates.IsNewer(r.Version) || r.Version == s.SkippedVersion) return;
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
	/// Opens the panel at the tray, or closes it. A click that has just closed the panel does not open it again.
	/// </summary>
	void ToggleFlyout(){
		if(_flyout is { IsDisposed: false }){ _flyout.Close(); return; }
		if((DateTime.Now - _flyoutClosed).TotalMilliseconds < 300) return;
		_flyout = new TrayFlyout(_core, this);
		_flyout.FormClosed +=(_, _) => { _flyoutClosed = DateTime.Now; _flyout = null; };
		_flyout.ShowAtTray();
	}

	/// <summary>
	/// Ends Typelit.
	/// </summary>
	public void Exit() => ExitThread();

	/// <summary>
	/// Closes the panel and reopens the settings in the new colours when Windows switches between light and dark.
	/// </summary>
	/// <param name="sender">Source of the event.</param>
	/// <param name="e">The event data.</param>
	void OnPreferenceChanged(object? sender, Microsoft.Win32.UserPreferenceChangedEventArgs e){
		if(e.Category != Microsoft.Win32.UserPreferenceCategory.General) return;
		_ui.BeginInvoke(() =>
		{
			if(!Ui.RefreshTheme()) return;
			_flyout?.Close();
			if(_settingsForm is not { IsDisposed: false } old) return;
			ReopenSettings(old, old.CurrentPage);
		});
	}

	/// <summary>
	/// Updates the icon and reopens the settings after the interface language has changed.
	/// </summary>
	void OnLanguageChanged(){
		_shownKey = "";
		UpdateIcon();
		_flyout?.Close();
		CheatSheetForm.CloseOpen();
		if(_settingsForm is not { IsDisposed: false } old) return;
		ReopenSettings(old, 3);
	}

	/// <summary>
	/// Replaces the settings window with a new one at the same place.
	/// </summary>
	/// <param name="old">Window to replace.</param>
	/// <param name="page">Page to show.</param>
	void ReopenSettings(SettingsForm old, int page){
		var bounds = old.Bounds;
		var maximized = old.WindowState == FormWindowState.Maximized;
		old.Close();
		ShowSettings(page);
		if(_settingsForm == null) return;
		_settingsForm.StartPosition = FormStartPosition.Manual;
		_settingsForm.Bounds = bounds;
		if(maximized) _settingsForm.WindowState = FormWindowState.Maximized;
	}

	/// <summary>
	/// Opens the panel and keeps it open when it loses the focus.
	/// </summary>
	public void ShowPanelForPreview(){
		ToggleFlyout();
		_flyout!.KeepOpen = true;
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
		if(st.Key == _shownKey) return;
		_shownKey = st.Key;
		_tray.Icon = GetIcon((st.Key.StartsWith("on:")) ? "on" : st.Key, Ui.Logo, st.Color);
		var tip = st.Tooltip;
		_tray.Text =(tip.Length > 63) ? tip[..63] : tip;
	}

	/// <summary>
	/// Returns the tray icon for a status and remembers it.
	/// </summary>
	/// <param name="key">Identifier of the status.</param>
	/// <param name="label">Letter to draw when there is no ready icon.</param>
	/// <param name="back">Colour of the status.</param>
	/// <returns>The shared icon.</returns>
	Icon GetIcon(string key, string label, Color back){
		if(_icons.TryGetValue(key, out var ic)) return ic;
		int size = SystemInformation.SmallIconSize.Width;
		ic =((label == Ui.Logo && Brand.NameOf(back) is { } name) ? Brand.TrayIcon(name, size) : null) ?? MakeIcon(label, back, size);
		_icons[key] = ic;
		return ic;
	}

	/// <summary>
	/// Draws an icon with a letter on a rounded square.
	/// </summary>
	/// <param name="label">Text to draw.</param>
	/// <param name="back">Colour of the square.</param>
	/// <param name="size">Width and height in pixels.</param>
	/// <returns>A new icon.</returns>
	public static Icon MakeIcon(string label, Color back, int size){
		using var bmp = new Bitmap(size, size);
		using(var g = Graphics.FromImage(bmp)){
			g.SmoothingMode = SmoothingMode.AntiAlias;
			g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
			g.Clear(Color.Transparent);
			using var path = RoundedRect(new RectangleF(0, 0, size - 1, size - 1), size / 5f);
			using var brush = new SolidBrush(back);
			g.FillPath(brush, path);
			float fontSize =(label.Length > 1) ? size * 0.42f : size * 0.6f;
			using var font = new Font("Segoe UI", fontSize, FontStyle.Bold, GraphicsUnit.Pixel);
			using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
			g.DrawString(label, font, Brushes.White, new RectangleF(0, 1, size, size), sf);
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
		_settingsForm = new SettingsForm(_core, tab);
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
	/// Closes the windows, removes the tray icon and frees everything before Typelit ends.
	/// </summary>
	protected override void ExitThreadCore(){
		L.Changed -= OnLanguageChanged;
		Microsoft.Win32.SystemEvents.UserPreferenceChanged -= OnPreferenceChanged;
		_timer.Stop();
		_timer.Dispose();
		_hintTimer.Dispose();
		_hint.Dispose();
		_flyout?.Close();
		_settingsForm?.Close();
		CheatSheetForm.CloseOpen();
		_core.Dispose();
		_tray.Visible = false;
		_tray.Dispose();
		foreach(var i in _icons.Values) i.Dispose();
		_icons.Clear();
		_ui.Dispose();
		base.ExitThreadCore();
	}
}

/// <summary>
/// Converts the selected text of the active window by way of the clipboard.
/// </summary>
static class SelectionConverter
{
	/// <summary>
	/// Copies the selected text, converts it to or from the current alphabet, pastes the result and restores the clipboard. Nothing happens while a modifier key stays held or when the clipboard cannot be saved first, and something that is copied meanwhile stays on the clipboard.
	/// </summary>
	/// <param name="core">Running core that knows the current language.</param>
	/// <returns>A task that completes when the clipboard has been restored.</returns>
	public static async Task ConvertAsync(Core core){
		for(int i = 0; i < 40 && AnyModifierDown(); i++) await Task.Delay(25);
		if(AnyModifierDown()) return;

		var layout = core.CurrentLayout(out bool excluded);
		if(layout == null || excluded) return;

		if(SaveClipboard() is not { } saved || !TryClipboard(Clipboard.Clear)){
			Log.Write("convert selection: the clipboard could not be saved");
			return;
		}

		Native.SendCtrlKey((ushort)'C');
		var text = "";
		for(int i = 0; i < 20 && text.Length == 0; i++){
			await Task.Delay(30);
			TryClipboard(() => text = Clipboard.GetText());
		}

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

		bool restored = TryClipboard(() => { if(saved.GetFormats().Length > 0) Clipboard.SetDataObject(saved, true); else Clipboard.Clear(); });
		if(!restored) Log.Write("convert selection: the clipboard could not be restored");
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