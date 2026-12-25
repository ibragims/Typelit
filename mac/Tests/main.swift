import Foundation

let layoutsDir = (CommandLine.arguments.count > 1) ? CommandLine.arguments[1] : "../Layouts"
var failed = 0
var passed = 0

/// Loads a language for the tests and ends the program when it cannot be read.
///
/// - Parameter name: File name of the language without the extension.
/// - Returns: The loaded language.
func load(_ name: String) -> Layout {
	guard let l = Layout.load((layoutsDir as NSString).appendingPathComponent(name + ".lzu")) else {
		print("FAIL cannot read \(name).lzu in \(layoutsDir)")
		exit(1)
	}
	return l
}

/// Types text key by key with a new engine.
///
/// - Parameters:
///   - layout: Language to type in.
///   - keys: Keys to press; the character U+001B stands for Escape.
///   - caps: Whether Caps Lock is on.
///   - learned: Words that are already learned.
///   - learnedOut: Receives the words that Escape teaches.
/// - Returns: Text that stands in the window at the end.
func type(_ layout: Layout, _ keys: String, caps: Bool = false, learned: Set<String> = [], learnedOut: ((String) -> Void)? = nil) -> String {
	let engine = TypingEngine()
	engine.setLayout(layout)
	engine.learned = learned
	engine.learn = learnedOut
	var box: [Character] = []
	for k in keys {
		let a = (k == "\u{1b}") ? engine.onEscape() : engine.onChar(k, capsLock: caps)
		if !a.swallow {
			if k != "\u{1b}" { box.append(k) }
			continue
		}
		box.removeLast(a.backspaces)
		box.append(contentsOf: a.text)
	}
	return String(box)
}

/// Compares a result with the expected one, counts it and prints a failure.
///
/// - Parameters:
///   - name: Name of the check.
///   - actual: Result of the program.
///   - expected: Result that is expected.
func check(_ name: String, _ actual: String, _ expected: String){
	if actual == expected { passed += 1; return }
	failed += 1
	print("FAIL \(name): expected \"\(expected)\", got \"\(actual)\"")
}

let ru = load("russian")
let ua = load("ukrainian")
let bg = load("bulgarian")
let sr = load("serbian")
let kz = load("kazakh")
let ge = load("georgian")
let hy = load("armenian")
let ce = load("chechen-ingush")
let el = load("greek")
let ruAz = ru.forKeyboard("AZERTY")
let ruQw = ru.forKeyboard("QWERTY")
let ruQz = ru.forKeyboard("QWERTZ")

