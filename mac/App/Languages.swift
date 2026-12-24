import Foundation
import Carbon

final class Languages {
    static let shared = Languages()
    static let bundleId = Bundle.main.bundleIdentifier ?? "com.ibragims.inputmethod.Typelit"
    static var modePrefix: String { bundleId + "." }

    let baseDir: URL
    let userDir: URL
    private var cache: [String: Layout] = [:]
    private var learnedCache: [String: Set<String>] = [:]

    private init() {
        let support = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0]
        baseDir = support.appendingPathComponent("Typelit", isDirectory: true)
        userDir = baseDir.appendingPathComponent("Layouts", isDirectory: true)
        try? FileManager.default.createDirectory(at: userDir, withIntermediateDirectories: true)
        prepareBundled()
    }

    /// Copies the bundled languages that the user does not have yet to the languages folder and replaces the ones that are unchanged copies of an older release. A file that the user has edited is left alone.
    private func prepareBundled() {
        guard let bundled = Bundle.main.resourceURL?.appendingPathComponent("Layouts"),
              let files = try? FileManager.default.contentsOfDirectory(at: bundled, includingPropertiesForKeys: nil) else { return }
        for f in files where f.pathExtension == "lzu" {
            let dest = userDir.appendingPathComponent(f.lastPathComponent)
            if FileManager.default.fileExists(atPath: dest.path) {
                guard let current = try? String(contentsOf: dest, encoding: .utf8), BundledLanguages.isOutdated(current) else { continue }
            }
            try? Data(contentsOf: f).write(to: dest, options: .atomic)
        }
    }

    static func currentModeId() -> String? {
        guard let src = TISCopyCurrentKeyboardInputSource()?.takeRetainedValue(),
              let p = TISGetInputSourceProperty(src, kTISPropertyInputSourceID) else { return nil }
        let id = Unmanaged<CFString>.fromOpaque(p).takeUnretainedValue() as String
        return id.hasPrefix(modePrefix) ? id : nil
    }

    func layout(forMode id: String) -> Layout? {
        guard id.hasPrefix(Languages.modePrefix) else { return nil }
        let file = String(id.dropFirst(Languages.modePrefix.count)) + ".lzu"
        if let l = cache[file] { return l }
        prepareBundled()
        let user = userDir.appendingPathComponent(file).path
        let bundled = Bundle.main.resourceURL?.appendingPathComponent("Layouts").appendingPathComponent(file).path
        let path = FileManager.default.fileExists(atPath: user) ? user : bundled
        guard let p = path, let l = Layout.load(p) else { return nil }
        cache[file] = l
        return l
    }

    func reload() {
        cache = [:]
        learnedCache = [:]
    }

    private func learnedFile(_ file: String) -> URL {
        baseDir.appendingPathComponent("learned-" + (file as NSString).deletingPathExtension + ".txt")
    }

    func learned(_ file: String) -> Set<String> {
        if let s = learnedCache[file] { return s }
        let text = (try? String(contentsOf: learnedFile(file), encoding: .utf8)) ?? ""
        let s = Set(text.split(whereSeparator: \.isNewline).map { $0.lowercased() })
        learnedCache[file] = s
        return s
    }

    func learn(_ word: String, file: String) {
        var s = learned(file)
        guard s.insert(word.lowercased()).inserted else { return }
        learnedCache[file] = s
        try? s.sorted().joined(separator: "\n").write(to: learnedFile(file), atomically: true, encoding: .utf8)
    }
}

enum Keyboard {
    static func kind() -> String {
        guard let src = TISCopyCurrentASCIICapableKeyboardLayoutInputSource()?.takeRetainedValue(),
              let p = TISGetInputSourceProperty(src, kTISPropertyUnicodeKeyLayoutData) else { return "QWERTY" }
        let data = Unmanaged<CFData>.fromOpaque(p).takeUnretainedValue()
        guard let bytes = CFDataGetBytePtr(data) else { return "QWERTY" }
        let layout = UnsafeRawPointer(bytes).assumingMemoryBound(to: UCKeyboardLayout.self)
        func letter(_ code: Int) -> String {
            var dead: UInt32 = 0
            var length = 0
            var buffer = [UniChar](repeating: 0, count: 4)
            let status = UCKeyTranslate(layout, UInt16(code), UInt16(kUCKeyActionDown), 0, UInt32(LMGetKbdType()),
                                        OptionBits(kUCKeyTranslateNoDeadKeysMask), &dead, 4, &length, &buffer)
            return status == noErr ? String(utf16CodeUnits: buffer, count: length).lowercased() : ""
        }
        if letter(kVK_ANSI_Q) == "a" { return "AZERTY" }
        if letter(kVK_ANSI_Y) == "z" { return "QWERTZ" }
        return "QWERTY"
    }
}

enum Installer {
    static func register(_ wanted: [String]) {
        let status = TISRegisterInputSource(Bundle.main.bundleURL as CFURL)
        print(status == noErr ? "Typelit registered." : "Register failed: \(status)")
        guard !wanted.isEmpty else { return }
        let filter = [kTISPropertyBundleID as String: Languages.bundleId] as CFDictionary
        guard let list = TISCreateInputSourceList(filter, true)?.takeRetainedValue() as NSArray? as? [TISInputSource] else { return }
        for src in list {
            guard let p = TISGetInputSourceProperty(src, kTISPropertyInputSourceID) else { continue }
            let id = Unmanaged<CFString>.fromOpaque(p).takeUnretainedValue() as String
            guard id.hasPrefix(Languages.modePrefix) else { continue }
            let name = String(id.dropFirst(Languages.modePrefix.count))
            if wanted.contains(name) || wanted.contains("all") {
                let r = TISEnableInputSource(src)
                print(r == noErr ? "Enabled \(name)" : "Could not enable \(name): \(r)")
            }
        }
    }
}
