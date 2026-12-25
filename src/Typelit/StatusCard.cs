namespace Typelit;

/// <summary>
/// Card with the current status, the main switch and the meaning of the icon colours.
/// </summary>
sealed class StatusCard : Card
{
	readonly Core _core;
	readonly ToggleSwitch _switch = new() { AccessibleName = L.T("Transliteration") };
	readonly HeaderView _header = new();
	bool _updating;
	
	/// <summary>
	/// Builds the card and shows the current status.
	/// </summary>
	/// <param name="core">Running core to show and control.</param>
	public StatusCard(Core core){
		_core = core;
		Padding = new Padding(Ui.S(16), Ui.S(14), Ui.S(16), Ui.S(14));
		Gap = Ui.S(12);
		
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
		Controls.Add(top);
		Controls.Add(new Legend());
		Sync();
	}
	
	/// <summary>
	/// Shows the current status and sets the switch without reacting to it as a click.
	/// </summary>
	public void Sync(){
		var st = Status.Of(_core);
		_updating = true;
		_switch.Checked = _core.Enabled;
		_switch.Enabled = st.Key != "none" && st.Key != "excl";
		_updating = false;
		_header.Set(st.Color,(st.Key.StartsWith("on:")) ? st.Layout!.Name : st.Title,
			(st.Key == "excl") ? st.Subtitle : st.LayoutName +((st.Keyboard.Length > 0) ? " · " + st.Keyboard : ""));
	}
	
	/// <summary>
	/// Top of the card with the status icon, title and status line.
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
		/// Shows another status and lets the card adjust the height when something changed.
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
		readonly(Color Back, string Text)[] _items = {(Ui.Accent, L.T("transliteration")),(Ui.Blue, L.T("normal typing")),(Ui.Orange, L.T("excluded")),(Ui.Grey, L.T("off")) };
		readonly string _title = L.T("Icon colour");
		
		/// <summary>
		/// Creates the explanation with a text for screen readers.
		/// </summary>
		public Legend(){
			SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
			BackColor = Color.Transparent;
			AccessibleRole = AccessibleRole.StaticText;
			AccessibleName = L.T("Icon colour: green is transliteration, blue is normal typing, orange is an excluded app, grey is off");
			Height = Ui.S(30);
		}
		
		/// <summary>
		/// Places the title and the four colours next to each other and starts a new line when one does not fit.
		/// </summary>
		/// <returns>Top left corner of the title and then of each colour.</returns>
		List<Point> Places(){
			var widths = _items.Select(i => Ui.S(18 + 8) + Ui.TextWidth(i.Text, Ui.F(8.5f))).Prepend(Ui.TextWidth(_title, Ui.F(8.5f, true)));
			var places = new List<Point>();
			int x = 0, y = Ui.S(12);
			foreach(int width in widths){
				if(x > 0 && x + width > Width){ x = 0; y += Ui.S(24); }
				places.Add(new Point(x, y));
				x += width + Ui.S(18);
			}
			return places;
		}
		
		/// <summary>
		/// Makes the explanation tall enough for its lines.
		/// </summary>
		/// <param name="e">The event data.</param>
		protected override void OnResize(EventArgs e){
			base.OnResize(e);
			int want = Places()[^1].Y + Ui.S(18);
			if(Height != want) Height = want;
		}
		
		/// <summary>
		/// Draws the line, the title and the four icons with their labels.
		/// </summary>
		/// <param name="e">The paint data.</param>
		protected override void OnPaint(PaintEventArgs e){
			var g = e.Graphics;
			int s = Ui.S(18), left = s + Ui.S(8);
			var places = Places();
			using(var pen = new Pen(Ui.Line)) g.DrawLine(pen, 0, 0, Width, 0);
			Ui.DrawText(g, _title, Ui.F(8.5f, true), new Rectangle(places[0], new Size(Width, s)), Ui.Muted);
			for(int i = 0; i < _items.Length; i++){
				var p = places[i + 1];
				Ui.Tile(g, new Rectangle(p.X, p.Y, s, s), _items[i].Back, Color.White, Ui.Logo, Ui.F(7.5f, true));
				Ui.DrawText(g, _items[i].Text, Ui.F(8.5f), new Rectangle(p.X + left, p.Y, Width - p.X - left, s), Ui.Text);
			}
		}
	}
}