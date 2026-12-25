using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Typelit;

/// <summary>
/// Colours, fonts, sizes and drawing helpers shared by all windows.
/// </summary>
static class Ui
{
	public static bool Dark { get; private set; } = ReadDark();
	
	/// <summary>
	/// Reads whether apps should be dark. The TYPELIT_THEME environment variable wins over the Windows setting.
	/// </summary>
	/// <returns>True for the dark theme.</returns>
	static bool ReadDark(){
		if(Environment.GetEnvironmentVariable("TYPELIT_THEME") is { Length: > 0 } forced) return forced == "dark";
		try
		{
			using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
			return key?.GetValue("AppsUseLightTheme") is int v && v == 0;
		}
		catch { return false; }
	}
	
	/// <summary>
	/// Reads the theme again.
	/// </summary>
	/// <returns>True when it has changed.</returns>
	public static bool RefreshTheme(){
		var dark = ReadDark();
		if(dark == Dark) return false;
		Dark = dark;
		return true;
	}
	
	/// <summary>
	/// Chooses a colour for the current theme.
	/// </summary>
	/// <param name="light">Colour in the light theme as RGB.</param>
	/// <param name="dark">Colour in the dark theme as RGB.</param>
	/// <returns>The opaque colour.</returns>
	static Color C(int light, int dark) => Color.FromArgb(unchecked((int)0xFF000000) |((Dark) ? dark : light));
	
	public static Color Accent => C(0x18794E, 0x2E9E68);
	public static Color AccentDark => C(0x0F5A38, 0x23845A);
	public static Color AccentSoft => C(0xE4F3EB, 0x1C3A2C);
	public static Color Text => C(0x1B1F1D, 0xE6ECE9);
	public static Color Muted => C(0x55605B, 0xA0ACA6);
	public static Color Border => C(0xDDE3E0, 0x34403A);
	public static Color Line => C(0xE6EAE8, 0x2C3631);
	public static Color Window => C(0xF7F9F8, 0x161B19);
	public static Color Side => C(0xEEF2F0, 0x1E2522);
	public static Color Surface => C(0xFFFFFF, 0x1F2724);
	public static Color SurfaceHover => C(0xF2F5F4, 0x27312C);
	public static Color Field => C(0xC9D1CD, 0x4A5651);
	public static Color Off => C(0xAEB7B3, 0x5E6964);
	public static Color Dot => C(0xC3CBC7, 0x5E6964);
	public static Color Hover => C(0xE3E9E6, 0x2A332F);
	public static Color Blue => C(0x2D5FD3, 0x4A7BEA);
	public static Color Orange => C(0xC2560F, 0xE0732A);
	public static Color OrangeSoft => C(0xFDF0E7, 0x3A2616);
	public static Color Grey => C(0x6B7470, 0x8A938F);
	
	/// <summary>
	/// Gives the standard controls inside a control the colours of the theme.
	/// </summary>
	/// <param name="root">Control whose children are coloured, at every depth.</param>
	public static void Theme(Control root){
		foreach(Control c in root.Controls){
			switch(c){
				case TextBox or ListBox when c.BackColor == SystemColors.Window || c.BackColor == SystemColors.Control:
					c.BackColor = Surface;
					c.ForeColor = Text;
					if(c is TextBox tb && Dark) tb.BorderStyle = BorderStyle.FixedSingle;
					break;
				case ComboBox cb:
					cb.BackColor = Surface;
					cb.ForeColor = Text;
					if(Dark) cb.FlatStyle = FlatStyle.Flat;
					break;
				case DataGridView g:
					g.BackgroundColor = Surface;
					g.GridColor = Line;
					g.DefaultCellStyle.BackColor = Surface;
					g.DefaultCellStyle.ForeColor = Text;
					g.DefaultCellStyle.SelectionBackColor = AccentSoft;
					g.DefaultCellStyle.SelectionForeColor = Text;
					g.ColumnHeadersDefaultCellStyle.BackColor = Surface;
					g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Surface;
					g.ColumnHeadersDefaultCellStyle.ForeColor = Muted;
					break;
				case Label l when l.ForeColor == SystemColors.ControlText:
					l.ForeColor = Text;
					break;
			}
			if(Dark && c.IsHandleCreated) DarkScroll(c);
			Theme(c);
		}
	}
	
	/// <summary>
	/// Gives a control dark scroll bars. Failures are ignored.
	/// </summary>
	/// <param name="c">Control to change.</param>
	static void DarkScroll(Control c){
		try { Native.SetWindowTheme(c.Handle,(c is ComboBox) ? "DarkMode_CFD" : "DarkMode_Explorer", null); }
		catch { }
	}
	
	public static readonly float K = GetScale();
	
	/// <summary>
	/// Reads the scale of the screen.
	/// </summary>
	/// <returns>The scale, where 1 stands for 96 dots per inch.</returns>
	static float GetScale(){ using var g = Graphics.FromHwnd(IntPtr.Zero); return g.DpiX / 96f; }
	
	/// <summary>
	/// Scales a size to the screen.
	/// </summary>
	/// <param name="v">Size at 96 dots per inch.</param>
	/// <returns>Size in pixels.</returns>
	public static int S(float v) =>(int)Math.Round(v * K);
	
	static readonly Dictionary<(float, bool, string), Font> _fonts = new();
	
	/// <summary>
	/// Returns a shared font, which must not be disposed.
	/// </summary>
	/// <param name="pt">Size in points.</param>
	/// <param name="semibold">Whether to use the semibold variant when no family is given.</param>
	/// <param name="family">Font family, or null for the interface font.</param>
	/// <returns>The font.</returns>
	public static Font F(float pt, bool semibold = false, string? family = null){
		family ??=(semibold) ? "Segoe UI Semibold" : "Segoe UI";
		var key =(pt, semibold, family);
		if(!_fonts.TryGetValue(key, out var f)) _fonts[key] = f = new Font(family, pt);
		return f;
	}
	
