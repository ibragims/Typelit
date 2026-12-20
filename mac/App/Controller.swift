import Cocoa
import InputMethodKit
import Carbon

@objc(TypelitController)
final class TypelitController: IMKInputController {
    private let engine = TypingEngine()
    private var modeId = ""
    private var keyboard = "QWERTY"
    private let notFound = NSRange(location: NSNotFound, length: 0)

    override init!(server: IMKServer!, delegate: Any!, client inputClient: Any!) {
        super.init(server: server, delegate: delegate, client: inputClient)
        engine.learn = { [weak self] word in
            guard let self = self, let layout = self.engine.layout else { return }
            Languages.shared.learn(word, file: layout.fileName)
            self.engine.learned = Languages.shared.learned(layout.fileName)
        }
    }

    override func recognizedEvents(_ sender: Any!) -> Int {
        Int(NSEvent.EventTypeMask([.keyDown, .leftMouseDown, .rightMouseDown]).rawValue)
    }

    override func activateServer(_ sender: Any!) {
        super.activateServer(sender)
        keyboard = Keyboard.kind()
        if let id = Languages.currentModeId() { modeId = id }
        prepareLayout(force: true)
    }

    override func deactivateServer(_ sender: Any!) {
        if let client = sender as? IMKTextInput { commit(client) } else { engine.reset() }
        super.deactivateServer(sender)
    }

    override func setValue(_ value: Any!, forTag tag: Int, client sender: Any!) {
        guard let id = value as? String, id.hasPrefix(Languages.modePrefix) else { return }
        if let client = sender as? IMKTextInput { commit(client) }
        modeId = id
        keyboard = Keyboard.kind()
        prepareLayout(force: true)
    }

    override func commitComposition(_ sender: Any!) {
        if let client = sender as? IMKTextInput { commit(client) } else { engine.reset() }
    }

    override func handle(_ event: NSEvent!, client sender: Any!) -> Bool {
        guard let event = event, let client = sender as? IMKTextInput else { return false }
        if event.type != .keyDown {
            commit(client)
            return false
        }
        prepareLayout(force: false)
        guard engine.layout != nil else { return false }

        let flags = event.modifierFlags.intersection(.deviceIndependentFlagsMask)
        if flags.contains(.command) || flags.contains(.control) {
            commit(client)
            return false
        }

        if event.keyCode == UInt16(kVK_Escape) {
            let a = engine.onEscape()
            guard a.swallow else { return false }
            client.insertText(keyboard == "AZERTY" ? KeyMap.back(a.text) : a.text, replacementRange: notFound)
            return true
        }

        guard let chars = event.characters, chars.count == 1, let typed = chars.first, isText(typed) else {
            commit(client)
            return false
        }

        let c = keyboard == "AZERTY" ? (KeyMap.azerty(String(typed)).first ?? typed) : typed
        let oldSrc = engine.pendingSource
        let oldOut = engine.pendingOutput
        let a = engine.onChar(c, capsLock: flags.contains(.capsLock))

        if !a.swallow {
            if oldOut.isEmpty { return false }
            client.insertText(oldOut + String(typed), replacementRange: notFound)
            return true
        }

        if oldSrc.isEmpty || engine.pendingSource != oldSrc + String(c) {
            if !oldOut.isEmpty { client.insertText(oldOut, replacementRange: notFound) }
        }
        mark(client, engine.pendingOutput)
        return true
    }

    override func menu() -> NSMenu! {
        let m = NSMenu()
        add(m, "Cheat sheet", #selector(showCheatSheet(_:)))
        add(m, "Open languages folder", #selector(openFolder(_:)))
        add(m, "Reload languages", #selector(reloadLanguages(_:)))
        m.addItem(.separator())
        add(m, "About Typelit", #selector(showAbout(_:)))
        return m
    }

    @objc func showCheatSheet(_ sender: Any?) {
        prepareLayout(force: true)
        guard let layout = engine.layout else { return }
        CheatSheet.show(layout, macAzerty: keyboard == "AZERTY")
    }

    @objc func openFolder(_ sender: Any?) {
        NSWorkspace.shared.open(Languages.shared.userDir)
    }

    @objc func reloadLanguages(_ sender: Any?) {
        Languages.shared.reload()
        engine.setLayout(nil)
        prepareLayout(force: true)
    }

    @objc func showAbout(_ sender: Any?) {
        NSApp.activate(ignoringOtherApps: true)
        NSApp.orderFrontStandardAboutPanel(options: [
            .credits: NSAttributedString(string: "Transliteration: type in Latin letters, get Cyrillic, Georgian, Armenian or Greek.")
        ])
    }

    private func add(_ menu: NSMenu, _ title: String, _ action: Selector) {
        let item = NSMenuItem(title: title, action: action, keyEquivalent: "")
        item.target = self
        menu.addItem(item)
    }

    private func prepareLayout(force: Bool) {
        if !force && engine.layout != nil { return }
        if modeId.isEmpty, let id = Languages.currentModeId() { modeId = id }
        guard let base = Languages.shared.layout(forMode: modeId) else {
            engine.setLayout(nil)
            return
        }
        let layout = base.forKeyboard(keyboard)
        if layout !== engine.layout {
            engine.setLayout(layout)
            engine.learned = Languages.shared.learned(layout.fileName)
        }
    }

    private func isText(_ c: Character) -> Bool {
        guard let s = c.unicodeScalars.first else { return false }
        if s.value < 0x20 || s.value == 0x7F { return false }
        if (0xF700...0xF8FF).contains(s.value) { return false }
        return true
    }

    private func mark(_ client: IMKTextInput, _ text: String) {
        client.setMarkedText(text, selectionRange: NSRange(location: text.utf16.count, length: 0), replacementRange: notFound)
    }

    private func commit(_ client: IMKTextInput) {
        let out = engine.pendingOutput
        engine.reset()
        if !out.isEmpty { client.insertText(out, replacementRange: notFound) }
    }
}
