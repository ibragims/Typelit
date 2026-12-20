using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Typelit;

sealed class TrayApp : ApplicationContext
{
    readonly Core _core;
    readonly NotifyIcon _tray;
    readonly System.Windows.Forms.Timer _timer;
    readonly Dictionary<string, Icon> _icons = new();
    readonly Control _ui = new();
    string _shownKey = "";
    SettingsForm? _settingsForm;
    TrayFlyout? _flyout;
    DateTime _flyoutClosed;
    bool _converting;
    readonly HintWindow _hint = new();
    readonly System.Windows.Forms.Timer _hintTimer = new() { Interval = 4000 };
    bool _hintQueued;
    bool? _wasOn;
    IntPtr _lastFg;

    public TrayApp(Core core)
    {
        _core = core;
        _ui.CreateControl();

        _tray = new NotifyIcon { Visible = true, Text = "Typelit" };
        _tray.MouseUp += (_, e) => { if (e.Button is MouseButtons.Left or MouseButtons.Right) ToggleFlyout(); };

        _core.StateChanged += UpdateIcon;
        _core.ConvertSelectionRequested += RequestConvert;
        _core.PendingChanged += QueueHint;
        _core.LanguageSwitched += (key, layout) => _ui.BeginInvoke(() => OnLanguageSwitched(key, layout));
        _hintTimer.Tick += (_, _) => HideHint();
        L.Changed += OnLanguageChanged;
        Microsoft.Win32.SystemEvents.UserPreferenceChanged += OnPreferenceChanged;

        _timer = new System.Windows.Forms.Timer { Interval = 200 };
        _timer.Tick += (_, _) => UpdateIcon();
        _timer.Start();
        UpdateIcon();

        _tray.BalloonTipClicked += (_, _) => { if (_updateUrl != null) Updates.Open(_updateUrl); };
        _tray.BalloonTipClosed += (_, _) => _updateUrl = null;
        if (Updates.Enabled) _ui.BeginInvoke(async () => { await Task.Delay(30000); await AutoCheckUpdates(); });
    }

    string? _updateUrl;

    async Task AutoCheckUpdates()
    {
        var s = _core.Settings;
        if (!s.CheckUpdates || DateTime.Now - s.LastUpdateCheck < TimeSpan.FromDays(1)) return;
        try
        {
            var r = await Updates.LatestAsync();
            s.LastUpdateCheck = DateTime.Now;
            s.Save();
            if (r == null || !Updates.IsNewer(r.Version) || r.Version == s.SkippedVersion) return;
            _updateUrl = r.Url;
            ShowBalloon(L.F("Typelit {0} is available. Click here to open the download page.", r.Version));
        }
        catch (Exception ex) { Log.Error("update check", ex); }
    }

    public void ShowBalloon(string text, ToolTipIcon icon = ToolTipIcon.Info) =>
        _tray.ShowBalloonTip(5000, "Typelit", text, icon);

    void ToggleFlyout()
    {
        if (_flyout is { IsDisposed: false }) { _flyout.Close(); return; }
        if ((DateTime.Now - _flyoutClosed).TotalMilliseconds < 300) return;
        _flyout = new TrayFlyout(_core, this);
        _flyout.FormClosed += (_, _) => { _flyoutClosed = DateTime.Now; _flyout = null; };
        _flyout.ShowAtTray();
    }

    public void Exit() => ExitThread();

    void OnPreferenceChanged(object? sender, Microsoft.Win32.UserPreferenceChangedEventArgs e)
    {
        if (e.Category != Microsoft.Win32.UserPreferenceCategory.General) return;
        _ui.BeginInvoke(() =>
        {
            if (!Ui.RefreshTheme()) return;
            _flyout?.Close();
            if (_settingsForm is not { IsDisposed: false } old) return;
            ReopenSettings(old, old.CurrentPage);
        });
    }

    void OnLanguageChanged()
    {
        _shownKey = "";
        UpdateIcon();
        _flyout?.Close();
        CheatSheetForm.CloseOpen();
        if (_settingsForm is not { IsDisposed: false } old) return;
        ReopenSettings(old, 3);
    }

