namespace Typelit;

/// <summary>
/// Short tour that is shown on the first start.
/// </summary>
sealed class WelcomeForm : Form
{
	static WelcomeForm? _open;
	
	readonly Core _core;
	readonly Action _openSettings;
	readonly TextBlock _title = new("", Ui.F(16f, true), Ui.Text);
	readonly TextBlock _body = new("", Ui.F(10f), Ui.Muted);
	readonly Panel _extra = new() { BackColor = Color.Transparent };
	readonly UiButton _back = new(L.T("Back"), ButtonKind.Secondary);
	readonly UiButton _next = new(L.T("Next"), ButtonKind.Primary);
	int _step;
	const int Steps = 3;
	
	/// <summary>
	/// Opens the tour, or brings the open one to the front.
	/// </summary>
	/// <param name="core">Running core whose settings the tour changes.</param>
	/// <param name="openSettings">Opens the settings window from the last step.</param>
	/// <param name="step">Step to start with.</param>
	public static void ShowFor(Core core, Action openSettings, int step = 0){
		if(_open is { IsDisposed: false }){ _open.Activate(); return; }
		_open = new WelcomeForm(core, openSettings);
		_open.Go(step);
		_open.FormClosed +=(_, _) => _open = null;
		_open.Show();
		_open.Activate();
	}
	
	/// <summary>
	/// Builds the window and shows the first step.
	/// </summary>
	/// <param name="core">Running core whose settings the tour changes.</param>
	/// <param name="openSettings">Opens the settings window from the last step.</param>
	WelcomeForm(Core core, Action openSettings){
		_core = core;
		_openSettings = openSettings;
		Text = L.T("Welcome to Typelit");
		Icon = Ui.AppIcon;
		AutoScaleMode = AutoScaleMode.None;
		FormBorderStyle = FormBorderStyle.FixedSingle;
		MaximizeBox = false;
		MinimizeBox = false;
		StartPosition = FormStartPosition.CenterScreen;
		Font = Ui.F(9.5f);
		ForeColor = Ui.Text;
		BackColor = Ui.Window;
		DoubleBuffered = true;
		ClientSize = new Size(Ui.S(560), Ui.S(400));
		
		int pad = Ui.S(32), top = Ui.S(104), width = ClientSize.Width - pad * 2;
		_title.SetBounds(pad, top, width, Ui.S(32));
		_body.SetBounds(pad, top + Ui.S(40), width, Ui.S(120));
		_extra.SetBounds(pad, top + Ui.S(170), width, Ui.S(44));
		_next.Location = new Point(ClientSize.Width - pad - _next.Width, ClientSize.Height - Ui.S(24) - _next.Height);
		_back.Location = new Point(_next.Left - Ui.S(8) - _back.Width, _next.Top);
		_back.Click +=(_, _) => Go(_step - 1);
		_next.Click +=(_, _) => { if(_step == Steps - 1) Close(); else Go(_step + 1); };
		Controls.AddRange(new Control[] { _title, _body, _extra, _back, _next });
		AcceptButton = null;
		KeyPreview = true;
		KeyDown +=(_, e) => { if(e.KeyCode == Keys.Escape) Close(); };
		Go(0);
	}
	
