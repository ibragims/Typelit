namespace Typelit;

/// <summary>
/// Panel at the tray with the status, the main switch and the settings button.
/// </summary>
sealed class TrayFlyout : Form
{
	readonly Core _core;
	readonly TrayApp _app;
	readonly ToggleSwitch _switch = new() { AccessibleName = L.T("Transliteration") };
	readonly Stack _body = new() { Gap = Ui.S(14), AutoHeight = true };
	readonly HeaderView _header = new();
	readonly System.Windows.Forms.Timer _timer = new() { Interval = 300 };
	bool _updating;
	public bool KeepOpen { get; set; }

	/// <summary>
	/// Builds the panel and starts following the status.
	/// </summary>
	/// <param name="core">Running core to show and control.</param>
	/// <param name="app">Tray application that opens the settings and ends Typelit.</param>
	public TrayFlyout(Core core, TrayApp app){
		_core = core;
		_app = app;
		FormBorderStyle = FormBorderStyle.None;
		ShowInTaskbar = false;
		TopMost = true;
		StartPosition = FormStartPosition.Manual;
		AutoScaleMode = AutoScaleMode.None;
		BackColor = Ui.Window;
		Font = Ui.F(9.5f);
		KeyPreview = true;
		Width = Ui.S(348);
		Padding = new Padding(Ui.S(16));

		_body.Dock = DockStyle.Top;

		var top = new Panel { Height = Ui.S(52), BackColor = Color.Transparent };
		top.Controls.Add(_header);
		top.Controls.Add(_switch);
		top.Layout +=(_, _) =>
		{
			int want = _header.HeightFor(top.Width - _switch.Width - Ui.S(10));
			if(top.Height != want) top.Height = want;
			_switch.Location = new Point(top.Width - _switch.Width,(top.Height - _switch.Height) / 2);
			_header.SetBounds(0, 0, _switch.Left - Ui.S(10), top.Height);
		};
		_switch.CheckedChanged +=(_, _) => { if(!_updating) _core.SetEnabled(_switch.Checked); };
		_body.Controls.Add(top);

		var settings = new UiButton(L.T("Settings"), ButtonKind.Secondary, Ui.IconGear);
		settings.Click +=(_, _) => { Close(); _app.ShowSettings(); };
		_body.Controls.Add(settings);

		_body.Controls.Add(new Legend { Height = Ui.S(78) });
		var foot = new Panel { Height = Ui.S(30), BackColor = Color.Transparent };
		var version = new Label { Text = "Typelit " + Ui.Version, AutoSize = true, ForeColor = Ui.Muted, Font = Ui.F(8.5f), BackColor = Color.Transparent };
		var exit = new UiButton(L.T("Exit"), ButtonKind.Ghost) { Height = Ui.S(30) };
		exit.Click +=(_, _) => { Close(); _app.Exit(); };
		foot.Controls.Add(version);
		foot.Controls.Add(exit);
		foot.Layout +=(_, _) =>
		{
			version.Location = new Point(0,(foot.Height - version.Height) / 2);
			exit.Location = new Point(foot.Width - exit.Width, 0);
		};
		_body.Controls.Add(foot);

		Controls.Add(_body);
		_body.SizeChanged +=(_, _) => FitHeight();

		Deactivate +=(_, _) => { if(!KeepOpen) Close(); };
		KeyDown +=(_, e) => { if(e.KeyCode == Keys.Escape) Close(); };
		_timer.Tick +=(_, _) => Sync();
		FormClosed +=(_, _) => _timer.Dispose();
		Sync();
	}

	protected override CreateParams CreateParams
	{
		get { var cp = base.CreateParams; cp.ClassStyle |= 0x20000; return cp; }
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
	/// Sizes and places the panel and starts refreshing it.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnShown(EventArgs e){
		base.OnShown(e);
		Width = Ui.S(348);
		Sync();
		_body.PerformLayout();
		FitHeight();
		Place();
		Activate();
		_timer.Start();
	}

	/// <summary>
	/// Draws the frame of the panel.
	/// </summary>
	/// <param name="e">The paint data.</param>
	protected override void OnPaint(PaintEventArgs e){
		using var pen = new Pen(Ui.Field);
		e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
	}

	/// <summary>
	/// Shows the panel in the corner of the screen and gives it the focus.
	/// </summary>
	public void ShowAtTray(){
		Place();
		Show();
		Activate();
	}

	/// <summary>
	/// Moves the panel to the bottom right corner of the screen with the mouse.
	/// </summary>
	void Place(){
		var wa = Screen.FromPoint(Cursor.Position).WorkingArea;
		int m = Ui.S(12);
		Location = new Point(wa.Right - Width - m, wa.Bottom - Height - m);
	}

	/// <summary>
	/// Sizes the panel to its content and keeps its bottom edge in place while it is open.
	/// </summary>
	void FitHeight(){
		int bottom = Bottom;
		ClientSize = new Size(ClientSize.Width, _body.Height + Padding.Vertical);
		if(Visible) Top = bottom - Height;
	}

	/// <summary>
	/// Shows the current status and sets the switch without reacting to it as a click.
	/// </summary>
	void Sync(){
		var st = Status.Of(_core);
		_updating = true;
		_switch.Checked = _core.Enabled;
		_switch.Enabled = st.Key != "none" && st.Key != "excl";
		_updating = false;
		_header.Set(st.Color,(st.Key.StartsWith("on:")) ? st.Layout!.Name : st.Title,
			(st.Key == "excl") ? st.Subtitle : st.LayoutName +((st.Keyboard.Length > 0) ? " · " + st.Keyboard : ""));
	}

