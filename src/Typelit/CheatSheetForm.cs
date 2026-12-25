namespace Typelit;

/// <summary>
/// Window that shows how to type every letter of a language.
/// </summary>
sealed class CheatSheetForm : Form
{
	static CheatSheetForm? _open;
	
	static readonly Color Back = Color.FromArgb(0x16, 0x20, 0x1B);
	static readonly Color Cell = Color.FromArgb(0x21, 0x2C, 0x26);
	static readonly Color CellEdge = Color.FromArgb(0x2A, 0x37, 0x30);
	static readonly Color KbCell = Color.FromArgb(0x1F, 0x4A, 0x34);
	static readonly Color KbEdge = Color.FromArgb(0x2E, 0x7A, 0x52);
	static readonly Color Fore = Color.FromArgb(0xEA, 0xF1, 0xED);
	static readonly Color Dim = Color.FromArgb(0xA3, 0xB3, 0xAB);
	
	const string Alphabet = "аәáбвгғґдђеёєжзиіїйјкқлљмнңњоөпрстћуұүўфхһцчџшщъыьэюяʼαάβγδεέζηήθιίϊκλμνξοόπρσςτυύϋφχψωώӀ";
	
	readonly Layout _layout;
	readonly List<(string Letter, string Typed, bool Keyboard)> _cells;
	const int Cols = 6;
	Rectangle _close;
	bool _closeHover;
	
	/// <summary>
	/// Closes the cheat sheet when it is open.
	/// </summary>
	public static void CloseOpen() => _open?.Close();
	
	/// <summary>
	/// Opens the cheat sheet for a language in place of the one that is open.
	/// </summary>
	/// <param name="layout">Language to show.</param>
	/// <param name="toggleKeys">Key combination that turns transliteration on and off, as shown at the bottom.</param>
	public static void ShowFor(Layout layout, string toggleKeys){
		_open?.Close();
		_open = new CheatSheetForm(layout, toggleKeys);
		_open.FormClosed +=(_, _) => _open = null;
		_open.Show();
		_open.Activate();
	}
	
	readonly string _toggleKeys;
	
