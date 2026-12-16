import XCTest
// Turns the phone sideways, opens the game in Safari, taps Play and fires. The pictures land in OUT on the Mac.
final class Thumbs: XCTestCase {
    let env = ProcessInfo.processInfo.environment, safari = XCUIApplication(bundleIdentifier: "com.apple.mobilesafari")
    func shot(_ name: String) { try? XCUIScreen.main.screenshot().pngRepresentation.write(to: URL(fileURLWithPath: "\(env["OUT"]!)/\(name).png")) }
    func at(_ x: Double, _ y: Double) -> XCUICoordinate { safari.coordinate(withNormalizedOffset: CGVector(dx: x, dy: y)) }
    func testPlay() {
        XCUIDevice.shared.orientation = .landscapeLeft
        safari.open(URL(string: env["SITE"]! + "play/")!); sleep(100); shot("iphone-title")                  // a simulator on a rented Mac is many times slower than a phone
        at(0.5, 0.83).tap(); sleep(25); shot("iphone-play")                                                 // Play, then the glide down to the water
        for _ in 0..<3 { at(0.92, 0.83).press(forDuration: 1.5) }; shot("iphone-fire"); sleep(10); shot("iphone-after")
    }
}
