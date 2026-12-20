using System.Runtime.InteropServices;
using System.Security.Principal;

namespace Typelit;

static class Caret
{
    [StructLayout(LayoutKind.Sequential)]
    struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    struct GUITHREADINFO
    {
        public int cbSize;
        public uint flags;
        public IntPtr hwndActive, hwndFocus, hwndCapture, hwndMenuOwner, hwndMoveSize, hwndCaret;
        public RECT rcCaret;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct POINT { public int X, Y; }

    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint threadId, ref GUITHREADINFO info);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr hwnd, ref POINT p);
    [DllImport("oleacc.dll")]
    static extern int AccessibleObjectFromWindow(IntPtr hwnd, uint id, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out object? obj);

    const uint OBJID_CARET = 0xFFFFFFF8;
    static Guid IID_IAccessible = new("618736E0-3C3D-11CF-810C-00AA00389B71");

    public static Rectangle? Find()
    {
        var fg = Native.GetForegroundWindow();
        if (fg == IntPtr.Zero) return null;
        var tid = Native.GetWindowThreadProcessId(fg, out _);
        var info = new GUITHREADINFO { cbSize = Marshal.SizeOf<GUITHREADINFO>() };
        if (!GetGUIThreadInfo(tid, ref info)) return null;

        if (info.hwndCaret != IntPtr.Zero && info.rcCaret.Bottom > info.rcCaret.Top)
        {
            var p = new POINT { X = info.rcCaret.Left, Y = info.rcCaret.Top };
            ClientToScreen(info.hwndCaret, ref p);
            return new Rectangle(p.X, p.Y, Math.Max(1, info.rcCaret.Right - info.rcCaret.Left), info.rcCaret.Bottom - info.rcCaret.Top);
        }

        var target = info.hwndFocus != IntPtr.Zero ? info.hwndFocus : fg;
        object? obj = null;
        try
        {
            if (AccessibleObjectFromWindow(target, OBJID_CARET, ref IID_IAccessible, out obj) != 0 || obj is not Accessibility.IAccessible acc)
                return null;
            acc.accLocation(out int x, out int y, out int w, out int h, 0);
            if (h <= 0 || (x == 0 && y == 0)) return null;
            return new Rectangle(x, y, Math.Max(1, w), h);
        }
        catch { return null; }
        finally { if (obj != null && Marshal.IsComObject(obj)) Marshal.ReleaseComObject(obj); }
    }

    public static bool IsElevated
    {
        get
        {
            try
            {
                using var id = WindowsIdentity.GetCurrent();
                return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }
    }
}

sealed class HintWindow : Form
{
    string _text = "";

    public HintWindow()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.FromArgb(0x1E, 0x24, 0x21);
        Font = Ui.F(9.5f);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x08000000 | 0x00000080 | 0x00000020 | 0x00000008;
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Ui.Style(this);
    }

    public void ShowText(string text, Rectangle caret)
    {
        if (text != _text)
        {
            _text = text;
            var size = TextRenderer.MeasureText(text, Font);
            ClientSize = new Size(size.Width + Ui.S(20), size.Height + Ui.S(10));
            Invalidate();
        }
        var screen = Screen.FromRectangle(caret).WorkingArea;
        int x = Math.Clamp(caret.Left, screen.Left, screen.Right - Width);
        int y = caret.Bottom + Ui.S(6);
        if (y + Height > screen.Bottom) y = caret.Top - Height - Ui.S(6);
        Location = new Point(x, y);
        if (!Visible) Show();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        using var pen = new Pen(Color.FromArgb(0x3A, 0x45, 0x40));
        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        TextRenderer.DrawText(e.Graphics, _text, Font, new Rectangle(Ui.S(10), 0, Width - Ui.S(20), Height),
            Color.FromArgb(0xE8, 0xEE, 0xEB), TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }
}
