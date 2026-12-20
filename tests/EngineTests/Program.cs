using System.Text.RegularExpressions;
using System.Text;
using Typelit;

var layoutsDir = args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "Layouts");
var ru = Layout.Load(Path.Combine(layoutsDir, "russian.lzu"));
var ua = Layout.Load(Path.Combine(layoutsDir, "ukrainian.lzu"));
var bg = Layout.Load(Path.Combine(layoutsDir, "bulgarian.lzu"));
var sr = Layout.Load(Path.Combine(layoutsDir, "serbian.lzu"));
var kz = Layout.Load(Path.Combine(layoutsDir, "kazakh.lzu"));
var ge = Layout.Load(Path.Combine(layoutsDir, "georgian.lzu"));
var hy = Layout.Load(Path.Combine(layoutsDir, "armenian.lzu"));
int failed = 0, passed = 0;

string Type(Layout layout, string keys, bool caps = false, ISet<string>? learned = null, List<string>? learnedOut = null)
{
    var engine = new TypingEngine();
    engine.SetLayout(layout);
    if (learned != null) engine.Learned = learned;
    if (learnedOut != null) engine.Learn += learnedOut.Add;
    var box = new StringBuilder();
    foreach (var k in keys)
    {
        var a = k == '\x1b' ? engine.OnEscape() : engine.OnChar(k, caps);
        if (!a.Swallow) { if (k != '\x1b') box.Append(k); continue; }
        box.Length -= a.Backspaces;
        box.Append(a.Text);
    }
    return box.ToString();
}

void Check(string name, string actual, string expected)
{
    if (actual == expected) { passed++; return; }
    failed++;
    Console.WriteLine($"FAIL {name}: expected \"{expected}\", got \"{actual}\"");
}

