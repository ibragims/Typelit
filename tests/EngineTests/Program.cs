using System.Text.RegularExpressions;
using System.Text;
using Typelit;

var layoutsDir =(args.Length > 0) ? args[0] : Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "Layouts");
var ru = Layout.Load(Path.Combine(layoutsDir, "russian.lzu"));
var ua = Layout.Load(Path.Combine(layoutsDir, "ukrainian.lzu"));
var bg = Layout.Load(Path.Combine(layoutsDir, "bulgarian.lzu"));
var sr = Layout.Load(Path.Combine(layoutsDir, "serbian.lzu"));
var kz = Layout.Load(Path.Combine(layoutsDir, "kazakh.lzu"));
var ge = Layout.Load(Path.Combine(layoutsDir, "georgian.lzu"));
var hy = Layout.Load(Path.Combine(layoutsDir, "armenian.lzu"));
int failed = 0, passed = 0;

/// <summary>
/// Types keys into a new engine and returns what a text box would contain.
/// </summary>
/// <param name="layout">Language to type in.</param>
/// <param name="keys">Keys to press, with Escape written as its control character.</param>
/// <param name="caps">Whether Caps Lock is on.</param>
/// <param name="learned">Words in which combinations are switched off, or null for none.</param>
/// <param name="learnedOut">Receives the words that the engine reports as learned, or null.</param>
/// <returns>The resulting text.</returns>
string Type(Layout layout, string keys, bool caps = false, ISet<string>? learned = null, List<string>? learnedOut = null){
	var engine = new TypingEngine();
	engine.SetLayout(layout);
	if(learned != null) engine.Learned = learned;
	if(learnedOut != null) engine.Learn += learnedOut.Add;
	var box = new StringBuilder();
	foreach(var k in keys){
		var a =(k == '\x1b') ? engine.OnEscape() : engine.OnChar(k, caps);
		if(!a.Swallow){ if(k != '\x1b') box.Append(k); continue; }
		box.Length -= a.Backspaces;
		box.Append(a.Text);
	}
	return box.ToString();
}

/// <summary>
/// Counts a passed test, or reports a failed one.
/// </summary>
/// <param name="name">Name of the test.</param>
/// <param name="actual">Value that the code produced.</param>
/// <param name="expected">Value that it should have produced.</param>
void Check(string name, string actual, string expected){
	if(actual == expected){ passed++; return; }
	failed++;
	Console.WriteLine($"FAIL {name}: expected \"{expected}\", got \"{actual}\"");
}

/// <summary>
/// Types keys as the program does and returns the words that would be checked.
/// </summary>
/// <param name="keys">Keys to press in Russian: Escape and Backspace are control characters, \r moves the caret and \a is a digit of the numeric keypad.</param>
/// <returns>The finished words, separated by commas.</returns>
string Finished(string keys){
	var engine = new TypingEngine();
	engine.SetLayout(ru);
	var tracker = new WordTracker();
	var words = new List<string>();
	foreach(var k in keys){
		if(k is '\b' or '\r' or '\a') engine.Reset();
		if(k == '\b'){ tracker.Backspace(); continue; }
		if(k == '\r'){ tracker.Clear(); continue; }
		if(k == '\a'){ tracker.SkipWord(); continue; }
		var a =(k == '\x1b') ? engine.OnEscape() : engine.OnChar(k, false);
		if(k == '\x1b' && !a.Swallow){ tracker.Clear(); continue; }
		if(tracker.Type(a.Backspaces,(a.Swallow) ? a.Text : k.ToString()) is { } word) words.Add(word);
	}
	return string.Join(",", words);
}

Check("слова: пробел и знаки", Finished("privet, kak dela? "), "привет,как,дела");
Check("слова: сочетания букв", Finished("shhuka zhuk "), "щука,жук");
Check("слова: Escape внутри слова", Finished("s" + "h" + "\x1b" + "ema "), "схема");
Check("слова: дефис", Finished("kto-to - "), "кто-то");
Check("слова: Backspace в слове", Finished("domm\b "), "дом");
Check("слова: Backspace возвращает к слову", Finished("dom \bik "), "дом,домик");
Check("слова: начало слова неизвестно", Finished("\bom dom "), "дом");
Check("слова: курсор переставлен", Finished("do\rkot "), "кот");
Check("слова: цифры цифрового блока", Finished("\aom dom "), "дом");
Check("слова: цифры, одна буква и сокращения", Finished("dom2 i SSSR "), "");
Check("слова: адрес почты", Finished("ivan@mail.ru "), "ру");
Check("слова: очень длинное", Finished(new string('a', 150) + " dom "), "дом");

Check("простое слово", Type(ru, "privet"), "привет");
Check("ж ш ч щ", Type(ru, "zhushchsx"), "жушчщ");
Check("заглавные", Type(ru, "Privet, Mir!"), "Привет, Мир!");
Check("Sh в начале", Type(ru, "Shkola"), "Школа");
Check("SH капсом", Type(ru, "SHKOLA", caps: true), "ШКОЛА");
Check("я ю ё э", Type(ru, "yajuyoje"), "яюёэ");
Check("ые не превращается в э", Type(ru, "vodyannye novye"), "водянные новые");
Check("белорусский ые", Type(Layout.Load(Path.Combine(layoutsDir, "belarusian.lzu")), "novye"), "новые");
Check("казахский ые", Type(kz, "zhanye"), "жаные");
Check("мягкий знак", Type(ru, "mat'"), "мать");
Check("твёрдый знак", Type(ru, "ob`yavlenie"), "объявление");
Check("й через i'", Type(ru, "moi'"), "мой");
Check("Escape отменяет sh", Type(ru, "s" + "h" + "\x1b"), "сх");
Check("Escape после ' даёт '", Type(ru, "'\x1b"), "'");
Check("Escape после буквы даёт латиницу", Type(ru, "a\x1b"), "a");
Check("Esc без сочетания пропускается", Type(ru, "\x1b"), "");
Check("цифры и пробел не трогаются", Type(ru, "dom 12"), "дом 12");
Check("щ через shh", Type(ru, "shhi"), "щи");
Check("Caps + ' = Ь", Type(ru, "'", caps: true), "Ь");
Check("украинский", Type(ua, "Ukrayina"), "Україна");
Check("украинский ї є", Type(ua, "yijeg"), "їєґ");