    void ReopenSettings(SettingsForm old, int page)
    {
        var bounds = old.Bounds;
        var maximized = old.WindowState == FormWindowState.Maximized;
        old.Close();
        ShowSettings(page);
        if (_settingsForm == null) return;
        _settingsForm.StartPosition = FormStartPosition.Manual;
        _settingsForm.Bounds = bounds;
        if (maximized) _settingsForm.WindowState = FormWindowState.Maximized;
    }

    public void ShowPanelForPreview()
    {
        ToggleFlyout();
        _flyout!.KeepOpen = true;
    }

    void UpdateIcon()
    {
        var st = Status.Of(_core);
        var fg = Native.GetForegroundWindow();
        bool on = st.Key.StartsWith("on:");
        if (_wasOn is { } was && was != on && fg == _lastFg && _core.Settings.SwitchSound) Sounds.Play(on);
        _wasOn = on;
        _lastFg = fg;
        if (st.Key == _shownKey) return;
        _shownKey = st.Key;
        _tray.Icon = GetIcon(st.Key.StartsWith("on:") ? "on" : st.Key, "К", st.Color);
        var tip = st.Tooltip;
        _tray.Text = tip.Length > 63 ? tip[..63] : tip;
    }
    Icon GetIcon(string key, string label, Color back)
    {
        if (_icons.TryGetValue(key, out var ic)) return ic;
        int size = SystemInformation.SmallIconSize.Width;
        ic = (label == "К" && Brand.NameOf(back) is { } name ? Brand.TrayIcon(name, size) : null) ?? MakeIcon(label, back, size);
        _icons[key] = ic;
        return ic;
    }

    public static Icon MakeIcon(string label, Color back, int size)
    {
        using var bmp = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.Transparent);
            using var path = RoundedRect(new RectangleF(0, 0, size - 1, size - 1), size / 5f);
            using var brush = new SolidBrush(back);
            g.FillPath(brush, path);
            float fontSize = label.Length > 1 ? size * 0.42f : size * 0.6f;
            using var font = new Font("Segoe UI", fontSize, FontStyle.Bold, GraphicsUnit.Pixel);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(label, font, Brushes.White, new RectangleF(0, 1, size, size), sf);
        }
        var h = bmp.GetHicon();
        try
        {
            using var borrowed = Icon.FromHandle(h);
            return (Icon)borrowed.Clone();
        }
        finally { Native.DestroyIcon(h); }
    }

    static GraphicsPath RoundedRect(RectangleF r, float rad)
    {
        var p = new GraphicsPath();
        float d = rad * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public SettingsForm? SettingsWindow => _settingsForm;

    public void ShowSettings(int tab = 3)
    {
        if (_settingsForm is { IsDisposed: false })
        {
            if (_settingsForm.WindowState == FormWindowState.Minimized) _settingsForm.WindowState = FormWindowState.Normal;
            _settingsForm.Activate();
            return;
        }
        _settingsForm = new SettingsForm(_core, tab);
        _settingsForm.Show();
        _settingsForm.Activate();
    }

    void QueueHint()
    {
        if (_hintQueued) return;
        _hintQueued = true;
        _ui.BeginInvoke(() =>
        {
            _hintQueued = false;
            UpdateHint();
        });
    }

    void UpdateHint()
    {
        if (!_core.Settings.CursorHint || _core.Pending.Length == 0) { HideHint(); return; }
        var more = _core.Continuations();
        if (more.Count == 0) { HideHint(); return; }
        var caret = Caret.Find();
        if (caret == null) { HideHint(); return; }
        var text = string.Join("   ", more.Select(m => $"{_core.Pending}{m.More} → {m.Result}"));
        _hint.ShowText(text, caret.Value);
        _hintTimer.Stop();
        _hintTimer.Interval = 4000;
        _hintTimer.Start();
    }

    void OnLanguageSwitched(string key, Layout layout)
    {
        try { _core.Settings.Save(); } catch (Exception ex) { Log.Error("save settings", ex); }
        if (_core.Settings.SwitchSound) Sounds.Play(true);
        if (_settingsForm is { IsDisposed: false } form) form.LanguageSwitched(key, layout.FileName);
        var caret = Caret.Find() ?? new Rectangle(Cursor.Position, new Size(1, Ui.S(18)));
        _hint.ShowText(layout.Name, caret);
        _hintTimer.Stop();
        _hintTimer.Interval = 1500;
        _hintTimer.Start();
        UpdateIcon();
    }

    void HideHint()
    {
        _hintTimer.Stop();
        if (_hint.Visible) _hint.Hide();
    }

    public void ShowCheatSheet()
    {
        var layout = _core.LastActiveLayout;
        if (layout == null)
        {
            ShowBalloon(L.T("The cheat sheet appears once you switch to a layout with a language."));
            return;
        }
        CheatSheetForm.ShowFor(layout, _core.Toggle.ToString());
    }

    void RequestConvert()
    {
        if (_converting) return;
        _converting = true;
        _ui.BeginInvoke(async () =>
        {
            try { await SelectionConverter.ConvertAsync(_core); }
            catch (Exception ex) { Log.Error("convert selection", ex); }
            finally { _converting = false; }
        });
    }

    protected override void ExitThreadCore()
    {
        L.Changed -= OnLanguageChanged;
        Microsoft.Win32.SystemEvents.UserPreferenceChanged -= OnPreferenceChanged;
        _timer.Stop();
        _timer.Dispose();
        _hintTimer.Dispose();
        _hint.Dispose();
        _flyout?.Close();
        _settingsForm?.Close();
        CheatSheetForm.CloseOpen();
        _core.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        foreach (var i in _icons.Values) i.Dispose();
        _icons.Clear();
        _ui.Dispose();
        base.ExitThreadCore();
    }
}

