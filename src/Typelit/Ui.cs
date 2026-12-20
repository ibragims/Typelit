using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Typelit;

static class Ui
{
    public static bool Dark { get; private set; } = ReadDark();

    static bool ReadDark()
    {
        if (Environment.GetEnvironmentVariable("TYPELIT_THEME") is { Length: > 0 } forced) return forced == "dark";
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch { return false; }
    }

    public static bool RefreshTheme()
    {
        var dark = ReadDark();
        if (dark == Dark) return false;
        Dark = dark;
        return true;
    }

    static Color C(int light, int dark) => Color.FromArgb(unchecked((int)0xFF000000) | (Dark ? dark : light));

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

    public static void Theme(Control root)
    {
        foreach (Control c in root.Controls)
        {
            switch (c)
            {
                case TextBox or ListBox when c.BackColor == SystemColors.Window || c.BackColor == SystemColors.Control:
                    c.BackColor = Surface;
                    c.ForeColor = Text;
                    if (c is TextBox tb && Dark) tb.BorderStyle = BorderStyle.FixedSingle;
                    break;
                case ComboBox cb:
                    cb.BackColor = Surface;
                    cb.ForeColor = Text;
                    if (Dark) cb.FlatStyle = FlatStyle.Flat;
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
            if (Dark && c.IsHandleCreated) DarkScroll(c);
            Theme(c);
        }
    }

    static void DarkScroll(Control c)
    {
        try { Native.SetWindowTheme(c.Handle, c is ComboBox ? "DarkMode_CFD" : "DarkMode_Explorer", null); } catch { }
    }

    public static readonly float K = GetScale();
    static float GetScale() { using var g = Graphics.FromHwnd(IntPtr.Zero); return g.DpiX / 96f; }
    public static int S(float v) => (int)Math.Round(v * K);

    static readonly Dictionary<(float, bool, string), Font> _fonts = new();
    public static Font F(float pt, bool semibold = false, string? family = null)
    {
        family ??= semibold ? "Segoe UI Semibold" : "Segoe UI";
        var key = (pt, semibold, family);
        if (!_fonts.TryGetValue(key, out var f)) _fonts[key] = f = new Font(family, pt);
        return f;
    }
    public static Font Mono(float pt) => F(pt, false, "Consolas");

    public static string Version { get; } = Application.ProductVersion.Split('+')[0];

    static Icon? _appIcon;
    public static Icon AppIcon => _appIcon ??= Brand.Icon(Brand.AppName) ?? TrayApp.MakeIcon("К", Blue, 32);

    public static GraphicsPath Round(RectangleF r, float rad)
    {
        var p = new GraphicsPath();
        float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
        if (d <= 0) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static void FillRound(Graphics g, RectangleF r, float rad, Color fill, Color? border = null)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (border is { } b) { r.Width -= 1; r.Height -= 1; }
        using var path = Round(r, rad);
        using (var br = new SolidBrush(fill)) g.FillPath(br, path);
        if (border is { } c) { using var pen = new Pen(c); g.DrawPath(pen, path); }
    }

    public static void Tile(Graphics g, Rectangle r, Color back, Color fore, string text, Font font)
    {
        if (text == "К" && Brand.NameOf(back) is { } name && Brand.Image(name, r.Width) is { } img)
        {
            g.DrawImage(img, r.Location);
            return;
        }
        FillRound(g, r, r.Width / 4f, back);
        TextRenderer.DrawText(g, text, font, r, fore, back,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
    }

    public static void DrawText(Graphics g, string text, Font font, Rectangle r, Color color, bool wrap = false, bool center = false)
    {
        var flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.Left |
                    (wrap ? TextFormatFlags.WordBreak : TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
        if (center) flags |= TextFormatFlags.HorizontalCenter;
        TextRenderer.DrawText(g, text, font, r, color, flags);
    }

    public static int TextHeight(string text, Font font, int width) =>
        TextRenderer.MeasureText(text, font, new Size(Math.Max(10, width), int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Height;

    public static int TextWidth(string text, Font font) =>
        TextRenderer.MeasureText(text, font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;

    public static void Style(Form f, Color? caption = null, bool round = true)
    {
        try
        {
            if (round) { int v = 2; Native.DwmSetWindowAttribute(f.Handle, 33, ref v, 4); }
            if (Dark) { int v = 1; Native.DwmSetWindowAttribute(f.Handle, 20, ref v, 4); }
            if (caption is { } c) { int v = c.R | (c.G << 8) | (c.B << 16); Native.DwmSetWindowAttribute(f.Handle, 35, ref v, 4); }
        }
        catch { }
    }

    public static void DragMove(Form f)
    {
        Native.ReleaseCapture();
        Native.SendMessage(f.Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
    }

    public delegate void IconPainter(Graphics g, RectangleF r, Color c);

    static Pen IconPen(RectangleF r, Color c) =>
        new(c, Math.Max(1.2f, r.Width / 24f * 1.6f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
    static PointF P(RectangleF r, float x, float y) => new(r.X + r.Width * x / 24f, r.Y + r.Height * y / 24f);
    static RectangleF R(RectangleF r, float x, float y, float w, float h) => new(r.X + r.Width * x / 24f, r.Y + r.Height * y / 24f, r.Width * w / 24f, r.Height * h / 24f);

    public static void IconKeyboard(Graphics g, RectangleF r, Color c)
    {
        using var pen = IconPen(r, c);
        using (var path = Round(R(r, 2, 6, 20, 12), r.Width / 12)) g.DrawPath(pen, path);
        foreach (var x in new[] { 6f, 10f, 14f, 18f }) g.DrawLine(pen, P(r, x, 10), P(r, x + 0.3f, 10));
        g.DrawLine(pen, P(r, 7, 14), P(r, 17, 14));
    }
    public static void IconLetters(Graphics g, RectangleF r, Color c)
    {
        using var pen = IconPen(r, c);
        g.DrawLine(pen, P(r, 4, 7), P(r, 11, 7)); g.DrawLine(pen, P(r, 7.5f, 7), P(r, 7.5f, 17));
        g.DrawLines(pen, new[] { P(r, 13, 17), P(r, 16.5f, 7), P(r, 20, 17) }); g.DrawLine(pen, P(r, 14.2f, 13.5f), P(r, 18.8f, 13.5f));
    }
    public static void IconBlock(Graphics g, RectangleF r, Color c)
    {
        using var pen = IconPen(r, c);
        g.DrawEllipse(pen, R(r, 3, 3, 18, 18)); g.DrawLine(pen, P(r, 5.6f, 5.6f), P(r, 18.4f, 18.4f));
    }
    public static void IconSliders(Graphics g, RectangleF r, Color c)
    {
        using var pen = IconPen(r, c);
        g.DrawLine(pen, P(r, 4, 6), P(r, 14, 6)); g.DrawLine(pen, P(r, 18, 6), P(r, 20, 6));
        g.DrawLine(pen, P(r, 4, 12), P(r, 8, 12)); g.DrawLine(pen, P(r, 12, 12), P(r, 20, 12));
        g.DrawLine(pen, P(r, 4, 18), P(r, 16, 18));
        g.DrawEllipse(pen, R(r, 14, 4, 4, 4)); g.DrawEllipse(pen, R(r, 8, 10, 4, 4)); g.DrawEllipse(pen, R(r, 16, 16, 4, 4));
    }
    public static void IconTable(Graphics g, RectangleF r, Color c)
    {
        using var pen = IconPen(r, c);
        using (var path = Round(R(r, 3, 4, 18, 16), r.Width / 12)) g.DrawPath(pen, path);
        g.DrawLine(pen, P(r, 3, 10), P(r, 21, 10)); g.DrawLine(pen, P(r, 9, 4), P(r, 9, 20));
    }
    public static void IconGear(Graphics g, RectangleF r, Color c)
    {
        using var pen = IconPen(r, c);
        g.DrawEllipse(pen, R(r, 9, 9, 6, 6));
        for (int i = 0; i < 8; i++)
        {
            double a = i * Math.PI / 4;
            g.DrawLine(pen, P(r, 12 + 6 * (float)Math.Cos(a), 12 + 6 * (float)Math.Sin(a)), P(r, 12 + 9 * (float)Math.Cos(a), 12 + 9 * (float)Math.Sin(a)));
        }
    }
    public static void IconPlus(Graphics g, RectangleF r, Color c)
    {
        using var pen = IconPen(r, c);
        g.DrawLine(pen, P(r, 12, 5), P(r, 12, 19)); g.DrawLine(pen, P(r, 5, 12), P(r, 19, 12));
    }
    public static void IconClose(Graphics g, RectangleF r, Color c)
    {
        using var pen = IconPen(r, c);
        g.DrawLine(pen, P(r, 6, 6), P(r, 18, 18)); g.DrawLine(pen, P(r, 18, 6), P(r, 6, 18));
    }
    public static void IconFolder(Graphics g, RectangleF r, Color c)
    {
        using var pen = IconPen(r, c);
        g.DrawLines(pen, new[] { P(r, 3, 7), P(r, 3, 19), P(r, 21, 19), P(r, 21, 9), P(r, 11, 9), P(r, 9, 6), P(r, 3, 6), P(r, 3, 7) });
    }
}

class Stack : Panel
{
    public int Gap { get; set; } = Ui.S(16);
    public bool AutoHeight { get; set; }

    public Stack()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
    }

    protected override Point ScrollToControl(Control activeControl) => DisplayRectangle.Location;

    protected override void OnLayout(LayoutEventArgs e)
    {
        var vis = Controls.Cast<Control>().Where(c => c.Visible).ToList();
        int x = Padding.Left, w = Math.Max(0, ClientSize.Width - Padding.Horizontal), y = Padding.Top;
        var fill = vis.FirstOrDefault(c => "fill".Equals(c.Tag));
        int offset = AutoScroll ? AutoScrollPosition.Y : 0;
        for (int pass = 0; pass < 4; pass++)
        {
            bool changed = false;
            y = Padding.Top;
            int fixedH = vis.Where(c => c != fill).Sum(c => c.Height) + Gap * Math.Max(0, vis.Count - 1);
            foreach (var c in vis)
            {
                int h = c == fill ? Math.Max(Ui.S(120), ClientSize.Height - Padding.Vertical - fixedH) : c.Height;
                c.SetBounds(x, y + offset, w, h);
                if (c.Height != h) changed = true;
                y += c.Height + Gap;
            }
            if (!changed) break;
        }
        int content = (vis.Count > 0 ? y - Gap : y) + Padding.Bottom;
        if (AutoScroll)
        {
            if (AutoScrollMinSize.Height != content) AutoScrollMinSize = new Size(0, content);
            AdjustFormScrollbars(true);
        }
        if (AutoHeight && Height != content) Height = content;
    }
}

class Card : Stack
{
    public int Radius { get; set; } = Ui.S(12);
    public Color Fill { get; set; } = Ui.Surface;
    public Color Edge { get; set; } = Ui.Border;

    public Card() { Gap = 0; AutoHeight = true; }

    protected override void OnPaint(PaintEventArgs e) =>
        Ui.FillRound(e.Graphics, new RectangleF(0, 0, Width, Height), Radius, Fill, Edge);
}

class TextBlock : Control
{
    public Color Color { get; set; } = Ui.Muted;

    public TextBlock(string text, Font font, Color? color = null)
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        Text = text; Font = font;
        if (color is { } c) Color = c;
        Height = Ui.TextHeight(text, font, 400);
    }

    void Fit() { int h = Ui.TextHeight(Text, Font, Width); if (h != Height) Height = h; }
    protected override void OnResize(EventArgs e) { base.OnResize(e); Fit(); }
    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Fit(); Invalidate(); }
    protected override void OnPaint(PaintEventArgs e) => Ui.DrawText(e.Graphics, Text, Font, ClientRectangle, Color, wrap: true);
}

class ToggleSwitch : Control
{
    bool _on, _hover;
    public event EventHandler? CheckedChanged;

    public ToggleSwitch()
    {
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
        set { if (_on == value) return; _on = value; AccessibleDescription = value ? L.T("on") : L.T("off"); Invalidate(); CheckedChanged?.Invoke(this, EventArgs.Empty); }
    }

    protected override void OnClick(EventArgs e) { base.OnClick(e); Focus(); Checked = !Checked; }
    protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode == Keys.Space) { Checked = !Checked; e.Handled = true; } }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var r = new RectangleF(1, 1, Width - 2, Height - 2);
        var track = _on ? (_hover ? Ui.AccentDark : Ui.Accent) : (_hover ? Ui.Grey : Ui.Off);
        Ui.FillRound(g, r, r.Height / 2, track);
        float d = r.Height - Ui.S(4);
        float x = _on ? r.Right - d - Ui.S(2) : r.X + Ui.S(2);
        using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, x, r.Y + Ui.S(2), d, d);
        if (Focused && ShowFocusCues)
        {
            using var pen = new Pen(Ui.Text, 1) { DashStyle = DashStyle.Dot };
            using var path = Ui.Round(new RectangleF(0, 0, Width - 1, Height - 1), Height / 2f);
            g.DrawPath(pen, path);
        }
    }
}

enum ButtonKind { Primary, Secondary, Ghost, Nav, Chip, Tile, Link }

class UiButton : Control, IButtonControl
{
    bool _hover, _down, _selected;
    public ButtonKind Kind { get; }
    public Ui.IconPainter? Icon { get; set; }
    public Color DotColor { get; set; } = Ui.Accent;
    public DialogResult DialogResult { get; set; }

    public UiButton(string text, ButtonKind kind = ButtonKind.Secondary, Ui.IconPainter? icon = null)
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        Kind = kind; Text = text; Icon = icon;
        Font = kind is ButtonKind.Primary or ButtonKind.Link ? Ui.F(9.5f, true) : kind == ButtonKind.Tile ? Ui.F(9f) : Ui.F(9.5f);
        Cursor = Cursors.Hand;
        TabStop = true;
        AccessibleRole = AccessibleRole.PushButton;
        AccessibleName = text;
        Height = kind switch { ButtonKind.Nav => Ui.S(40), ButtonKind.Tile => Ui.S(58), ButtonKind.Chip => Ui.S(38), _ => Ui.S(36) };
        FitWidth();
    }

    public bool Selected
    {
        get => _selected;
        set { _selected = value; Font = Kind is ButtonKind.Nav or ButtonKind.Chip ? Ui.F(Kind == ButtonKind.Chip ? 9.5f : 10f, value) : Font; Invalidate(); }
    }

    public void FitWidth()
    {
        int w = Ui.TextWidth(Text, Font) + Ui.S(Kind == ButtonKind.Link ? 4 : 28);
        if (Icon != null && Kind is ButtonKind.Primary or ButtonKind.Secondary or ButtonKind.Ghost) w += Ui.S(22);
        Width = Kind == ButtonKind.Tile ? Ui.S(140) : w;
    }

    public void NotifyDefault(bool value) { }
    public void PerformClick() => OnClick(EventArgs.Empty);

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = _down = false; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); _down = true; Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _down = false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); AccessibleName = Text; Invalidate(); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Space or Keys.Enter) { e.Handled = true; OnClick(EventArgs.Empty); }
    }
    protected override bool IsInputKey(Keys k) => k is Keys.Enter or Keys.Space || base.IsInputKey(k);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        var r = new RectangleF(0, 0, Width, Height);
        float rad = Ui.S(8);
        Color fg = Enabled ? Ui.Text : Ui.Off;

        switch (Kind)
        {
            case ButtonKind.Primary:
                Ui.FillRound(g, r, rad, !Enabled ? Ui.Off : _down || _hover ? Ui.AccentDark : Ui.Accent);
                fg = Color.White;
                break;
            case ButtonKind.Secondary:
                Ui.FillRound(g, r, rad, _down ? Ui.Hover : _hover ? Ui.SurfaceHover : Ui.Surface, Ui.Field);
                break;
            case ButtonKind.Ghost:
                if (_hover || _down) Ui.FillRound(g, r, rad, Ui.Hover);
                break;
            case ButtonKind.Link:
                fg = _hover ? Ui.AccentDark : Ui.Accent;
                break;
            case ButtonKind.Nav:
                if (_selected) Ui.FillRound(g, r, rad, Ui.Surface, Ui.Border);
                else if (_hover) Ui.FillRound(g, r, rad, Ui.Hover);
                if (_selected) fg = Ui.Accent;
                break;
            case ButtonKind.Chip:
                Ui.FillRound(g, r, rad, _selected ? Ui.AccentSoft : _hover ? Ui.SurfaceHover : Ui.Surface, _selected ? Ui.Accent : Ui.Border);
                break;
            case ButtonKind.Tile:
                Ui.FillRound(g, r, Ui.S(10), _down ? Ui.Hover : _hover ? Ui.SurfaceHover : Ui.Surface, Ui.Border);
                break;
        }

        int pad = Ui.S(12), icon = Ui.S(18);
        Rectangle text;
        if (Kind == ButtonKind.Nav)
        {
            Icon?.Invoke(g, new RectangleF(pad, (Height - icon) / 2f, icon, icon), fg);
            text = new Rectangle(pad + icon + Ui.S(12), 0, Width - pad * 2 - icon - Ui.S(12), Height);
            Ui.DrawText(g, Text, Font, text, fg);
        }
        else if (Kind == ButtonKind.Chip)
        {
            int d = Ui.S(8);
            using (var b = new SolidBrush(_selected ? DotColor : Ui.Dot))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.FillEllipse(b, Ui.S(10), (Height - d) / 2f, d, d);
            }
            Ui.DrawText(g, Text, Font, new Rectangle(Ui.S(26), 0, Width - Ui.S(32), Height), fg);
        }
        else if (Kind == ButtonKind.Tile)
        {
            Icon?.Invoke(g, new RectangleF((Width - icon) / 2f, Ui.S(9), icon, icon), fg);
            Ui.DrawText(g, Text, Font, new Rectangle(0, Ui.S(31), Width, Ui.S(20)), fg, center: true);
        }
        else
        {
            int tw = Ui.TextWidth(Text, Font);
            int total = tw + (Icon != null ? icon - Ui.S(4) + Ui.S(8) : 0);
            int x = Kind == ButtonKind.Link ? 0 : (Width - total) / 2;
            if (Icon != null)
            {
                Icon(g, new RectangleF(x - Ui.S(2), (Height - icon) / 2f + Ui.S(2), icon - Ui.S(4), icon - Ui.S(4)), fg);
                x += icon - Ui.S(4) + Ui.S(8);
            }
            Ui.DrawText(g, Text, Font, new Rectangle(x, 0, Width - x, Height), fg);
        }

        if (Focused && ShowFocusCues)
        {
            using var pen = new Pen(Ui.Text, 1) { DashStyle = DashStyle.Dot };
            using var path = Ui.Round(new RectangleF(1, 1, Width - 3, Height - 3), rad);
            g.DrawPath(pen, path);
        }
    }
}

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

    public ItemRow(string title, string subtitle, Control? trailing = null)
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        Title = title; Subtitle = subtitle;
        AccessibleRole = AccessibleRole.Grouping;
        Height = Ui.S(subtitle.Length > 60 ? 76 : 68);
        if (trailing != null) { Trailing = trailing; Controls.Add(trailing); }
    }

    int TextLeft => TileText.Length > 0 ? Ui.S(16 + 40 + 14) : Ui.S(16);
    int TextRight => Trailing != null ? Trailing.Left - Ui.S(16) : Width - Ui.S(16);

    protected override void OnLayout(LayoutEventArgs e)
    {
        int textRight = Trailing != null ? Width - Ui.S(32) - Trailing.Width : Width - Ui.S(16);
        int want = Ui.S(14) * 2 + Ui.TextHeight(Title, Ui.F(10.5f, true), 1000) + Ui.S(2) +
                   (Subtitle.Length > 0 ? Ui.TextHeight(Subtitle, SubFont, Math.Max(50, textRight - TextLeft)) : 0);
        want = Math.Max(Ui.S(TileText.Length > 0 ? 68 : 60), want);
        if (Height != want) Height = want;
        if (Trailing != null) Trailing.Location = new Point(Width - Ui.S(16) - Trailing.Width, (Height - Trailing.Height) / 2);
    }

    protected override void OnResize(EventArgs e) { base.OnResize(e); PerformLayout(); Invalidate(); }

    Font SubFont => MonoSubtitle ? Ui.Mono(9f) : Ui.F(9f);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        if (LineAbove) using (var pen = new Pen(Ui.Line)) g.DrawLine(pen, 0, 0, Width, 0);
        if (TileText.Length > 0)
            Ui.Tile(g, new Rectangle(Ui.S(16), (Height - Ui.S(40)) / 2, Ui.S(40), Ui.S(40)), TileBack, TileFore, TileText, Ui.F(10f, true));

        var titleFont = Ui.F(10.5f, true);
        int th = Ui.TextHeight(Title, titleFont, 1000);
        int sh = Subtitle.Length > 0 ? Ui.TextHeight(Subtitle, SubFont, Math.Max(50, TextRight - TextLeft)) : 0;
        int y = (Height - th - sh - (sh > 0 ? Ui.S(2) : 0)) / 2;
        int tw = Math.Min(Ui.TextWidth(Title, titleFont), TextRight - TextLeft);
        Ui.DrawText(g, Title, titleFont, new Rectangle(TextLeft, y, tw + 2, th), Ui.Text);
        if (Badge.Length > 0)
        {
            var bf = Ui.F(8.5f, true);
            int bw = Ui.TextWidth(Badge, bf) + Ui.S(16), bh = Ui.S(20);
            var br = new Rectangle(TextLeft + tw + Ui.S(8), y + (th - bh) / 2, bw, bh);
            Ui.FillRound(g, br, bh / 2f, Ui.AccentSoft);
            TextRenderer.DrawText(g, Badge, bf, br, Ui.Accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }
        if (sh > 0) Ui.DrawText(g, Subtitle, SubFont, new Rectangle(TextLeft, y + th + Ui.S(2), TextRight - TextLeft, sh), Ui.Muted, wrap: true);
    }
}