Check("простое слово", Type(ru, "privet"), "привет");
Check("ж ш ч щ", Type(ru, "zhushchsx"), "жушчщ");
Check("заглавные", Type(ru, "Privet, Mir!"), "Привет, Мир!");
Check("Sh в начале", Type(ru, "Shkola"), "Школа");
Check("SH капсом", Type(ru, "SHKOLA", caps: true), "ШКОЛА");
Check("я ю ё э", Type(ru, "yajuyoje"), "яюёэ");
Check("ые не превращается в э", Type(ru, "vodyannye novye"), "водянные новые");
Check("белорусский ые", Type(Layout.Load(Path.Combine(layoutsDir, "belarusian.lzu")), "novye"), "новые");
Check("казахский ые", Type(kz, "zhanye"), "жаные");
var oldRu = Path.Combine(Path.GetTempPath(), "typelit-old-ru.lzu");
var ruText = File.ReadAllText(Path.Combine(layoutsDir, "russian.lzu"));
var firstSection = ruText.IndexOf("\n[", StringComparison.Ordinal);
File.WriteAllText(oldRu, ruText.Insert(firstSection + 1, "ye = э\n"));
Check("старое ye = э убирается у пользователя", LayoutUpdates.RemoveDroppedRules(oldRu, Path.Combine(layoutsDir, "russian.lzu")) + " " + Type(Layout.Load(oldRu), "novye"), "True новые");
Check("второй раз ничего не меняет", LayoutUpdates.RemoveDroppedRules(oldRu, Path.Combine(layoutsDir, "russian.lzu")).ToString(), "False");
File.Delete(oldRu);
File.Delete(oldRu + ".bak");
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
Check("грузинский не делает заглавных", Type(ge, "Gamarjoba", caps: true), "გამარჯობა");
Check("грузинский обратно", ge.Reverse("თბილისი"), "Tbilisi");
var geCopy = Path.Combine(Path.GetTempPath(), "typelit-ge-test.lzu");
ge.Save(geCopy);
Check("грузинский: #Case exact сохраняется", Layout.Load(geCopy).ExactCase ? "да" : "нет", "да");
File.Delete(geCopy);
Check("армянский", Type(hy, "barev"), "բարև");
Check("армянский заглавные", Type(hy, "Hayyastan, Erevan"), "Հայաստան, Երևան");
Check("армянский ճ ծ ռ", Type(hy, "tchanaparh tsarr"), "ճանապարհ ծառ");
Check("армянский թ ու յ", Type(hy, "shnorhakaluthyyun"), "շնորհակալություն");
Check("армянский Ch", Type(hy, "Chkah"), "Չկահ");
var ce = Layout.Load(Path.Combine(layoutsDir, "chechen-ingush.lzu"));
Check("чеченский Нохчийн", Type(ce, "Noxchijn"), "Нохчийн");
Check("ингушский ГӀалгӀай", Type(ce, "Gqalgqaj"), "ГӀалгӀай");
Check("чеченский кӀ хӀ тӀ чӀ кх", Type(ce, "kqant hqusam tqa chqara kxo"), "кӀант хӀусам тӀа чӀара кхо");
Check("чеченский кх через k h", Type(ce, "kho"), "кхо");
Check("чеченский заглавная КӀ", Type(ce, "Kqant"), "КӀант");
Check("ингушский/чеченский: название", ce.Name, "ГӀалгӀай / Нохчийн");
var renameDir = Path.Combine(Path.GetTempPath(), "typelit-rename-test");
Directory.CreateDirectory(renameDir);
var oldCe = Path.Combine(renameDir, "chechen-ingush.lzu");
File.WriteAllText(oldCe, File.ReadAllText(Path.Combine(layoutsDir, "chechen-ingush.lzu")).Replace("#Name ГӀалгӀай / Нохчийн", "#Name Нохчийн · ГӀалгӀай"));
Check("старое название меняется", LayoutUpdates.RenameDefault(oldCe, Path.Combine(layoutsDir, "chechen-ingush.lzu")) + " " + Layout.Load(oldCe).Name + " " + LayoutUpdates.RenameDefault(oldCe, Path.Combine(layoutsDir, "chechen-ingush.lzu")), "True ГӀалгӀай / Нохчийн False");
Check("палочка на 1", Type(ce, "k1ant g1alg1aj"), "кӀант гӀалгӀай");
Check("палочка на & (AZERTY)", Type(ce.ForKeyboard("AZERTY"), "k&ant"), "кӀант");
Check("цифра 1 через Escape", Type(ce, "1\x1b"), "1");
Check("сочетания для шпаргалки", ce.ForKeyboard("AZERTY").Combos.Count + " " + string.Join(" ", ce.Combos.Select(c => c.Typed + "=" + c.Letter)), "8 kq=кӀ gq=гӀ hq=хӀ tq=тӀ pq=пӀ cq=цӀ chq=чӀ kh=кх");
var oldCe1 = Path.Combine(renameDir, "chechen-ingush-old.lzu");
File.WriteAllText(oldCe1, string.Join("\n", File.ReadAllLines(Path.Combine(layoutsDir, "chechen-ingush.lzu")).Where(l => !l.StartsWith("1 =") && !l.StartsWith("& =") && !l.StartsWith("#Combos"))), new UTF8Encoding(true));
Check("палочка на 1 добавляется пользователю",
    LayoutUpdates.AddNewDefaults(oldCe1, Path.Combine(layoutsDir, "chechen-ingush.lzu")) + " " + Type(Layout.Load(oldCe1).ForKeyboard("AZERTY"), "k1 k&") + " " + Layout.Load(oldCe1).Combos.Count + " " + LayoutUpdates.AddNewDefaults(oldCe1, Path.Combine(layoutsDir, "chechen-ingush.lzu")),
    "True кӀ кӀ 8 False");
Check("у русского новых правил нет", LayoutUpdates.AddNewDefaults(Path.Combine(layoutsDir, "russian.lzu"), Path.Combine(layoutsDir, "russian.lzu")).ToString(), "False");
var quick = new AppSettings();
quick.Bindings["0000080C"] = "chechen-ingush.lzu";
var avail = new List<string> { "russian.lzu", "chechen-ingush.lzu", "greek.lzu" };
Check("быстрая смена: по умолчанию", string.Join(",", quick.QuickList(avail)), "chechen-ingush.lzu,russian.lzu");
quick.QuickLanguages = new() { "greek.lzu", "missing.lzu" };
Check("быстрая смена: свой список", string.Join(",", quick.QuickList(avail)), "greek.lzu");
quick.SwitchHotkey = "Ctrl+Alt+J";
var quickCopy = quick.Clone();
Check("быстрая смена: копия настроек", quickCopy.SwitchHotkey + " " + string.Join(",", quickCopy.QuickLanguages!) + " " + ReferenceEquals(quickCopy.QuickLanguages, quick.QuickLanguages), "Ctrl+Alt+J greek.lzu,missing.lzu False");
Check("быстрая смена: сочетание по умолчанию", new AppSettings().SwitchHotkey, "Ctrl+Alt+L");
var el = Layout.Load(Path.Combine(layoutsDir, "greek.lzu"));
Check("греческий", Type(el, "kalhme'ra"), "καλημέρα");
Check("греческий заглавные и ς", Type(el, "Ellhnikoc logoc"), "Ελληνικος λογος");
Check("греческий θ ξ ψ χ", Type(el, "theksapsichi"), "θεξαψιχι");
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
Check("одна буква без Ctrl/Alt не годится", Hotkey.Parse("K").IsSet ? "да" : "нет", "нет");
Check("F-клавиша годится одна", Hotkey.Parse("F9").ToString(), "F9");
Check("Scroll Lock годится", Hotkey.Parse("Scroll Lock").ToString(), "Scroll Lock");
Check("сочетание совпадает", Hotkey.Parse("Ctrl+Alt+K").Matches(0x4B, true, true, false, false) ? "да" : "нет", "да");
Check("лишний Shift не совпадает", Hotkey.Parse("Ctrl+Alt+K").Matches(0x4B, true, true, true, false) ? "да" : "нет", "нет");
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
Check("шпаргалка AZERTY без '", ruAz.EffectiveRules.Any(r => r.Source == "'") ? "есть" : "нет", "нет");