Check("болгарский", Type(bg, "Zdravej, Bylgariya"), "Здравей, България");
Check("болгарский щ", Type(bg, "shtastie"), "щастие");
Check("болгарский ьо", Type(bg, "shofyor"), "шофьор");
Check("болгарский йо", Type(bg, "Jordan rajon"), "Йордан район");
Check("болгарский AZERTY ь", Type(bg.ForKeyboard("AZERTY"), "²"), "ь");
Check("сербский", Type(sr, "Zdravo, Beograde"), "Здраво, Београде");
Check("сербский љ њ ђ", Type(sr, "ljubav njiva Djordje"), "љубав њива Ђорђе");
Check("сербский ћ ч џ", Type(sr, "cjevapi chas dzep"), "ћевапи час џеп");
Check("сербский латиница", Type(sr, "šećer"), "шећер");
Check("казахский", Type(kz, "Qazaqstan"), "Қазақстан");
Check("казахский ә і", Type(kz, "saelem, kitap"), "сәлем, кітап");
Check("грузинский", Type(ge, "gamarjoba"), "გამარჯობა");
Check("грузинский Shift: T = თ, t = ტ", Type(ge, "Tbilisi tyuila"), "თბილისი ტყუილა");
Check("грузинский საქართველო", Type(ge, "saqarTvelo"), "საქართველო");
Check("грузинский ჩ წ ყ ჭ შ ძ ღ ჟ", Type(ge, "CwyWSZRJ"), "ჩწყჭშძღჟ");
Check("грузинский: Shift без пары = та же буква", Type(ge, "Madloba"), "მადლობა");
Check("грузинский: Caps Lock не меняет букв", Type(ge, "GAMARJOBA", caps: true), "გამარჯობა");
Check("грузинский: Shift при Caps Lock", Type(ge, "tBILISI", caps: true), "თბილისი");
Check("грузинский: Escape при Caps Lock", Type(ge, "G\x1b", caps: true), "G");
Check("грузинский обратно", ge.Reverse("თბილისი"), "Tbilisi");
var geCopy = Path.Combine(Path.GetTempPath(), "typelit-ge-test.lzu");
ge.Save(geCopy);
Check("грузинский: #Case exact сохраняется",(Layout.Load(geCopy).ExactCase) ? "да" : "нет", "да");
File.Delete(geCopy);
Check("армянский", Type(hy, "barev"), "բարև");
Check("армянский заглавные", Type(hy, "Hayyastan, Erevan"), "Հայաստան, Երևան");
Check("армянский ճ ծ ռ", Type(hy, "tchanaparh tsarr"), "ճանապարհ ծառ");
Check("армянский թ ու յ", Type(hy, "shnorhakaluthyyun"), "շնորհակալություն");
Check("армянский և: заглавные", Type(hy, "Ev EV"), "Եվ ԵՎ");
Check("армянский Caps Lock", Type(hy, "EREVAN TUN", caps: true), "ԵՐԵՎԱՆ ՏՈՒՆ");
Check("армянский: Shift на ու", Type(hy, "Urbat"), "Ուրբատ");
Check("армянский Ch", Type(hy, "Chkah"), "Չկահ");
var ce = Layout.Load(Path.Combine(layoutsDir, "chechen.lzu"));
Check("чеченский Нохчийн", Type(ce, "Noxchijn"), "Нохчийн");
Check("ингушский ГӀалгӀай", Type(ce, "Gqalgqaj"), "ГӀалгӀай");
Check("чеченский кӀ хӀ тӀ чӀ кх", Type(ce, "kqant hqusam tqa chqara kxo"), "кӀант хӀусам тӀа чӀара кхо");
Check("чеченский кх через k h", Type(ce, "kho"), "кхо");
Check("чеченский заглавная КӀ", Type(ce, "Kqant"), "КӀант");
foreach(var(file, name, code) in new[] { ("ingush.lzu", "ГӀалгӀай", "INH"), ("chechen.lzu", "Нохчийн", "CE") }){
	var separate = Layout.Load(Path.Combine(layoutsDir, file));
	Check(file + ": название и код", separate.Name + " " + separate.Code, name + " " + code);
	Check(file + ": набор", Type(separate, "Noxchijn Gqalgqaj k1ant"), "Нохчийн ГӀалгӀай кӀант");
	Check(file + ": одинаковые правила", string.Join(" ", separate.Rules.Select(r => r.Keyboard + r.Source + "=" + r.Result + "|" + r.EscapeResult)), string.Join(" ", ce.Rules.Select(r => r.Keyboard + r.Source + "=" + r.Result + "|" + r.EscapeResult)));
}
Check("палочка на 1", Type(ce, "k1ant g1alg1aj"), "кӀант гӀалгӀай");
Check("палочка на & (AZERTY)", Type(ce.ForKeyboard("AZERTY"), "k&ant"), "кӀант");
Check("палочка при Caps Lock: одна и та же", Type(ce, "K1ANT KQANT", caps: true), "КӀАНТ КӀАНТ");
Check("палочка на & при Caps Lock", Type(ce.ForKeyboard("AZERTY"), "K&ANT", caps: true), "КӀАНТ");
Check("цифра 1 через Escape", Type(ce, "1\x1b"), "1");
Check("сочетания для шпаргалки", ce.ForKeyboard("AZERTY").Combos.Count + " " + string.Join(" ", ce.Combos.Select(c => c.Typed + "=" + c.Letter)), "8 kq=кӀ gq=гӀ hq=хӀ tq=тӀ pq=пӀ cq=цӀ chq=чӀ kh=кх");
var quick = new AppSettings();
quick.Bindings["0000080C"] = "ingush.lzu";
var avail = new List<string> { "russian.lzu", "ingush.lzu", "greek.lzu" };
Check("быстрая смена: по умолчанию", string.Join(",", quick.QuickList(avail)), "ingush.lzu,russian.lzu");
quick.QuickLanguages = new() { "greek.lzu", "missing.lzu" };
Check("быстрая смена: свой список", string.Join(",", quick.QuickList(avail)), "greek.lzu");
quick.SwitchHotkey = "Ctrl+Alt+J";
var quickCopy = quick.Clone();
Check("быстрая смена: копия настроек", quickCopy.SwitchHotkey + " " + string.Join(",", quickCopy.QuickLanguages!) + " " + ReferenceEquals(quickCopy.QuickLanguages, quick.QuickLanguages), "Ctrl+Alt+J greek.lzu,missing.lzu False");
Check("быстрая смена: сочетание по умолчанию", new AppSettings().SwitchHotkey, "Ctrl+Alt+L");
var el = Layout.Load(Path.Combine(layoutsDir, "greek.lzu"));
Check("греческий", Type(el, "kalhme'ra"), "καλημέρα");
Check("греческий заглавные и ς", Type(el, "Ellhnikoc logoc"), "Ελληνικος λογος");
Check("греческий θ ξ ψ χ", Type(el, "qeksapsichi"), "θεξαψιχι");
Check("греческий τη", Type(el, "thn Qelw qelw"), "την Θελω θελω");
Check("греческий ευχαριστώ", Type(el, "eyxaristw'"), "ευχαριστώ");
var learnedWords = new List<string>();
Check("Escape разделяет dj", Type(sr, "odj\u001bek", learnedOut: learnedWords), "одјек");
Check("Escape запоминает слово", string.Join(",", learnedWords), "odj");
var learnedSet = new HashSet<string>(learnedWords, StringComparer.OrdinalIgnoreCase);
Check("выученное слово больше не сливается", Type(sr, "odjek", learned: learnedSet), "одјек");
Check("в других словах dj работает", Type(sr, "Djordje", learned: learnedSet), "Ђорђе");
Check("Escape после одной буквы ничего не учит", Type(ru, "s\x1b", learnedOut: learnedWords) + learnedWords.Count, "s1");
var hintEngine = new TypingEngine();
hintEngine.SetLayout(ru);
hintEngine.OnChar('s', false);
Check("подсказка после s", string.Join(" ", hintEngine.Continuations().Select(c => "s" + c.More + "=" + c.Result)), "sh=ш sx=щ shh=щ");
Check("сочетание клавиш читается", Hotkey.Parse("Ctrl+Alt+K").ToString(), "Ctrl+Alt+K");
Check("сочетание с Shift", Hotkey.Parse("ctrl+alt+shift+k").ToString(), "Ctrl+Alt+Shift+K");
Check("одна буква без Ctrl/Alt не годится",(Hotkey.Parse("K").IsSet) ? "да" : "нет", "нет");
Check("F-клавиша годится одна", Hotkey.Parse("F9").ToString(), "F9");
Check("Scroll Lock годится", Hotkey.Parse("Scroll Lock").ToString(), "Scroll Lock");
Check("сочетание совпадает",(Hotkey.Parse("Ctrl+Alt+K").Matches(0x4B, true, true, false, false)) ? "да" : "нет", "да");
Check("лишний Shift не совпадает",(Hotkey.Parse("Ctrl+Alt+K").Matches(0x4B, true, true, true, false)) ? "да" : "нет", "нет");
Check("сочетание с \\: обычная клавиша",(Hotkey.Parse(new Hotkey(true, true, false, false, Keys.OemPipe).ToString()).Matches(0xDC, true, true, false, false)) ? "да" : "нет", "да");
Check("сочетание с \\: клавиша европейской клавиатуры",(Hotkey.Parse(new Hotkey(true, true, false, false, Keys.OemBackslash).ToString()).Matches(0xE2, true, true, false, false)) ? "да" : "нет", "да");
Check("сочетание с \\: другая клавиша",(Hotkey.Parse("Ctrl+Alt+\\").Matches(0xDD, true, true, false, false)) ? "да" : "нет", "нет");
Check("казахский ғ ң ө ұ ү", Type(kz, "aghash zhangbyr oezen wl uej"), "ағаш жаңбыр өзен ұл үй");
Check("казахский и", Type(kz, "iiyt"), "иыт");
Check("казахский AZERTY ь", Type(kz.ForKeyboard("AZERTY"), "mat²"), "мать");

