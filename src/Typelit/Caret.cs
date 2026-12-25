using System.Runtime.InteropServices;
using System.Security.Principal;

namespace Typelit;

/// <summary>
/// Finds the text caret of the active window on the screen.
/// </summary>
static class Caret
{
	/// <summary>
	/// Native rectangle given by its four edges.
	/// </summary>
	[StructLayout(LayoutKind.Sequential)]
	struct RECT { public int Left, Top, Right, Bottom; }
	
	/// <summary>
	/// Native description of the windows and the caret of a thread.
	/// </summary>
	[StructLayout(LayoutKind.Sequential)]
	struct GUITHREADINFO
	{
		public int cbSize;
		public uint flags;
		public IntPtr hwndActive, hwndFocus, hwndCapture, hwndMenuOwner, hwndMoveSize, hwndCaret;
		public RECT rcCaret;
	}
	
	/// <summary>
	/// Native point.
	/// </summary>
	[StructLayout(LayoutKind.Sequential)]
	struct POINT { public int X, Y; }
	
	/// <summary>
	/// Reads which windows of a thread are active, focused and hold the caret.
	/// </summary>
	/// <param name="threadId">Thread to ask about.</param>
	/// <param name="info">Structure to fill; its size field must be set.</param>
	/// <returns>True when the information was read.</returns>
	[DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint threadId, ref GUITHREADINFO info);
	
	/// <summary>
	/// Converts a point from window coordinates to screen coordinates.
	/// </summary>
	/// <param name="hwnd">Window that the point belongs to.</param>
	/// <param name="p">Point to convert in place.</param>
	/// <returns>True when the point was converted.</returns>
	[DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr hwnd, ref POINT p);
	
	/// <summary>
	/// Asks a window for an accessibility object, such as its caret.
	/// </summary>
	/// <param name="hwnd">Window to ask.</param>
	/// <param name="id">Identifier of the wanted object.</param>
	/// <param name="iid">Interface that the object must support.</param>
	/// <param name="obj">Receives the object, or null.</param>
	/// <returns>Zero on success, otherwise an error code.</returns>
	[DllImport("oleacc.dll")]
	static extern int AccessibleObjectFromWindow(IntPtr hwnd, uint id, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out object? obj);
	
	/// <summary>
	/// Reads the style of a window.
	/// </summary>
	/// <param name="hwnd">Window to ask.</param>
	/// <param name="index">Which value to read.</param>
	/// <returns>The value, or zero when it cannot be read.</returns>
	[DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd, int index);
	
	const int GWL_STYLE = -16;
	const int ES_PASSWORD = 0x20;
	const int STATE_SYSTEM_PROTECTED = 0x20000000;
	const uint OBJID_CLIENT = 0xFFFFFFFC;
	const uint OBJID_CARET = 0xFFFFFFF8;
	static Guid IID_IAccessible = new("618736E0-3C3D-11CF-810C-00AA00389B71");
	
	/// <summary>
	/// Finds the caret of the active window, first through Windows itself and then through accessibility for apps that draw their own caret.
	/// </summary>
	/// <returns>The caret in screen coordinates, or null when the app does not report it.</returns>
	public static Rectangle? Find(){
		var fg = Native.GetForegroundWindow();
		if(fg == IntPtr.Zero) return null;
		var tid = Native.GetWindowThreadProcessId(fg, out _);
		var info = new GUITHREADINFO { cbSize = Marshal.SizeOf<GUITHREADINFO>() };
		if(!GetGUIThreadInfo(tid, ref info)) return null;
		
		if(info.hwndCaret != IntPtr.Zero && info.rcCaret.Bottom > info.rcCaret.Top){
			var p = new POINT { X = info.rcCaret.Left, Y = info.rcCaret.Top };
			ClientToScreen(info.hwndCaret, ref p);
			return new Rectangle(p.X, p.Y, Math.Max(1, info.rcCaret.Right - info.rcCaret.Left), info.rcCaret.Bottom - info.rcCaret.Top);
		}
		
		var target =(info.hwndFocus != IntPtr.Zero) ? info.hwndFocus : fg;
		object? obj = null;
		try
		{
			if(AccessibleObjectFromWindow(target, OBJID_CARET, ref IID_IAccessible, out obj) != 0 || obj is not Accessibility.IAccessible acc)
				return null;
			acc.accLocation(out int x, out int y, out int w, out int h, 0);
			if(h <= 0 ||(x == 0 && y == 0)) return null;
			return new Rectangle(x, y, Math.Max(1, w), h);
		}
		catch { return null; }
		finally { if(obj != null && Marshal.IsComObject(obj)) Marshal.ReleaseComObject(obj); }
	}
	