	/// <summary>
	/// Returns the shared font for typed keys.
	/// </summary>
	/// <param name="pt">Size in points.</param>
	/// <returns>The font.</returns>
	public static Font Mono(float pt) => F(pt, false, "Consolas");
	
	public static string Version { get; } = Application.ProductVersion.Split('+')[0];
	
	static Icon? _appIcon;
	public const string Logo = "T";
	
	public static Icon AppIcon => _appIcon ??= Brand.Icon(Brand.AppName) ?? TrayApp.MakeIcon(Blue, 32);
	
	/// <summary>
	/// Creates the outline of a rectangle with rounded corners.
	/// </summary>
	/// <param name="r">The rectangle.</param>
	/// <param name="rad">Radius of the corners, limited to what fits.</param>
	/// <returns>A new outline.</returns>
	public static GraphicsPath Round(RectangleF r, float rad){
		var p = new GraphicsPath();
		float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
		if(d <= 0){ p.AddRectangle(r); return p; }
		p.AddArc(r.X, r.Y, d, d, 180, 90);
		p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
		p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
		p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
		p.CloseFigure();
		return p;
	}
	
	/// <summary>
	/// Fills a rectangle with rounded corners.
	/// </summary>
	/// <param name="g">Surface to draw on.</param>
	/// <param name="r">The rectangle.</param>
	/// <param name="rad">Radius of the corners.</param>
	/// <param name="fill">Colour of the inside.</param>
	/// <param name="border">Colour of the border, or null for none.</param>
	public static void FillRound(Graphics g, RectangleF r, float rad, Color fill, Color? border = null){
		g.SmoothingMode = SmoothingMode.AntiAlias;
		if(border is not null){ r.Width -= 1; r.Height -= 1; }
		using var path = Round(r, rad);
		using(var br = new SolidBrush(fill)) g.FillPath(br, path);
		if(border is { } c){ using var pen = new Pen(c); g.DrawPath(pen, path); }
	}
	