	/// <summary>
	/// Top of the panel with the status icon, title and status line.
	/// </summary>
	sealed class HeaderView : Control
	{
		Color _color = Ui.Accent;
		string _title = "", _sub = "";

		/// <summary>
		/// Creates an empty header.
		/// </summary>
		public HeaderView(){
			SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
			BackColor = Color.Transparent;
			AccessibleRole = AccessibleRole.StaticText;
		}

		/// <summary>
		/// Shows another status and lets the panel adjust the height when something changed.
		/// </summary>
		/// <param name="c">Colour of the status.</param>
		/// <param name="title">Main text.</param>
		/// <param name="sub">Status line under the title.</param>
		public void Set(Color c, string title, string sub){
			if(c == _color && title == _title && sub == _sub) return;
			_color = c; _title = title; _sub = sub;
			AccessibleName = title + ". " + sub;
			Parent?.PerformLayout();
			Invalidate();
		}

		static int TextLeft => Ui.S(48) + Ui.S(14);

		/// <summary>
		/// Measures the title at the given header width.
		/// </summary>
		/// <param name="width">Header width in pixels.</param>
		/// <returns>Title height in pixels, at least one line.</returns>
		int TitleHeight(int width) => Math.Max(Ui.S(24), Ui.TextHeight(_title, Ui.F(12f, true), width - TextLeft));

		/// <summary>
		/// Measures the status line under the title at the given header width.
		/// </summary>
		/// <param name="width">Header width in pixels.</param>
		/// <returns>Status line height in pixels, at least one line.</returns>
		int SubHeight(int width) => Math.Max(Ui.S(18), Ui.TextHeight(_sub, Ui.F(8.5f), width - TextLeft));

		/// <summary>
		/// Returns the header height that shows the whole title and status line at the given width.
		/// </summary>
		/// <param name="width">Header width in pixels.</param>
		/// <returns>Header height in pixels.</returns>
		public int HeightFor(int width) => Ui.S(52) + TitleHeight(width) - Ui.S(24) + SubHeight(width) - Ui.S(18);

		/// <summary>
		/// Draws the icon, the title and the status line.
		/// </summary>
		/// <param name="e">The paint data.</param>
		protected override void OnPaint(PaintEventArgs e){
			int t = Ui.S(48);
			Ui.Tile(e.Graphics, new Rectangle(0,(Height - t) / 2, t, t), _color, Color.White, Ui.Logo, Ui.F(17f, true));
			int x = TextLeft, th = TitleHeight(Width), sh = SubHeight(Width);
			Ui.DrawText(e.Graphics, _title, Ui.F(12f, true), new Rectangle(x, Ui.S(5), Width - x, th), Ui.Text, wrap: th > Ui.S(24));
			Ui.DrawText(e.Graphics, _sub, Ui.F(8.5f), new Rectangle(x, Ui.S(5) + th, Width - x, sh), Ui.Muted, wrap: sh > Ui.S(18));
		}
	}

	/// <summary>
	/// Explanation of the four icon colours.
	/// </summary>
	sealed class Legend : Control
	{
		/// <summary>
		/// Creates the explanation with a text for screen readers.
		/// </summary>
		public Legend(){
			SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
			BackColor = Color.Transparent;
			AccessibleRole = AccessibleRole.StaticText;
			AccessibleName = L.T("Icon colour: green is transliteration, blue is normal typing, orange is an excluded app, grey is off");
		}

		/// <summary>
		/// Finds where the second column starts, moving it left when its labels need more than half of the width.
		/// </summary>
		/// <param name="labels">The four labels, row by row.</param>
		/// <returns>Left edge of the second column in pixels.</returns>
		int SecondColumn(string[] labels){
			int icon = Ui.S(18) + Ui.S(8), half = Width / 2;
			int first = icon + Math.Max(Ui.TextWidth(labels[0], Ui.F(8.5f)), Ui.TextWidth(labels[2], Ui.F(8.5f))) + Ui.S(10);
			int second = icon + Math.Max(Ui.TextWidth(labels[1], Ui.F(8.5f)), Ui.TextWidth(labels[3], Ui.F(8.5f))) + Ui.S(2);
			return(second > half) ? Math.Max(first, Width - second) : half;
		}

		/// <summary>
		/// Draws the four icons with their labels in two columns.
		/// </summary>
		/// <param name="e">The paint data.</param>
		protected override void OnPaint(PaintEventArgs e){
			var g = e.Graphics;
			using(var pen = new Pen(Ui.Line)) g.DrawLine(pen, 0, 0, Width, 0);
			Ui.DrawText(g, L.T("Icon colour"), Ui.F(8.5f, true), new Rectangle(0, Ui.S(10), Width, Ui.S(18)), Ui.Muted);
			(Color c, string t)[] items = {(Ui.Accent, L.T("transliteration")),(Ui.Blue, L.T("normal typing")),(Ui.Orange, L.T("excluded")),(Ui.Grey, L.T("off")) };
			int column = SecondColumn(items.Select(i => i.t).ToArray()), s = Ui.S(18);
			for(int i = 0; i < items.Length; i++){
				int x = i % 2 * column, y = Ui.S(34) + i / 2 * Ui.S(24);
				int room =((i % 2 == 0) ? column : Width - column) - s - Ui.S(8);
				Ui.Tile(g, new Rectangle(x, y, s, s), items[i].c, Color.White, Ui.Logo, Ui.F(7.5f, true));
				Ui.DrawText(g, items[i].t, Ui.F(8.5f), new Rectangle(x + s + Ui.S(8), y, room, s), Ui.Text);
			}
		}
	}
}