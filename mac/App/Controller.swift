import Cocoa
import InputMethodKit
import Carbon

/// Connects one text input of an app with the typing engine: passes the typed keys to the engine and puts the converted text in the app.
@objc(TypelitController)
final class TypelitController: IMKInputController {
	private let engine = TypingEngine()
	private var modeId = ""
	private var keyboard = "QWERTY"
	private let notFound = NSRange(location: NSNotFound, length: 0)
	
	/// Creates the controller and lets the engine save the words that Escape teaches it.
	///
	/// - Parameters:
	///   - server: Server that the controller belongs to.
	///   - delegate: Delegate of the controller.
	///   - inputClient: Text input that the controller serves.
	override init!(server: IMKServer!, delegate: Any!, client inputClient: Any!){
		super.init(server: server, delegate: delegate, client: inputClient)
		engine.learn = { [weak self] word in
			guard let self = self, let layout = self.engine.layout else { return }
			Languages.shared.learn(word, file: layout.fileName)
			self.engine.learned = Languages.shared.learned(layout.fileName)
		}
	}
	
	/// Tells the system which events the controller wants to receive.
	///
	/// - Parameter sender: Text input of the active app.
	/// - Returns: Mask for key presses and clicks of the left and right mouse buttons.
	override func recognizedEvents(_ sender: Any!) -> Int {
		Int(NSEvent.EventTypeMask([.keyDown, .leftMouseDown, .rightMouseDown]).rawValue)
	}
	
	/// Prepares the language and the keyboard when a text input becomes active.
	///
	/// - Parameter sender: Text input that became active.
	override func activateServer(_ sender: Any!){
		super.activateServer(sender)
		keyboard = Keyboard.kind()
		if let id = Languages.currentModeId(){ modeId = id }
		prepareLayout(force: true)
	}
	
	/// Puts the unfinished combination in the text when a text input stops being active.
	///
	/// - Parameter sender: Text input that is left.
	override func deactivateServer(_ sender: Any!){
		if let client = sender as? IMKTextInput {
			commit(client)
		}
		else
		{
			engine.reset()
		}
		super.deactivateServer(sender)
	}
	
	/// Changes the language when the user picks another Typelit input mode. Other values are ignored.
	///
	/// - Parameters:
	///   - value: Identifier of the input mode.
	///   - tag: Tag of the value.
	///   - sender: Text input of the active app.
	override func setValue(_ value: Any!, forTag tag: Int, client sender: Any!){
		guard let id = value as? String, id.hasPrefix(Languages.modePrefix) else { return }
		if let client = sender as? IMKTextInput { commit(client) }
		modeId = id
		keyboard = Keyboard.kind()
		prepareLayout(force: true)
	}
	
	/// Puts the unfinished combination in the text when the system asks for it.
	///
	/// - Parameter sender: Text input of the active app.
	override func commitComposition(_ sender: Any!){
		if let client = sender as? IMKTextInput {
			commit(client)
		}
		else
		{
			engine.reset()
		}
	}
	
	/// Handles a key press or a mouse click in the active app. Shortcuts and the numeric keypad only end the unfinished combination, so that digits typed there stay digits.
	///
	/// - Parameters:
	///   - event: Event to handle.
	///   - sender: Text input of the active app.
	/// - Returns: True when the event must not reach the app.
	override func handle(_ event: NSEvent!, client sender: Any!) -> Bool {
		guard let event = event, let client = sender as? IMKTextInput else { return false }
		if event.type != .keyDown {
			commit(client)
			return false
		}
		prepareLayout(force: false)
		guard let layout = engine.layout else { return false }
		
		let flags = event.modifierFlags.intersection(.deviceIndependentFlagsMask)
		if flags.contains(.command) || flags.contains(.control) || flags.contains(.numericPad){
			commit(client)
			return false
		}
		
		if event.keyCode == UInt16(kVK_Escape){
			let a = engine.onEscape()
			guard a.swallow else { return false }
			client.insertText((keyboard == "AZERTY") ? KeyMap.back(a.text) : a.text, replacementRange: notFound)
			return true
		}
		
		guard let chars = event.characters, chars.count == 1, let typed = chars.first, isText(typed) else {
			commit(client)
			return false
		}
		
		let capsLock = flags.contains(.capsLock)
		let key = (keyboard == "AZERTY") ? (KeyMap.azerty(String(typed)).first ?? typed) : typed
		let c = (layout.exactCase) ? KeyMap.shiftUndoesCaps(key, capsLock: capsLock, shift: flags.contains(.shift)) : key
		let oldSrc = engine.pendingSource
		let oldOut = engine.pendingOutput
		let a = engine.onChar(c, capsLock: capsLock)
		
		if !a.swallow {
			if oldOut.isEmpty { return false }
			client.insertText(oldOut + String(typed), replacementRange: notFound)
			return true
		}
		
		if oldSrc.isEmpty || engine.pendingSource != oldSrc + String(c){
			if !oldOut.isEmpty { client.insertText(oldOut, replacementRange: notFound) }
		}
		mark(client, engine.pendingOutput)
		return true
	}
	
