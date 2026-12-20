import Cocoa
import InputMethodKit

let arguments = CommandLine.arguments
if let at = arguments.firstIndex(of: "--register") {
    Installer.register(Array(arguments[(at + 1)...]))
    exit(0)
}

let connection = Bundle.main.infoDictionary?["InputMethodConnectionName"] as? String ?? "com.ibragims.inputmethod.Typelit_Connection"
let server = IMKServer(name: connection, bundleIdentifier: Bundle.main.bundleIdentifier)
_ = Languages.shared
NSApplication.shared.setActivationPolicy(.accessory)
withExtendedLifetime(server) {
    NSApplication.shared.run()
}