check("простое слово", type(ru, "privet"), "привет")
check("ж ш ч щ", type(ru, "zhushchsx"), "жушчщ")
check("заглавные", type(ru, "Privet, Mir!"), "Привет, Мир!")
check("Sh в начале", type(ru, "Shkola"), "Школа")
check("SH капсом", type(ru, "SHKOLA", caps: true), "ШКОЛА")
check("я ю ё э", type(ru, "yajuyoje"), "яюёэ")
check("ые не превращается в э", type(ru, "vodyannye novye"), "водянные новые")
check("белорусский ые", type(load("belarusian"), "novye"), "новые")
check("казахский ые", type(kz, "zhanye"), "жаные")
check("мягкий знак", type(ru, "mat'"), "мать")
check("твёрдый знак", type(ru, "ob`yavlenie"), "объявление")
check("й через i'", type(ru, "moi'"), "мой")
check("Escape отменяет sh", type(ru, "s" + "h" + "\u{1b}"), "сх")
check("Escape после ' даёт '", type(ru, "'\u{1b}"), "'")
check("Escape после буквы даёт латиницу", type(ru, "a\u{1b}"), "a")
check("Esc без сочетания пропускается", type(ru, "\u{1b}"), "")
check("цифры и пробел не трогаются", type(ru, "dom 12"), "дом 12")
check("щ через shh", type(ru, "shhi"), "щи")
check("Caps + ' = Ь", type(ru, "'", caps: true), "Ь")
check("украинский", type(ua, "Ukrayina"), "Україна")
check("украинский ї є", type(ua, "yijeg"), "їєґ")
check("болгарский", type(bg, "Zdravej, Bylgariya"), "Здравей, България")
check("болгарский щ", type(bg, "shtastie"), "щастие")
check("болгарский ьо", type(bg, "shofyor"), "шофьор")
check("болгарский йо", type(bg, "Jordan rajon"), "Йордан район")
check("болгарский AZERTY ь", type(bg.forKeyboard("AZERTY"), "²"), "ь")
check("сербский", type(sr, "Zdravo, Beograde"), "Здраво, Београде")
check("сербский љ њ ђ", type(sr, "ljubav njiva Djordje"), "љубав њива Ђорђе")
check("сербский ћ ч џ", type(sr, "cjevapi chas dzep"), "ћевапи час џеп")
check("сербский латиница", type(sr, "šećer"), "шећер")
check("казахский", type(kz, "Qazaqstan"), "Қазақстан")
check("казахский ә і", type(kz, "saelem, kitap"), "сәлем, кітап")
check("грузинский", type(ge, "gamarjoba"), "გამარჯობა")
check("грузинский Shift: T = თ, t = ტ", type(ge, "Tbilisi tyuila"), "თბილისი ტყუილა")
check("грузинский საქართველო", type(ge, "saqarTvelo"), "საქართველო")
check("грузинский ჩ წ ყ ჭ შ ძ ღ ჟ", type(ge, "CwyWSZRJ"), "ჩწყჭშძღჟ")
check("грузинский: Shift без пары = та же буква", type(ge, "Madloba"), "მადლობა")
check("грузинский: Caps Lock не меняет букв", type(ge, "GAMARJOBA", caps: true), "გამარჯობა")
check("грузинский: Shift при Caps Lock", type(ge, "tBILISI", caps: true), "თბილისი")
check("грузинский: Escape при Caps Lock", type(ge, "G\u{1b}", caps: true), "G")
check("Mac: Shift при Caps Lock даёт строчную", String(KeyMap.shiftUndoesCaps("T", capsLock: true, shift: true)), "t")
check("Mac: один Caps Lock не меняет букву", String(KeyMap.shiftUndoesCaps("T", capsLock: true, shift: false)), "T")
check("Mac: один Shift не меняет букву", String(KeyMap.shiftUndoesCaps("T", capsLock: false, shift: true)), "T")
check("армянский", type(hy, "barev"), "բարև")
check("армянский заглавные", type(hy, "Hayyastan, Erevan"), "Հայաստան, Երևան")
check("армянский ճ ծ ռ", type(hy, "tchanaparh tsarr"), "ճանապարհ ծառ")
check("армянский թ ու յ", type(hy, "shnorhakaluthyyun"), "շնորհակալություն")
check("армянский և: заглавные", type(hy, "Ev EV"), "Եվ ԵՎ")
check("армянский Caps Lock", type(hy, "EREVAN TUN", caps: true), "ԵՐԵՎԱՆ ՏՈՒՆ")
check("армянский: Shift на ու", type(hy, "Urbat"), "Ուրբատ")
check("армянский Ch", type(hy, "Chkah"), "Չկահ")
check("чеченский Нохчийн", type(ce, "Noxchijn"), "Нохчийн")
check("ингушский ГӀалгӀай", type(ce, "Gqalgqaj"), "ГӀалгӀай")
check("чеченский кӀ хӀ тӀ чӀ кх", type(ce, "kqant hqusam tqa chqara kxo"), "кӀант хӀусам тӀа чӀара кхо")
check("чеченский кх через k h", type(ce, "kho"), "кхо")
check("чеченский заглавная КӀ", type(ce, "Kqant"), "КӀант")
check("ингушский/чеченский: название", ce.name, "ГӀалгӀай / Нохчийн")
check("ингушский: название и набор", load("ingush").name + " " + type(load("ingush"), "Gqalgqaj"), "ГӀалгӀай ГӀалгӀай")
check("чеченский: название и набор", load("chechen").name + " " + type(load("chechen"), "Noxchijn"), "Нохчийн Нохчийн")
check("палочка на 1", type(ce, "k1ant g1alg1aj"), "кӀант гӀалгӀай")
check("палочка на & (AZERTY)", type(ce.forKeyboard("AZERTY"), "k&ant"), "кӀант")
check("палочка при Caps Lock: одна и та же", type(ce, "K1ANT KQANT", caps: true), "КӀАНТ КӀАНТ")
check("палочка на & при Caps Lock", type(ce.forKeyboard("AZERTY"), "K&ANT", caps: true), "КӀАНТ")
check("цифра 1 через Escape", type(ce, "1\u{1b}"), "1")
check("сочетания для шпаргалки", "\(ce.forKeyboard("AZERTY").combos.count) " + ce.combos.map { "\($0.typed)=\($0.letter)" }.joined(separator: " "), "8 kq=кӀ gq=гӀ hq=хӀ tq=тӀ pq=пӀ cq=цӀ chq=чӀ kh=кх")
check("греческий", type(el, "kalhme'ra"), "καλημέρα")
check("греческий заглавные и ς", type(el, "Ellhnikoc logoc"), "Ελληνικος λογος")
check("греческий θ ξ ψ χ", type(el, "qeksapsichi"), "θεξαψιχι")
check("греческий τη", type(el, "thn Qelw qelw"), "την Θελω θελω")
check("греческий ευχαριστώ", type(el, "eyxaristw'"), "ευχαριστώ")
check("казахский ғ ң ө ұ ү", type(kz, "aghash zhangbyr oezen wl uej"), "ағаш жаңбыр өзен ұл үй")
check("казахский и", type(kz, "iiyt"), "иыт")
check("казахский AZERTY ь", type(kz.forKeyboard("AZERTY"), "mat²"), "мать")
check("Translate", ru.translate("Zhizn' khoroshaya"), "Жизнь кхорошая")
check("AZERTY: ² = ь", type(ruAz, "mat²"), "мать")
check("AZERTY: ù = ъ", type(ruAz, "obùyavlenie"), "объявление")
check("AZERTY: Ù (Caps) = Ъ", type(ruAz, "Ù"), "Ъ")
check("AZERTY: ² с Caps = Ь", type(ruAz, "²", caps: true), "Ь")
check("AZERTY: ³ = Ь", type(ruAz, "³"), "Ь")
check("AZERTY: ' остаётся '", type(ruAz, "l'"), "л'")
check("AZERTY: % остаётся %", type(ruAz, "50%"), "50%")
check("AZERTY: i² = й", type(ruAz, "moi²"), "мой")
check("AZERTY: ù Esc = ù", type(ruAz, "ù\u{1b}"), "ù")
check("AZERTY: ² Esc = ²", type(ruAz, "²\u{1b}"), "²")
check("QWERTY: ' = ь", type(ruQw, "mat'"), "мать")
check("QWERTY: ù не правило", type(ruQw, "ù"), "ù")
check("QWERTZ: # = ь", type(ruQz, "mat#"), "мать")
check("другая клавиатура = QWERTY", type(ru.forKeyboard(""), "mat'"), "мать")
check("буквы общие для всех", type(ruAz, "zhuk") + type(ruQz, "zhuk"), "жукжук")
check("шпаргалка AZERTY без '", (ruAz.effectiveRules.contains { $0.source == "'" }) ? "есть" : "нет", "нет")