static class SelectionConverter
{
    public static async Task ConvertAsync(Core core)
    {
        for (int i = 0; i < 40 && AnyModifierDown(); i++) await Task.Delay(25);

        var layout = core.CurrentLayout(out bool excluded);
        if (layout == null || excluded) return;

        var saved = SaveClipboard();
        TryClipboard(() => { Clipboard.Clear(); return ""; });

        Native.SendCtrlKey((ushort)'C');
        string? text = null;
        for (int i = 0; i < 20; i++)
        {
            await Task.Delay(30);
            text = TryClipboard(() => Clipboard.ContainsText() ? Clipboard.GetText() : null);
            if (!string.IsNullOrEmpty(text)) break;
        }

        if (!string.IsNullOrEmpty(text))
        {
            int latin = text.Count(c => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z');
            int other = text.Count(c => char.IsLetter(c) && c > '\u024F');
            var converted = latin >= other ? layout.Translate(text) : layout.Reverse(text);
            TryClipboard(() => { Clipboard.SetText(converted); return ""; });
            Native.SendCtrlKey((ushort)'V');
            await Task.Delay(250);
        }

        TryClipboard(() =>
        {
            if (saved != null) Clipboard.SetDataObject(saved, true); else Clipboard.Clear();
            return "";
        });
    }

    static DataObject? SaveClipboard()
    {
        DataObject? copy = null;
        TryClipboard(() =>
        {
            var current = Clipboard.GetDataObject();
            if (current == null) return null;
            copy = new DataObject();
            foreach (var format in current.GetFormats(false))
            {
                try
                {
                    if (current.GetData(format, false) is { } data) copy.SetData(format, false, data);
                }
                catch { }
            }
            return "";
        });
        return copy is { } c && c.GetFormats().Length > 0 ? c : null;
    }

    static bool AnyModifierDown() =>
        new[] { 0x10, 0x11, 0x12, 0x5B, 0x5C }.Any(vk => (Native.GetAsyncKeyState(vk) & 0x8000) != 0);

    static string? TryClipboard(Func<string?> f)
    {
        for (int i = 0; i < 5; i++)
        {
            try { return f(); }
            catch (System.Runtime.InteropServices.ExternalException) { Thread.Sleep(30); }
            catch (Exception ex) { Log.Error("clipboard", ex); return null; }
        }
        return null;
    }
}
