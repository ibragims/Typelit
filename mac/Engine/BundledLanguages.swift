import CryptoKit
import Foundation

/// Recognizes language files that are unchanged copies of an older release and may be replaced.
enum BundledLanguages {
    private static let outdated: Set<String> = [
        "f0a0a13ca77afec89ae75b4dbc3cfcda11298864fe962d964a038892ebb5e4e2",
        "e0133f1aa3fad4c2c9c9dc6ad5bfbed95a338a6d84089bcff3b4e925308a794a",
    ]

    /// Tells whether the text of a language file is an older release that the user has not edited. When a bundled language changes, the fingerprint of its previous version belongs in the list of outdated ones, here and in the Windows version.
    ///
    /// - Parameter text: Text of the file.
    /// - Returns: True when the SHA-256 of the text, regardless of the kind of line endings, is in the list.
    static func isOutdated(_ text: String) -> Bool {
        let plain = (text.hasPrefix("\u{FEFF}")) ? String(text.dropFirst()) : text
        let hash = SHA256.hash(data: Data(plain.replacingOccurrences(of: "\r\n", with: "\n").utf8))
        return outdated.contains(hash.map { String(format: "%02x", $0) }.joined())
    }
}