Check("Translate", ru.Translate("Zhizn' khoroshaya"), "Жизнь кхорошая");
Check("Reverse", ru.Reverse("Щука и мёд"), "Sxuka i myod");

var ruAz = ru.ForKeyboard("AZERTY");
var ruQw = ru.ForKeyboard("QWERTY");
var ruQz = ru.ForKeyboard("QWERTZ");
Check("AZERTY: ² = ь", Type(ruAz, "mat²"), "мать");
Check("AZERTY: ù = ъ", Type(ruAz, "obùyavlenie"), "объявление");
Check("AZERTY: Ù (Caps) = Ъ", Type(ruAz, "Ù"), "Ъ");
Check("AZERTY: ² с Caps = Ь", Type(ruAz, "²", caps: true), "Ь");
Check("AZERTY: ³ = Ь", Type(ruAz, "³"), "Ь");
Check("AZERTY: ' остаётся '", Type(ruAz, "l'"), "л'");
Check("AZERTY: % остаётся %", Type(ruAz, "50%"), "50%");
Check("AZERTY: i² = й", Type(ruAz, "moi²"), "мой");
Check("AZERTY: ù Esc = ù", Type(ruAz, "ù\x1b"), "ù");
Check("AZERTY: ² Esc = ²", Type(ruAz, "²\x1b"), "²");
Check("QWERTY: ' = ь", Type(ruQw, "mat'"), "мать");
Check("QWERTY: ù не правило", Type(ruQw, "ù"), "ù");
Check("QWERTZ: # = ь", Type(ruQz, "mat#"), "мать");
Check("другая клавиатура = QWERTY", Type(ru.ForKeyboard(""), "mat'"), "мать");
Check("буквы общие для всех", Type(ruAz, "zhuk") + Type(ruQz, "zhuk"), "жукжук");
Check("Reverse на AZERTY", ruAz.Reverse("мать объ"), "mat² obù");
Check("шпаргалка AZERTY без '",(ruAz.EffectiveRules.Any(r => r.Source == "'")) ? "есть" : "нет", "нет");

