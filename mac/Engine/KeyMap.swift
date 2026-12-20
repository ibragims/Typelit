import Foundation

enum KeyMap {
    private static let toPc: [Character: Character] = ["@": "²", "#": "³"]
    private static let toMac: [Character: Character] = ["²": "@", "³": "#"]

    static func azerty(_ s: String) -> String { String(s.map { toPc[$0] ?? $0 }) }

    static func back(_ s: String) -> String { String(s.map { toMac[$0] ?? $0 }) }
}
