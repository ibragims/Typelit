import Foundation

/// Holds one rule of a language: what is typed and what it becomes.
final class Rule {
	let source: String
	let result: String
	let escapeResult: String?
	let keyboard: String
	
	/// Creates a rule.
	///
	/// - Parameters:
	///   - source: Combination that is typed.
	///   - result: Text that replaces the combination.
	///   - escapeResult: Text that Escape gives after a single key, or nil for the key itself.
	///   - keyboard: Kind of keyboard that the rule is for, or an empty text for all keyboards.
	init(source: String, result: String, escapeResult: String?, keyboard: String){
		self.source = source
		self.result = result
		self.escapeResult = escapeResult
		self.keyboard = keyboard
	}
}

/// Holds one combination that the cheat sheet shows in addition to the rules.
struct Combo {
	let typed: String
	let letter: String
}

/// Holds a language with its rules and converts Latin text to its alphabet.
final class Layout {
	static let keyboards = ["AZERTY", "QWERTY", "QWERTZ"]
	static let fallback = "QWERTY"
	
	var name = ""
	var code = ""
	var filePath = ""
	var exactCase = false
	var combos: [Combo] = []
	var rules: [Rule] = []
	private(set) var keyboard = ""
	private(set) var effectiveRules: [Rule] = []
	
	private var map: [String: Rule] = [:]
	private var prefixes = Set<String>()
	private var maxLen = 1
	private var variants: [String: Layout] = [:]
	
	var fileName: String { (filePath as NSString).lastPathComponent }
	
	/// Makes the letters of a text small and leaves the other characters as they are.
	///
	/// - Parameter s: Text to change.
	/// - Returns: Text with small letters.
	static func norm(_ s: String) -> String {
		var out = ""
		for c in s { out += (c.isLetter) ? c.lowercased() : String(c) }
		return out
	}
	
	/// Finds the section of rules that belongs to a keyboard.
	///
	/// - Parameter keyboard: Kind of keyboard.
	/// - Returns: The same kind when the language has rules for it, otherwise QWERTY.
	func sectionFor(_ keyboard: String) -> String {
		if !keyboard.isEmpty && rules.contains(where: { $0.keyboard == keyboard }){ return keyboard }
		return Layout.fallback
	}
	
	/// Gives this language with the rules for a keyboard. Each variant is made once and kept.
	///
	/// - Parameter keyboard: Kind of keyboard. An unknown kind gets the rules for QWERTY.
	/// - Returns: Variant of the language for the keyboard.
	func forKeyboard(_ keyboard: String) -> Layout {
		let kb = (Layout.keyboards.contains(keyboard)) ? keyboard : ""
		if let v = variants[kb] { return v }
		let v = Layout()
		v.name = name
		v.code = code
		v.filePath = filePath
		v.exactCase = exactCase
		v.keyboard = kb
		v.rules = rules
		v.combos = combos
		v.rebuild()
		variants[kb] = v
		return v
	}
	
	/// Prepares the rules for typing: the ones for the current keyboard come before the common ones, and only the first rule for each combination counts.
	func rebuild(){
		variants = [:]
		let section = sectionFor(keyboard)
		var list = rules.filter { $0.keyboard == section }
		list += rules.filter { $0.keyboard.isEmpty }
		map = [:]
		prefixes = []
		maxLen = 1
		var kept: [Rule] = []
		for r in list where !r.source.isEmpty && !r.result.isEmpty {
			let k = key(r.source)
			if map[k] != nil { continue }
			map[k] = r
			kept.append(r)
			for i in 1...k.count { prefixes.insert(String(k.prefix(i))) }
			maxLen = max(maxLen, k.count)
		}
		effectiveRules = kept
	}
	
	/// Gives the form in which a combination is looked up.
	///
	/// - Parameter s: Combination.
	/// - Returns: The same text when case matters in this language, otherwise the text in small letters.
	private func key(_ s: String) -> String { (exactCase) ? s : Layout.norm(s) }
	
	/// Undoes the effect of Caps Lock when case matters in this language, so that a key gives the same letter with Caps Lock on and off.
	///
	/// - Parameters:
	///   - s: Typed text.
	///   - capsLock: Whether Caps Lock is on.
	/// - Returns: The text as it would be without Caps Lock, or the same text when case does not matter.
	private func withoutCaps(_ s: String, _ capsLock: Bool) -> String {
		guard exactCase && capsLock else { return s }
		return s.map { ($0.isUppercase) ? $0.lowercased() : $0.uppercased() }.joined()
	}
	
	/// Tells whether a rule starts with the typed text or equals it.
	///
	/// - Parameters:
	///   - src: Typed text.
	///   - capsLock: Whether Caps Lock is on.
	/// - Returns: True when the text is, or can still become, a combination.
	func isPrefix(_ src: String, capsLock: Bool = false) -> Bool {
		prefixes.contains(key(withoutCaps(src, capsLock))) || (exactCase && prefixes.contains(Layout.norm(src)))
	}
	
	/// Finds the rule for a complete combination. When case matters and there is no exact match, the lower-case rule is used.
	///
	/// - Parameters:
	///   - src: Typed combination.
	///   - capsLock: Whether Caps Lock is on.
	/// - Returns: The rule, or nil when there is none.
	func find(_ src: String, capsLock: Bool = false) -> Rule? {
		if let r = map[key(withoutCaps(src, capsLock))] { return r }
		if exactCase, let r = map[Layout.norm(src)] { return r }
		return nil
	}
	