var tmp = Path.Combine(Path.GetTempPath(), "typelit-test.lzu");
var copy = Layout.Load(Path.Combine(layoutsDir, "russian.lzu"));
copy.Save(tmp);
var reloaded = Layout.Load(tmp);
Check("сохранение: число правил", reloaded.Rules.Count.ToString(), copy.Rules.Count.ToString());
Check("сохранение: разделы", string.Join(",", reloaded.Rules.Select(r => r.Keyboard).Distinct()), ",AZERTY,QWERTY,QWERTZ");
File.WriteAllText(tmp, "a = б в\nc = г д | e f\nh = ж // note\ni = |");
var spaced = Layout.Load(tmp);
spaced.Save(tmp);
spaced = Layout.Load(tmp);
Check("пробел в результате правила", Type(spaced, "a"), "б в");
Check("пробел в тексте после Escape", Type(spaced, "c\x1b"), "e f");
Check("пояснение после правила", Type(spaced, "hi"), "ж|");
File.Delete(tmp);

var dataDir = Path.Combine(Path.GetTempPath(), "typelit-test-" + Guid.NewGuid().ToString("N"));
Environment.SetEnvironmentVariable("TYPELIT_DATA", dataDir);
var settingsFile = Path.Combine(dataDir, "settings.json");
Check("настроек нет: значения по умолчанию", AppSettings.Load().ToggleHotkey, "Ctrl+Alt+K");
new AppSettings { Bindings = new() { ["4090409"] = "greek.lzu" }, Exclusions = new() { "keepass" }, UiLanguage = "ru" }.Save();
var stored = AppSettings.Load();
Check("настройки: сохранение и чтение", $"{stored.Bindings["4090409"]} {stored.Exclusions[0]} {stored.UiLanguage}", "greek.lzu keepass ru");
Check("настройки: временный файл не остаётся", string.Join(",", Directory.GetFiles(dataDir).Select(Path.GetFileName)), "settings.json");

/// <summary>
/// Reads the settings while the file is in use by another program.
/// </summary>
/// <param name="milliseconds">Time after which the file is released.</param>
/// <returns>Number of languages chosen in the settings, or the kind of error.</returns>
string LoadWhileLocked(int milliseconds){
	var opened = new FileStream(settingsFile, FileMode.Open, FileAccess.Read, FileShare.None);
	var release = Task.Run(async() => { await Task.Delay(milliseconds); opened.Dispose(); });
	try { return AppSettings.Load().Bindings.Count.ToString(); }
	catch(IOException){ return "IOException"; }
	finally { release.Wait(); }
}
Check("настройки ненадолго заняты: читаются", LoadWhileLocked(400), "1");
Check("настройки заняты надолго: ошибка, а не пустые настройки", LoadWhileLocked(4000), "IOException");
Check("настройки заняты: файл цел", AppSettings.Load().Bindings.Count.ToString(), "1");

File.WriteAllText(settingsFile, "{\"Bindings\":{\"a\":");
Check("настройки повреждены: значения по умолчанию", AppSettings.Load().Bindings.Count.ToString(), "0");
Check("настройки повреждены: копия .bad", File.ReadAllText(settingsFile + ".bad"), "{\"Bindings\":{\"a\":");
File.WriteAllText(settingsFile, "{\"Bindings\":null,\"ToggleHotkey\":null,\"ConvertHotkey\":null,\"SwitchHotkey\":null,\"Learned\":null,\"SkippedVersion\":\"3.0.1\",\"Exclusions\":null,\"UiLanguage\":null}");
stored = AppSettings.Load().Clone();
Check("настройки с null: значения по умолчанию", $"{stored.Bindings.Count} {stored.ToggleHotkey} {stored.Learned.Count} {stored.Exclusions.Count} {stored.UiLanguage}", "0 Ctrl+Alt+K 0 0 en");

var exported = Path.Combine(dataDir, "test.typelit");