	/// <summary>
	/// Draws a square tile with a short text, or the ready Typelit icon when the text is the logo on a status colour.
	/// </summary>
	/// <param name="g">Surface to draw on.</param>
	/// <param name="r">Place of the tile.</param>
	/// <param name="back">Colour of the tile.</param>
	/// <param name="fore">Colour of the text.</param>
	/// <param name="text">Text on the tile.</param>
	/// <param name="font">Font of the text.</param>
	public static void Tile(Graphics g, Rectangle r, Color back, Color fore, string text, Font font){
		if(text == Logo && Brand.NameOf(back) is { } name && Brand.Image(name, r.Width) is { } img){
			g.DrawImage(img, r.Location);
			return;
		}
		FillRound(g, r, r.Width / 4f, back);
		TextRenderer.DrawText(g, text, font, r, fore, back,
			TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
	}
	
	/// <summary>
	/// Draws a text, by default on one line with an ellipsis when it does not fit.
	/// </summary>
	/// <param name="g">Surface to draw on.</param>
	/// <param name="text">Text to draw.</param>
	/// <param name="font">Font of the text.</param>
	/// <param name="r">Place of the text.</param>
	/// <param name="color">Colour of the text.</param>
	/// <param name="wrap">Whether the text may take several lines.</param>
	/// <param name="center">Whether the text is centred horizontally.</param>
	public static void DrawText(Graphics g, string text, Font font, Rectangle r, Color color, bool wrap = false, bool center = false){
		var flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.Left |
					((wrap) ? TextFormatFlags.WordBreak : TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
		if(center) flags |= TextFormatFlags.HorizontalCenter;
		TextRenderer.DrawText(g, text, font, r, color, flags);
	}
	
	/// <summary>
	/// Measures the height of a text that wraps at a width.
	/// </summary>
	/// <param name="text">Text to measure.</param>
	/// <param name="font">Font of the text.</param>
	/// <param name="width">Available width in pixels.</param>
	/// <returns>Height in pixels.</returns>
	public static int TextHeight(string text, Font font, int width) =>
		TextRenderer.MeasureText(text, font, new Size(Math.Max(10, width), int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Height;
	
	/// <summary>
	/// Measures the width of a text on one line.
	/// </summary>
	/// <param name="text">Text to measure.</param>
	/// <param name="font">Font of the text.</param>
	/// <returns>Width in pixels.</returns>
	public static int TextWidth(string text, Font font) =>
		TextRenderer.MeasureText(text, font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
	
	/// <summary>
	/// Gives a window the Windows 11 look with rounded corners. Versions of Windows that do not know it ignore this.
	/// </summary>
	/// <param name="f">Window to change.</param>
	/// <param name="caption">Colour of the title bar, or null for the default one.</param>
	public static void Style(Form f, Color? caption = null){
		try
		{
			int corners = 2;
			Native.DwmSetWindowAttribute(f.Handle, 33, ref corners, 4);
			if(Dark){ int v = 1; Native.DwmSetWindowAttribute(f.Handle, 20, ref v, 4); }
			if(caption is { } c){ int v = c.R |(c.G << 8) |(c.B << 16); Native.DwmSetWindowAttribute(f.Handle, 35, ref v, 4); }
		}
		catch { }
	}
	
	/// <summary>
	/// Lets the user move a window without a title bar while the mouse button is held.
	/// </summary>
	/// <param name="f">Window to move.</param>
	public static void DragMove(Form f){
		Native.ReleaseCapture();
		Native.SendMessage(f.Handle, 0xA1,(IntPtr)2, IntPtr.Zero);
	}
	
	/// <summary>
	/// Draws an icon.
	/// </summary>
	/// <param name="g">Surface to draw on.</param>
	/// <param name="r">Place of the icon.</param>
	/// <param name="c">Colour of the lines.</param>
	public delegate void IconPainter(Graphics g, RectangleF r, Color c);
	
	/// <summary>
	/// Creates the pen for an icon.
	/// </summary>
	/// <param name="r">Place of the icon, which sets the width of the lines.</param>
	/// <param name="c">Colour of the lines.</param>
	/// <returns>A new pen.</returns>
	static Pen IconPen(RectangleF r, Color c) =>
		new(c, Math.Max(1.2f, r.Width / 24f * 1.6f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
	
	/// <summary>
	/// Converts a point from the 24 by 24 grid of the icons.
	/// </summary>
	/// <param name="r">Place of the icon.</param>
	/// <param name="x">Horizontal position on the grid.</param>
	/// <param name="y">Vertical position on the grid.</param>
	/// <returns>The point on the drawing surface.</returns>
	static PointF P(RectangleF r, float x, float y) => new(r.X + r.Width * x / 24f, r.Y + r.Height * y / 24f);
	
	/// <summary>
	/// Converts a rectangle from the 24 by 24 grid of the icons.
	/// </summary>
	/// <param name="r">Place of the icon.</param>
	/// <param name="x">Left edge on the grid.</param>
	/// <param name="y">Top edge on the grid.</param>
	/// <param name="w">Width on the grid.</param>
	/// <param name="h">Height on the grid.</param>
	/// <returns>The rectangle on the drawing surface.</returns>
	static RectangleF R(RectangleF r, float x, float y, float w, float h) => new(r.X + r.Width * x / 24f, r.Y + r.Height * y / 24f, r.Width * w / 24f, r.Height * h / 24f);
	
	/// <summary>
	/// Draws a keyboard.
	/// </summary>
	/// <param name="g">Surface to draw on.</param>
	/// <param name="r">Place of the icon.</param>
	/// <param name="c">Colour of the lines.</param>
	public static void IconKeyboard(Graphics g, RectangleF r, Color c){
		using var pen = IconPen(r, c);
		using(var path = Round(R(r, 2, 6, 20, 12), r.Width / 12)) g.DrawPath(pen, path);
		foreach(var x in new[] { 6f, 10f, 14f, 18f }) g.DrawLine(pen, P(r, x, 10), P(r, x + 0.3f, 10));
		g.DrawLine(pen, P(r, 7, 14), P(r, 17, 14));
	}
	
	/// <summary>
	/// Draws two letters.
	/// </summary>
	/// <param name="g">Surface to draw on.</param>
	/// <param name="r">Place of the icon.</param>
	/// <param name="c">Colour of the lines.</param>
	public static void IconLetters(Graphics g, RectangleF r, Color c){
		using var pen = IconPen(r, c);
		g.DrawLine(pen, P(r, 4, 7), P(r, 11, 7)); g.DrawLine(pen, P(r, 7.5f, 7), P(r, 7.5f, 17));
		g.DrawLines(pen, new[] { P(r, 13, 17), P(r, 16.5f, 7), P(r, 20, 17) }); g.DrawLine(pen, P(r, 14.2f, 13.5f), P(r, 18.8f, 13.5f));
	}
	
	/// <summary>
	/// Draws a crossed-out circle.
	/// </summary>
	/// <param name="g">Surface to draw on.</param>
	/// <param name="r">Place of the icon.</param>
	/// <param name="c">Colour of the lines.</param>
	public static void IconBlock(Graphics g, RectangleF r, Color c){
		using var pen = IconPen(r, c);
		g.DrawEllipse(pen, R(r, 3, 3, 18, 18)); g.DrawLine(pen, P(r, 5.6f, 5.6f), P(r, 18.4f, 18.4f));
	}
	
	/// <summary>
	/// Draws three sliders.
	/// </summary>
	/// <param name="g">Surface to draw on.</param>
	/// <param name="r">Place of the icon.</param>
	/// <param name="c">Colour of the lines.</param>
	public static void IconSliders(Graphics g, RectangleF r, Color c){
		using var pen = IconPen(r, c);
		g.DrawLine(pen, P(r, 4, 6), P(r, 14, 6)); g.DrawLine(pen, P(r, 18, 6), P(r, 20, 6));
		g.DrawLine(pen, P(r, 4, 12), P(r, 8, 12)); g.DrawLine(pen, P(r, 12, 12), P(r, 20, 12));
		g.DrawLine(pen, P(r, 4, 18), P(r, 16, 18));
		g.DrawEllipse(pen, R(r, 14, 4, 4, 4)); g.DrawEllipse(pen, R(r, 8, 10, 4, 4)); g.DrawEllipse(pen, R(r, 16, 16, 4, 4));
	}
	
	/// <summary>
	/// Draws a table.
	/// </summary>
	/// <param name="g">Surface to draw on.</param>
	/// <param name="r">Place of the icon.</param>
	/// <param name="c">Colour of the lines.</param>
	public static void IconTable(Graphics g, RectangleF r, Color c){
		using var pen = IconPen(r, c);
		using(var path = Round(R(r, 3, 4, 18, 16), r.Width / 12)) g.DrawPath(pen, path);
		g.DrawLine(pen, P(r, 3, 10), P(r, 21, 10)); g.DrawLine(pen, P(r, 9, 4), P(r, 9, 20));
	}
	
	/// <summary>
	/// Draws a key cap.
	/// </summary>
	/// <param name="g">Surface to draw on.</param>
	/// <param name="r">Place of the icon.</param>
	/// <param name="c">Colour of the lines.</param>
	public static void IconKey(Graphics g, RectangleF r, Color c){
		using var pen = IconPen(r, c);
		using(var path = Round(R(r, 3, 3, 18, 18), r.Width / 6)) g.DrawPath(pen, path);
		using(var path = Round(R(r, 7, 5.5f, 10, 10), r.Width / 12)) g.DrawPath(pen, path);
	}
	
	/// <summary>
	/// Draws an open book.
	/// </summary>
	/// <param name="g">Surface to draw on.</param>
	/// <param name="r">Place of the icon.</param>
	/// <param name="c">Colour of the lines.</param>
	public static void IconBook(Graphics g, RectangleF r, Color c){
		using var pen = IconPen(r, c);
		g.DrawLines(pen, new[] { P(r, 12, 7), P(r, 9, 5), P(r, 3, 5), P(r, 3, 18), P(r, 9, 18), P(r, 12, 20), P(r, 15, 18), P(r, 21, 18), P(r, 21, 5), P(r, 15, 5), P(r, 12, 7) });
		g.DrawLine(pen, P(r, 12, 7), P(r, 12, 20));
	}
	
	/// <summary>
	/// Draws a gear.
	/// </summary>
	/// <param name="g">Surface to draw on.</param>
	/// <param name="r">Place of the icon.</param>
	/// <param name="c">Colour of the lines.</param>
	public static void IconGear(Graphics g, RectangleF r, Color c){
		using var pen = IconPen(r, c);
		g.DrawEllipse(pen, R(r, 9, 9, 6, 6));
		for(int i = 0; i < 8; i++){
			double a = i * Math.PI / 4;
			g.DrawLine(pen, P(r, 12 + 6 *(float)Math.Cos(a), 12 + 6 *(float)Math.Sin(a)), P(r, 12 + 9 *(float)Math.Cos(a), 12 + 9 *(float)Math.Sin(a)));
		}
	}
	
	/// <summary>
	/// Draws a plus sign.
	/// </summary>
	/// <param name="g">Surface to draw on.</param>
	/// <param name="r">Place of the icon.</param>
	/// <param name="c">Colour of the lines.</param>
	public static void IconPlus(Graphics g, RectangleF r, Color c){
		using var pen = IconPen(r, c);
		g.DrawLine(pen, P(r, 12, 5), P(r, 12, 19)); g.DrawLine(pen, P(r, 5, 12), P(r, 19, 12));
	}
	
	/// <summary>
	/// Draws a closing cross.
	/// </summary>
	/// <param name="g">Surface to draw on.</param>
	/// <param name="r">Place of the icon.</param>
	/// <param name="c">Colour of the lines.</param>
	public static void IconClose(Graphics g, RectangleF r, Color c){
		using var pen = IconPen(r, c);
		g.DrawLine(pen, P(r, 6, 6), P(r, 18, 18)); g.DrawLine(pen, P(r, 18, 6), P(r, 6, 18));
	}
}

/// <summary>
/// Panel that places its controls under each other at full width. A control tagged fill takes the remaining height. A panel that scrolls keeps its right margin wide enough for the scroll bar, so its controls keep their width when the bar appears.
/// </summary>
class Stack : Panel
{
	public int Gap { get; set; } = Ui.S(16);
	public bool AutoHeight { get; set; }
	
	/// <summary>
	/// Creates an empty transparent panel.
	/// </summary>
	public Stack(){
		SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
		BackColor = Color.Transparent;
	}
	
	/// <summary>
	/// Keeps the scroll position when a control gets the focus.
	/// </summary>
	/// <param name="activeControl">Control that got the focus.</param>
	/// <returns>The current position.</returns>
	protected override Point ScrollToControl(Control activeControl) => DisplayRectangle.Location;
	
	/// <summary>
	/// Places the controls and repeats this while their heights still change, then adjusts the scroll area or the own height.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnLayout(LayoutEventArgs e){
		var vis = Controls.Cast<Control>().Where(c => c.Visible).ToList();
		int right =(AutoScroll) ? Math.Max(Padding.Right, SystemInformation.VerticalScrollBarWidth) : Padding.Right;
		int x = Padding.Left, w = Math.Max(0, Width - Padding.Left - right), y = Padding.Top;
		var fill = vis.FirstOrDefault(c => "fill".Equals(c.Tag));
		int offset =(AutoScroll) ? AutoScrollPosition.Y : 0;
		for(int pass = 0; pass < 4; pass++){
			bool changed = false;
			y = Padding.Top;
			int fixedH = vis.Where(c => c != fill).Sum(c => c.Height) + Gap * Math.Max(0, vis.Count - 1);
			foreach(var c in vis){
				int h =(c == fill) ? Math.Max(Ui.S(120), ClientSize.Height - Padding.Vertical - fixedH) : c.Height;
				c.SetBounds(x, y + offset, w, h);
				if(c.Height != h) changed = true;
				y += c.Height + Gap;
			}
			if(!changed) break;
		}
		int content =((vis.Count > 0) ? y - Gap : y) + Padding.Bottom;
		if(AutoScroll){
			if(AutoScrollMinSize.Height != content) AutoScrollMinSize = new Size(0, content);
			AdjustFormScrollbars(true);
		}
		if(AutoHeight && Height != content) Height = content;
	}
}

/// <summary>
/// Stack on a rounded background with a border.
/// </summary>
class Card : Stack
{
	public int Radius { get; set; } = Ui.S(12);
	public Color Fill { get; set; } = Ui.Surface;
	public Color Edge { get; set; } = Ui.Border;
	
	/// <summary>
	/// Creates an empty card that follows the height of its contents.
	/// </summary>
	public Card(){ Gap = 0; AutoHeight = true; }
	
	/// <summary>
	/// Draws the background.
	/// </summary>
	/// <param name="e">The paint data.</param>
	protected override void OnPaint(PaintEventArgs e) =>
		Ui.FillRound(e.Graphics, new RectangleF(0, 0, Width, Height), Radius, Fill, Edge);
}

/// <summary>
/// Text that wraps and adjusts its height to its width.
/// </summary>
class TextBlock : Control
{
	public Color Color { get; set; } = Ui.Muted;
	
	/// <summary>
	/// Creates a text block.
	/// </summary>
	/// <param name="text">Text to show.</param>
	/// <param name="font">Font of the text.</param>
	/// <param name="color">Colour of the text, or null for the muted one.</param>
	public TextBlock(string text, Font font, Color? color = null){
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
		BackColor = Color.Transparent;
		Text = text; Font = font;
		if(color is { } c) Color = c;
		Height = Ui.TextHeight(text, font, 400);
	}
	
	/// <summary>
	/// Adjusts the height to the text.
	/// </summary>
	void Fit(){ int h = Ui.TextHeight(Text, Font, Width); if(h != Height) Height = h; }
	
	/// <summary>
	/// Adjusts the height after the width has changed.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnResize(EventArgs e){ base.OnResize(e); Fit(); }
	
	/// <summary>
	/// Adjusts the height to a new text and draws it.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnTextChanged(EventArgs e){ base.OnTextChanged(e); Fit(); Invalidate(); }
	
	/// <summary>
	/// Draws the text.
	/// </summary>
	/// <param name="e">The paint data.</param>
	protected override void OnPaint(PaintEventArgs e) => Ui.DrawText(e.Graphics, Text, Font, ClientRectangle, Color, wrap: true);
}

/// <summary>
/// Switch that is either on or off.
/// </summary>
class ToggleSwitch : Control
{
	bool _on, _hover;
	public event EventHandler? CheckedChanged;
	
	/// <summary>
	/// Creates a switch that is off.
	/// </summary>
	public ToggleSwitch(){
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
		BackColor = Color.Transparent;
		Size = new Size(Ui.S(44), Ui.S(24));
		Cursor = Cursors.Hand;
		TabStop = true;
		AccessibleRole = AccessibleRole.CheckButton;
	}
	
	public bool Checked
	{
		get => _on;
		set { if(_on == value) return; _on = value; AccessibleDescription =(value) ? L.T("on") : L.T("off"); Invalidate(); CheckedChanged?.Invoke(this, EventArgs.Empty); }
	}
	
	/// <summary>
	/// Takes the focus and changes the state.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnClick(EventArgs e){ base.OnClick(e); Focus(); Checked = !Checked; }
	
	/// <summary>
	/// Changes the state with the space bar.
	/// </summary>
	/// <param name="e">The key data.</param>
	protected override void OnKeyDown(KeyEventArgs e){ base.OnKeyDown(e); if(e.KeyCode == Keys.Space){ Checked = !Checked; e.Handled = true; } }
	
	/// <summary>
	/// Highlights the switch.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnMouseEnter(EventArgs e){ base.OnMouseEnter(e); _hover = true; Invalidate(); }
	
	/// <summary>
	/// Ends the highlight.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnMouseLeave(EventArgs e){ base.OnMouseLeave(e); _hover = false; Invalidate(); }
	
	/// <summary>
	/// Draws the switch with the focus frame.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnGotFocus(EventArgs e){ base.OnGotFocus(e); Invalidate(); }
	
	/// <summary>
	/// Draws the switch without the focus frame.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnLostFocus(EventArgs e){ base.OnLostFocus(e); Invalidate(); }
	
	/// <summary>
	/// Draws the track, the knob and the focus frame.
	/// </summary>
	/// <param name="e">The paint data.</param>
	protected override void OnPaint(PaintEventArgs e){
		var g = e.Graphics;
		var r = new RectangleF(1, 1, Width - 2, Height - 2);
		var track =(_on) ? ((_hover) ? Ui.AccentDark : Ui.Accent) : ((_hover) ? Ui.Grey : Ui.Off);
		Ui.FillRound(g, r, r.Height / 2, track);
		float d = r.Height - Ui.S(4);
		float x =(_on) ? r.Right - d - Ui.S(2) : r.X + Ui.S(2);
		using(var b = new SolidBrush(Color.White)) g.FillEllipse(b, x, r.Y + Ui.S(2), d, d);
		if(Focused && ShowFocusCues){
			using var pen = new Pen(Ui.Text, 1) { DashStyle = DashStyle.Dot };
			using var path = Ui.Round(new RectangleF(0, 0, Width - 1, Height - 1), Height / 2f);
			g.DrawPath(pen, path);
		}
	}
}

/// <summary>
/// Looks that a button can have.
/// </summary>
enum ButtonKind { Primary, Secondary, Ghost, Nav, Link }

/// <summary>
/// Button in the style of Typelit.
/// </summary>
class UiButton : Control, IButtonControl
{
	bool _hover, _down, _selected;
	public ButtonKind Kind { get; }
	public Ui.IconPainter? Icon { get; set; }
	public DialogResult DialogResult { get; set; }
	
	/// <summary>
	/// Creates a button that is as wide as its contents.
	/// </summary>
	/// <param name="text">Text on the button.</param>
	/// <param name="kind">Look of the button.</param>
	/// <param name="icon">Draws the icon, or null for none.</param>
	public UiButton(string text, ButtonKind kind = ButtonKind.Secondary, Ui.IconPainter? icon = null){
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
		BackColor = Color.Transparent;
		Kind = kind; Text = text; Icon = icon;
		Font =(kind is ButtonKind.Primary or ButtonKind.Link) ? Ui.F(9.5f, true) : Ui.F(9.5f);
		Cursor = Cursors.Hand;
		TabStop = true;
		AccessibleRole = AccessibleRole.PushButton;
		AccessibleName = text;
		Height = Ui.S((kind == ButtonKind.Nav) ? 40 : 36);
		FitWidth();
	}
	
	public bool Selected
	{
		get => _selected;
		set { _selected = value; Font =(Kind == ButtonKind.Nav) ? Ui.F(10f, value) : Font; Invalidate(); }
	}
	
	/// <summary>
	/// Adjusts the width to the text and the icon.
	/// </summary>
	public void FitWidth(){
		int w = Ui.TextWidth(Text, Font) + Ui.S((Kind == ButtonKind.Link) ? 4 : 28);
		if(Icon != null && Kind is ButtonKind.Primary or ButtonKind.Secondary or ButtonKind.Ghost) w += Ui.S(22);
		Width = w;
	}
	
	/// <summary>
	/// Does nothing, because the default button of a window looks the same.
	/// </summary>
	/// <param name="value">Whether the button is the default one.</param>
	public void NotifyDefault(bool value){ }
	
	/// <summary>
	/// Presses the button from code.
	/// </summary>
	public void PerformClick() => OnClick(EventArgs.Empty);
	
	/// <summary>
	/// Highlights the button.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnMouseEnter(EventArgs e){ base.OnMouseEnter(e); _hover = true; Invalidate(); }
	
	/// <summary>
	/// Ends the highlight.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnMouseLeave(EventArgs e){ base.OnMouseLeave(e); _hover = _down = false; Invalidate(); }
	
	/// <summary>
	/// Draws the button as pressed.
	/// </summary>
	/// <param name="e">The mouse data.</param>
	protected override void OnMouseDown(MouseEventArgs e){ base.OnMouseDown(e); _down = true; Invalidate(); }
	
	/// <summary>
	/// Draws the button as released.
	/// </summary>
	/// <param name="e">The mouse data.</param>
	protected override void OnMouseUp(MouseEventArgs e){ base.OnMouseUp(e); _down = false; Invalidate(); }
	
	/// <summary>
	/// Draws the button with the focus frame.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnGotFocus(EventArgs e){ base.OnGotFocus(e); Invalidate(); }
	
	/// <summary>
	/// Draws the button without the focus frame.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnLostFocus(EventArgs e){ base.OnLostFocus(e); Invalidate(); }
	
	/// <summary>
	/// Passes a new text to screen readers and draws it.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnTextChanged(EventArgs e){ base.OnTextChanged(e); AccessibleName = Text; Invalidate(); }
	
	/// <summary>
	/// Presses the button with the space bar or Enter.
	/// </summary>
	/// <param name="e">The key data.</param>
	protected override void OnKeyDown(KeyEventArgs e){
		base.OnKeyDown(e);
		if(e.KeyCode is Keys.Space or Keys.Enter){ e.Handled = true; OnClick(EventArgs.Empty); }
	}
	
	/// <summary>
	/// Tells Windows which keys the button handles itself.
	/// </summary>
	/// <param name="k">Key to check.</param>
	/// <returns>True for Enter and the space bar, otherwise the default answer.</returns>
	protected override bool IsInputKey(Keys k) => k is Keys.Enter or Keys.Space || base.IsInputKey(k);
	
	/// <summary>
	/// Draws the button according to its look and state.
	/// </summary>
	/// <param name="e">The paint data.</param>
	protected override void OnPaint(PaintEventArgs e){
		var g = e.Graphics;
		g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
		var r = new RectangleF(0, 0, Width, Height);
		float rad = Ui.S(8);
		Color fg =(Enabled) ? Ui.Text : Ui.Off;
		
		switch(Kind){
			case ButtonKind.Primary:
				Ui.FillRound(g, r, rad,(!Enabled) ? Ui.Off : (_down || _hover) ? Ui.AccentDark : Ui.Accent);
				fg = Color.White;
				break;
			case ButtonKind.Secondary:
				Ui.FillRound(g, r, rad,(_down) ? Ui.Hover : (_hover) ? Ui.SurfaceHover : Ui.Surface, Ui.Field);
				break;
			case ButtonKind.Ghost:
				if(_hover || _down) Ui.FillRound(g, r, rad, Ui.Hover);
				break;
			case ButtonKind.Link:
				fg =(_hover) ? Ui.AccentDark : Ui.Accent;
				break;
			case ButtonKind.Nav:
				if(_selected) Ui.FillRound(g, r, rad, Ui.Surface, Ui.Border);
				else if(_hover) Ui.FillRound(g, r, rad, Ui.Hover);
				if(_selected) fg = Ui.Accent;
				break;
		}
		
		int pad = Ui.S(12), icon = Ui.S(18);
		Rectangle text;
		if(Kind == ButtonKind.Nav){
			Icon?.Invoke(g, new RectangleF(pad,(Height - icon) / 2f, icon, icon), fg);
			text = new Rectangle(pad + icon + Ui.S(12), 0, Width - pad * 2 - icon - Ui.S(12), Height);
			Ui.DrawText(g, Text, Font, text, fg);
		}
		else
		{
			int tw = Ui.TextWidth(Text, Font);
			int total = tw +((Icon != null) ? icon - Ui.S(4) + Ui.S(8) : 0);
			int x =(Kind == ButtonKind.Link) ? 0 : (Width - total) / 2;
			if(Icon != null){
				Icon(g, new RectangleF(x - Ui.S(2),(Height - icon) / 2f + Ui.S(2), icon - Ui.S(4), icon - Ui.S(4)), fg);
				x += icon - Ui.S(4) + Ui.S(8);
			}
			Ui.DrawText(g, Text, Font, new Rectangle(x, 0, Width - x, Height), fg);
		}
		
		if(Focused && ShowFocusCues){
			using var pen = new Pen(Ui.Text, 1) { DashStyle = DashStyle.Dot };
			using var path = Ui.Round(new RectangleF(1, 1, Width - 3, Height - 3), rad);
			g.DrawPath(pen, path);
		}
	}
}

/// <summary>
/// Row of a card with a tile, a title, an explanation and a control on the right.
/// </summary>
class ItemRow : Control
{
	public string Title { get => _title; set { _title = value; AccessibleName = value; Invalidate(); } }
	string _title = "";
	public string Subtitle { get; set; } = "";
	public string Badge { get; set; } = "";
	public string TileText { get; set; } = "";
	public Color TileBack { get; set; } = Ui.Side;
	public Color TileFore { get; set; } = Ui.Muted;
	public bool MonoSubtitle { get; set; }
	public bool LineAbove { get; set; }
	public Control? Trailing { get; private set; }
	
	/// <summary>
	/// Creates a row.
	/// </summary>
	/// <param name="title">Main text.</param>
	/// <param name="subtitle">Explanation under the title.</param>
	/// <param name="trailing">Control on the right, or null for none.</param>
	public ItemRow(string title, string subtitle, Control? trailing = null){
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
		BackColor = Color.Transparent;
		Title = title; Subtitle = subtitle;
		AccessibleRole = AccessibleRole.Grouping;
		Height = Ui.S((subtitle.Length > 60) ? 76 : 68);
		if(trailing != null){ Trailing = trailing; Controls.Add(trailing); }
	}
	
	int TextLeft =>(TileText.Length > 0) ? Ui.S(16 + 40 + 14) : Ui.S(16);
	int TextRight =>(Trailing != null) ? Trailing.Left - Ui.S(16) : Width - Ui.S(16);
	
	/// <summary>
	/// Adjusts the height to the texts and places the control on the right.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnLayout(LayoutEventArgs e){
		int textRight =(Trailing != null) ? Width - Ui.S(32) - Trailing.Width : Width - Ui.S(16);
		int want = Ui.S(14) * 2 + Ui.TextHeight(Title, Ui.F(10.5f, true), 1000) + Ui.S(2) +
			((Subtitle.Length > 0) ? Ui.TextHeight(Subtitle, SubFont, Math.Max(50, textRight - TextLeft)) : 0);
		want = Math.Max(Ui.S((TileText.Length > 0) ? 68 : 60), want);
		if(Height != want) Height = want;
		if(Trailing != null) Trailing.Location = new Point(Width - Ui.S(16) - Trailing.Width,(Height - Trailing.Height) / 2);
	}
	
	/// <summary>
	/// Lays out and draws the row again after its size has changed.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnResize(EventArgs e){ base.OnResize(e); PerformLayout(); Invalidate(); }
	
	Font SubFont =>(MonoSubtitle) ? Ui.Mono(9f) : Ui.F(9f);
	
	/// <summary>
	/// Draws the line, the tile, the texts and the badge.
	/// </summary>
	/// <param name="e">The paint data.</param>
	protected override void OnPaint(PaintEventArgs e){
		var g = e.Graphics;
		if(LineAbove) using(var pen = new Pen(Ui.Line)) g.DrawLine(pen, 0, 0, Width, 0);
		if(TileText.Length > 0)
			Ui.Tile(g, new Rectangle(Ui.S(16),(Height - Ui.S(40)) / 2, Ui.S(40), Ui.S(40)), TileBack, TileFore, TileText, Ui.F(10f, true));
		
		var titleFont = Ui.F(10.5f, true);
		int th = Ui.TextHeight(Title, titleFont, 1000);
		int sh =(Subtitle.Length > 0) ? Ui.TextHeight(Subtitle, SubFont, Math.Max(50, TextRight - TextLeft)) : 0;
		int y =(Height - th - sh -((sh > 0) ? Ui.S(2) : 0)) / 2;
		int tw = Math.Min(Ui.TextWidth(Title, titleFont), TextRight - TextLeft);
		Ui.DrawText(g, Title, titleFont, new Rectangle(TextLeft, y, tw + 2, th), Ui.Text);
		if(Badge.Length > 0){
			var bf = Ui.F(8.5f, true);
			int bw = Ui.TextWidth(Badge, bf) + Ui.S(16), bh = Ui.S(20);
			var br = new Rectangle(TextLeft + tw + Ui.S(8), y +(th - bh) / 2, bw, bh);
			Ui.FillRound(g, br, bh / 2f, Ui.AccentSoft);
			TextRenderer.DrawText(g, Badge, bf, br, Ui.Accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
		}
		if(sh > 0) Ui.DrawText(g, Subtitle, SubFont, new Rectangle(TextLeft, y + th + Ui.S(2), TextRight - TextLeft, sh), Ui.Muted, wrap: true);
	}
}

/// <summary>
/// Bar in which exactly one of a few items is selected.
/// </summary>
class Segmented : Control
{
	readonly string[] _items;
	int _index, _hover = -1;
	public event EventHandler? SelectedChanged;
	
	/// <summary>
	/// Creates a bar with the first item selected.
	/// </summary>
	/// <param name="items">Texts of the items.</param>
	public Segmented(params string[] items){
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
		BackColor = Color.Transparent;
		_items = items;
		Height = Ui.S(36);
		Font = Ui.F(9f, true);
		TabStop = true;
		Cursor = Cursors.Hand;
		AccessibleRole = AccessibleRole.PageTabList;
	}
	
	public string Selected
	{
		get => _items[_index];
		set { int i = Array.IndexOf(_items, value); if(i >= 0 && i != _index){ _index = i; Invalidate(); SelectedChanged?.Invoke(this, EventArgs.Empty); } }
	}
	
	/// <summary>
	/// Finds the item at a horizontal position.
	/// </summary>
	/// <param name="x">Position in pixels from the left edge.</param>
	/// <returns>Index of the nearest item.</returns>
	int At(int x) => Math.Clamp((x - Ui.S(3)) * _items.Length / Math.Max(1, Width - Ui.S(6)), 0, _items.Length - 1);
	
	/// <summary>
	/// Highlights the item under the mouse.
	/// </summary>
	/// <param name="e">The mouse data.</param>
	protected override void OnMouseMove(MouseEventArgs e){ base.OnMouseMove(e); int h = At(e.X); if(h != _hover){ _hover = h; Invalidate(); } }
	
	/// <summary>
	/// Ends the highlight.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnMouseLeave(EventArgs e){ base.OnMouseLeave(e); _hover = -1; Invalidate(); }
	
	/// <summary>
	/// Takes the focus and selects the item under the mouse.
	/// </summary>
	/// <param name="e">The mouse data.</param>
	protected override void OnMouseClick(MouseEventArgs e){ base.OnMouseClick(e); Focus(); Selected = _items[At(e.X)]; }
	
	/// <summary>
	/// Tells Windows which keys the bar handles itself.
	/// </summary>
	/// <param name="k">Key to check.</param>
	/// <returns>True for the left and right arrows, otherwise the default answer.</returns>
	protected override bool IsInputKey(Keys k) => k is Keys.Left or Keys.Right || base.IsInputKey(k);
	
	/// <summary>
	/// Selects the previous or the next item with the arrows.
	/// </summary>
	/// <param name="e">The key data.</param>
	protected override void OnKeyDown(KeyEventArgs e){
		base.OnKeyDown(e);
		if(e.KeyCode == Keys.Left) Selected = _items[Math.Max(0, _index - 1)];
		if(e.KeyCode == Keys.Right) Selected = _items[Math.Min(_items.Length - 1, _index + 1)];
	}
	
	/// <summary>
	/// Draws the bar with the focus frame.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnGotFocus(EventArgs e){ base.OnGotFocus(e); Invalidate(); }
	
	/// <summary>
	/// Draws the bar without the focus frame.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnLostFocus(EventArgs e){ base.OnLostFocus(e); Invalidate(); }
	
	/// <summary>
	/// Draws the items and the focus frame.
	/// </summary>
	/// <param name="e">The paint data.</param>
	protected override void OnPaint(PaintEventArgs e){
		var g = e.Graphics;
		Ui.FillRound(g, new RectangleF(0, 0, Width, Height), Ui.S(8), Ui.Side);
		float w =(Width - Ui.S(6)) /(float)_items.Length;
		for(int i = 0; i < _items.Length; i++){
			var r = new RectangleF(Ui.S(3) + i * w, Ui.S(3), w, Height - Ui.S(6));
			if(i == _index) Ui.FillRound(g, r, Ui.S(6), Ui.Surface, Ui.Border);
			else if(i == _hover) Ui.FillRound(g, r, Ui.S(6), Ui.Hover);
			TextRenderer.DrawText(g, _items[i], Font, Rectangle.Round(r),(i == _index) ? Ui.Accent : Ui.Muted,
				TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
		}
		if(Focused && ShowFocusCues){
			using var pen = new Pen(Ui.Text, 1) { DashStyle = DashStyle.Dot };
			using var path = Ui.Round(new RectangleF(0, 0, Width - 1, Height - 1), Ui.S(8));
			g.DrawPath(pen, path);
		}
	}
}

/// <summary>
/// Panel that places its controls next to each other. A control tagged fill takes the remaining width; without one, controls that do not fit continue on a new line.
/// </summary>
class Row : Panel
{
	int _line = Ui.S(36);
	public int Gap { get; set; } = Ui.S(10);
	public int LineHeight { get => _line; set { _line = value; Height = value; } }
	
	/// <summary>
	/// Creates an empty transparent row.
	/// </summary>
	public Row(){
		SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer, true);
		BackColor = Color.Transparent;
		Height = _line;
	}
	
	/// <summary>
	/// Places the controls from left to right, centred vertically in their line, and adjusts the height to the number of lines.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnLayout(LayoutEventArgs e){
		var vis = Controls.Cast<Control>().Where(c => c.Visible).ToList();
		var fill = vis.FirstOrDefault(c => "fill".Equals(c.Tag));
		if(fill != null)
			fill.Width = Math.Max(0, Width - Padding.Horizontal - vis.Where(c => c != fill).Sum(c => c.Width) - Gap *(vis.Count - 1));
		int x = Padding.Left, y = 0;
		foreach(var c in vis){
			if(fill == null && x > Padding.Left && x + c.Width > Width - Padding.Right){
				x = Padding.Left;
				y += _line + Gap;
			}
			c.Location = new Point(x, y +(_line - c.Height) / 2);
			x += c.Width + Gap;
		}
		if(Height != y + _line) Height = y + _line;
	}
}

/// <summary>
/// Field that records a key combination.
/// </summary>
sealed class HotkeyBox : TextBox
{
	Hotkey _value;
	bool _recording;
	
	public event Action? ValueChanged;
	
	/// <summary>
	/// Creates a field without a combination.
	/// </summary>
	public HotkeyBox(){
		ReadOnly = true;
		Cursor = Cursors.Hand;
		Width = Ui.S(200);
		TextAlign = HorizontalAlignment.Center;
		BackColor = Ui.Surface;
		ForeColor = Ui.Text;
		ShortcutsEnabled = false;
	}
	
	public Hotkey Value
	{
		get => _value;
		set { _value = value; ShowValue(); }
	}
	
	/// <summary>
	/// Shows the combination, or an invitation to press the keys while recording.
	/// </summary>
	void ShowValue() => Text =(_recording) ? L.T("Press the keys…") : (_value.IsSet) ? _value.ToString() : L.T("Not set");
	
	/// <summary>
	/// Starts recording when the field gets the focus.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnEnter(EventArgs e){ base.OnEnter(e); _recording = true; ShowValue(); }
	
	/// <summary>
	/// Stops recording when the field loses the focus.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnLeave(EventArgs e){ base.OnLeave(e); _recording = false; ShowValue(); }
	
	/// <summary>
	/// Records the pressed combination. Escape cancels, Backspace and Delete clear the combination, and Tab moves on.
	/// </summary>
	/// <param name="msg">The window message.</param>
	/// <param name="keyData">The pressed key with its modifiers.</param>
	/// <returns>True when the field has handled the key.</returns>
	protected override bool ProcessCmdKey(ref Message msg, Keys keyData){
		if(!_recording) return base.ProcessCmdKey(ref msg, keyData);
		var key = keyData & Keys.KeyCode;
		if(key == Keys.Tab &&(keyData &(Keys.Control | Keys.Alt)) == 0) return base.ProcessCmdKey(ref msg, keyData);
		if(Hotkey.IsModifier(key)) return true;
		if(key == Keys.Escape &&(keyData & Keys.Modifiers) == 0){ Parent?.SelectNextControl(this, true, true, true, true); return true; }
		if(key is Keys.Back or Keys.Delete &&(keyData & Keys.Modifiers) == 0){
			_value = Hotkey.None;
			Finish();
			return true;
		}
		var h = new Hotkey((keyData & Keys.Control) != 0,(keyData & Keys.Alt) != 0,(keyData & Keys.Shift) != 0,
			(Control.ModifierKeys & Keys.LWin) != 0 || Native.GetAsyncKeyState(0x5B) < 0 || Native.GetAsyncKeyState(0x5C) < 0, key);
		if(!Hotkey.Allowed(h)){ Text = L.T("Add Ctrl, Alt or Win"); return true; }
		_value = h;
		Finish();
		return true;
	}
	
	/// <summary>
	/// Stops recording, reports the new combination and moves the focus to the next control.
	/// </summary>
	void Finish(){
		_recording = false;
		ShowValue();
		ValueChanged?.Invoke();
		Parent?.SelectNextControl(this, true, true, true, true);
	}
}