import CoreGraphics
import Foundation

/// Sees whether another app has a window covering a whole display. Our own windows never count.
enum Fullscreen {
    /// A window covering the display, with a little slack for shadows and rounded corners.
    static func covers(_ w: CGRect, _ display: CGRect, slack: CGFloat = 2) -> Bool {
        w.minX <= display.minX + slack && w.minY <= display.minY + slack && w.maxX >= display.maxX - slack && w.maxY >= display.maxY - slack
    }

    static func active() -> Bool {
        guard let list = CGWindowListCopyWindowInfo([.optionOnScreenOnly, .excludeDesktopElements], kCGNullWindowID) as? [[String: Any]] else { return false }
        var count: UInt32 = 0
        guard CGGetActiveDisplayList(0, nil, &count) == .success, count > 0 else { return false }
        var ids = [CGDirectDisplayID](repeating: 0, count: Int(count))
        guard CGGetActiveDisplayList(count, &ids, &count) == .success else { return false }
        let displays = ids.prefix(Int(count)).map { CGDisplayBounds($0) }
        let me = ProcessInfo.processInfo.processIdentifier
        for info in list {
            guard let pid = info[kCGWindowOwnerPID as String] as? Int, pid != Int(me),
                  let layer = info[kCGWindowLayer as String] as? Int, layer == 0,
                  let b = info[kCGWindowBounds as String] as? [String: Any],
                  let r = CGRect(dictionaryRepresentation: b as CFDictionary) else { continue }
            if displays.contains(where: { covers(r, $0) }) { return true }
        }
        return false
    }
}
