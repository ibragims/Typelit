import Foundation

/// Translates between the keys of a Mac keyboard and the keys that the rules of the languages expect.
enum KeyMap {
	private static let toPc: [Character: Character] = ["@": "²", "#": "³"]
	private static let toMac: [Character: Character] = ["²": "@", "³": "#"]
	
	/// Replaces the signs of a French Mac keyboard by the ones that a French PC keyboard has on the same key.
	///
	/// - Parameter s: Typed text.
	/// - Returns: Text as a PC keyboard would give it.
	static func azerty(_ s: String) -> String { String(s.map { toPc[$0] ?? $0 }) }
	
	/// Replaces the signs of a French PC keyboard by the ones that a French Mac keyboard has on the same key.
	///
	/// - Parameter s: Text with the signs of a PC keyboard.
	/// - Returns: Text with the signs of a Mac keyboard.
	static func back(_ s: String) -> String { String(s.map { toMac[$0] ?? $0 }) }
	
	/// Gives a letter typed with both Caps Lock and Shift its small form. macOS types a capital then, while the engine expects Shift to undo Caps Lock as on Windows.
	///
	/// - Parameters:
	///   - c: Typed character.
	///   - capsLock: Whether Caps Lock is on.
	///   - shift: Whether Shift is held.
	/// - Returns: The small letter when both are on, otherwise the same character.
	static func shiftUndoesCaps(_ c: Character, capsLock: Bool, shift: Bool) -> Character {
		(capsLock && shift) ? (c.lowercased().first ?? c) : c
	}
}