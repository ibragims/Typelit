import Foundation

/// Describes how the text changes after a key: how many characters go and what is written instead.
struct EngineAction {
	let swallow: Bool
	let backspaces: Int
	let text: String
	
	static let pass = EngineAction(swallow: false, backspaces: 0, text: "")
}

/// Converts typed characters one by one and keeps the combination that is not finished yet.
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
	
	/// Sets the language. Another language drops the unfinished combination.
	///
	/// - Parameter layout: Language to use, or nil for none.
	func setLayout(_ layout: Layout?){
		if layout !== self.layout { reset() }
		self.layout = layout
	}
	
	/// Forgets the unfinished combination and the start of the word.
	func reset(){
		src = ""
		out = ""
		before = ""
	}
	
	/// Tells whether the user undid this combination in the same word before.
	///
	/// - Parameter s: Typed combination.
	/// - Returns: True when the word is learned and the combination must not be made.
	private func blocked(_ s: String) -> Bool {
		!learned.isEmpty && learned.contains((before + s).lowercased())
	}
	
	/// Handles a typed character: extends the unfinished combination, starts a new one or lets the character through.
	///
	/// - Parameters:
	///   - c: Typed character.
	///   - capsLock: Whether Caps Lock is on.
	/// - Returns: The change to make in the active window.
	func onChar(_ c: Character, capsLock: Bool) -> EngineAction {
		guard let layout = layout else {
			reset()
			return .pass
		}
		caps = capsLock
		let one = String(c)
		let s2 = src + one
		if !src.isEmpty && layout.isPrefix(s2, capsLock: capsLock) && !blocked(s2){ return replace(s2) }
		
		let carried = (c.isLetter || layout.isPrefix(one, capsLock: capsLock)) ? before + src : ""
		reset()
		before = carried
		if !layout.isPrefix(one, capsLock: capsLock){
			before = (c.isLetter) ? before + one : ""
			return .pass
		}
		return replace(one)
	}
	
	/// Converts the longer combination and finds what has to change in the text that is already there.
	///
	/// - Parameter newSrc: Combination with the new character.
	/// - Returns: The change to make in the active window.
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
	
	/// Handles Escape: undoes the unfinished combination. A single key gives the text that its rule sets for Escape, or else the key itself, and the letters of a longer combination are converted one by one and reported as learned.
	///
	/// - Returns: The change to make in the active window, or no change when there is nothing to undo.
	func onEscape() -> EngineAction {
		guard let layout = layout, !src.isEmpty else {
			reset()
			return .pass
		}
		let text: String
		if src.count == 1 {
			text = layout.find(src, capsLock: caps)?.escapeResult ?? src
		}
		else
		{
			text = src.map { layout.translate(String($0), capsLock: caps) }.joined()
			learn?((before + src).lowercased())
		}
		let action = EngineAction(swallow: true, backspaces: out.count, text: text)
		reset()
		return action
	}
}