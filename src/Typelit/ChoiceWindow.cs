namespace Typelit;

/// <summary>
/// Small list of words next to the caret from which the user chooses one. It never takes the focus, so the selected text stays selected.
/// </summary>
sealed class ChoiceWindow : Form
{
	IReadOnlyList<string> _words = Array.Empty<string>();
	string _caption = "";
	int _selected;
	
	/// <summary>
	/// Reports the word that the user chose, after the list has closed.
	/// </summary>
	public event Action<string>? Chosen;
	
	/// <summary>
	/// Creates the hidden list.
	/// </summary>
	public ChoiceWindow(){
		FormBorderStyle = FormBorderStyle.None;
		ShowInTaskbar = false;
		TopMost = true;
		StartPosition = FormStartPosition.Manual;
		AutoScaleMode = AutoScaleMode.None;
		BackColor = Color.FromArgb(0x1E, 0x24, 0x21);
		Font = Ui.F(10.5f);
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
	}
	
	protected override bool ShowWithoutActivation => true;
	
	protected override CreateParams CreateParams
	{
		get
		{
			var cp = base.CreateParams;
			cp.ExStyle |= 0x08000000 | 0x00000080 | 0x00000008;
			return cp;
		}
	}
	
	static int RowHeight => Ui.S(28);
	int FirstRow => Ui.S(4) +((_caption.Length > 0) ? RowHeight : 0);
	
	/// <summary>
	/// Applies the Typelit window style once the window exists.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnHandleCreated(EventArgs e){
		base.OnHandleCreated(e);
		Ui.Style(this);
	}
	
	/// <summary>
	/// Shows words to choose from under the caret, or above it when there is no room. The first word is selected.
	/// </summary>
	/// <param name="words">Words, the most likely one first; at most nine.</param>
	/// <param name="caret">Caret in screen coordinates.</param>
	/// <param name="caption">Text above the words, or an empty string for none.</param>
	public void ShowWords(IReadOnlyList<string> words, Rectangle caret, string caption){
		_words = words;
		_caption = caption;
		_selected = 0;
		ClientSize = new Size(Math.Max(words.Max(w => TextRenderer.MeasureText(w, Font).Width) + Ui.S(52), TextRenderer.MeasureText(caption, Font).Width + Ui.S(24)), FirstRow + words.Count * RowHeight + Ui.S(4));
		Location = HintWindow.Place(Size, caret, false);
		Invalidate();
		if(!Visible) Show();
	}
	
	/// <summary>
	/// Handles a key press while the list is open. Digits choose a word, the arrows and Enter as well, Escape closes the list, and any other key closes it and goes on to the active window.
	/// </summary>
	/// <param name="vk">Virtual key code.</param>
	/// <param name="modified">Whether Ctrl, Alt or a Windows key is held.</param>
	/// <returns>True when the key press must not reach the active window.</returns>
	public bool Press(uint vk, bool modified){
		var key =(modified) ? Keys.None : (Keys)vk;
		switch(key){
			case >= Keys.D1 and <= Keys.D9:
				Choose(key - Keys.D1);
				return true;
			case >= Keys.NumPad1 and <= Keys.NumPad9:
				Choose(key - Keys.NumPad1);
				return true;
			case Keys.Enter:
				Choose(_selected);
				return true;
			case Keys.Up or Keys.Down:
				Mark((_selected +((key == Keys.Down) ? 1 : _words.Count - 1)) % _words.Count);
				return true;
			case Keys.Escape:
				Hide();
				return true;
			default:
				Hide();
				return false;
		}
	}
	
	/// <summary>
	/// Closes the list and reports a word. Nothing happens when there is no such word.
	/// </summary>
	/// <param name="index">Place of the word in the list, from zero.</param>
	void Choose(int index){
		if(index < 0 || index >= _words.Count) return;
		Hide();
		Chosen?.Invoke(_words[index]);
	}
	
	/// <summary>
	/// Moves the selection to a word.
	/// </summary>
	/// <param name="index">Place of the word in the list, from zero.</param>
	void Mark(int index){
		if(index == _selected) return;
		_selected = index;
		Invalidate();
	}
	
	/// <summary>
	/// Finds the word under the mouse.
	/// </summary>
	/// <param name="e">The mouse data.</param>
	/// <returns>Place of the word in the list, from zero.</returns>
	int RowAt(MouseEventArgs e) => Math.Clamp((e.Y - FirstRow) / RowHeight, 0, _words.Count - 1);
	
	/// <summary>
	/// Selects the word under the mouse.
	/// </summary>
	/// <param name="e">The mouse data.</param>
	protected override void OnMouseMove(MouseEventArgs e) => Mark(RowAt(e));
	
	/// <summary>
	/// Chooses the word under the mouse.
	/// </summary>
	/// <param name="e">The mouse data.</param>
	protected override void OnMouseUp(MouseEventArgs e){
		if(e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location)) Choose(RowAt(e));
	}
	
	/// <summary>
	/// Draws the numbered words and marks the selected one.
	/// </summary>
	/// <param name="e">The paint data.</param>
	protected override void OnPaint(PaintEventArgs e){
		using var pen = new Pen(Color.FromArgb(0x3A, 0x45, 0x40));
		using var mark = new SolidBrush(Color.FromArgb(0x23, 0x84, 0x5A));
		const TextFormatFlags Flags = TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
		TextRenderer.DrawText(e.Graphics, _caption, Font, new Rectangle(Ui.S(12), Ui.S(4), Width - Ui.S(12), RowHeight), Color.FromArgb(0xA0, 0xAC, 0xA6), Flags);
		for(int i = 0; i < _words.Count; i++){
			var row = new Rectangle(Ui.S(4), FirstRow + i * RowHeight, Width - Ui.S(8), RowHeight);
			if(i == _selected) e.Graphics.FillRectangle(mark, row);
			TextRenderer.DrawText(e.Graphics,(i + 1).ToString(), Font, new Rectangle(row.X + Ui.S(8), row.Y, Ui.S(20), row.Height),(i == _selected) ? Color.White : Color.FromArgb(0xA0, 0xAC, 0xA6), Flags);
			TextRenderer.DrawText(e.Graphics, _words[i], Font, new Rectangle(row.X + Ui.S(30), row.Y, row.Width - Ui.S(30), row.Height), Color.FromArgb(0xE8, 0xEE, 0xEB), Flags);
		}
		e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
	}
}