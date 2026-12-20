import Foundation

struct EngineAction {
    let swallow: Bool
    let backspaces: Int
    let text: String

    static let pass = EngineAction(swallow: false, backspaces: 0, text: "")
}

final class TypingEngine {
    private var src = ""
    private var out = ""
    private var before = ""
    private var caps = false

    var learned = Set<String>()
    var learn: ((String) -> Void)?

    private(set) var layout: Layout?
    var pendingSource: String { src }
    var pendingOutput: String { out }

    func setLayout(_ layout: Layout?) {
        if layout !== self.layout { reset() }
        self.layout = layout
    }

    func reset() {
        src = ""
        out = ""
        before = ""
    }

    private func blocked(_ s: String) -> Bool {
        !learned.isEmpty && learned.contains((before + s).lowercased())
    }

    func onChar(_ c: Character, capsLock: Bool) -> EngineAction {
        guard let layout = layout else {
            reset()
            return .pass
        }
        caps = capsLock
        let one = String(c)
        let s2 = src + one
        if !src.isEmpty && layout.isPrefix(s2) && !blocked(s2) { return replace(s2) }

        let carried = c.isLetter || layout.isPrefix(one) ? before + src : ""
        reset()
        before = carried
        if !layout.isPrefix(one) {
            before = c.isLetter ? before + one : ""
            return .pass
        }
        return replace(one)
    }

    private func replace(_ newSrc: String) -> EngineAction {
        let newOut = layout!.translate(newSrc, capsLock: caps)
        let old = Array(out)
        let new = Array(newOut)
        var common = 0
        while common < old.count && common < new.count && old[common] == new[common] { common += 1 }
        let action = EngineAction(swallow: true, backspaces: old.count - common, text: String(new[common...]))
        src = newSrc
        out = newOut
        return action
    }

    func onEscape() -> EngineAction {
        guard let layout = layout, !src.isEmpty else {
            reset()
            return .pass
        }
        let text: String
        if src.count == 1 {
            text = layout.find(src)?.escapeResult ?? src
        } else {
            text = src.map { layout.translate(String($0), capsLock: caps) }.joined()
            learn?((before + src).lowercased())
        }
        let action = EngineAction(swallow: true, backspaces: out.count, text: text)
        reset()
        return action
    }
}