	/// <summary>
	/// Tells whether the user is typing in a password field, as far as the app reports it.
	/// </summary>
	/// <returns>True for a password field; false for other fields and when the app does not tell.</returns>
	public static bool InPasswordField(){
		var tid = Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), out _);
		var info = new GUITHREADINFO { cbSize = Marshal.SizeOf<GUITHREADINFO>() };
		if(!GetGUIThreadInfo(tid, ref info) || info.hwndFocus == IntPtr.Zero) return false;
		if(Native.ClassName(info.hwndFocus).Contains("Edit", StringComparison.OrdinalIgnoreCase) &&(GetWindowLong(info.hwndFocus, GWL_STYLE) & ES_PASSWORD) != 0) return true;
		object? obj = null, focus = null;
		try
		{
			if(AccessibleObjectFromWindow(info.hwndFocus, OBJID_CLIENT, ref IID_IAccessible, out obj) != 0 || obj is not Accessibility.IAccessible window) return false;
			focus = window.accFocus;
			var state =(focus is Accessibility.IAccessible field) ? field.accState[0] : window.accState[focus ?? 0];
			return state is int flags &&(flags & STATE_SYSTEM_PROTECTED) != 0;
		}
		catch { return false; }
		finally
		{
			if(focus != null && Marshal.IsComObject(focus)) Marshal.ReleaseComObject(focus);
			if(obj != null && Marshal.IsComObject(obj)) Marshal.ReleaseComObject(obj);
		}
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

/// <summary>
/// Small window next to the caret that shows a hint without taking the focus.
/// </summary>
sealed class HintWindow : Form
{
	string _text = "";
	
	/// <summary>
	/// Creates the hidden hint window.
	/// </summary>
	public HintWindow(){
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
	
	/// <summary>
	/// Applies the Typelit window style once the window exists.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnHandleCreated(EventArgs e){
		base.OnHandleCreated(e);
		Ui.Style(this);
	}
	
	/// <summary>
	/// Shows a text under or above the caret, or on the other side when there is no room.
	/// </summary>
	/// <param name="text">Text to show.</param>
	/// <param name="caret">Caret in screen coordinates.</param>
	/// <param name="above">Whether the text belongs above the caret.</param>
	public void ShowText(string text, Rectangle caret, bool above = false){
		if(text != _text){
			_text = text;
			var size = TextRenderer.MeasureText(text, Font);
			ClientSize = new Size(size.Width + Ui.S(20), size.Height + Ui.S(10));
			Invalidate();
		}
		Location = Place(Size, caret, above);
		if(!Visible) Show();
	}
	
	/// <summary>
	/// Finds the place for a window next to the caret that stays on the screen.
	/// </summary>
	/// <param name="size">Size of the window.</param>
	/// <param name="caret">Caret in screen coordinates.</param>
	/// <param name="above">Whether the window belongs above the caret.</param>
	/// <returns>The upper left corner of the window.</returns>
	public static Point Place(Size size, Rectangle caret, bool above){
		var screen = Screen.FromRectangle(caret).WorkingArea;
		int x = Math.Clamp(caret.Left, screen.Left, Math.Max(screen.Left, screen.Right - size.Width));
		int under = caret.Bottom + Ui.S(6), over = caret.Top - size.Height - Ui.S(6);
		return new Point(x,((above && over >= screen.Top) || under + size.Height > screen.Bottom) ? over : under);
	}
	
	/// <summary>
	/// Draws the frame and the text of the hint.
	/// </summary>
	/// <param name="e">The paint data.</param>
	protected override void OnPaint(PaintEventArgs e){
		using var pen = new Pen(Color.FromArgb(0x3A, 0x45, 0x40));
		e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
		TextRenderer.DrawText(e.Graphics, _text, Font, new Rectangle(Ui.S(10), Ui.S(5), Width - Ui.S(20), Height - Ui.S(10)),
			Color.FromArgb(0xE8, 0xEE, 0xEB), TextFormatFlags.NoPrefix);
	}
}