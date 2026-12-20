import Foundation

final class Rule {
    let source: String
    let result: String
    let escapeResult: String?
    let keyboard: String

    init(source: String, result: String, escapeResult: String?, keyboard: String) {
        self.source = source
        self.result = result
        self.escapeResult = escapeResult
        self.keyboard = keyboard
    }
}

struct Combo {
    let typed: String
    let letter: String
}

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

    static func norm(_ s: String) -> String {
        var out = ""
        for c in s { out += c.isLetter ? c.lowercased() : String(c) }
        return out
    }

    func sectionFor(_ keyboard: String) -> String {
        if !keyboard.isEmpty && rules.contains(where: { $0.keyboard == keyboard }) { return keyboard }
        return Layout.fallback
    }

    func forKeyboard(_ keyboard: String) -> Layout {
        let kb = Layout.keyboards.contains(keyboard) ? keyboard : ""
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

    func rebuild() {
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

    private func key(_ s: String) -> String { exactCase ? s : Layout.norm(s) }

    func isPrefix(_ src: String) -> Bool {
        prefixes.contains(key(src)) || (exactCase && prefixes.contains(Layout.norm(src)))
    }

    func find(_ src: String) -> Rule? {
        if let r = map[key(src)] { return r }
        if exactCase, let r = map[Layout.norm(src)] { return r }
        return nil
    }

    func translate(_ src: String, capsLock: Bool = false) -> String {
        let chars = Array(src)
        var out = ""
        var i = 0
        while i < chars.count {
            var matched = false
            var len = min(maxLen, chars.count - i)
            while len >= 1 {
                let piece = String(chars[i..<(i + len)])
                if let rule = find(piece) {
                    out += exactCase ? rule.result : Layout.applyCase(rule.result, piece, capsLock)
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

    static func applyCase(_ result: String, _ piece: String, _ capsLock: Bool) -> String {
        guard let first = piece.first, !result.isEmpty else { return result }
        if first.isLetter {
            if first.isUppercase {
                let allUpper = piece.count > 1 && piece.allSatisfy { !$0.isLetter || $0.isUppercase }
                return allUpper ? result.uppercased() : result.prefix(1).uppercased() + result.dropFirst()
            }
            return result
        }
        if capsLock && result.count == 1, let r = result.first, r.isLetter {
            return r.isUppercase ? result.lowercased() : result.uppercased()
        }
        return result
    }

    static func load(_ path: String) -> Layout? {
        guard var text = try? String(contentsOfFile: path, encoding: .utf8) else { return nil }
        if text.hasPrefix("\u{FEFF}") { text.removeFirst() }
        let layout = Layout()
        layout.filePath = path
        var section = ""
        for raw in text.components(separatedBy: .newlines) {
            let line = raw.trimmingCharacters(in: .whitespaces)
            if line.isEmpty || line.hasPrefix("//") { continue }
            if let v = header(line, "#Name ") { layout.name = v; continue }
            if let v = header(line, "#Code ") { layout.code = v; continue }
            if let v = header(line, "#Case ") { layout.exactCase = v.lowercased() == "exact"; continue }
            if let v = header(line, "#Combos ") {
                for pair in v.split(whereSeparator: { $0.isWhitespace }) {
                    guard let at = pair.firstIndex(of: "="), at != pair.startIndex, pair.index(after: at) != pair.endIndex else { continue }
                    layout.combos.append(Combo(typed: String(pair[..<at]), letter: String(pair[pair.index(after: at)...])))
                }
                continue
            }
            if line.count > 2 && line.hasPrefix("[") && line.hasSuffix("]") {
                let name = String(line.dropFirst().dropLast()).trimmingCharacters(in: .whitespaces).uppercased()
                section = keyboards.contains(name) ? name : ""
                continue
            }
            let parts = line.split(whereSeparator: { $0.isWhitespace }).map(String.init)
            if parts.count < 3 || parts[1] != "=" { continue }
            let escape = parts.count >= 5 && parts[3] == "|" ? parts[4] : nil
            layout.rules.append(Rule(source: parts[0], result: parts[2], escapeResult: escape, keyboard: section))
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

    private static func header(_ line: String, _ prefix: String) -> String? {
        guard line.count >= prefix.count, String(line.prefix(prefix.count)).lowercased() == prefix.lowercased() else { return nil }
        return String(line.dropFirst(prefix.count)).trimmingCharacters(in: .whitespaces)
    }
}