class Segmented : Control
{
    readonly string[] _items;
    int _index, _hover = -1;
    public event EventHandler? SelectedChanged;

    public Segmented(params string[] items)
    {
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
        set { int i = Array.IndexOf(_items, value); if (i >= 0 && i != _index) { _index = i; Invalidate(); SelectedChanged?.Invoke(this, EventArgs.Empty); } }
    }

    int At(int x) => Math.Clamp((x - Ui.S(3)) * _items.Length / Math.Max(1, Width - Ui.S(6)), 0, _items.Length - 1);
    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); int h = At(e.X); if (h != _hover) { _hover = h; Invalidate(); } }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = -1; Invalidate(); }
    protected override void OnMouseClick(MouseEventArgs e) { base.OnMouseClick(e); Focus(); Selected = _items[At(e.X)]; }
    protected override bool IsInputKey(Keys k) => k is Keys.Left or Keys.Right || base.IsInputKey(k);
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Left) Selected = _items[Math.Max(0, _index - 1)];
        if (e.KeyCode == Keys.Right) Selected = _items[Math.Min(_items.Length - 1, _index + 1)];
    }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Ui.FillRound(g, new RectangleF(0, 0, Width, Height), Ui.S(8), Ui.Side);
        float w = (Width - Ui.S(6)) / (float)_items.Length;
        for (int i = 0; i < _items.Length; i++)
        {
            var r = new RectangleF(Ui.S(3) + i * w, Ui.S(3), w, Height - Ui.S(6));
            if (i == _index) Ui.FillRound(g, r, Ui.S(6), Ui.Surface, Ui.Border);
            else if (i == _hover) Ui.FillRound(g, r, Ui.S(6), Ui.Hover);
            TextRenderer.DrawText(g, _items[i], Font, Rectangle.Round(r), i == _index ? Ui.Accent : Ui.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }
        if (Focused && ShowFocusCues)
        {
            using var pen = new Pen(Ui.Text, 1) { DashStyle = DashStyle.Dot };
            using var path = Ui.Round(new RectangleF(0, 0, Width - 1, Height - 1), Ui.S(8));
            g.DrawPath(pen, path);
        }
    }
}