	/// Builds the Typelit commands of the input menu.
	///
	/// - Returns: Menu with the commands.
	override func menu() -> NSMenu! {
		let m = NSMenu()
		add(m, "Cheat sheet", #selector(showCheatSheet(_:)))
		add(m, "Open languages folder", #selector(openFolder(_:)))
		add(m, "Reload languages", #selector(reloadLanguages(_:)))
		m.addItem(.separator())
		add(m, "About Typelit", #selector(showAbout(_:)))
		return m
	}
	
	/// Opens the cheat sheet of the current language.
	///
	/// - Parameter sender: Menu item that was chosen.
	@objc func showCheatSheet(_ sender: Any?){
		prepareLayout(force: true)
		guard let layout = engine.layout else { return }
		CheatSheet.show(layout, macAzerty: keyboard == "AZERTY")
	}
	
	/// Opens the folder with the languages of the user in Finder.
	///
	/// - Parameter sender: Menu item that was chosen.
	@objc func openFolder(_ sender: Any?){
		NSWorkspace.shared.open(Languages.shared.userDir)
	}
	
	/// Reads the languages and the learned words from the disk again.
	///
	/// - Parameter sender: Menu item that was chosen.
	@objc func reloadLanguages(_ sender: Any?){
		Languages.shared.reload()
		engine.setLayout(nil)
		prepareLayout(force: true)
	}
	
	/// Opens the window with information about Typelit.
	///
	/// - Parameter sender: Menu item that was chosen.
	@objc func showAbout(_ sender: Any?){
		NSApp.activate(ignoringOtherApps: true)
		NSApp.orderFrontStandardAboutPanel(options: [
			.credits: NSAttributedString(string: "Transliteration: type in Latin letters, get Cyrillic, Georgian, Armenian or Greek.")
		])
	}
	
	/// Adds a command of this controller to a menu.
	///
	/// - Parameters:
	///   - menu: Menu to extend.
	///   - title: Text of the command.
	///   - action: Method that the command calls.
	private func add(_ menu: NSMenu, _ title: String, _ action: Selector){
		let item = NSMenuItem(title: title, action: action, keyEquivalent: "")
		item.target = self
		menu.addItem(item)
	}
	
	/// Gives the engine the language of the current input mode and the words learned for it, including the ones learned in other apps meanwhile.
	///
	/// - Parameter force: Whether to look again when the engine already has a language.
	private func prepareLayout(force: Bool){
		if !force && engine.layout != nil { return }
		if modeId.isEmpty, let id = Languages.currentModeId(){ modeId = id }
		guard let base = Languages.shared.layout(forMode: modeId) else {
			engine.setLayout(nil)
			return
		}
		let layout = base.forKeyboard(keyboard)
		engine.setLayout(layout)
		engine.learned = Languages.shared.learned(layout.fileName)
	}
	
	/// Tells whether a character is text and not a control character or a function key.
	///
	/// - Parameter c: Character to check.
	/// - Returns: True when the character can stand in a text.
	private func isText(_ c: Character) -> Bool {
		guard let s = c.unicodeScalars.first else { return false }
		if s.value < 0x20 || s.value == 0x7F { return false }
		if(0xF700...0xF8FF).contains(s.value){ return false }
		return true
	}
	
	/// Shows the unfinished combination in the text as marked text, with the cursor at its end.
	///
	/// - Parameters:
	///   - client: Text input of the active app.
	///   - text: Converted text of the combination.
	private func mark(_ client: IMKTextInput, _ text: String){
		client.setMarkedText(text, selectionRange: NSRange(location: text.utf16.count, length: 0), replacementRange: notFound)
	}
	
	/// Ends the unfinished combination and puts its converted text in the app.
	///
	/// - Parameter client: Text input of the active app.
	private func commit(_ client: IMKTextInput){
		let out = engine.pendingOutput
		engine.reset()
		if !out.isEmpty { client.insertText(out, replacementRange: notFound) }
	}
}