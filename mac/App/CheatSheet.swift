import Cocoa

/// Shows the window with the letters of a language and the keys that give them.
enum CheatSheet {
	private static var window: NSWindow?
	
	/// Collects the letters of a language with the keys that give them, first from the rules and then from the combinations of the language.
	///
	/// - Parameters:
	///   - layout: Language to show.
	///   - macAzerty: Whether to show the keys as they are printed on a French Mac keyboard.
	/// - Returns: One line for each letter, with its keys in one text.
	static func lines(_ layout: Layout, macAzerty: Bool) -> [(letter: String, keys: String)] {
		var order: [String] = []
		var keys: [String: [String]] = [:]
		for r in layout.effectiveRules {
			let src = (macAzerty) ? KeyMap.back(r.source) : r.source
			if keys[r.result] == nil { order.append(r.result) }
			keys[r.result, default: []].append(src)
		}
		for c in layout.combos where keys[c.letter] == nil {
			order.append(c.letter)
			keys[c.letter] = [c.typed]
		}
		return order.map { ($0, keys[$0]!.joined(separator: " · ")) }
	}
	
	/// Opens the cheat sheet, or fills the open window with another language.
	///
	/// - Parameters:
	///   - layout: Language to show.
	///   - macAzerty: Whether to show the keys as they are printed on a French Mac keyboard.
	static func show(_ layout: Layout, macAzerty: Bool){
		let rows = lines(layout, macAzerty: macAzerty)
		let text = NSMutableAttributedString()
		let big = NSFont.systemFont(ofSize: 18, weight: .medium)
		let mono = NSFont.monospacedSystemFont(ofSize: 13, weight: .regular)
		for row in rows {
			text.append(NSAttributedString(string: row.letter.padding(toLength: 4, withPad: " ", startingAt: 0), attributes: [.font: big, .foregroundColor: NSColor.labelColor]))
			text.append(NSAttributedString(string: row.keys + "\n", attributes: [.font: mono, .foregroundColor: NSColor.secondaryLabelColor]))
		}
		text.append(NSAttributedString(string: "\nEsc — undo combination", attributes: [.font: NSFont.systemFont(ofSize: 12), .foregroundColor: NSColor.secondaryLabelColor]))
		
		let w = window ?? NSWindow(contentRect: NSRect(x: 0, y: 0, width: 360, height: 560), styleMask: [.titled, .closable, .resizable], backing: .buffered, defer: false)
		w.isReleasedWhenClosed = false
		w.level = .floating
		w.title = "Cheat sheet · \(layout.name) · \((layout.keyboard.isEmpty) ? "QWERTY" : layout.keyboard)"
		let scroll = NSScrollView(frame: w.contentView!.bounds)
		scroll.autoresizingMask = [.width, .height]
		scroll.hasVerticalScroller = true
		let view = NSTextView(frame: scroll.bounds)
		view.isEditable = false
		view.textContainerInset = NSSize(width: 14, height: 14)
		view.autoresizingMask = [.width]
		view.textStorage?.setAttributedString(text)
		scroll.documentView = view
		w.contentView = scroll
		if window == nil { w.center() }
		window = w
		NSApp.activate(ignoringOtherApps: true)
		w.makeKeyAndOrderFront(nil)
	}
}