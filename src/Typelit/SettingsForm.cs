using Lang = Typelit.Layout;
using System.ComponentModel;
using System.Diagnostics;

namespace Typelit;

/// <summary>
/// Settings window. It works on its own copy of the settings and saves every change at once.
/// </summary>
sealed class SettingsForm : Form
{
	readonly Core _core;
	readonly AppSettings _s;
	readonly System.Windows.Forms.Timer _statusTimer = new() { Interval = 400 };

	readonly StatusCard _statusCard;
	readonly Action _exit;
	readonly UiButton[] _nav = new UiButton[5];
	readonly Stack[] _pages = new Stack[5];

	readonly Card _layoutsCard = new();
	readonly Card _quickCard = new();
	readonly ToggleSwitch _perApp = new() { AccessibleName = L.T("Remember the language for each app") };
	readonly ComboBox _langBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = Ui.S(170) };
	readonly TextBox _langName = new() { Width = Ui.S(150), PlaceholderText = L.T("Name") }, _langCode = new() { Width = Ui.S(56), MaxLength = 3, PlaceholderText = L.T("Code") };
	readonly DataGridView _rulesGrid = new();
	readonly Segmented _keyboard = new("AZERTY", "QWERTY", "QWERTZ");
	readonly SignsList _signs = new();
	readonly TextBox _testIn = new();
	readonly Label _testOut = new();
	readonly System.Windows.Forms.Timer _saveTimer = new() { Interval = 700 };
	BindingList<Rule> _rules = new();
	Lang? _editing;
	bool _loading;
	readonly Card _exclCard = new();
	readonly ToggleSwitch _autostart = new(), _escape = new(), _learn = new(), _hint = new(), _sound = new(), _updates = new();

	/// <summary>
	/// An item of a list that shows a text and stands for a value.
	/// </summary>
	/// <param name="Text">Text to show.</param>
	/// <param name="Value">Value behind the text.</param>
	record Choice(string Text, string Value){
		/// <summary>
		/// Returns the text that the list shows.
		/// </summary>
		/// <returns>The text of the item.</returns>
		public override string ToString() => Text;
	}

	/// <summary>
	/// Builds the pages and shows one of them.
	/// </summary>
	/// <param name="core">Running core whose settings are edited.</param>
	/// <param name="tab">Page to show; a number out of range gives the nearest page.</param>
	/// <param name="exit">Ends Typelit.</param>
	public SettingsForm(Core core, int tab, Action exit){
		_core = core;
		_exit = exit;
		_statusCard = new StatusCard(core);
		_s = core.Settings.Clone();
		_s.FirstRunDone = true;

		Text = L.T("Typelit settings");
		Icon = Ui.AppIcon;
		AutoScaleMode = AutoScaleMode.None;
		Font = Ui.F(9.5f);
		ForeColor = Ui.Text;
		BackColor = Ui.Window;
		StartPosition = FormStartPosition.CenterScreen;
		ClientSize = new Size(Ui.S(1000), Ui.S(660));
		MinimumSize = SizeFromClientSize(new Size(Ui.S(860), Ui.S(560)));
		DoubleBuffered = true;

		_pages[0] = BuildLayoutsPage();
		_pages[1] = BuildRulesPage();
		_pages[2] = BuildExclusionsPage();
		_pages[3] = BuildGeneralPage();
		_pages[4] = BuildDictionariesPage();

		var content = new Panel { Dock = DockStyle.Fill, BackColor = Ui.Window };
		foreach(var p in _pages){ p.Dock = DockStyle.Fill; p.Visible = false; p.Padding = new Padding(Ui.S(24), Ui.S(16), Ui.S(24), Ui.S(20)); content.Controls.Add(p); }
		_pages[0].AutoScroll = _pages[2].AutoScroll = _pages[3].AutoScroll = _pages[4].AutoScroll = true;

		Controls.Add(content);
		Controls.Add(BuildSideBar());
		content.BringToFront();

		ShowPage(Math.Clamp(tab, 0, _pages.Length - 1));
		_statusTimer.Tick +=(_, _) => _statusCard.Sync();
		_statusTimer.Start();
		_saveTimer.Tick +=(_, _) => { _saveTimer.Stop(); SaveLanguage(); };
		FormClosing +=(_, _) => FlushSave();
		FormClosed +=(_, _) => { _statusTimer.Dispose(); _saveTimer.Dispose(); };
	}

	/// <summary>
	/// Applies the Typelit window style once the window exists.
	/// </summary>
	/// <param name="e">The event data.</param>
	protected override void OnHandleCreated(EventArgs e){
		base.OnHandleCreated(e);
		Ui.Style(this, Ui.Side);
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
	/// Creates the side bar with the page buttons, the version and the exit button.
	/// </summary>
	/// <returns>The side bar.</returns>
	Control BuildSideBar(){
		var side = new Panel { Dock = DockStyle.Left, Width = Ui.S(244), BackColor = Ui.Side, Padding = new Padding(Ui.S(12), Ui.S(12), Ui.S(12), Ui.S(16)) };
		var stack = new Stack { Gap = Ui.S(4), Dock = DockStyle.Fill };
		string[] names = { L.T("Layouts"), L.T("Languages and rules"), L.T("Exclusions"), L.T("General"), L.T("Dictionaries") };
		Ui.IconPainter[] icons = { Ui.IconKeyboard, Ui.IconLetters, Ui.IconBlock, Ui.IconSliders, Ui.IconBook };
		foreach(int i in new[] { 3, 0, 1, 4, 2 }){
			int page = i;
			_nav[i] = new UiButton(names[i], ButtonKind.Nav, icons[i]);
			_nav[i].Click +=(_, _) => ShowPage(page);
			stack.Controls.Add(_nav[i]);
		}

		var info = new TextBlock(L.F("{0}: on / off", _core.Toggle.ToString()) + "\n" + L.T("Changes are saved at once"), Ui.F(8.5f)) { Dock = DockStyle.Bottom };
		var foot = new Panel { Dock = DockStyle.Bottom, Height = Ui.S(34), BackColor = Color.Transparent };
		var version = new TextBlock(L.F("Version {0}", Ui.Version), Ui.F(8.5f));
		var exit = new UiButton(L.T("Exit"), ButtonKind.Ghost) { Height = Ui.S(30) };
		exit.Click +=(_, _) => _exit();
		foot.Controls.Add(version);
		foot.Controls.Add(exit);
		foot.Layout +=(_, _) =>
		{
			exit.Location = new Point(foot.Width - exit.Width,(foot.Height - exit.Height) / 2);
			version.SetBounds(0,(foot.Height - version.Height) / 2, exit.Left, version.Height);
		};
		side.Controls.Add(info);
		side.Controls.Add(foot);
		side.Controls.Add(stack);
		stack.BringToFront();
		return side;
	}

	public int CurrentPage { get; private set; }

	/// <summary>
	/// Shows a page and marks its button.
	/// </summary>
	/// <param name="i">Index of the page.</param>
	void ShowPage(int i){
		CurrentPage = i;
		for(int p = 0; p < _pages.Length; p++){
			_pages[p].Visible = p == i;
			_nav[p].Selected = p == i;
		}
		if(i == 0) FillBindings();
		Ui.Theme(_pages[i]);
	}

	/// <summary>
	/// Creates the title of a page.
	/// </summary>
	/// <param name="text">Text of the title.</param>
	/// <returns>The text block.</returns>
	static TextBlock H1(string text) => new(text, Ui.F(19f, true), Ui.Text);

	/// <summary>
	/// Creates an explanation in muted text.
	/// </summary>
	/// <param name="text">Text of the explanation.</param>
	/// <returns>The text block.</returns>
	static TextBlock Hint(string text) => new(text, Ui.F(9.5f), Ui.Muted);

	/// <summary>
	/// Creates the top of a page.
	/// </summary>
	/// <param name="title">Title of the page.</param>
	/// <param name="hint">Explanation under the title, or an empty string for none.</param>
	/// <returns>The block with both texts.</returns>
	static Stack Header(string title, string hint){
		var s = new Stack { Gap = Ui.S(4), AutoHeight = true };
		s.Controls.Add(H1(title));
		if(hint.Length > 0) s.Controls.Add(Hint(hint));
		return s;
	}

	/// <summary>
	/// Scrolls the general page to its end.
	/// </summary>
	public void ScrollToEnd() => BeginInvoke(() => _pages[3].AutoScrollPosition = new Point(0, 100000));

	/// <summary>
	/// Saves the edited settings together with the words learned and the update check made meanwhile, and puts them into effect. A failure is reported to the user.
	/// </summary>
	void Commit(){
		try
		{
			foreach(var(file, words) in _core.Settings.Learned){
				if(!_s.Learned.TryGetValue(file, out var mine)) _s.Learned[file] = mine = new List<string>();
				mine.AddRange(words.Where(w => !mine.Contains(w, StringComparer.OrdinalIgnoreCase)));
			}
			_s.OwnWords = AppSettings.CopyWords(_core.Settings.OwnWords);
			_s.LastUpdateCheck = _core.Settings.LastUpdateCheck;
			_s.Save();
			_core.ApplySettings(_s.Clone());
		}
		catch(Exception ex){ Log.Error("save settings", ex); MessageBox.Show(this, L.F("Could not save: {0}", ex.Message), "Typelit"); }
		_statusCard.Sync();
	}

	/// <summary>
	/// Creates the page that gives each Windows layout a language.
	/// </summary>
	/// <returns>The page.</returns>
	Stack BuildLayoutsPage(){
		var page = new Stack();
		page.Controls.Add(Header(L.T("Layouts"),
			L.T("Choose which language each Windows layout turns on. On a layout without a language Typelit stays completely silent, even its keys do nothing.")));
		page.Controls.Add(_layoutsCard);
		page.Controls.Add(Hint(L.T("Quick language switch: tick the languages the switch key goes through.")));
		page.Controls.Add(_quickCard);

		var perAppCard = new Card();
		perAppCard.Controls.Add(new ItemRow(L.T("Remember the language for each app"),
			L.T("Turn on Russian in Firefox and it stays there, while other apps start with normal typing. This is a Windows setting: a separate input method for each window."), _perApp));
		_perApp.Checked = Native.PerAppInputEnabled;
		_perApp.CheckedChanged +=(_, _) =>
		{
			Native.PerAppInputEnabled = _perApp.Checked;
			if(Native.PerAppInputEnabled != _perApp.Checked)
				MessageBox.Show(this, L.T("Windows did not allow changing this setting. Turn it on yourself: Settings → Time & language → Typing → Advanced keyboard settings."), "Typelit");
		};
		page.Controls.Add(perAppCard);

		var buttons = new Row();
		var win = new UiButton(L.T("Windows languages…"), ButtonKind.Ghost);
		win.Click +=(_, _) => OpenUri("ms-settings:regionlanguage");
		buttons.Controls.Add(win);
		page.Controls.Add(buttons);
		page.Controls.Add(Hint(L.T("Switch layouts with Win + Space or Alt + Shift.")));
		return page;
	}

	/// <summary>
	/// Lists what a Windows layout can be set to.
	/// </summary>
	/// <returns>Normal typing and then all languages by name.</returns>
	List<Choice> LanguageChoices(){
		var list = new List<Choice> { new(L.T("Normal typing"), "") };
		list.AddRange(_core.Layouts.Values.OrderBy(l => l.Name).Select(l => new Choice(l.Name, l.FileName)));
		return list;
	}

	/// <summary>
	/// Fills the list of Windows layouts again, each with its language.
	/// </summary>
	void FillBindings(){
		_layoutsCard.SuspendLayout();
		foreach(Control c in _layoutsCard.Controls.Cast<Control>().ToList()){ _layoutsCard.Controls.Remove(c); c.Dispose(); }
		var choices = LanguageChoices();
		var active = Native.HklKey(_core.LastWindowHkl);
		bool first = true;
		foreach(var lang in Native.UserLayouts()){
			var key = Native.HklKey(lang.Handle);
			var kind = KeyboardKinds.Of(lang.Handle);
			var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = Ui.S(210), AccessibleName = L.F("Language for {0}", lang.LayoutName) };
			box.Items.AddRange(choices.ToArray());
			var value =(_s.Bindings.TryGetValue(key, out var f)) ? f : "";
			box.SelectedIndex = Math.Max(0, choices.FindIndex(c => c.Value.Equals(value, StringComparison.OrdinalIgnoreCase)));
			var native = lang.Culture.NativeName;
			var title =(native.Length > 0) ? char.ToUpper(native[0], lang.Culture) + native[1..] : lang.LayoutName;
			var row = new ItemRow(title, $"{lang.LayoutName} · " +((kind.Length > 0) ? L.F("{0} keyboard", kind) : L.T("other keyboard")), box)
			{
				TileText = lang.Culture.TwoLetterISOLanguageName.ToUpperInvariant(),
				Badge =(key == active) ? L.T("active") : "",
				LineAbove = !first,
			};
			Tint(row, value.Length > 0);
			box.SelectedIndexChanged +=(_, _) =>
			{
				var v =((Choice)box.SelectedItem!).Value;
				if(v.Length == 0) _s.Bindings.Remove(key); else _s.Bindings[key] = v;
				Tint(row, v.Length > 0);
				row.Invalidate();
				Commit();
			};
			_layoutsCard.Controls.Add(row);
			first = false;
		}
		_layoutsCard.ResumeLayout(true);
		FillQuick();

		/// <summary>
		/// Colours the tile of a Windows layout.
		/// </summary>
		/// <param name="row">Row of the layout.</param>
		/// <param name="bound">Whether the layout has a language.</param>
		static void Tint(ItemRow row, bool bound){
			row.TileBack =(bound) ? Ui.AccentSoft : Ui.Side;
			row.TileFore =(bound) ? Ui.Accent : Ui.Muted;
		}
	}


	/// <summary>
	/// Fills the list of languages for the quick switch key again.
	/// </summary>
	void FillQuick(){
		_quickCard.SuspendLayout();
		foreach(Control c in _quickCard.Controls.Cast<Control>().ToList()){ _quickCard.Controls.Remove(c); c.Dispose(); }
		var chosen = _s.QuickList(_core.Layouts.Keys);
		foreach(var layout in _core.Layouts.Values.OrderBy(l => l.Name)){
			var file = layout.FileName;
			var toggle = new ToggleSwitch { Checked = chosen.Contains(file, StringComparer.OrdinalIgnoreCase), AccessibleName = layout.Name };
			toggle.CheckedChanged +=(_, _) =>
			{
				var list = _s.QuickList(_core.Layouts.Keys);
				list.RemoveAll(f => f.Equals(file, StringComparison.OrdinalIgnoreCase));
				if(toggle.Checked) list.Add(file);
				_s.QuickLanguages = list;
				Commit();
			};
			_quickCard.Controls.Add(new ItemRow(layout.Name, L.F("{0} switches to it", _s.SwitchHotkey), toggle)
			{
				TileText = layout.Code,
				TileBack = Ui.AccentSoft,
				TileFore = Ui.Accent,
				LineAbove = _quickCard.Controls.Count > 0,
			});
		}
		_quickCard.ResumeLayout(true);
	}

	/// <summary>
	/// Takes over the languages that were chosen outside the window, with the switch key or in the welcome tour.
	/// </summary>
	public void TakeLanguages(){
		var current = _core.Settings.Clone();
		_s.QuickLanguages = current.QuickLanguages;
		if(_s.Bindings.Count == current.Bindings.Count && _s.Bindings.All(b => current.Bindings.TryGetValue(b.Key, out var file) && file == b.Value)) return;
		_s.Bindings = current.Bindings;
		if(_pages[0].Visible) FillBindings();
	}

	/// <summary>
	/// Creates the page where languages and their rules are edited and tried out.
	/// </summary>
	/// <returns>The page.</returns>
	Stack BuildRulesPage(){
		var page = new Stack { Gap = Ui.S(14) };
		page.Controls.Add(Header(L.T("Languages and rules"), L.T("What to type in Latin letters to get each letter. Changes are saved automatically.")));

		var bar = new Row();
		_langBox.AccessibleName = L.T("Language");
		_langBox.SelectedIndexChanged +=(_, _) =>
		{
			if(_loading) return;
			FlushSave();
			LoadRules((_langBox.SelectedItem is Choice c && _core.Layouts.TryGetValue(c.Value, out var l)) ? l : null);
		};
		_langName.AccessibleName = L.T("Language name");
		_langCode.AccessibleName = L.T("Short code");
		_langName.TextChanged +=(_, _) => Changed();
		_langCode.TextChanged +=(_, _) => Changed();
		var add = new UiButton(L.T("New language"), ButtonKind.Primary, Ui.IconPlus);
		add.Click +=(_, _) => NewLanguage();
		var del = new UiButton(L.T("Delete"), ButtonKind.Ghost);
		del.Click +=(_, _) => DeleteLanguage();
		bar.Controls.Add(_langBox);
		bar.Controls.Add(_langName);
		bar.Controls.Add(_langCode);
		bar.Controls.Add(new Panel { Tag = "fill", BackColor = Color.Transparent, Height = 1 });
		bar.Controls.Add(add);
		bar.Controls.Add(del);
		bar.Resize +=(_, _) =>
		{
			int box = Ui.S(170), name = Ui.S(150);
			int missing = Math.Max(0, box + name + _langCode.Width + add.Width + del.Width + bar.Gap * 5 - bar.Width);
			_langBox.Width = box - missing / 2;
			_langName.Width = name - missing + missing / 2;
		};
		page.Controls.Add(bar);

		var columns = new Panel { Tag = "fill", BackColor = Color.Transparent };
		var rulesCard = new Card { AutoHeight = false, Padding = new Padding(Ui.S(14), Ui.S(10), Ui.S(14), Ui.S(10)), Gap = Ui.S(6) };
		rulesCard.Controls.Add(new TextBlock(L.T("ALL RULES  ·  Del deletes a row"), Ui.F(8.5f, true), Ui.Muted));
		StyleGrid(_rulesGrid);
		_rulesGrid.Tag = "fill";
		rulesCard.Controls.Add(_rulesGrid);

		var signsCard = new Card { Width = Ui.S(260), AutoHeight = false, Padding = new Padding(Ui.S(14), Ui.S(10), Ui.S(14), Ui.S(10)), Gap = Ui.S(8) };
		signsCard.Controls.Add(new TextBlock(L.T("SIGNS FOR THE KEYBOARD"), Ui.F(8.5f, true), Ui.Muted));
		_keyboard.AccessibleName = L.T("Keyboard");
		_keyboard.SelectedChanged +=(_, _) => UpdateTest();
		signsCard.Controls.Add(_keyboard);
		_signs.Tag = "fill";
		signsCard.Controls.Add(_signs);

		columns.Controls.Add(rulesCard);
		columns.Controls.Add(signsCard);
		columns.Layout +=(_, _) =>
		{
			int gap = Ui.S(14);
			signsCard.SetBounds(columns.Width - signsCard.Width, 0, signsCard.Width, columns.Height);
			rulesCard.SetBounds(0, 0, columns.Width - signsCard.Width - gap, columns.Height);
		};
		page.Controls.Add(columns);

		var testCard = new Card { Padding = new Padding(Ui.S(14), Ui.S(10), Ui.S(14), Ui.S(12)), Gap = Ui.S(6) };
		testCard.Controls.Add(new TextBlock(L.T("Try it"), Ui.F(10f, true), Ui.Text));
		var testRow = new Panel { Height = Ui.S(36), BackColor = Color.Transparent };
		_testIn.Font = Ui.Mono(10.5f);
		_testIn.AccessibleName = L.T("Latin text");
		_testIn.TextChanged +=(_, _) => UpdateTest();
		_testOut.Font = Ui.F(10.5f, true);
		_testOut.ForeColor = Ui.AccentDark;
		_testOut.BackColor = Ui.AccentSoft;
		_testOut.AutoEllipsis = true;
		_testOut.TextAlign = ContentAlignment.MiddleLeft;
		_testOut.Padding = new Padding(Ui.S(8), 0, 0, 0);
		var arrow = new Label { Text = "→", AutoSize = false, Width = Ui.S(28), TextAlign = ContentAlignment.MiddleCenter, ForeColor = Ui.Muted, Font = Ui.F(12f), BackColor = Color.Transparent };
		testRow.Controls.AddRange(new Control[] { _testIn, arrow, _testOut });
		testRow.Layout +=(_, _) =>
		{
			int half =(testRow.Width - arrow.Width) / 2;
			_testIn.SetBounds(0,(testRow.Height - _testIn.Height) / 2, half, _testIn.Height);
			arrow.SetBounds(half, 0, arrow.Width, testRow.Height);
			_testOut.SetBounds(half + arrow.Width, 0, testRow.Width - half - arrow.Width, testRow.Height);
		};
		testCard.Controls.Add(testRow);
		page.Controls.Add(testCard);

		_keyboard.Selected = DefaultKeyboard();
		_testIn.Text = Sample(_keyboard.Selected);
		_keyboard.SelectedChanged +=(_, _) => { if(Lang.Keyboards.Select(Sample).Contains(_testIn.Text)) _testIn.Text = Sample(_keyboard.Selected); };
		FillLanguages(_core.LastActiveLayout?.FileName);
		return page;
	}

	/// <summary>
	/// Returns a sample text that uses the signs of a keyboard.
	/// </summary>
	/// <param name="kb">Keyboard kind.</param>
	/// <returns>The Latin sample text.</returns>
	static string Sample(string kb) => kb switch
	{
		"AZERTY" => "Privet! mat², obùyavlenie, moi²",
		"QWERTZ" => "Privet! mat#, obäyavlenie, moi#",
		_ => "Privet! mat', ob`yavlenie, moi'",
	};

	/// <summary>
	/// Sets up the look, the columns and the events of the table with rules.
	/// </summary>
	/// <param name="g">Table to set up.</param>
	void StyleGrid(DataGridView g){
		g.BorderStyle = BorderStyle.None;
		g.BackgroundColor = Ui.Surface;
		g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
		g.GridColor = Ui.Line;
		g.EnableHeadersVisualStyles = false;
		g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
		g.ColumnHeadersDefaultCellStyle.BackColor = Ui.Surface;
		g.ColumnHeadersDefaultCellStyle.ForeColor = Ui.Muted;
		g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Ui.Surface;
		g.ColumnHeadersDefaultCellStyle.Font = Ui.F(9f);
		g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
		g.ColumnHeadersHeight = Ui.S(32);
		g.RowTemplate.Height = Ui.S(32);
		g.DefaultCellStyle.SelectionBackColor = Ui.AccentSoft;
		g.DefaultCellStyle.SelectionForeColor = Ui.Text;
		g.DefaultCellStyle.Padding = new Padding(Ui.S(6), 0, 0, 0);
		g.RowHeadersVisible = false;
		g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
		g.EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2;
		g.AutoGenerateColumns = false;
		g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
		g.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = L.T("Latin"), DataPropertyName = nameof(Rule.Source), FillWeight = 26, DefaultCellStyle = { Font = Ui.Mono(10f) } });
		g.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = L.T("Letter"), DataPropertyName = nameof(Rule.Result), FillWeight = 18, DefaultCellStyle = { Font = Ui.F(10.5f, true) } });
		g.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = L.T("After Esc"), DataPropertyName = nameof(Rule.EscapeResult), FillWeight = 22, DefaultCellStyle = { Font = Ui.Mono(10f) } });
		g.Columns.Add(new DataGridViewComboBoxColumn
		{
			HeaderText = L.T("Keyboard"),
			DataPropertyName = nameof(Rule.Keyboard),
			DisplayMember = "Text",
			ValueMember = "Value",
			DataSource = KeyboardChoices(),
			FlatStyle = FlatStyle.Flat,
			FillWeight = 26,
			DisplayStyle = DataGridViewComboBoxDisplayStyle.Nothing,
		});
		g.CellEndEdit +=(_, _) => Changed();
		g.UserDeletedRow +=(_, _) => Changed();
		g.DataError +=(_, e) => e.ThrowException = false;
	}

	/// <summary>
	/// Fills the list of languages again and opens one of them.
	/// </summary>
	/// <param name="select">File name of the language to open, or null for the first one.</param>
	void FillLanguages(string? select){
		_loading = true;
		_langBox.Items.Clear();
		var list = _core.Layouts.Values.OrderBy(l => l.Name).Select(l => new Choice(l.Name, l.FileName)).ToList();
		_langBox.Items.AddRange(list.ToArray());
		int idx = list.FindIndex(c => c.Value.Equals(select, StringComparison.OrdinalIgnoreCase));
		if(list.Count > 0) _langBox.SelectedIndex = Math.Max(0, idx);
		_loading = false;
		LoadRules((_langBox.SelectedItem is Choice c && _core.Layouts.TryGetValue(c.Value, out var l)) ? l : null);
	}

	/// <summary>
	/// Opens a language for editing. The table works on copies of the rules.
	/// </summary>
	/// <param name="l">Language to open, or null for none.</param>
	void LoadRules(Lang? l){
		_loading = true;
		_editing = l;
		_rules = new BindingList<Rule>(l?.Rules.Select(r => new Rule { Source = r.Source, Result = r.Result, EscapeResult = r.EscapeResult, Keyboard = r.Keyboard }).ToList() ?? new());
		_rulesGrid.DataSource = _rules;
		_langName.Text = l?.Name ?? "";
		_langCode.Text = l?.Code ?? "";
		_loading = false;
		UpdateTest();
	}

	/// <summary>
	/// Updates the test after an edit and saves the language a moment later.
	/// </summary>
	void Changed(){
		if(_loading) return;
		UpdateTest();
		_saveTimer.Stop();
		_saveTimer.Start();
	}

	/// <summary>
	/// Saves the language at once when a save is still waiting.
	/// </summary>
	void FlushSave(){
		if(!_saveTimer.Enabled) return;
		_saveTimer.Stop();
		SaveLanguage();
	}

	/// <summary>
	/// Builds a language from what the page currently contains, without incomplete rules.
	/// </summary>
	/// <returns>The language as edited.</returns>
	Lang DraftLayout(){
		var d = new Lang { Name = _langName.Text.Trim(), Code = _langCode.Text.Trim().ToUpperInvariant(), FilePath = _editing?.FilePath ?? "", ExactCase = _editing?.ExactCase ?? false };
		d.Rules.AddRange(_rules.Where(r => !string.IsNullOrWhiteSpace(r.Source) && !string.IsNullOrWhiteSpace(r.Result)).Select(r => new Rule { Source = r.Source.Trim(), Result = r.Result.Trim(), EscapeResult =(string.IsNullOrWhiteSpace(r.EscapeResult)) ? null : r.EscapeResult.Trim(), Keyboard = r.Keyboard ?? "" }));
		if(_editing != null) d.Combos.AddRange(_editing.Combos);
		d.Rebuild();
		return d;
	}

	/// <summary>
	/// Converts the test text with the edited rules and shows the signs for the chosen keyboard.
	/// </summary>
	void UpdateTest(){
		try
		{
			var d = DraftLayout();
			var kb = _keyboard.Selected;
			_testOut.Text = d.ForKeyboard(kb).Translate(_testIn.Text);
			var section = d.SectionFor(kb);
			_signs.SetRules(d.Rules.Where(r => r.Keyboard.Length > 0 && r.Keyboard == section).ToList(),
				(section.Length > 0 && section != kb) ? L.F("No signs of its own for {0}: the {1} signs are used.", kb, section) : "");
		}
		catch { _testOut.Text = ""; }
	}

	/// <summary>
	/// Writes the edited language to its file and puts it into effect. A language without a name is not saved, and a failure is reported to the user.
	/// </summary>
	void SaveLanguage(){
		if(_editing == null) return;
		_rulesGrid.EndEdit();
		var d = DraftLayout();
		if(d.Name.Length == 0) return;
		try
		{
			bool renamed = d.Name != _editing.Name;
			d.Save(_editing.FilePath);
			_core.ReloadLayouts();
			_editing =(_core.Layouts.TryGetValue(d.FileName, out var fresh)) ? fresh : _editing;
			if(renamed){
				_loading = true;
				int i = _langBox.SelectedIndex;
				if(i >= 0) _langBox.Items[i] = new Choice(d.Name, d.FileName);
				_loading = false;
			}
		}
		catch(Exception ex){ Log.Error("save language", ex); MessageBox.Show(this, L.F("Could not save the language: {0}", ex.Message), "Typelit"); }
	}

	/// <summary>
	/// Asks for a name and creates a language with the rules of the current one.
	/// </summary>
	void NewLanguage(){
		FlushSave();
		var name = Prompt.Ask(this, L.T("Name of the new language (the rules are copied from the current one):"),(_editing != null) ? L.F("{0} (mine)", _editing.Name) : L.T("My language"));
		if(string.IsNullOrWhiteSpace(name)) return;
		var file = string.Concat(name.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == ' ')).Trim().Replace(' ', '-').ToLowerInvariant();
		if(file.Length == 0) file = "language";
		var path = Path.Combine(AppSettings.LayoutsDir, file + ".lzu");
		for(int i = 2; File.Exists(path); i++) path = Path.Combine(AppSettings.LayoutsDir, $"{file}-{i}.lzu");
		_rulesGrid.EndEdit();
		var d = DraftLayout();
		d.Name = name.Trim();
		Directory.CreateDirectory(AppSettings.LayoutsDir);
		d.Save(path);
		_core.ReloadLayouts();
		FillLanguages(Path.GetFileName(path));
	}

	/// <summary>
	/// Moves the file of the current language to the Recycle Bin after a confirmation and removes the language from the Windows layouts.
	/// </summary>
	void DeleteLanguage(){
		if(_editing == null) return;
		_saveTimer.Stop();
		if(MessageBox.Show(this, L.F("Delete the language “{0}”? The file {1} goes to the Recycle Bin.", _editing.Name, _editing.FileName), "Typelit", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
		try
		{
			Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(_editing.FilePath,
				Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
		}
		catch(Exception ex){ MessageBox.Show(this, ex.Message, "Typelit"); return; }
		foreach(var k in _s.Bindings.Where(b => b.Value.Equals(_editing.FileName, StringComparison.OrdinalIgnoreCase)).Select(b => b.Key).ToList())
			_s.Bindings.Remove(k);
		_core.ReloadLayouts();
		Commit();
		FillLanguages(null);
	}

	/// <summary>
	/// A keyboard that a rule can be limited to.
	/// </summary>
	/// <param name="Text">Text to show.</param>
	/// <param name="Value">Keyboard kind, or an empty string for all keyboards.</param>
	record KeyboardChoice(string Text, string Value);

	/// <summary>
	/// Lists the keyboards that a rule can be limited to.
	/// </summary>
	/// <returns>All keyboards together and then each kind.</returns>
	static List<KeyboardChoice> KeyboardChoices() =>
		new[] { new KeyboardChoice(L.T("all"), "") }.Concat(Lang.Keyboards.Select(k => new KeyboardChoice(k, k))).ToList();

	/// <summary>
	/// Finds the keyboard to show first: that of the last active window, or of a Windows layout that has a language.
	/// </summary>
	/// <returns>The keyboard kind, or QWERTY when it is unknown.</returns>
	string DefaultKeyboard(){
		var kind = KeyboardKinds.Of(_core.LastWindowHkl);
		if(kind.Length > 0) return kind;
		var langs = Native.UserLayouts();
		var bound = langs.FirstOrDefault(l => _s.Bindings.ContainsKey(Native.HklKey(l.Handle))) ?? langs.FirstOrDefault();
		kind =(bound != null) ? KeyboardKinds.Of(bound.Handle) : "";
		return(kind.Length > 0) ? kind : "QWERTY";
	}

	/// <summary>
	/// Creates the page with the programs in which Typelit stays silent.
	/// </summary>
	/// <returns>The page.</returns>
	Stack BuildExclusionsPage(){
		var page = new Stack();
		page.Controls.Add(Header(L.T("Exclusions"),
			L.T("Transliteration is off in the apps you add here, such as games, terminals and password managers. The tray icon turns orange there.")));
		page.Controls.Add(_exclCard);
		FillExclusions();

		var buttons = new Row();
		var pick = new UiButton(L.T("Pick from open windows"), ButtonKind.Primary);
		pick.Click +=(_, _) => PickRunning(pick);
		var file = new UiButton(L.T("Choose an .exe file…"), ButtonKind.Secondary);
		file.Click +=(_, _) =>
		{
			using var dlg = new OpenFileDialog { Filter = L.T("Programs (*.exe)|*.exe"), Title = L.T("Excluded app") };
			if(dlg.ShowDialog(this) == DialogResult.OK) AddExclusion(Path.GetFileNameWithoutExtension(dlg.FileName));
		};
		buttons.Controls.Add(pick);
		buttons.Controls.Add(file);
		page.Controls.Add(buttons);
		return page;
	}

	/// <summary>
	/// Fills the list of excluded programs again.
	/// </summary>
	void FillExclusions(){
		_exclCard.SuspendLayout();
		foreach(Control c in _exclCard.Controls.Cast<Control>().ToList()){ _exclCard.Controls.Remove(c); c.Dispose(); }
		if(_s.Exclusions.Count == 0)
			_exclCard.Controls.Add(new ItemRow(L.T("No exclusions"), L.T("Typelit works in every app.")));
		bool first = true;
		foreach(var name in _s.Exclusions.OrderBy(n => n, StringComparer.OrdinalIgnoreCase)){
			var remove = new UiButton("", ButtonKind.Ghost, Ui.IconClose) { Width = Ui.S(36) };
			remove.AccessibleName = L.F("Remove {0}", name);
			var row = new ItemRow(name, name + ".exe", remove)
			{
				TileText = name[..1].ToUpperInvariant(),
				TileBack = Ui.OrangeSoft,
				TileFore = Ui.Orange,
				MonoSubtitle = true,
				LineAbove = !first,
			};
			remove.Click +=(_, _) =>
			{
				_s.Exclusions.RemoveAll(e => e.Equals(name, StringComparison.OrdinalIgnoreCase));
				Commit();
				FillExclusions();
			};
			_exclCard.Controls.Add(row);
			first = false;
		}
		_exclCard.ResumeLayout(true);
	}

	/// <summary>
	/// Adds a program to the exclusions unless it is already there, and saves the settings.
	/// </summary>
	/// <param name="name">Name of the program, with or without .exe.</param>
	void AddExclusion(string name){
		name = name.Trim();
		if(name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
		if(name.Length == 0 || _s.Exclusions.Contains(name, StringComparer.OrdinalIgnoreCase)) return;
		_s.Exclusions.Add(name);
		Commit();
		FillExclusions();
	}

	/// <summary>
	/// Shows a menu with the open programs to choose an exclusion from.
	/// </summary>
	/// <param name="anchor">Control under which the menu opens.</param>
	void PickRunning(Control anchor){
		var menu = new ContextMenuStrip { Font = Ui.F(9.5f), ShowImageMargin = false };
		foreach(var(name, title) in OpenWindows()){
			var item = menu.Items.Add($"{name} — {((title.Length > 50) ? title[..50] + "…" : title)}");
			item.Enabled = !_s.Exclusions.Contains(name, StringComparer.OrdinalIgnoreCase);
			item.Click +=(_, _) => AddExclusion(name);
		}
		if(menu.Items.Count == 0) menu.Items.Add(L.T("No open windows")).Enabled = false;
		menu.Closed +=(_, _) => BeginInvoke(menu.Dispose);
		menu.Show(anchor, new Point(0, anchor.Height + Ui.S(4)));
	}

	/// <summary>
	/// Lists the programs that have a window with a title, without Typelit itself.
	/// </summary>
	/// <returns>Program names with the title of their window, sorted by name.</returns>
	static List<(string Name, string Title)> OpenWindows(){
		var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		var own = Environment.ProcessId;
		Process[] all;
		try { all = Process.GetProcesses(); }
		catch(Exception ex){ Log.Error("list windows", ex); return new(); }
		foreach(var p in all){
			using(p){
				try
				{
					if(p.Id == own || p.MainWindowHandle == IntPtr.Zero || p.MainWindowTitle.Length == 0) continue;
					result.TryAdd(p.ProcessName, p.MainWindowTitle);
				}
				catch { }
			}
		}
		return result.OrderBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase).Select(kv =>(kv.Key, kv.Value)).ToList();
	}

	/// <summary>
	/// Creates the page where spelling dictionaries are downloaded and turned on.
	/// </summary>
	/// <returns>The page.</returns>
	Stack BuildDictionariesPage(){
		var page = new Stack();
		page.Controls.Add(Header(L.T("Dictionaries"), L.T("Typelit checks every word you finish and shows the right spelling next to the cursor. Your text does not change, and nothing you type leaves this computer.")));
		foreach(var info in Dictionaries.Known) page.Controls.Add(BuildDictionary(info));
		var keys = new Card();
		var box = new HotkeyBox { Value = Hotkey.Parse(_s.AddWordHotkey), AccessibleName = L.T("Add a word to the dictionary") };
		box.ValueChanged +=() => { _s.AddWordHotkey = box.Value.ToString(); Commit(); };
		keys.Controls.Add(new ItemRow(L.T("Add a word to the dictionary"), L.T("Press these keys while the hint is showing if the word is correct."), box));
		page.Controls.Add(keys);
		return page;
	}

	/// <summary>
	/// Creates the card of a dictionary with its switch, its buttons and the user's own words.
	/// </summary>
	/// <param name="info">Dictionary to show.</param>
	/// <returns>The card.</returns>
	Card BuildDictionary(DictionaryInfo info){
		var card = new Card();
		var toggle = new ToggleSwitch { AccessibleName = info.Name };
		var row = new ItemRow(info.Name, "", toggle) { TileText = info.Code, TileBack = Ui.AccentSoft, TileFore = Ui.Accent };
		var download = new UiButton(L.T("Download"), ButtonKind.Primary);
		var update = new UiButton(L.T("Update"), ButtonKind.Secondary);
		var delete = new UiButton(L.T("Delete"), ButtonKind.Ghost);
		var source = new UiButton(L.T("Source"), ButtonKind.Link);
		var buttons = new Row();
		buttons.Controls.AddRange(new Control[] { download, update, delete, source });
		var own = new TextBox { Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical, Height = Ui.S(84), AccessibleName = L.T("My words, one per line") };
		var body = new Stack { AutoHeight = true, Gap = Ui.S(8), Padding = new Padding(Ui.S(16), 0, Ui.S(16), Ui.S(16)) };
		body.Controls.Add(Hint(L.F("Author: {0} · Licence: {1}", info.Author, info.License)));
		body.Controls.Add(buttons);
		body.Controls.Add(Hint(L.T("My words, one per line")));
		body.Controls.Add(own);
		card.Controls.Add(row);
		card.Controls.Add(body);
		bool showing = false;

		/// <summary>
		/// Brings the row and the buttons up to date with the file on this computer.
		/// </summary>
		void ShowState(){
			var version = Dictionaries.InstalledVersion(info.Id);
			showing = true;
			toggle.Enabled = version != null;
			toggle.Checked = version != null && _s.SpellCheck.Contains(info.Id);
			showing = false;
			download.Visible = version == null;
			update.Visible = delete.Visible = version != null;
			ShowStatus((version == null) ? L.F("Not downloaded · {0} MB",(info.Size / 1048576.0).ToString("0.0")) : L.F("Version {0}", version));
		}

		/// <summary>
		/// Shows a text under the name of the dictionary.
		/// </summary>
		/// <param name="text">Text to show.</param>
		void ShowStatus(string text){
			row.Subtitle = text;
			row.PerformLayout();
			row.Invalidate();
		}

		/// <summary>
		/// Turns the dictionary on or off in the settings.
		/// </summary>
		/// <param name="on">Whether words are checked with it.</param>
		void Use(bool on){
			_s.SpellCheck.Remove(info.Id);
			if(on) _s.SpellCheck.Add(info.Id);
			Commit();
		}

		/// <summary>
		/// Downloads the published version. A dictionary that was not there before is turned on.
		/// </summary>
		async void Fetch(){
			bool first = Dictionaries.InstalledVersion(info.Id) == null;
			buttons.Enabled = false;
			ShowStatus(L.T("Downloading…"));
			try
			{
				bool changed = await Dictionaries.UpdateAsync(info.Id);
				if(IsDisposed) return;
				if(first) Use(true);
				else if(!changed) MessageBox.Show(this, L.F("You have the latest version ({0}).", Dictionaries.InstalledVersion(info.Id)!), "Typelit");
			}
			catch(Exception ex){
				Log.Error("dictionary " + info.Id, ex);
				if(IsDisposed) return;
				MessageBox.Show(this, L.F("Could not download the dictionary: {0}", ex.Message), "Typelit");
			}
			buttons.Enabled = true;
			ShowState();
		}

		/// <summary>
		/// Shows the stored own words, unless the user is changing them.
		/// </summary>
		void ShowWords(){
			if(own.Modified) return;
			own.Text =(_core.Settings.OwnWords.TryGetValue(info.Id, out var words)) ? string.Join("\r\n", words) : "";
		}

		/// <summary>
		/// Stores the own words when the user has changed them.
		/// </summary>
		void SaveWords(){
			if(!own.Modified) return;
			_core.Settings.OwnWords[info.Id] = own.Lines.Select(w => w.Trim()).Where(w => w.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
			own.Modified = false;
			Commit();
		}

		toggle.CheckedChanged +=(_, _) => { if(!showing) Use(toggle.Checked); };
		download.Click +=(_, _) => Fetch();
		update.Click +=(_, _) => Fetch();
		delete.Click +=(_, _) =>
		{
			try { Dictionaries.Delete(info.Id); Use(false); }
			catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){ Log.Error("dictionary " + info.Id, ex); MessageBox.Show(this, ex.Message, "Typelit"); }
			ShowState();
		};
		source.Click +=(_, _) => OpenUri(info.Source);
		own.VisibleChanged +=(_, _) => ShowWords();
		own.Enter +=(_, _) => ShowWords();
		own.Leave +=(_, _) => SaveWords();
		FormClosing +=(_, _) => SaveWords();
		ShowState();
		return card;
	}

	/// <summary>
	/// Creates the page with the status, the interface language, the key combinations and the other options.
	/// </summary>
	/// <returns>The page.</returns>
	Stack BuildGeneralPage(){
		var page = new Stack();
		page.Controls.Add(Header(L.T("General"), ""));
		page.Controls.Add(_statusCard);

		var langCard = new Card();
		var langBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = Ui.S(180), AccessibleName = L.T("Interface language") };
		langBox.Items.AddRange(L.Languages.Select(l =>(object)new Choice((l.Code == "en" || l.English.Length == 0) ? l.Name : $"{l.Name} ({l.English})", l.Code)).ToArray());
		langBox.SelectedIndex = Math.Max(0, L.Languages.ToList().FindIndex(l => l.Code == L.Language));
		langBox.SelectedIndexChanged +=(_, _) =>
		{
			var code =((Choice)langBox.SelectedItem!).Value;
			if(code == L.Language) return;
			_s.UiLanguage = code;
			Commit();
			BeginInvoke(() => L.Set(code));
		};
		langCard.Controls.Add(new ItemRow(L.T("Interface language"), L.T("Language of Typelit's windows and menus"), langBox)
		{
			TileText = L.Language.ToUpperInvariant(),
			TileBack = Ui.AccentSoft,
			TileFore = Ui.Accent,
		});
		page.Controls.Add(langCard);

		var keys = new Card();

		/// <summary>
		/// Adds a row with a key combination to the page.
		/// </summary>
		/// <param name="title">Name of the option.</param>
		/// <param name="sub">Explanation under the name.</param>
		/// <param name="value">Current combination in text form.</param>
		/// <param name="set">Stores a new combination.</param>
		void AddKey(string title, string sub, string value, Action<string> set){
			var box = new HotkeyBox { Value = Hotkey.Parse(value), AccessibleName = title };
			box.ValueChanged +=() => set(box.Value.ToString());
			keys.Controls.Add(new ItemRow(title, sub, box) { LineAbove = keys.Controls.Count > 0 });
		}
		AddKey(L.T("Turn transliteration on and off"), L.T("Click the field and press the keys. Right Alt (AltGr) does not count."), _s.ToggleHotkey,
			v => { _s.ToggleHotkey = v; Commit(); });
		AddKey(L.T("Convert selected text"), L.T("Latin ⇄ the chosen alphabet in any app. Backspace removes the shortcut."), _s.ConvertHotkey,
			v => { _s.ConvertHotkey = v; Commit(); });
		AddKey(L.T("Switch language"), L.T("Next language for the current layout. Pick the languages on the Layouts page."), _s.SwitchHotkey,
			v => { _s.SwitchHotkey = v; Commit(); });
		page.Controls.Add(keys);

		var card = new Card();

		/// <summary>
		/// Adds a row with a switch to the page.
		/// </summary>
		/// <param name="t">Switch to use.</param>
		/// <param name="title">Name of the option.</param>
		/// <param name="sub">Explanation under the name.</param>
		/// <param name="value">Current state.</param>
		/// <param name="set">Stores a new state.</param>
		void Add(ToggleSwitch t, string title, string sub, bool value, Action<bool> set){
			t.Checked = value;
			t.AccessibleName = title;
			t.CheckedChanged +=(_, _) => set(t.Checked);
			card.Controls.Add(new ItemRow(title, sub, t) { LineAbove = card.Controls.Count > 0 });
		}
		if(AdminStart.Installed){
			_autostart.Checked = true;
			_autostart.Enabled = false;
			_autostart.AccessibleName = L.T("Start with Windows");
			card.Controls.Add(new ItemRow(L.T("Start with Windows"), L.T("Starts with administrator rights. Change this in the installer."), _autostart));
		}
		else
		{
			Add(_autostart, L.T("Start with Windows"), L.T("Typelit starts when you sign in"), AppSettings.Autostart, SetAutostart);
		}
		Add(_escape, L.T("Escape undoes the last combination"), L.T("s h Esc → «сх», a sign then Esc → the sign itself"), _s.UseEscape,
			v => { _s.UseEscape = v; Commit(); });
		Add(_learn, L.T("Learn from Escape"), L.T("Undo a combination with Escape and Typelit stops joining those letters in that word"), _s.LearnFromEscape,
			v => { _s.LearnFromEscape = v; Commit(); });
		Add(_hint, L.T("Hint next to the cursor"), L.T("Shows which letters a combination can still become: s → sh ш"), _s.CursorHint,
			v => { _s.CursorHint = v; Commit(); });
		Add(_sound, L.T("Sound when switching"), L.T("A short click when transliteration turns on or off."), _s.SwitchSound,
			v => { _s.SwitchSound = v; Commit(); });
		if(Updates.Enabled)
			Add(_updates, L.T("Check for updates"), L.T("Once a day Typelit looks for a new version and tells you about it"), _s.CheckUpdates,
				v => { _s.CheckUpdates = v; Commit(); });
		page.Controls.Add(card);

		var buttons = new Row();
		var cheat = new UiButton(L.T("Show cheat sheet"), ButtonKind.Secondary, Ui.IconTable);
		cheat.Click +=(_, _) =>
		{
			var l = _core.LastActiveLayout ?? _editing;
			if(l != null) CheatSheetForm.ShowFor((l.Keyboard.Length > 0) ? l : l.ForKeyboard(DefaultKeyboard()), _core.Toggle.ToString());
		};
		buttons.Controls.Add(cheat);
		var tour = new UiButton(L.T("Welcome tour"), ButtonKind.Secondary);
		tour.Click +=(_, _) => WelcomeForm.ShowFor(_core,() => { ShowPage(0); Activate(); });
		buttons.Controls.Add(tour);
		var forget = new UiButton(L.F("Forget learned words ({0})", _s.Learned.Values.Sum(v => v.Count)), ButtonKind.Secondary);
		forget.Click +=(_, _) =>
		{
			_core.Settings.Learned.Clear();
			_s.Learned.Clear();
			Commit();
			forget.Text = L.F("Forget learned words ({0})", 0);
		};
		buttons.Controls.Add(forget);
		page.Controls.Add(buttons);

		var transfer = new Row();
		var export = new UiButton(L.T("Export settings…"), ButtonKind.Secondary);
		export.Click +=(_, _) => ExportSettings();
		var import = new UiButton(L.T("Import settings…"), ButtonKind.Secondary);
		import.Click +=(_, _) => ImportSettings();
		transfer.Controls.Add(export);
		transfer.Controls.Add(import);
		if(Updates.Enabled){
			var check = new UiButton(L.T("Check now"), ButtonKind.Secondary);
			check.Click += async(_, _) => await Updates.CheckAsync(this);
			transfer.Controls.Add(check);
		}
		page.Controls.Add(transfer);
		page.Controls.Add(Hint((Caret.IsElevated) ? L.T("Typelit runs with administrator rights, so it also works in apps run as administrator.")
#if STORE
			: L.T("In apps run as administrator, Windows does not let Typelit read the keys.")));
#else
			: L.T("In apps run as administrator, Windows does not let Typelit read the keys. To fix this, run the installer again and tick «Also work in apps run as administrator».")));
#endif
		page.Controls.Add(BuildAbout());
		return page;
	}

	/// <summary>
	/// Turns starting with Windows on or off. The Store build shows the state Windows kept and opens its startup settings when Windows refuses to turn it on.
	/// </summary>
	/// <param name="enabled">Whether Typelit should start at sign-in.</param>
	void SetAutostart(bool enabled){
		try { AppSettings.Autostart = enabled; }
		catch(Exception ex){ Log.Error("autostart", ex); }
#if STORE
		var actual = AppSettings.Autostart;
		if(actual == enabled) return;
		_autostart.Checked = actual;
		if(enabled) OpenUri("ms-settings:startupapps");
#endif
	}

	/// <summary>
	/// Asks for a file and saves the settings and languages to it.
	/// </summary>
	void ExportSettings(){
		using var dlg = new SaveFileDialog
		{
			Filter = L.T("Typelit settings (*.typelit)|*.typelit"),
			FileName = $"Typelit-{DateTime.Now:yyyy-MM-dd}.typelit",
		};
		if(dlg.ShowDialog(this) != DialogResult.OK) return;
		try
		{
			SettingsTransfer.Export(dlg.FileName, _s);
			MessageBox.Show(this, L.F("Saved: {0}", dlg.FileName), "Typelit");
		}
		catch(Exception ex){ Log.Error("export", ex); MessageBox.Show(this, L.F("Could not save: {0}", ex.Message), "Typelit"); }
	}

	/// <summary>
	/// Asks for an exported file and a confirmation, replaces the settings with those in the file and closes the window.
	/// </summary>
	void ImportSettings(){
		using var dlg = new OpenFileDialog { Filter = L.T("Typelit settings (*.typelit)|*.typelit") };
		if(dlg.ShowDialog(this) != DialogResult.OK) return;
		SettingsTransfer.Package package;
		try { package = SettingsTransfer.Read(dlg.FileName); }
		catch(Exception ex){ Log.Error("import", ex); MessageBox.Show(this, L.F("This file cannot be read: {0}", ex.Message), "Typelit"); return; }
		var ask = L.F("Replace your settings with the ones from {0}? Language files in it: {1}. Only language files that get overwritten are kept as .bak copies; your current settings are not backed up.", Path.GetFileName(dlg.FileName), package.Languages.Count);
		if(MessageBox.Show(this, ask, "Typelit", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
		try
		{
			SettingsTransfer.Apply(package);
			_core.ReloadLayouts();
			_core.ApplySettings(package.Settings.Clone());
			MessageBox.Show(this, L.T("Settings imported."), "Typelit");
			var language = package.Settings.UiLanguage;
			Close();
			L.Set(language);
		}
		catch(Exception ex){ Log.Error("import", ex); MessageBox.Show(this, L.F("Could not save: {0}", ex.Message), "Typelit"); }
	}

	/// <summary>
	/// Creates the card with the version, the copyright and the links.
	/// </summary>
	/// <returns>The card.</returns>
	Control BuildAbout(){
		var card = new Card { Padding = new Padding(Ui.S(16), Ui.S(14), Ui.S(16), Ui.S(14)), Gap = Ui.S(6) };
		card.Controls.Add(new TextBlock(L.F("About · Typelit {0}", Ui.Version), Ui.F(10.5f, true), Ui.Text));
		card.Controls.Add(new TextBlock(L.T("Typelit turns Latin letters into another alphabet as you type, in any Windows app: privet → привет. It works on any layout and picks the keys for ь and ъ to suit your keyboard."), Ui.F(9.5f), Ui.Muted));
		card.Controls.Add(new TextBlock(L.T("© 2026 IbraGims. All rights reserved.\nFree software. Not for sale.").Replace('\n', ' '), Ui.F(9.5f), Ui.Text));
		card.Controls.Add(new TextBlock(L.F("Ingush translation and corrections: {0}", "Sapraliev Mikail"), Ui.F(9.5f), Ui.Text));
		var links = new Row { LineHeight = Ui.S(30) };
		var license = new UiButton(L.T("License agreement"), ButtonKind.Link);
		license.Click +=(_, _) =>
		{
			var file = Path.Combine(AppContext.BaseDirectory, "LICENSE.txt");
			if(File.Exists(file)) OpenUri(file);
			else MessageBox.Show(this, L.F("License file not found: {0}", file), "Typelit");
		};
		var data = new UiButton(L.T("Settings folder"), ButtonKind.Link);
		data.Click +=(_, _) => OpenUri(AppSettings.DataDir);
		links.Gap = Ui.S(20);
		links.Controls.Add(license);
		links.Controls.Add(data);
		card.Controls.Add(links);
		return card;
	}

	/// <summary>
	/// Opens an address, a file or a folder with the program that Windows uses for it. Failures are only logged.
	/// </summary>
	/// <param name="uri">Address or path to open.</param>
	static void OpenUri(string uri){
		try { Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true }); }
		catch(Exception ex){ Log.Error("open " + uri, ex); }
	}
}