class Row : Panel
{
    public int Gap { get; set; } = Ui.S(10);
    public Row()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer, true);
        BackColor = Color.Transparent;
        Height = Ui.S(36);
    }
    protected override void OnLayout(LayoutEventArgs e)
    {
        var vis = Controls.Cast<Control>().Where(c => c.Visible).ToList();
        var fill = vis.FirstOrDefault(c => "fill".Equals(c.Tag));
        if (fill != null)
            fill.Width = Math.Max(0, Width - Padding.Horizontal - vis.Where(c => c != fill).Sum(c => c.Width) - Gap * (vis.Count - 1));
        int x = Padding.Left;
        foreach (var c in vis)
        {
            c.Location = new Point(x, (Height - c.Height) / 2);
            x += c.Width + Gap;
        }
    }
}

sealed class HotkeyBox : TextBox
{
    Hotkey _value;
    bool _recording;

    public event Action? ValueChanged;

    public HotkeyBox()
    {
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

    void ShowValue() => Text = _recording ? L.T("Press the keys…") : _value.IsSet ? _value.ToString() : L.T("Not set");

    protected override void OnEnter(EventArgs e) { base.OnEnter(e); _recording = true; ShowValue(); }
    protected override void OnLeave(EventArgs e) { base.OnLeave(e); _recording = false; ShowValue(); }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (!_recording) return base.ProcessCmdKey(ref msg, keyData);
        var key = keyData & Keys.KeyCode;
        if (key == Keys.Tab && (keyData & (Keys.Control | Keys.Alt)) == 0) return base.ProcessCmdKey(ref msg, keyData);
        if (Hotkey.IsModifier(key)) return true;
        if (key == Keys.Escape && (keyData & Keys.Modifiers) == 0) { Parent?.SelectNextControl(this, true, true, true, true); return true; }
        if (key is Keys.Back or Keys.Delete && (keyData & Keys.Modifiers) == 0)
        {
            _value = Hotkey.None;
            Finish();
            return true;
        }
        var h = new Hotkey((keyData & Keys.Control) != 0, (keyData & Keys.Alt) != 0, (keyData & Keys.Shift) != 0,
            (Control.ModifierKeys & Keys.LWin) != 0 || Native.GetAsyncKeyState(0x5B) < 0 || Native.GetAsyncKeyState(0x5C) < 0, key);
        if (!Hotkey.Allowed(h)) { Text = L.T("Add Ctrl, Alt or Win"); return true; }
        _value = h;
        Finish();
        return true;
    }

    void Finish()
    {
        _recording = false;
        ShowValue();
        ValueChanged?.Invoke();
        Parent?.SelectNextControl(this, true, true, true, true);
    }
}