var tmp = Path.Combine(Path.GetTempPath(), "typelit-test.lzu");
var copy = Layout.Load(Path.Combine(layoutsDir, "russian.lzu"));
copy.Save(tmp);
var reloaded = Layout.Load(tmp);
Check("сохранение: число правил", reloaded.Rules.Count.ToString(), copy.Rules.Count.ToString());
Check("сохранение: разделы", string.Join(",", reloaded.Rules.Select(r => r.Keyboard).Distinct()), ",AZERTY,QWERTY,QWERTZ");
File.Delete(tmp);

var userLayouts = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Typelit", "Layouts");
foreach (var name in new[] { "russian.lzu", "ukrainian.lzu" })
{
    var real = Path.Combine(userLayouts, name);
    if (!File.Exists(real)) continue;
    var work = Path.Combine(Path.GetTempPath(), "typelit-upd-" + name);
    File.Copy(real, work, true);
    var bundledFile = Path.Combine(layoutsDir, name);
    LayoutUpdates.AddKeyboardSections(work, bundledFile);
    LayoutUpdates.ReplaceOldAzerty(work, bundledFile);
    var upd = Layout.Load(work).ForKeyboard("AZERTY");
    Check($"обновление {name}: ² = ь", Type(upd, "²"), "ь");
    Check($"обновление {name}: буквы на месте", Type(upd, "zhuk"), "жук");
    Check($"обновление {name}: повторно ничего не меняет", LayoutUpdates.ReplaceOldAzerty(work, bundledFile).ToString(), "False");
    File.Delete(work); File.Delete(work + ".bak");
}
var srcDir = Path.Combine(layoutsDir, "..", "src", "Typelit");
var used = Directory.GetFiles(srcDir, "*.cs")
    .Where(f => !Path.GetFileName(f).StartsWith("L."))
    .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"L\.[TF]\(""((?:[^""\\]|\\.)*)""").Select(m => m.Groups[1].Value.Replace("\\n", "\n").Replace("\\\"", "\"")))
    .Distinct().ToList();
Check("в коде есть тексты интерфейса", used.Count > 50 ? "ok" : used.Count.ToString(), "ok");
string Holes(string s) => string.Join(",", Regex.Matches(s, @"\{\d+\}").Select(m => m.Value).OrderBy(x => x));
var langDir = Path.Combine(layoutsDir, "..", "Lang");
var uiLanguages = L.Load(new[] { langDir });
Check("файлы языков интерфейса читаются", string.Join(" | ", L.LoadErrors), "");
Check("все файлы языков интерфейса загружены", uiLanguages.Count.ToString(), Directory.GetFiles(langDir, "*.json").Length.ToString());
Check("в en.json все тексты", string.Join(" | ", used.Where(k => !System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(langDir, "en.json"))).RootElement.GetProperty("strings").TryGetProperty(k, out _))), "");
foreach (var (code, table) in uiLanguages.Where(l => l.Code != "en").Select(l => (l.Code, l.Strings)))
{
    var missing = used.Where(k => !table.ContainsKey(k)).ToList();
    Check($"интерфейс {code}: все тексты переведены", string.Join(" | ", missing), "");
    var unused = table.Keys.Where(k => !used.Contains(k)).ToList();
    Check($"интерфейс {code}: нет лишних текстов", string.Join(" | ", unused), "");
    var holes = table.Where(kv => Holes(kv.Key) != Holes(kv.Value)).Select(kv => kv.Key).ToList();
    Check($"интерфейс {code}: {{0}} {{1}} на месте", string.Join(" | ", holes), "");
}

Console.WriteLine($"{passed} passed, {failed} failed");
return failed == 0 ? 0 : 1;
