import Foundation

/// Tests screen-space clamp mathematics only; no NSScreen, windows, real
/// pointer, graphics context or UserDefaults access.
enum DualCatGeometryTests {
    static func run() -> Bool {
        var ok = true
        func check(_ name: String, _ pass: Bool) {
            if !pass { ok = false }
            print(pass ? "PASS" : "FAIL", "dual cat geometry: \(name)")
        }
        let leftMonitor = CGRect(x: -1920, y: -80, width: 1920, height: 1080)
        check("valid parked point remains unchanged", parkedCatClamp(CGPoint(x: -500, y: 200), to: leftMonitor, size: 1) == CGPoint(x: -500, y: 200))
        check("negative screen origin respected when clamping upper-left", parkedCatClamp(CGPoint(x: -2100, y: 1100), to: leftMonitor, size: 1) == CGPoint(x: -1875, y: 915))
        check("negative screen origin respected when clamping lower-right", parkedCatClamp(CGPoint(x: 30, y: -90), to: leftMonitor, size: 1) == CGPoint(x: -45, y: -70))
        let belowMonitor = CGRect(x: 225, y: -800, width: 1200, height: 800)
        check("clamp respects vertically offset monitor and larger cat size", parkedCatClamp(CGPoint(x: 1500, y: 100), to: belowMonitor, size: 1.5) == CGPoint(x: 1357.5, y: -127.5))
        let tinyMonitor = CGRect(x: -22, y: 50, width: 40, height: 18)
        check("tiny-display margins never invert bounds", parkedCatClamp(CGPoint(x: 600, y: 900), to: tinyMonitor, size: 2) == CGPoint(x: -2, y: 59))
        let survivingMonitor = CGRect(x: 0, y: 0, width: 1000, height: 600)
        check("detached display point clamps inside surviving display", parkedCatClamp(CGPoint(x: -500, y: 900), to: survivingMonitor, size: 1) == CGPoint(x: 45, y: 515))
        return ok
    }
}
