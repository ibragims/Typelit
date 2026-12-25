import Foundation
import Carbon

/// Keeps the languages and the learned words in the folder of the user and gives them to the input controllers.
final class Languages {
	static let shared = Languages()
	static let bundleId = Bundle.main.bundleIdentifier ?? "com.ibragims.inputmethod.Typelit"
	static var modePrefix: String { bundleId + "." }
	
	let baseDir: URL
	let userDir: URL
	private var cache: [String: Layout] = [:]
	private var learnedCache: [String: Set<String>] = [:]
	
	/// Finds the folders of the user, creates the languages folder and fills it with the bundled languages.
	private init(){
		let support = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0]
		baseDir = support.appendingPathComponent("Typelit", isDirectory: true)
		userDir = baseDir.appendingPathComponent("Layouts", isDirectory: true)
		try? FileManager.default.createDirectory(at: userDir, withIntermediateDirectories: true)
		prepareBundled()
	}
	
	/// Copies the bundled languages that the user does not have yet to the languages folder and replaces the ones that are unchanged copies of an older release. A file that the user has edited is left alone.
	private func prepareBundled(){
		guard let bundled = Bundle.main.resourceURL?.appendingPathComponent("Layouts"), let files = try? FileManager.default.contentsOfDirectory(at: bundled, includingPropertiesForKeys: nil) else { return }
		for f in files where f.pathExtension == "lzu" {
			let dest = userDir.appendingPathComponent(f.lastPathComponent)
			if FileManager.default.fileExists(atPath: dest.path){
				guard let current = try? String(contentsOf: dest, encoding: .utf8), BundledLanguages.isOutdated(current) else { continue }
			}
			try? Data(contentsOf: f).write(to: dest, options: .atomic)
		}
	}
	
	/// Finds the Typelit input mode that is chosen in the system.
	///
	/// - Returns: Identifier of the input mode, or nil when another input source is chosen.
	static func currentModeId() -> String? {
		guard let src = TISCopyCurrentKeyboardInputSource()?.takeRetainedValue(), let p = TISGetInputSourceProperty(src, kTISPropertyInputSourceID) else { return nil }
		let id = Unmanaged<CFString>.fromOpaque(p).takeUnretainedValue() as String
		return(id.hasPrefix(modePrefix)) ? id : nil
	}
	
	/// Gives the language of an input mode. The file in the folder of the user comes before the bundled one.
	///
	/// - Parameter id: Identifier of the input mode.
	/// - Returns: The language, or nil when the input mode is not from Typelit or its file cannot be read.
	func layout(forMode id: String) -> Layout? {
		guard id.hasPrefix(Languages.modePrefix) else { return nil }
		let file = String(id.dropFirst(Languages.modePrefix.count)) + ".lzu"
		if let l = cache[file] { return l }
		prepareBundled()
		let user = userDir.appendingPathComponent(file).path
		let bundled = Bundle.main.resourceURL?.appendingPathComponent("Layouts").appendingPathComponent(file).path
		let path = (FileManager.default.fileExists(atPath: user)) ? user : bundled
		guard let p = path, let l = Layout.load(p) else { return nil }
		cache[file] = l
		return l
	}
	
	/// Forgets the loaded languages and learned words, so that they are read from the disk again.
	func reload(){
		cache = [:]
		learnedCache = [:]
	}
	
	/// Gives the place of the file with the learned words of a language.
	///
	/// - Parameter file: File name of the language.
	/// - Returns: Address of the file, which may not exist yet.
	private func learnedFile(_ file: String) -> URL {
		baseDir.appendingPathComponent("learned-" + (file as NSString).deletingPathExtension + ".txt")
	}
	
	/// Gives the words in which the user undid a combination with Escape.
	///
	/// - Parameter file: File name of the language.
	/// - Returns: Learned words in small letters, or an empty set when there are none.
	func learned(_ file: String) -> Set<String> {
		if let s = learnedCache[file] { return s }
		let text = (try? String(contentsOf: learnedFile(file), encoding: .utf8)) ?? ""
		let s = Set(text.split(whereSeparator: \.isNewline).map { $0.lowercased() })
		learnedCache[file] = s
		return s
	}
	
	/// Remembers a word in which the user undid a combination with Escape and saves it to the disk.
	///
	/// - Parameters:
	///   - word: Word as it was typed.
	///   - file: File name of the language.
	func learn(_ word: String, file: String){
		var s = learned(file)
		guard s.insert(word.lowercased()).inserted else { return }
		learnedCache[file] = s
		try? s.sorted().joined(separator: "\n").write(to: learnedFile(file), atomically: true, encoding: .utf8)
	}
}

/// Recognizes the kind of the physical keyboard.
enum Keyboard {
	/// Tells the kind of the keyboard by the letters on its Q and Y keys.
	///
	/// - Returns: AZERTY or QWERTZ, otherwise QWERTY, also when the keyboard cannot be read.
	static func kind() -> String {
		guard let src = TISCopyCurrentASCIICapableKeyboardLayoutInputSource()?.takeRetainedValue(), let p = TISGetInputSourceProperty(src, kTISPropertyUnicodeKeyLayoutData) else { return "QWERTY" }
		let data = Unmanaged<CFData>.fromOpaque(p).takeUnretainedValue()
		guard let bytes = CFDataGetBytePtr(data) else { return "QWERTY" }
		let layout = UnsafeRawPointer(bytes).assumingMemoryBound(to: UCKeyboardLayout.self)
		/// Gives the letter of a key without modifier keys.
		///
		/// - Parameter code: Code of the key.
		/// - Returns: Small letter of the key, or an empty text when it cannot be found.
		func letter(_ code: Int) -> String {
			var dead: UInt32 = 0
			var length = 0
			var buffer = [UniChar](repeating: 0, count: 4)
			let status = UCKeyTranslate(layout, UInt16(code), UInt16(kUCKeyActionDown), 0, UInt32(LMGetKbdType()), OptionBits(kUCKeyTranslateNoDeadKeysMask), &dead, 4, &length, &buffer)
			return(status == noErr) ? String(utf16CodeUnits: buffer, count: length).lowercased() : ""
		}
		if letter(kVK_ANSI_Q) == "a" { return "AZERTY" }
		if letter(kVK_ANSI_Y) == "z" { return "QWERTZ" }
		return "QWERTY"
	}
}

/// Registers Typelit in the system from the command line.
enum Installer {
	/// Registers the input method, switches on the chosen languages and prints the result.
	///
	/// - Parameter wanted: File names of the languages without the extension, or "all" for every language. With an empty list no language is switched on.
	static func register(_ wanted: [String]){
		let status = TISRegisterInputSource(Bundle.main.bundleURL as CFURL)
		print((status == noErr) ? "Typelit registered." : "Register failed: \(status)")
		guard !wanted.isEmpty else { return }
		let filter = [kTISPropertyBundleID as String: Languages.bundleId] as CFDictionary
		guard let list = TISCreateInputSourceList(filter, true)?.takeRetainedValue() as NSArray? as? [TISInputSource] else { return }
		for src in list {
			guard let p = TISGetInputSourceProperty(src, kTISPropertyInputSourceID) else { continue }
			let id = Unmanaged<CFString>.fromOpaque(p).takeUnretainedValue() as String
			guard id.hasPrefix(Languages.modePrefix) else { continue }
			let name = String(id.dropFirst(Languages.modePrefix.count))
			if wanted.contains(name) || wanted.contains("all"){
				let r = TISEnableInputSource(src)
				print((r == noErr) ? "Enabled \(name)" : "Could not enable \(name): \(r)")
			}
		}
	}
}