/// <summary>
/// Reads an exported file with the given contents.
/// </summary>
/// <param name="json">Contents of the file.</param>
/// <returns>The kind of error, or a summary of the settings that were read.</returns>
string Import(string json){
	File.WriteAllText(exported, json);
	try
	{
		var s = SettingsTransfer.Read(exported).Settings.Clone();
		return $"{string.Join(",", s.Bindings.Keys)}; {string.Join(",", s.Exclusions)}; {string.Join(",", s.QuickLanguages ?? new())}; {string.Join(",", s.Learned.Select(kv => kv.Key + ":" + string.Join("+", kv.Value)))}";
	}
	catch(Exception ex){ return ex.GetType().Name; }
}
Check("импорт с null внутри", Import("{\"Format\":1,\"Settings\":{\"Bindings\":{\"a\":null,\"b\":\"greek.lzu\"},\"Exclusions\":[null,\"\",\"keepass\"],\"QuickLanguages\":[null,\"greek.lzu\"],\"Learned\":{\"a.lzu\":null,\"b.lzu\":[\"sh\",null],\"B.lzu\":[\"SH\",\"zh\"]}},\"Languages\":null}"), "b; keepass; greek.lzu; a.lzu:,b.lzu:sh+zh");
Check("импорт без настроек", Import("{\"Format\":1,\"Settings\":null}"), "InvalidDataException");
Check("импорт с пустым языком", Import("{\"Format\":1,\"Settings\":{},\"Languages\":{\"a.lzu\":null}}"), "InvalidDataException");
Check("импорт с чужим путём", Import("{\"Format\":1,\"Settings\":{},\"Languages\":{\"..\\\\a.lzu\":\"\"}}"), "InvalidDataException");
SettingsTransfer.Export(exported, new AppSettings { Exclusions = new() { "keepass" } });
SettingsTransfer.Apply(SettingsTransfer.Read(exported));
Check("экспорт и импорт", AppSettings.Load().Exclusions[0], "keepass");

Directory.CreateDirectory(AppSettings.LayoutsDir);
foreach(var f in Directory.GetFiles(layoutsDir, "*.lzu")) File.Copy(f, Path.Combine(AppSettings.LayoutsDir, Path.GetFileName(f)));
var windowsLayout =(IntPtr)0x04090409;