	/// <summary>
	/// Collects the letters of the language in alphabetical order and sizes the window to fit them.
	/// </summary>
	/// <param name="layout">Language to show.</param>
	/// <param name="toggleKeys">Key combination that turns transliteration on and off, as shown at the bottom.</param>
	CheatSheetForm(Layout layout, string toggleKeys){
		_layout = layout;
		_toggleKeys = toggleKeys;
		Text = L.F("Typelit cheat sheet: {0}", layout.Name);
		Icon = Ui.AppIcon;
		FormBorderStyle = FormBorderStyle.None;
		AutoScaleMode = AutoScaleMode.None;
		TopMost = true;
		ShowInTaskbar = true;
		StartPosition = FormStartPosition.CenterScreen;
		BackColor = Back;
		KeyPreview = true;
		DoubleBuffered = true;
		
		var rules = layout.EffectiveRules.ToList();
		var results = rules.Select(r => r.Result).ToHashSet();
		_cells = rules.Where(r => r.Result.Length > 0 &&(r.Result == r.Result.ToLowerInvariant() || !char.IsLetter(r.Result[0]) || !results.Contains(r.Result.ToLowerInvariant()))).GroupBy(r => r.Result).OrderBy(g => { int i = Alphabet.IndexOf(g.Key[0]); return(i < 0) ? 1000 + g.Key[0] : i; }).Select(g =>(g.Key, string.Join(" · ", g.Select(r => r.Source).Distinct().Take(3)), g.Any(r => r.Keyboard.Length > 0))).Concat(layout.Combos.Select(c =>(c.Letter, c.Typed, false))).ToList();
		
		int rows = Math.Max(1,(_cells.Count + Cols - 1) / Cols);
		ClientSize = new Size(Ui.S(600), Ui.S(20 + 32 + 14) + rows * Ui.S(64) - Ui.S(6) + Ui.S(14 + 18 + 20));
		AccessibleName = Text + ". " + string.Join(", ", _cells.Select(c => $"{c.Letter} — {c.Typed}"));
		
		KeyDown +=(_, e) => { if(e.KeyCode == Keys.Escape) Close(); };
		MouseDown +=(_, e) =>
		{
			if(e.Button != MouseButtons.Left) return;
			if(_close.Contains(e.Location)) Close(); else Ui.DragMove(this);
		};
		MouseMove +=(_, e) => { bool h = _close.Contains(e.Location); if(h != _closeHover){ _closeHover = h; Cursor =(h) ? Cursors.Hand : Cursors.Default; Invalidate(_close); } };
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
	/// Draws the title, the close button, the letters and the keys at the bottom.
	/// </summary>
	/// <param name="e">The paint data.</param>
	protected override void OnPaint(PaintEventArgs e){
		var g = e.Graphics;
		int pad = Ui.S(22), y = Ui.S(20);
		
		Ui.Tile(g, new Rectangle(pad, y, Ui.S(30), Ui.S(30)), Ui.Blue, Color.White, Ui.Logo, Ui.F(11f, true));
		var title = L.F("Cheat sheet · {0}", _layout.Name);
		var tf = Ui.F(12f, true);
		int tx = pad + Ui.S(42);
		Ui.DrawText(g, title, tf, new Rectangle(tx, y, Ui.S(400), Ui.S(30)), Fore);
		if(_layout.Keyboard.Length > 0)
			Ui.DrawText(g, "· " + _layout.Keyboard, Ui.F(12f), new Rectangle(tx + Ui.TextWidth(title, tf) + Ui.S(6), y, Ui.S(120), Ui.S(30)), Dim);
		_close = new Rectangle(ClientSize.Width - pad - Ui.S(32), y - 1, Ui.S(32), Ui.S(32));
		Ui.FillRound(g, _close, Ui.S(8),(_closeHover) ? Color.FromArgb(0x33, 0x42, 0x3A) : Color.FromArgb(0x24, 0x30, 0x2A));
		Ui.IconClose(g, new RectangleF(_close.X + Ui.S(9), _close.Y + Ui.S(9), Ui.S(14), Ui.S(14)), Fore);
		
		y += Ui.S(32 + 14);
		int gap = Ui.S(6), w =(ClientSize.Width - pad * 2 - gap *(Cols - 1)) / Cols, h = Ui.S(58);
		for(int i = 0; i < _cells.Count; i++){
			var(letter, typed, kb) = _cells[i];
			var r = new Rectangle(pad + i % Cols *(w + gap), y + i / Cols *(h + gap), w, h);
			Ui.FillRound(g, r, Ui.S(9),(kb) ? KbCell : Cell,(kb) ? KbEdge : CellEdge);
			Ui.DrawText(g, letter, Ui.F(15f, true), new Rectangle(r.X, r.Y + Ui.S(6), r.Width, Ui.S(28)), Fore, center: true);
			Ui.DrawText(g, typed, Ui.Mono(9f), new Rectangle(r.X + Ui.S(4), r.Y + Ui.S(35), r.Width - Ui.S(8), Ui.S(16)), Dim, center: true);
		}
		
		int fy = ClientSize.Height - Ui.S(20) - Ui.S(18);
		int fx = pad;
		foreach(var(key, text) in new[] {("Esc", " — " + L.T("undo combination")),((_layout.ExactCase) ? "Shift" : "Caps Lock", " — " +((_layout.ExactCase) ? L.T("second letter of a pair") : L.T("capitals"))),(_toggleKeys, " — " + L.T("on / off")) }){
			Ui.DrawText(g, key, Ui.Mono(9f), new Rectangle(fx, fy, Ui.S(120), Ui.S(18)), Fore);
			fx += Ui.TextWidth(key, Ui.Mono(9f));
			Ui.DrawText(g, text, Ui.F(8.5f), new Rectangle(fx, fy, Ui.S(200), Ui.S(18)), Dim);
			fx += Ui.TextWidth(text, Ui.F(8.5f)) + Ui.S(18);
		}
	}
}