	/// <summary>
	/// Applies the Typelit window style once the window exists.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnHandleCreated(EventArgs e){
		base.OnHandleCreated(e);
		Ui.Style(this);
	}
	
	/// <summary>
	/// Applies the colours of the theme once the window is visible.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnShown(EventArgs e){
		base.OnShown(e);
		Ui.Theme(this);
	}
	
	/// <summary>
	/// Shows a step of the tour.
	/// </summary>
	/// <param name="step">Step to show; a number out of range gives the nearest step.</param>
	void Go(int step){
		_step = Math.Clamp(step, 0, Steps - 1);
		foreach(Control c in _extra.Controls.Cast<Control>().ToList()){ _extra.Controls.Remove(c); c.Dispose(); }
		var s = _core.Settings;
		switch(_step){
			case 0:
				var lang = InputLanguage.CurrentInputLanguage;
				_title.Text = L.T("Choose a language for your keyboard");
				_body.Text = L.F("Typelit only works on the Windows layouts you give a language to; on the others it stays silent. Pick the language for your current layout, {0}. You can change it later in Settings → Layouts.", lang.LayoutName);
				_extra.Controls.Add(LanguageBox(lang));
				break;
			case 1:
				_title.Text = L.T("Keys to remember");
				_body.Text = string.Join("\n", new[]
				{
					L.F("{0}: turn transliteration on and off", s.ToggleHotkey),
					L.F("{0}: next language for this layout", s.SwitchHotkey),
					L.F("{0}: convert selected text", s.ConvertHotkey),
					L.T("Esc: undo the last combination, for example in Russian: s h Esc → «сх»"),
				});
				break;
			default:
				_title.Text = L.T("The icon shows what is on");
				_body.Text = L.T("Green: transliteration is on. Blue: normal typing. Orange: this app is excluded. Grey: turned off. Click the icon in the tray to open the settings; the cheat sheet with all letters is in Settings → General.");
				var settings = new UiButton(L.T("Open settings"), ButtonKind.Secondary, Ui.IconGear);
				settings.Click +=(_, _) => { Close(); _openSettings(); };
				_extra.Controls.Add(settings);
				break;
		}
		_body.Top = Math.Max(_title.Top + Ui.S(40), _title.Bottom + Ui.S(10));
		_extra.Top = _body.Bottom + Ui.S(20);
		_back.Visible = _step > 0;
		_next.Text =(_step == Steps - 1) ? L.T("Done") : L.T("Next");
		_next.FitWidth();
		_next.Location = new Point(ClientSize.Width - Ui.S(32) - _next.Width, _next.Top);
		_back.Location = new Point(_next.Left - Ui.S(8) - _back.Width, _next.Top);
		if(IsHandleCreated) Ui.Theme(this);
		Invalidate();
	}
	
	/// <summary>
	/// Creates the list that chooses a language for a Windows layout and saves the choice at once.
	/// </summary>
	/// <param name="lang">Windows layout to choose for.</param>
	/// <returns>The list.</returns>
	ComboBox LanguageBox(InputLanguage lang){
		var key = Native.HklKey(lang.Handle);
		var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = Ui.S(260), AccessibleName = L.F("Language for {0}", lang.LayoutName) };
		var values = new List<string> { "" };
		box.Items.Add(L.T("Normal typing"));
		foreach(var l in _core.Layouts.Values.OrderBy(l => l.Name)){
			values.Add(l.FileName);
			box.Items.Add(l.Name);
		}
		var current =(_core.Settings.Bindings.TryGetValue(key, out var f)) ? f : "";
		box.SelectedIndex = Math.Max(0, values.FindIndex(v => v.Equals(current, StringComparison.OrdinalIgnoreCase)));
		box.SelectedIndexChanged +=(_, _) =>
		{
			var s = _core.Settings.Clone();
			var v = values[box.SelectedIndex];
			if(v.Length == 0) s.Bindings.Remove(key); else s.Bindings[key] = v;
			try { s.Save(); _core.ApplySettings(s); }
			catch(Exception ex){ Log.Error("save settings", ex); }
		};
		return box;
	}
	
	/// <summary>
	/// Draws the logo, the step number and the dots that show the progress.
	/// </summary>
	/// <param name="e">The paint data.</param>
	protected override void OnPaint(PaintEventArgs e){
		var g = e.Graphics;
		int pad = Ui.S(32), size = Ui.S(48);
		if(Brand.Image(Brand.AppName, size) is { } img) g.DrawImage(img, pad, Ui.S(28), size, size);
		else Ui.Tile(g, new Rectangle(pad, Ui.S(28), size, size), Ui.Blue, Color.White, Ui.Logo, Ui.F(18f, true));
		Ui.DrawText(g, "Typelit", Ui.F(13f, true), new Rectangle(pad + size + Ui.S(14), Ui.S(28), Ui.S(200), Ui.S(26)), Ui.Text);
		Ui.DrawText(g, L.F("Step {0} of {1}", _step + 1, Steps), Ui.F(9f), new Rectangle(pad + size + Ui.S(14), Ui.S(54), Ui.S(200), Ui.S(20)), Ui.Muted);
		
		int d = Ui.S(8), gap = Ui.S(6), x = ClientSize.Width - pad - Steps * d -(Steps - 1) * gap;
		g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
		for(int i = 0; i < Steps; i++){
			using var b = new SolidBrush((i == _step) ? Ui.Accent : Ui.Dot);
			g.FillEllipse(b, x + i *(d + gap), Ui.S(48), d, d);
		}
	}
}