/// <summary>
/// Presses the switch key several times without listening to the keyboard.
/// </summary>
/// <param name="core">Core to use.</param>
/// <param name="times">Number of presses.</param>
/// <returns>The languages of the Windows layout from the first to the last, without file extensions.</returns>
string SwitchTimes(Core core, int times){
	var method = typeof(Core).GetMethod("SwitchLanguage", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
	var seen = new List<string> { core.Settings.Bindings[Native.HklKey(windowsLayout)] };
	for(int i = 0; i < times; i++){
		method.Invoke(core, new object[] { windowsLayout });
		seen.Add(core.Settings.Bindings[Native.HklKey(windowsLayout)]);
	}
	return string.Join(" ", seen.Select(Path.GetFileNameWithoutExtension));
}
using var switching = new Core(new AppSettings { Bindings = new() { [Native.HklKey(windowsLayout)] = "ingush.lzu" } });
Check("быстрая смена: исходный язык возвращается", SwitchTimes(switching, 4), "ingush russian ingush russian ingush");
Check("быстрая смена: список запоминается", string.Join(",", switching.Settings.QuickLanguages!), "ingush.lzu,russian.lzu");
using var single = new Core(new AppSettings { Bindings = new() { [Native.HklKey(windowsLayout)] = "russian.lzu" } });
var round = SwitchTimes(single, single.Layouts.Count).Split(' ');
Check("быстрая смена: один язык - по кругу все", $"{round.Distinct().Count()} {round[^1]}", $"{single.Layouts.Count} russian");

/// <summary>
/// Presses F9, set as the key that turns transliteration on and off, without listening to the keyboard.
/// </summary>
/// <param name="core">Core to use, with a language for the active window.</param>
/// <param name="messages">Keyboard messages to send for the key.</param>
/// <returns>Whether transliteration is on after each message, and whether all messages were hidden.</returns>
string PressF9(Core core, params int[] messages){
	var method = typeof(Core).GetMethod("HandleKey", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
	bool hidden = true;
	var seen = new List<string>();
	foreach(var m in messages){
		hidden &=(bool)method.Invoke(core, new object[] { m, new Native.KBDLLHOOKSTRUCT { vkCode = 0x78 } })!;
		seen.Add((core.Enabled) ? "+" : "-");
	}
	return string.Concat(seen) + " " + hidden;
}
using var holding = new Core(new AppSettings { ToggleHotkey = "F9", Bindings = new() { [Native.HklKey(Native.ForegroundLayout(out _, out _))] = "russian.lzu" } });
Check("удержание сочетания срабатывает один раз", PressF9(holding, Native.WM_KEYDOWN, Native.WM_KEYDOWN, Native.WM_KEYDOWN, 0x0101), "---- True");
Check("после отпускания сочетание срабатывает снова", PressF9(holding, Native.WM_KEYDOWN, Native.WM_KEYDOWN, 0x0101), "+++ True");


/// <summary>
/// Presses keys while a list of words is open, without listening to the keyboard.
/// </summary>
/// <param name="core">Core to use.</param>
/// <param name="keys">Virtual key codes; each key is pressed twice, as when it is held, and released.</param>
/// <returns>The keys that the list received and whether every message was hidden.</returns>
string PressInList(Core core, params uint[] keys){
	var method = typeof(Core).GetMethod("HandleKey", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
	var seen = new List<string>();
	bool hidden = true;
	core.ListKey =(vk, modified) => { seen.Add(vk.ToString("X")); if(vk == 0x0D) core.ListKey = null; return true; };
	foreach(var vk in keys)
		foreach(var m in new[] { Native.WM_KEYDOWN, Native.WM_KEYDOWN, 0x0101 })
			hidden &=(bool)method.Invoke(core, new object[] { m, new Native.KBDLLHOOKSTRUCT { vkCode = vk } })!;
	return string.Join(" ", seen) + " " + hidden;
}
Check("список слов: клавиши не доходят до окна, удержание Enter тоже", PressInList(holding, 0x28, 0x0D), "28 D True");
foreach(var(text, expected) in new[] { ("галгай", "|галгай|"), (" «кто-то», ", " «|кто-то|», "), ("два слова", "нет"), ("слово\r\n", "нет"), ("", "нет"), (" ... ", "нет"), ("гӀалгӀай ", "|гӀалгӀай| ") })
	Check($"выделенное слово: '{text.Trim()}'",(WordTracker.Single(text) is { } one) ? $"{one.Before}|{one.Word}|{one.After}" : "нет", expected);

var greekFile = Path.Combine(AppSettings.LayoutsDir, "greek.lzu");
var bulgarianFile = Path.Combine(AppSettings.LayoutsDir, "bulgarian.lzu");
var greekText = File.ReadAllText(greekFile);
var bulgarianText = File.ReadAllText(bulgarianFile);
var oldGreek = greekText.Replace("q = θ (th остаётся τη), ", "").Replace("q = θ", "th = θ");
var oldBulgarian = bulgarianText.Replace("yo = ьо", "yo = ьо\r\njo = ьо");
File.WriteAllText(greekFile, oldGreek.Replace("\r\n", "\n"));
File.WriteAllText(bulgarianFile, oldBulgarian);
File.Delete(Path.Combine(AppSettings.LayoutsDir, "serbian.lzu"));
BundledLanguages.Prepare(layoutsDir);
Check("доставка: старый греческий заменён",(File.ReadAllText(greekFile) == greekText) ? "да" : "нет", "да");
Check("доставка: старый болгарский заменён",(File.ReadAllText(bulgarianFile) == bulgarianText) ? "да" : "нет", "да");
Check("доставка: недостающий язык добавлен",(File.Exists(Path.Combine(AppSettings.LayoutsDir, "serbian.lzu"))) ? "да" : "нет", "да");
var sharedFile = Path.Combine(AppSettings.LayoutsDir, "chechen-ingush.lzu");
var ingushText = File.ReadAllText(Path.Combine(layoutsDir, "ingush.lzu"));

/// <summary>
/// Starts with the former common language for Ingush and Chechen and replaces it.
/// </summary>
/// <param name="text">Text of the common language file.</param>
/// <param name="interfaceLanguage">Code of the interface language.</param>
/// <returns>Whether the file is still there, the language of the layout, the quick languages and the learned words.</returns>
string Replace(string text, string interfaceLanguage){
	File.WriteAllText(sharedFile, text);
	var old = new AppSettings { UiLanguage = interfaceLanguage, Bindings = new() { ["80C080C"] = "chechen-ingush.lzu", ["813"] = "russian.lzu" }, QuickLanguages = new() { "russian.lzu", "chechen-ingush.lzu", "ingush.lzu" } };
	old.Learned["chechen-ingush.lzu"] = new() { "kq" };
	BundledLanguages.ReplaceShared(old);
	return $"{File.Exists(sharedFile)} {old.Bindings["80C080C"]} {old.Bindings["813"]} {string.Join("+", old.QuickLanguages!)} {string.Join("+", old.Learned.Select(l => l.Key + "=" + string.Join(",", l.Value)))}";
}
Check("общий язык: заменён ингушским", Replace(ingushText, "ru"), "False ingush.lzu russian.lzu russian.lzu+ingush.lzu ingush.lzu=kq");
Check("общий язык: заменён чеченским", Replace(ingushText, "ce"), "False chechen.lzu russian.lzu russian.lzu+chechen.lzu+ingush.lzu chechen.lzu=kq");
Check("общий язык: старая версия без палочки на 1", Replace(ingushText.Replace("1 = Ӏ | 1\r\n", ""), "ru").Split(' ')[0], "False");
Check("общий язык: со своими правилами остаётся", Replace(ingushText + "zz = жж\r\n", "ru"), "True chechen-ingush.lzu russian.lzu russian.lzu+chechen-ingush.lzu+ingush.lzu chechen-ingush.lzu=kq");
File.Delete(sharedFile);
var oldInstall = Path.Combine(dataDir, "old-install");
Directory.CreateDirectory(oldInstall);
File.WriteAllText(Path.Combine(oldInstall, "chechen-ingush.lzu"), ingushText);
BundledLanguages.Prepare(oldInstall);
Check("общий язык: из старой папки программы не возвращается",(File.Exists(sharedFile)) ? "да" : "нет", "нет");
File.WriteAllText(greekFile, oldGreek + "j = ξ\r\n");
BundledLanguages.Prepare(layoutsDir);
Check("доставка: свои правки не тронуты", File.ReadAllText(greekFile), oldGreek + "j = ξ\r\n");
File.WriteAllText(greekFile, oldGreek);
using(new FileStream(greekFile, FileMode.Open, FileAccess.Read, FileShare.None)) BundledLanguages.Prepare(layoutsDir);
Check("доставка: занятый файл пропускается", File.ReadAllText(greekFile), oldGreek);

var ownId =(uint)Environment.ProcessId;
var ownName = System.Diagnostics.Process.GetCurrentProcess().ProcessName;
Check("имя программы", single.ProcessName(1, ownId), ownName);
typeof(Core).GetField("_named", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.SetValue(single,((IntPtr)1, ownId, "closed"));
Check("имя программы: то же окно не читается заново", single.ProcessName(1, ownId), "closed");
Check("имя программы: новое окно с тем же номером процесса", single.ProcessName(2, ownId), ownName);

var published = Path.Combine(layoutsDir, "..", "Dictionaries");
var downloads = Path.Combine(dataDir, "published");
Directory.CreateDirectory(downloads);
foreach(var f in Directory.GetFiles(published)) File.Copy(f, Path.Combine(downloads, Path.GetFileName(f)));
Environment.SetEnvironmentVariable("TYPELIT_DICTIONARIES", downloads);

/// <summary>
/// Downloads the Russian dictionary from the test folder.
/// </summary>
/// <returns>Whether a version was downloaded, or the name of the error.</returns>
string Fetch(){
	try { return Dictionaries.UpdateAsync("ru").GetAwaiter().GetResult().ToString(); }
	catch(Exception ex){ return ex.GetType().Name; }
}
var russian = Dictionaries.Known.Single(d => d.Id == "ru");
Check("словари: язык есть в программе",(File.Exists(Path.Combine(layoutsDir, russian.Layout))) ? "да" : "нет", "да");
Check("словари: размер в списке", russian.Size.ToString(), new FileInfo(Path.Combine(published, russian.File)).Length.ToString());
Check("словари: сначала не скачан", Dictionaries.InstalledVersion("ru") ?? "нет", "нет");
Check("словари: скачивание", Fetch(), "True");
Check("словари: версия", Dictionaries.InstalledVersion("ru") ?? "нет", russian.Version);
Check("словари: повторно не скачивается", Fetch(), "False");
var checker = SpellChecker.Load(Dictionaries.PathOf("ru"), false);
Check("проверка: верные слова", string.Join(",", new[] { "привет", "Москва", "ёлка", "елка", "кто-то", "сделаем" }.Where(w => !checker.Knows(w))), "");
Check("проверка: ошибки", string.Join(",", new[] { "привед", "карова", "сабака", "зделать", "росия" }.Where(checker.Knows)), "");
foreach(var(wrong, right) in new[] { ("карова", "корова"), ("Сабака", "Собака"), ("зделать", "сделать"), ("росия", "Россия"), ("москва", "Москва"), ("програма", "программа") })
	Check("подсказка: " + wrong, checker.Suggest(wrong, 3).FirstOrDefault() ?? "", right);
Check("подсказка: не больше трёх",(checker.Suggest("кот", 3).Count <= 3) ? "да" : "нет", "да");
foreach(var info in Dictionaries.Known){
	var file = Path.Combine(published, info.File);
	Check($"словари: {info.Id}: язык, размер и сумма", File.Exists(Path.Combine(layoutsDir, info.Layout)) + " " + new FileInfo(file).Length + " " + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(file))).ToLowerInvariant(), "True " + info.Size + " " + info.Sha256);
	Check($"словари: {info.Id}: код как у языка", Layout.Load(Path.Combine(layoutsDir, info.Layout)).Code, info.Code);
	Check($"словари: {info.Id}: скачивание и версия", Dictionaries.UpdateAsync(info.Id).GetAwaiter().GetResult() + " " + Dictionaries.InstalledVersion(info.Id),(info.Id != "ru") + " " + info.Version);
}
Check("словари: у каждого свой язык", string.Join(" ", Dictionaries.Known.Select(d => d.Id + "=" + d.Layout + "=" + d.Partial)), "ru=russian.lzu=False inh=ingush.lzu=True ce=chechen.lzu=True");
foreach(var(id, right, pairs) in new[] {
	("inh", "гӀалгӀай ГӀалгӀай дошлорг кердадаккха хӀана мотт", new[] { ("галгай", "гӀалгӀай"), ("Гӏалгай", "ГӀалгӀай"), ("дошлорк", "дошлорг"), ("мот", "мотт") }),
	("ce", "нохчийн Нохчийн дешнаш кӀант хӀинца хьуна", new[] { ("кант", "кӀант"), ("хинца", "хӀинца"), ("дешнашь", "дешнаш"), ("нохчин", "нохчийн") }) }){
	var wordList = SpellChecker.Load(Dictionaries.PathOf(id), true);
	Check($"проверка {id}: верные слова", string.Join(",", right.Split(' ').Where(w => !wordList.Knows(w))), "");
	foreach(var(wrong, expected) in pairs) Check($"подсказка {id}: {wrong}",(wordList.Knows(wrong)) ? "верное" : (wordList.Suggest(wrong, 3).Contains(expected)) ? expected : string.Join(",", wordList.Suggest(wrong, 3)), expected);
	var capitals = pairs[0].Item1.ToUpperInvariant();
	Check($"слова для выделенного {id}: прописные", string.Join(",", wordList.Suggest(capitals, 5, true).Take(1)), pairs[0].Item2.ToUpperInvariant());
	Check($"слова для выделенного {id}: первым то же, что при наборе", wordList.Suggest(pairs[0].Item1, 5, true).FirstOrDefault() ?? "", wordList.Suggest(pairs[0].Item1, 3).FirstOrDefault() ?? "-");
	Check($"слова для выделенного {id}: не больше пяти",(wordList.Suggest(pairs[1].Item1, 5, true).Count is > 0 and <= 5) ? "да" : "нет", "да");
	var(chosen, first) =(id == "inh") ? ("олхазар галга", "оалхазар гӀалгӀа") : ("дешнаш", "дешнаша");
	Check($"слова для выделенного {id}: {chosen}", string.Join(" ", chosen.Split(' ').Zip(first.Split(' '),(w, f) =>(id == "inh") ? wordList.Suggest(w, 5, true).FirstOrDefault() : (wordList.Suggest(w, 5, true).Contains(f)) ? f : "нет")), first);
	Check($"слова для выделенного {id}: без разрезанных", string.Join(",", pairs.SelectMany(p => wordList.Suggest(p.Item1, 5, true)).Where(w => w.Contains(' ') || w.Contains('-'))), "");
	Check($"подсказка {id}: непохожее слово", string.Join(",", wordList.Suggest("щыщэщыщ", 3)), "");
}
var ingush = SpellChecker.Load(Dictionaries.PathOf("inh"), true);
Check("проверка inh: описок и обрывков нет", string.Join(",", "галга вӀаштехьа кашете борга-каш лхазар лхазарий ашка нашка царча цеи шка".Split(' ').Where(ingush.Knows)), "");
Check("проверка inh: верные слова рядом с ними", string.Join(",", "гӀалгӀа вӀаштӀехьа оалхазар техе доагача темаш галг".Split(' ').Where(w => !ingush.Knows(w))), "");
var catalogFile = Path.Combine(downloads, "catalog.json");
var catalogText = File.ReadAllText(catalogFile);
File.WriteAllText(catalogFile, catalogText.Replace(russian.Version, "2099.1.1"));
Check("словари: обновление", Fetch(), "True");
File.WriteAllBytes(Path.Combine(downloads, russian.File), new byte[] { 1, 2, 3 });
Check("словари: повреждённый файл не принимается", Fetch(), "InvalidDataException");
Check("словари: прежний файл остаётся", Dictionaries.InstalledVersion("ru") ?? "нет", russian.Version);
File.WriteAllText(catalogFile, catalogText.Replace(russian.Version, "2099.1.1").Replace(russian.File, "../ru.zip"));
Check("словари: путь в имени файла не принимается", Fetch(), "InvalidDataException");
File.WriteAllText(catalogFile, "[]");
Check("словари: словаря нет в списке", Fetch(), "InvalidDataException");
Dictionaries.Delete("ru");
Check("словари: удаление", Dictionaries.InstalledVersion("ru") ?? "нет", "нет");
Environment.SetEnvironmentVariable("TYPELIT_DICTIONARIES", null);
var empty = new AppSettings { SpellCheck = null!, WordsHotkey = null! };
empty.Normalize();
Check("настройки: пропущенные значения словарей", empty.SpellCheck.Count + " " + empty.WordsHotkey, "0 Ctrl+Space");
File.WriteAllText(settingsFile, "{\"SuggestHotkey\":\"Ctrl+Alt+S\"}");
Check("настройки: сочетание пробной сборки не мешает новому", AppSettings.Load().WordsHotkey, "Ctrl+Space");
Check("сочетание с пробелом",(Hotkey.Parse("Ctrl+Space").Matches(0x20, true, false, false, false)) ? Hotkey.Parse("Ctrl+Space").ToString() : "нет", "Ctrl+Space");
Check("настройки: сочетание для выделенного слова копируется", new AppSettings { WordsHotkey = "F8" }.Clone().WordsHotkey, "F8");
Directory.Delete(dataDir, true);

var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
Check("автозапуск от администратора: Program Files",(AdminTask.InProgramFiles(Path.Combine(programFiles, "Typelit", "Typelit.exe"))) ? "да" : "нет", "да");
Check("автозапуск от администратора: другая папка",(AdminTask.InProgramFiles(@"D:\Typelit\Typelit.exe")) ? "да" : "нет", "нет");
Check("автозапуск от администратора: похожее имя",(AdminTask.InProgramFiles(programFiles + @"2\Typelit.exe")) ? "да" : "нет", "нет");
Check("автозапуск от администратора: выход через ..",(AdminTask.InProgramFiles(programFiles + @"\..\Typelit\Typelit.exe")) ? "да" : "нет", "нет");

var srcDir = Path.Combine(layoutsDir, "..", "src", "Typelit");
var used = Directory.GetFiles(srcDir, "*.cs").Where(f => !Path.GetFileName(f).StartsWith("L.")).SelectMany(f => Regex.Matches(File.ReadAllText(f), @"L\.[TF]\(""((?:[^""\\]|\\.)*)""").Select(m => m.Groups[1].Value.Replace("\\n", "\n").Replace("\\\"", "\""))).Distinct().ToList();
Check("в коде есть тексты интерфейса",(used.Count > 50) ? "ok" : used.Count.ToString(), "ok");

/// <summary>
/// Lists the numbered placeholders in a text in sorted order.
/// </summary>
/// <param name="s">Text to search.</param>
/// <returns>The placeholders, separated by commas.</returns>
string Holes(string s) => string.Join(",", Regex.Matches(s, @"\{\d+\}").Select(m => m.Value).OrderBy(x => x));
var langDir = Path.Combine(layoutsDir, "..", "Lang");
var uiLanguages = L.Load(new[] { langDir });
Check("файлы языков интерфейса читаются", string.Join(" | ", L.LoadErrors), "");
Check("все файлы языков интерфейса загружены", uiLanguages.Count.ToString(), Directory.GetFiles(langDir, "*.json").Length.ToString());
Check("в en.json все тексты", string.Join(" | ", used.Where(k => !System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(langDir, "en.json"))).RootElement.GetProperty("strings").TryGetProperty(k, out _))), "");
foreach(var(code, table) in uiLanguages.Where(l => l.Code != "en").Select(l =>(l.Code, l.Strings))){
	var missing = used.Where(k => !table.ContainsKey(k)).ToList();
	Check($"интерфейс {code}: все тексты переведены", string.Join(" | ", missing), "");
	var unused = table.Keys.Where(k => !used.Contains(k)).ToList();
	Check($"интерфейс {code}: нет лишних текстов", string.Join(" | ", unused), "");
	var holes = table.Where(kv => Holes(kv.Key) != Holes(kv.Value)).Select(kv => kv.Key).ToList();
	Check($"интерфейс {code}: {{0}} {{1}} на месте", string.Join(" | ", holes), "");
}

Console.WriteLine($"{passed} passed, {failed} failed");
return(failed == 0) ? 0 : 1;

namespace Typelit
{
	/// <summary>
	/// Stands in for the window helpers, of which the tests need only the version.
	/// </summary>
	static class Ui
	{
		public static string Version => "0.0.0";
	}
}