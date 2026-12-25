namespace Typelit;

/// <summary>
/// Entry point of Typelit and of the commands that the installer calls.
/// </summary>
static class Program
{
	/// <summary>
	/// Handles the installer commands, or starts Typelit when it is not running yet.
	/// </summary>
	/// <param name="args">Command line arguments.</param>
	/// <returns>Zero on success, one on failure.</returns>
	[STAThread]
	static int Main(string[] args){
		if(args.Length == 2 && args[0] == "--autostart"){
			AppSettings.Autostart = args[1] == "on";
			return 0;
		}
		if(args.Length >= 2 && args[0] == "--admin-task"){
			try
			{
				if(args[1] == "on" && args.Length >= 3) AdminTask.Install(args[2]);
				else AdminTask.Remove();
			}
			catch(Exception ex){ Log.Error("admin task", ex); return 1; }
			return 0;
		}
		if(args.Length >= 1 && args[0] == "--setup"){
			try
			{
				if(args.Contains("perapp")) Native.PerAppInputEnabled = true;
				if(args.FirstOrDefault(a => a.StartsWith("lang=")) is { } lang && !AppSettings.Exists)
					new AppSettings { UiLanguage = L.Normalize(lang[5..]) }.Save();
			}
			catch(Exception ex){ Log.Error("setup", ex); return 1; }
			return 0;
		}
		
#if STORE
		if(!AppSettings.Exists) new AppSettings { UiLanguage = L.Normalize(StoreApp.SystemLanguage) }.Save();
#endif
		if(LoadSettings() is not { } stored) return 1;
		L.Set(stored.UiLanguage);
		
		Mutex mutex;
		bool first;
		try { mutex = new Mutex(true,(Environment.GetEnvironmentVariable("TYPELIT_TEST") == "1") ? @"Local\Typelit.Test" : @"Local\Typelit.SingleInstance", out first); }
		catch(UnauthorizedAccessException){
			MessageBox.Show(L.T("Typelit is already running: its icon is in the tray, next to the clock."), "Typelit", MessageBoxButtons.OK, MessageBoxIcon.Information);
			return 0;
		}
		using var ownMutex = mutex;
		if(!first){
			MessageBox.Show(L.T("Typelit is already running: its icon is in the tray, next to the clock."), "Typelit", MessageBoxButtons.OK, MessageBoxIcon.Information);
			return 0;
		}
		
		ApplicationConfiguration.Initialize();
		Application.ThreadException +=(_, e) => Log.Error("ui", e.Exception);
		AppDomain.CurrentDomain.UnhandledException +=(_, e) => Log.Error("unhandled",(Exception)e.ExceptionObject);
		Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
		
		if(LoadSettings() is not { } settings) return 1;
		bool firstRun = !settings.FirstRunDone;
		BundledLanguages.Prepare(Path.Combine(AppContext.BaseDirectory, "Layouts"));
		BundledLanguages.ReplaceShared(settings);
		if(firstRun) DefaultBindings(settings);
		RemoveHiddenBindings(settings);
		settings.FirstRunDone = true;
		settings.Save();
		
		using var core = new Core(settings);
		
		if(args.Length is 2 or 3 && args[0] == "--preview"){
			var preview = new TrayApp(core);
			int tab = Array.IndexOf(new[] { "settings", "rules", "exclusions", "general", "dictionaries", "shortcuts" }, args[1]);
			if(tab >= 0) preview.ShowSettings(tab);
			else if(args[1].StartsWith("welcome")) WelcomeForm.ShowFor(core,() => preview.ShowSettings(0),(args[1].Length > 7) ? args[1][7] - '1' : 0);
			else if(args[1] == "general-end"){ preview.ShowSettings(3); preview.SettingsWindow?.ScrollToEnd(); }
			else if(args[1] == "cheat" &&((args.Length > 2 && core.Layouts.TryGetValue(args[2], out var pick)) ? pick : core.Layouts.Values.FirstOrDefault()) is { } l) CheatSheetForm.ShowFor(l.ForKeyboard("AZERTY"), core.Toggle.ToString());
			Application.Run(preview);
			return 0;
		}
		
		try { core.Start(); }
		catch(Exception ex){
			Log.Error("start", ex);
			MessageBox.Show(ex.Message, "Typelit", MessageBoxButtons.OK, MessageBoxIcon.Error);
			return 1;
		}
		
		var app = new TrayApp(core);
		if(firstRun){
			WelcomeForm.ShowFor(core,() => app.ShowSettings(0));
		}
		else if(settings.Bindings.Count == 0){
			app.ShowSettings(0);
			app.ShowBalloon(L.T("Choose which Windows layout turns on transliteration."));
		}
		Application.Run(app);
		return 0;
	}
	
	/// <summary>
	/// Reads the settings and tells the user when the file stays unreadable, so that it is never replaced with default settings.
	/// </summary>
	/// <returns>The settings, or null when Typelit must not start.</returns>
	static AppSettings? LoadSettings(){
		try { return AppSettings.Load(); }
		catch(Exception ex){
			Log.Error("settings load", ex);
			MessageBox.Show(L.F("This file cannot be read: {0}", ex.Message), "Typelit", MessageBoxButtons.OK, MessageBoxIcon.Error);
			return null;
		}
	}
	
	/// <summary>
	/// Removes the language choices for Windows layouts that are no longer in the user's language list.
	/// </summary>
	/// <param name="s">Settings to change.</param>
	static void RemoveHiddenBindings(AppSettings s){
		var tags = Native.UserLanguageTags();
		if(tags == null) return;
		foreach(var key in s.Bindings.Keys.Where(k => ulong.TryParse(k, System.Globalization.NumberStyles.HexNumber, null, out var hkl) && !Native.IsUserLayout((IntPtr)(long)hkl, tags)).ToList()){
			Log.Write($"removed binding of hidden Windows layout {key} ({s.Bindings[key]})");
			s.Bindings.Remove(key);
		}
	}
	
	/// <summary>
	/// Chooses Russian for the US English layout on the first start, provided that there is another layout for normal typing.
	/// </summary>
	/// <param name="s">Settings to change.</param>
	static void DefaultBindings(AppSettings s){
		var layouts = Native.UserLayouts();
		foreach(var lang in layouts){
			var hkl =(ulong)lang.Handle.ToInt64();
			if(((hkl >> 16) & 0xFFFF) == 0x0409 && layouts.Count > 1){
				s.Bindings[Native.HklKey(lang.Handle)] = "russian.lzu";
				return;
			}
		}
	}
}