/// <summary>
/// List of the rules that belong to one keyboard.
/// </summary>
sealed class SignsList : Control
{
	List<Rule> _rules = new();
	string _note = "";

	/// <summary>
	/// Creates an empty list.
	/// </summary>
	public SignsList(){
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
		BackColor = Color.Transparent;
		AccessibleRole = AccessibleRole.List;
	}

	/// <summary>
	/// Shows other rules.
	/// </summary>
	/// <param name="rules">Rules to show.</param>
	/// <param name="note">Remark above the rules, or an empty string for none.</param>
	public void SetRules(List<Rule> rules, string note){
		_rules = rules; _note = note;
		AccessibleName = string.Join(", ", rules.Select(r => $"{r.Source} — {r.Result}"));
		Invalidate();
	}

	/// <summary>
	/// Draws the remark and as many rules as fit.
	/// </summary>
	/// <param name="e">The paint data.</param>
	protected override void OnPaint(PaintEventArgs e){
		var g = e.Graphics;
		int y = 0, rowH = Ui.S(38);
		if(_note.Length > 0){
			int h = Ui.TextHeight(_note, Ui.F(8.5f), Width);
			Ui.DrawText(g, _note, Ui.F(8.5f), new Rectangle(0, y, Width, h), Ui.Muted, wrap: true);
			y += h + Ui.S(6);
		}
		if(_rules.Count == 0)
			Ui.DrawText(g, L.T("This language has no signs for specific keyboards."), Ui.F(8.5f), new Rectangle(0, y, Width, Ui.S(40)), Ui.Muted, wrap: true);
		using var line = new Pen(Ui.Line);
		foreach(var r in _rules){
			if(y + rowH > Height) break;
			var key = new Rectangle(0, y + Ui.S(6), Math.Max(Ui.S(48), Ui.TextWidth(r.Source, Ui.Mono(10f)) + Ui.S(16)), rowH - Ui.S(12));
			Ui.FillRound(g, key, Ui.S(6), Ui.Surface, Ui.Field);
			using(var under = new Pen(Ui.Field, Ui.S(2))) g.DrawLine(under, key.Left + Ui.S(3), key.Bottom - 1, key.Right - Ui.S(4), key.Bottom - 1);
			TextRenderer.DrawText(g, r.Source, Ui.Mono(10f), key, Ui.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
			int x = key.Right + Ui.S(10);
			Ui.DrawText(g, "→", Ui.F(10f), new Rectangle(x, y, Ui.S(18), rowH), Ui.Muted);
			Ui.DrawText(g, r.Result, Ui.F(12.5f, true), new Rectangle(x + Ui.S(24), y, Ui.S(40), rowH), Ui.Text);
			if(!string.IsNullOrEmpty(r.EscapeResult))
				Ui.DrawText(g, "Esc → " + r.EscapeResult, Ui.F(8.5f), new Rectangle(x + Ui.S(64), y, Width - x - Ui.S(64), rowH), Ui.Muted);
			y += rowH;
			g.DrawLine(line, 0, y - 1, Width, y - 1);
		}
	}
}

/// <summary>
/// Small window that asks for a text.
/// </summary>
static class Prompt
{
	/// <summary>
	/// Asks the user for a text.
	/// </summary>
	/// <param name="owner">Window that the question belongs to.</param>
	/// <param name="question">Text of the question.</param>
	/// <param name="value">Text to start with.</param>
	/// <returns>The entered text, or null when the user cancelled.</returns>
	public static string? Ask(IWin32Window owner, string question, string value){
		using var f = new Form
		{
			Text = "Typelit",
			FormBorderStyle = FormBorderStyle.FixedDialog,
			MaximizeBox = false,
			MinimizeBox = false,
			ShowInTaskbar = false,
			StartPosition = FormStartPosition.CenterParent,
			ClientSize = new Size(Ui.S(420), Ui.S(150)),
			Font = Ui.F(9.5f),
			AutoScaleMode = AutoScaleMode.None,
			BackColor = Ui.Window,
		};
		var label = new Label { Text = question, Left = Ui.S(16), Top = Ui.S(14), Width = Ui.S(388), Height = Ui.S(40), ForeColor = Ui.Text };
		var box = new TextBox { Text = value, Left = Ui.S(16), Top = Ui.S(58), Width = Ui.S(388) };
		var ok = new UiButton(L.T("Create"), ButtonKind.Primary);
		var cancel = new UiButton(L.T("Cancel"), ButtonKind.Secondary);
		cancel.Location = new Point(Ui.S(404) - cancel.Width, Ui.S(100));
		ok.Location = new Point(cancel.Left - Ui.S(8) - ok.Width, Ui.S(100));
		ok.Click +=(_, _) => f.DialogResult = DialogResult.OK;
		cancel.Click +=(_, _) => f.DialogResult = DialogResult.Cancel;
		f.Controls.AddRange(new Control[] { label, box, ok, cancel });
		f.HandleCreated +=(_, _) => Ui.Style(f);
		f.Shown +=(_, _) => Ui.Theme(f);
		f.AcceptButton = ok;
		f.CancelButton = cancel;
		return(f.ShowDialog(owner) == DialogResult.OK) ? box.Text : null;
	}
}