let spacedPath = NSTemporaryDirectory() + "typelit-test-\(ProcessInfo.processInfo.processIdentifier).lzu"
try! "a = б в\nc = г д | e f\nh = ж // note\ni = |".write(toFile: spacedPath, atomically: true, encoding: .utf8)
let spaced = Layout.load(spacedPath)!
try? FileManager.default.removeItem(atPath: spacedPath)
check("пробел в результате правила", type(spaced, "a"), "б в")
check("пробел в тексте после Escape", type(spaced, "c\u{1b}"), "e f")
check("пояснение после правила", type(spaced, "hi"), "ж|")

let greekText = try! String(contentsOfFile: el.filePath, encoding: .utf8)
let bulgarianText = try! String(contentsOfFile: bg.filePath, encoding: .utf8)
let oldGreek = greekText.replacingOccurrences(of: "q = θ (th остаётся τη), ", with: "").replacingOccurrences(of: "q = θ", with: "th = θ")
let oldBulgarian = bulgarianText.replacingOccurrences(of: "yo = ьо", with: "yo = ьо\r\njo = ьо")
check("доставка: старые версии узнаны", "\(BundledLanguages.isOutdated(oldGreek)) \(BundledLanguages.isOutdated(oldBulgarian))", "true true")
check("доставка: новые версии не трогаются", "\(BundledLanguages.isOutdated(greekText)) \(BundledLanguages.isOutdated(bulgarianText))", "false false")
check("доставка: свои правки не тронуты", String(BundledLanguages.isOutdated(oldGreek + "j = ξ\r\n")), "false")

var learnedWords: [String] = []
check("Escape разделяет dj", type(sr, "odj\u{1b}ek", learnedOut: { learnedWords.append($0) }), "одјек")
check("Escape запоминает слово", learnedWords.joined(separator: ","), "odj")
check("выученное слово больше не сливается", type(sr, "odjek", learned: Set(learnedWords)), "одјек")
check("в других словах dj работает", type(sr, "Djordje", learned: Set(learnedWords)), "Ђорђе")
check("Escape после одной буквы ничего не учит", type(ru, "s\u{1b}", learnedOut: { learnedWords.append($0) }) + String(learnedWords.count), "s1")
check("все языки читаются", String(["armenian", "belarusian", "bulgarian", "chechen", "chechen-ingush", "georgian", "greek", "ingush", "kazakh", "russian", "serbian", "ukrainian"].filter { !load($0).effectiveRules.isEmpty }.count), "12")
check("Mac AZERTY: клавиша @ даёт ь", type(ruAz, KeyMap.azerty("mat@")), "мать")
check("Mac AZERTY: # даёт Ь", type(ruAz, KeyMap.azerty("#")), "Ь")
check("Mac AZERTY: @ Esc = @", KeyMap.back(type(ruAz, KeyMap.azerty("@") + "\u{1b}")), "@")

print("\(passed) passed, \(failed) failed")
exit((failed == 0) ? 0 : 1)