	/// Converts Latin text to the alphabet of this language, always taking the longest matching combination.
	///
	/// - Parameters:
	///   - src: Text to convert.
	///   - capsLock: Whether Caps Lock is on. It also gives capitals for combinations that start with a sign, and does not change the letters when case matters.
	/// - Returns: The converted text; characters without a rule stay as they are.
	func translate(_ src: String, capsLock: Bool = false) -> String {
		let chars = Array(src)
		var out = ""
		var i = 0
		while i < chars.count {
			var matched = false
			var len = min(maxLen, chars.count - i)
			while len >= 1 {
				let piece = String(chars[i..<(i + len)])
				if let rule = find(piece, capsLock: capsLock){
					out += (exactCase) ? rule.result : Layout.applyCase(rule.result, piece, capsLock)
					i += len
					matched = true
					break
				}
				len -= 1
			}
			if !matched {
				out.append(chars[i])
				i += 1
			}
		}
		return out
	}
	
	/// Gives a letter the case of the combination that was typed for it. The Armenian և has no capital of its own and becomes Եվ or ԵՎ, and the palochka Ӏ stays a capital, as it is written in every word.
	///
	/// - Parameters:
	///   - result: Letter or letters from the rule.
	///   - piece: Combination as it was typed.
	///   - capsLock: Whether Caps Lock is on. It makes all letters of the result capitals when a single key gives several letters, and changes the case when the combination starts with a sign.
	/// - Returns: The result in the matching case.
	static func applyCase(_ result: String, _ piece: String, _ capsLock: Bool) -> String {
		guard let first = piece.first, !result.isEmpty else { return result }
		if first.isLetter {
			if first.isUppercase {
				let allUpper = (piece.count > 1 || capsLock) && piece.allSatisfy { !$0.isLetter || $0.isUppercase }
				if result == "և" { return(allUpper) ? "ԵՎ" : "Եվ" }
				return(allUpper) ? result.uppercased() : result.prefix(1).uppercased() + result.dropFirst()
			}
			return result
		}
		if capsLock && result.count == 1 && result != "Ӏ", let r = result.first, r.isLetter {
			return(r.isUppercase) ? result.lowercased() : result.uppercased()
		}
		return result
	}
	
	/// Loads a language from an .lzu file. Lines that are not valid rules are skipped, a result may contain spaces, and text after // at the end of a rule is ignored.
	///
	/// - Parameter path: Path of the file.
	/// - Returns: The loaded language, or nil when the file cannot be read.
	static func load(_ path: String) -> Layout? {
		guard var text = try? String(contentsOfFile: path, encoding: .utf8) else { return nil }
		if text.hasPrefix("\u{FEFF}"){ text.removeFirst() }
		let layout = Layout()
		layout.filePath = path
		var section = ""
		for raw in text.components(separatedBy: .newlines){
			let line = raw.trimmingCharacters(in: .whitespaces)
			if line.isEmpty || line.hasPrefix("//"){ continue }
			if let v = header(line, "#Name "){ layout.name = v; continue }
			if let v = header(line, "#Code "){ layout.code = v; continue }
			if let v = header(line, "#Case "){ layout.exactCase = v.lowercased() == "exact"; continue }
			if let v = header(line, "#Combos "){
				for pair in v.split(whereSeparator: { $0.isWhitespace }){
					guard let at = pair.firstIndex(of: "="), at != pair.startIndex, pair.index(after: at) != pair.endIndex else { continue }
					layout.combos.append(Combo(typed: String(pair[..<at]), letter: String(pair[pair.index(after: at)...])))
				}
				continue
			}
			if line.count > 2 && line.hasPrefix("[") && line.hasSuffix("]"){
				let name = String(line.dropFirst().dropLast()).trimmingCharacters(in: .whitespaces).uppercased()
				section = (keyboards.contains(name)) ? name : ""
				continue
			}
			let parts = line.split(whereSeparator: { $0.isWhitespace }).map(String.init)
			if parts.count < 3 || parts[1] != "=" { continue }
			let rest = parts[3...].prefix { !$0.hasPrefix("//") }
			let result = ([parts[2]] + rest.prefix { $0 != "|" }).joined(separator: " ")
			let escape = rest.drop { $0 != "|" }.dropFirst().joined(separator: " ")
			layout.rules.append(Rule(source: parts[0], result: result, escapeResult: (escape.isEmpty) ? nil : escape, keyboard: section))
		}
		if layout.name.trimmingCharacters(in: .whitespaces).isEmpty {
			layout.name = ((path as NSString).lastPathComponent as NSString).deletingPathExtension
		}
		if layout.code.trimmingCharacters(in: .whitespaces).isEmpty {
			layout.code = String(layout.name.filter { $0.isLetter }.prefix(2)).uppercased()
		}
		layout.rebuild()
		return layout
	}
	
	/// Reads the value of a heading line, such as the name of the language.
	///
	/// - Parameters:
	///   - line: Line of the file.
	///   - prefix: Start of the heading, in which case does not matter.
	/// - Returns: Text after the heading, or nil when the line does not start with it.
	private static func header(_ line: String, _ prefix: String) -> String? {
		guard line.count >= prefix.count, String(line.prefix(prefix.count)).lowercased() == prefix.lowercased() else { return nil }
		return String(line.dropFirst(prefix.count)).trimmingCharacters(in: .whitespaces)
	}
}