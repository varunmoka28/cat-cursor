import AppKit
import CoreAudio
import IOKit.ps
import QuartzCore

/// Hides the real arrow system-wide. A background app needs this window-server property for the hide to stick.
enum SystemPointer {
    private typealias Conn = @convention(c) () -> Int32
    private typealias SetProp = @convention(c) (Int32, Int32, CFString, CFTypeRef) -> Int32
    private static var hidden = 0
    private static let ready: Bool = {
        let h = dlopen(nil, RTLD_NOW)
        guard let a = dlsym(h, "_CGSDefaultConnection") ?? dlsym(h, "CGSMainConnectionID"), let b = dlsym(h, "CGSSetConnectionProperty") else { return false }
        let c = unsafeBitCast(a, to: Conn.self)()
        return unsafeBitCast(b, to: SetProp.self)(c, c, "SetsCursorInBackground" as CFString, kCFBooleanTrue) == 0
    }()
    private static let isVisible: (@convention(c) () -> UInt32)? = dlsym(dlopen(nil, RTLD_NOW), "CGCursorIsVisible").map { unsafeBitCast($0, to: (@convention(c) () -> UInt32).self) }
    static var visible: Bool { (isVisible?() ?? 1) != 0 }

    static func hide() {
        guard ready else { return }
        if hidden == 0 { if CGDisplayHideCursor(CGMainDisplayID()) == .success { hidden = 1 } }
        else if visible {       // macOS brings the arrow back when apps activate: release our hide and take it again
            CGDisplayShowCursor(CGMainDisplayID()); CGDisplayHideCursor(CGMainDisplayID())
        }
    }
    static func show() { if hidden > 0 { CGDisplayShowCursor(CGMainDisplayID()); hidden = 0 } }
}

enum SystemVolume {
    struct State {
        var volume: Float?, muted: Bool?
        var output: (id: UInt64, personal: Bool)
    }
    static func read() -> State? {
        var dev = AudioDeviceID(0), n: UInt32 = 4
        var a = AudioObjectPropertyAddress(mSelector: kAudioHardwarePropertyDefaultOutputDevice, mScope: kAudioObjectPropertyScopeGlobal, mElement: kAudioObjectPropertyElementMain)
        guard AudioObjectGetPropertyData(AudioObjectID(kAudioObjectSystemObject), &a, 0, nil, &n, &dev) == noErr, dev != 0 else { return nil }
        func property(_ selector: AudioObjectPropertySelector, global: Bool = false, object: AudioObjectID? = nil) -> UInt32? {
            var value: UInt32 = 0, size: UInt32 = 4
            var address = AudioObjectPropertyAddress(mSelector: selector, mScope: global ? kAudioObjectPropertyScopeGlobal : kAudioDevicePropertyScopeOutput, mElement: kAudioObjectPropertyElementMain)
            guard AudioObjectGetPropertyData(object ?? dev, &address, 0, nil, &size, &value) == noErr else { return nil }
            return value
        }
        let transport = property(kAudioDevicePropertyTransportType, global: true)
        let source = property(kAudioDevicePropertyDataSource) ?? 0
        let terminal = property(kAudioDevicePropertyStreams).flatMap {
            property(kAudioStreamPropertyTerminalType, global: true, object: $0)
        }
        let headphones = source == 0x6864706E || source == kAudioStreamTerminalTypeHeadphones || terminal == kAudioStreamTerminalTypeHeadphones
        let personal = headphones || transport == kAudioDeviceTransportTypeBluetooth || transport == kAudioDeviceTransportTypeBluetoothLE
        let muted = property(kAudioDevicePropertyMute).map { $0 == 1 }
        let volume = property(0x766D7663).map { muted == true ? 0 : Float(bitPattern: $0) } // 'vmvc' main volume
        return State(volume: volume, muted: muted, output: (UInt64(dev) << 32 | UInt64(source), personal))
    }
}

private func readBattery() -> (Int, Bool)? {
    guard let info = IOPSCopyPowerSourcesInfo()?.takeRetainedValue(),
          let sources = IOPSCopyPowerSourcesList(info)?.takeRetainedValue() as? [CFTypeRef] else { return nil }
    for source in sources {
        guard let d = IOPSGetPowerSourceDescription(info, source)?.takeUnretainedValue() as? [String: Any],
              d[kIOPSTypeKey] as? String == kIOPSInternalBatteryType,
              let state = d[kIOPSPowerSourceStateKey] as? String,
              let level = d[kIOPSCurrentCapacityKey] as? Int, let capacity = d[kIOPSMaxCapacityKey] as? Int,
              capacity > 0, (0...capacity).contains(level) else { continue }
        return (100 * level / capacity, state == kIOPSACPowerValue)
    }
    return nil
}

func overlayWindow(_ size: CGSize, level: Int) -> NSWindow {
    let w = NSPanel(contentRect: CGRect(origin: .zero, size: size), styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
    w.isOpaque = false; w.backgroundColor = .clear; w.hasShadow = false; w.ignoresMouseEvents = true; w.hidesOnDeactivate = false; w.isReleasedWhenClosed = false
    w.level = NSWindow.Level(level); w.animationBehavior = .none
    w.collectionBehavior = [.canJoinAllSpaces, .stationary, .fullScreenAuxiliary, .ignoresCycle]
    return w
}

/// Returns the window origin for a cat whose canvas is magnified around the
/// pointer while keeping the paw anchor on that pointer.
func catOverlayOrigin(position: CGPoint, pointer: CGPoint, pawOffset: CGPoint, rigOrigin: CGPoint, baseScale: CGFloat, locateScale: CGFloat) -> CGPoint {
    // At scale 1 the origin remains tied to Follower.position, preserving the
    // cat's smooth chase. The locate effect then scales that existing canvas
    // around the pointer instead of changing the cat's chase target.
    let baseOrigin = CGPoint(x: position.x - rigOrigin.x * baseScale,
                             y: position.y - rigOrigin.y * baseScale)
    let paw = CGPoint(x: baseOrigin.x + rigOrigin.x * baseScale + pawOffset.x,
                      y: baseOrigin.y + rigOrigin.y * baseScale + pawOffset.y)
    let pointerDelta = CGPoint(x: pointer.x - paw.x, y: pointer.y - paw.y)
    let zoomCenter = CGPoint(x: paw.x + pointerDelta.x, y: paw.y + pointerDelta.y)
    return CGPoint(x: zoomCenter.x - (zoomCenter.x - baseOrigin.x) * locateScale,
                   y: zoomCenter.y - (zoomCenter.y - baseOrigin.y) * locateScale)
}

/// A tiny, nonactivating hit surface over the visible torso/head. The full
/// transparent cat canvas and the effects layers always stay click-through.
private final class CatSelectionView: NSView {
    var down: ((CGPoint) -> Void)?, dragged: ((CGPoint) -> Void)?, up: ((CGPoint) -> Void)?
    var segments: [(CGPoint, CGPoint, CGFloat)] = [] { didSet { if highlighted { needsDisplay = true } } }
    var highlighted = false { didSet { if highlighted != oldValue { needsDisplay = true; displayIfNeeded() } } }
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
    override func draw(_ dirty: NSRect) {
        guard let c = NSGraphicsContext.current?.cgContext else { return }
        c.clear(dirty)
        guard highlighted else { return }
        // Indicate the actual body/head hit area only when the cursor hovers
        // during released mode. A visible alpha avoids an invisible capture
        // surface; copy blending prevents overlap from making it opaque.
        c.saveGState(); defer { c.restoreGState() }
        c.setBlendMode(.copy); c.setLineCap(.round)
        let tint = NSColor.controlAccentColor.withAlphaComponent(0.20).cgColor
        c.setFillColor(tint); c.setStrokeColor(tint)
        for (a, b, d) in segments {
            if a == b { c.fillEllipse(in: CGRect(x: a.x - d, y: a.y - d, width: 2 * d, height: 2 * d)) }
            else { c.setLineWidth(2 * d); c.beginPath(); c.move(to: a); c.addLine(to: b); c.strokePath() }
        }
    }
    private func screenPoint(_ e: NSEvent) -> CGPoint { window?.convertPoint(toScreen: e.locationInWindow) ?? NSEvent.mouseLocation }
    override func mouseDown(with event: NSEvent) { down?(screenPoint(event)) }
    override func mouseDragged(with event: NSEvent) { dragged?(screenPoint(event)) }
    override func mouseUp(with event: NSEvent) { up?(screenPoint(event)) }
}

/// Clamp parked feet to the monitor's visible frame, with bounded margins even
/// for a tiny display and a negative/offset screen origin. Pure for self-tests.
func parkedCatClamp(_ point: CGPoint, to frame: CGRect, size: CGFloat) -> CGPoint {
    let xPad = min(frame.width / 2, 45 * size), topPad = min(frame.height / 2, 85 * size), bottomPad = min(frame.height / 2, 10 * size)
    return CGPoint(x: min(frame.maxX - xPad, max(frame.minX + xPad, point.x)), y: min(frame.maxY - topPad, max(frame.minY + bottomPad, point.y)))
}

private final class OverlayCat {
    let follower = Follower(), power = PowerLayer()
    let cat = CatView(frame: .zero)
    let window = overlayWindow(CGSize(width: 100, height: 100), level: 2001)
    let target = overlayWindow(CGSize(width: 1, height: 1), level: 2003)
    let hitView = CatSelectionView(frame: .zero)
    private(set) var hitFrame = CGRect.zero
    private var hitSegments: [(CGPoint, CGPoint, CGFloat)] = []

    init() {
        window.contentView = cat; target.contentView = hitView
        (target as? NSPanel)?.becomesKeyOnlyIfNeeded = true
        target.acceptsMouseMovedEvents = true
    }
    func enableTarget(_ enabled: Bool) {
        if enabled { hitView.highlighted = true; hitView.displayIfNeeded(); target.ignoresMouseEvents = false }
        else { target.ignoresMouseEvents = true; hitView.highlighted = false }
    }
    func hideTarget() { enableTarget(false); if target.isVisible { target.orderOut(nil) } }
    func hide() { hideTarget(); window.orderOut(nil); power.hide(); follower.anim.hush() }
    func park(at p: CGPoint) {
        follower.resetForRestart(); follower.jump(to: p); follower.anim.hush()
        follower.anim.held = false; follower.anim.play(.sit)
        power.hide()
    }
    func renderParked(_ dt: Double, style: Style, size k: CGFloat, opacity: CGFloat, screen: CGRect?) {
        follower.anim.held = false; follower.anim.turnRate = 0; follower.anim.push = 0
        follower.anim.play(.sit); follower.anim.step(Float(dt))
        if let screen { follower.pos = parkedCatClamp(follower.pos, to: screen, size: k) }
        let origin = CGPoint(x: follower.pos.x - CGFloat(originU.x) * k, y: follower.pos.y - CGFloat(originU.y) * k)
        let frame = CGRect(origin: origin, size: CGSize(width: CGFloat(canvasW) * k, height: CGFloat(canvasH) * k))
        if window.frame.size != frame.size { window.setFrame(frame, display: false) }
        else if window.frame.origin != frame.origin { window.setFrameOrigin(frame.origin) }
        window.alphaValue = opacity
        cat.render(follower.anim, style, effects: false)
    }
    /// All selectable coordinates use AppKit screen points, including monitors
    /// left of or below the main display. Match the rig's y-up projection.
    func placeTarget(style: Style) {
        let k = window.frame.width / CGFloat(canvasW)
        guard k > 0 else { hideTarget(); return }
        let a = follower.anim
        let rig = buildRig(a.pose, style: style, heading: a.heading + a.spin, eyes: a.eyes, spinner: -1, time: a.time, wind: a.wind)
        func point(_ x: Float, _ y: Float) -> CGPoint { CGPoint(x: window.frame.minX + CGFloat(x) * k, y: window.frame.minY + CGFloat(y) * k) }
        hitSegments = rig.prims.compactMap { p in
            guard let part = Part(rawValue: p.info.x), [.body, .neck, .head, .ear, .muzzle].contains(part) else { return nil }
            // Slightly inset the maximum radius: blank canvas isn't selectable.
            let radius = max(4, CGFloat(min(p.a.w, p.b.w)) * k * 0.88)
            return (point(p.a.x, p.a.y), point(p.b.x, p.b.y), radius)
        }
        if style.animal == .picture {
            let c = point(120, 83); hitSegments = [(c, c, max(8, 24 * k))]
        }
        hitFrame = hitSegments.reduce(CGRect.null) { r, segment in
            let (a, b, d) = segment
            return r.union(CGRect(x: min(a.x, b.x) - d, y: min(a.y, b.y) - d,
                                  width: abs(a.x - b.x) + 2 * d, height: abs(a.y - b.y) + 2 * d))
        }.intersection(window.frame)
        guard !hitFrame.isNull, !hitFrame.isEmpty else { hideTarget(); return }
        if target.frame != hitFrame { target.setFrame(hitFrame, display: false) }
        hitView.segments = hitSegments.map { a, b, r in
            (CGPoint(x: a.x - hitFrame.minX, y: a.y - hitFrame.minY), CGPoint(x: b.x - hitFrame.minX, y: b.y - hitFrame.minY), r)
        }
        if !target.isVisible { target.orderFrontRegardless() }
    }
    func contains(_ point: CGPoint) -> Bool {
        guard hitFrame.contains(point), window.alphaValue > 0.05 else { return false }
        return hitSegments.contains { a, b, r in
            let dx = b.x - a.x, dy = b.y - a.y, length = dx * dx + dy * dy
            let t = length > 0 ? max(0, min(1, ((point.x - a.x) * dx + (point.y - a.y) * dy) / length)) : 0
            return hypot(point.x - a.x - t * dx, point.y - a.y - t * dy) <= r
        }
    }
}

final class Overlay: NSObject {
    private let cats = [OverlayCat(), OverlayCat()]
    private var selection = DualCatSelection(), dualMode = false, lastControlledSlot = 0
    private var selectionKeys: UInt32 = 0, selectionCounts: [UInt32] = [0, 0, 0], pendingSince: CFTimeInterval = 0
    private var liveCat: OverlayCat { cats[selection.activeSlot ?? lastControlledSlot] }
    var follower: Follower { liveCat.follower }
    private var cat: CatView { liveCat.cat }
    private var win: NSWindow { liveCat.window }
    var power: PowerLayer { liveCat.power }
    private let dotWin = overlayWindow(CGSize(width: 96, height: 96), level: 2002)
    private let dot = CALayer(), glyph = CALayer()
    private var link: CADisplayLink?, before: CFTimeInterval = 0, slow: Double = 0, tick = 0
    private var counts: [UInt32] = [0, 0, 0], keys: UInt32 = 0, typingHidden = false, fade: CGFloat = 1
    private var scroll: CGFloat = 0, monitors: [Any] = [], volume: Float?, volumeEvent: Float?, busyUntil: CFTimeInterval = 0, menuOpen = false, observers: [NSObjectProtocol] = []
    private var audio: SystemVolume.State?, battery: (Int, Bool)?
    private var muteEvent = false, quitEvent = false, wakeEvent = false
    private var screens: [CGRect] = []
    private var hour = 12, day = 0
    private func readDate() {
        let c = Calendar.current.dateComponents([.year, .month, .day, .hour], from: Date())
        hour = c.hour ?? 12; day = (c.year ?? 0) * 10000 + (c.month ?? 0) * 100 + (c.day ?? 0)
    }
    private var motionDistance: CGFloat = 0, motionEvents = 0, lastMotionPoint: CGPoint?
    private var arrowSig = "", glyphSig = ""
    private(set) var quietFullscreen = false
    private var quietSystemActive = false, autoPaused = false
    private var quietNow: Bool { quietFullscreen || quietSystemActive }
    let yarn = Yarn()
    private var breaks = BreakTimer(), visit: Visit?, greet = false, greeting = 0.0, typedLast = false, realP = CGPoint.zero
    /// Self-test only: replaces the real mouse.
    var script: ((Double) -> MouseSample?)?
    private var scriptT = 0.0
    private(set) var running = false
    var model: Model!

    override init() {
        super.init()
        for i in cats.indices {
            let h = cats[i].hitView
            h.down = { [weak self] p in self?.selectDown(i, at: p) }
            h.dragged = { [weak self] p in self?.selection.clickDragged(to: p) }
            h.up = { [weak self] p in self?.selectUp(i, at: p) }
        }
        let v = NSView(); v.wantsLayer = true; dotWin.contentView = v
        dot.bounds = CGRect(x: 0, y: 0, width: 9, height: 9); dot.cornerRadius = 4.5; dot.position = CGPoint(x: 48, y: 48)
        dot.borderWidth = 1.5; dot.borderColor = NSColor.white.cgColor; dot.backgroundColor = NSColor(white: 0.25, alpha: 0.95).cgColor
        dot.shadowOpacity = 0.3; dot.shadowRadius = 1.5; dot.shadowOffset = .zero
        v.layer!.addSublayer(dot); v.layer!.addSublayer(glyph)
    }

    func start() {
        guard !running else { return }
        running = true; before = 0; breaks.reset(); visit = nil; greeting = 0; greet = false; typedLast = false; realP = NSEvent.mouseLocation
        dualMode = false; lastControlledSlot = 0
        selection.reset(active: 0, optionCurrentlyHeld: NSEvent.modifierFlags.contains(.option))
        cats[1].hide(); follower.resetForRestart()
        counts = readCounts(); keys = CGEventSource.counterForEventType(.combinedSessionState, eventType: .keyDown)
        selectionCounts = counts; selectionKeys = keys
        screens = NSScreen.screens.map(\.frame)
        readDate(); follower.morningDay = model.morningDay
        // Baseline only: neither the initial device state nor the cat's entrance is user activity.
        audio = SystemVolume.read(); volume = audio?.volume; battery = readBattery()
        muteEvent = false; quitEvent = false; wakeEvent = false; volumeEvent = nil
        arrowSig = Self.signature(NSCursor.arrow)
        let pointer = NSEvent.mouseLocation
        follower.jump(to: CGPoint(x: pointer.x + 60, y: pointer.y + 30), pointer: pointer)
        win.orderFrontRegardless(); dotWin.orderFrontRegardless()
        refreshDualMode(at: pointer)
        let onScroll: (NSEvent) -> Void = { [weak self] e in self?.scroll += e.scrollingDeltaY == 0 ? e.scrollingDeltaX : e.scrollingDeltaY }
        if let g = NSEvent.addGlobalMonitorForEvents(matching: .scrollWheel, handler: onScroll) { monitors.append(g) }
        if let l = NSEvent.addLocalMonitorForEvents(matching: .scrollWheel, handler: { onScroll($0); return $0 }) { monitors.append(l) }
        let onMove: (NSEvent) -> Void = { [weak self] e in
            self?.recordMouseMove(e); self?.updateTargetInteraction(at: NSEvent.mouseLocation)
        }
        if let g = NSEvent.addGlobalMonitorForEvents(matching: .mouseMoved, handler: onMove) { monitors.append(g) }
        if let l = NSEvent.addLocalMonitorForEvents(matching: .mouseMoved, handler: { onMove($0); return $0 }) { monitors.append(l) }
        // Observe quick Option taps where event monitoring is available; frame
        // polling below is the permission-free fallback. Never consume keys.
        let onFlags: (NSEvent) -> Void = { [weak self] e in self?.observeSelectionInput(e.modifierFlags) }
        if let g = NSEvent.addGlobalMonitorForEvents(matching: .flagsChanged, handler: onFlags) { monitors.append(g) }
        if let l = NSEvent.addLocalMonitorForEvents(matching: .flagsChanged, handler: { onFlags($0); return $0 }) { monitors.append(l) }
        let nc = NSWorkspace.shared.notificationCenter
        observers = [nc.addObserver(forName: NSWorkspace.willLaunchApplicationNotification, object: nil, queue: .main) { [weak self] _ in self?.busyUntil = CACurrentMediaTime() + 12 },
                     nc.addObserver(forName: NSWorkspace.didLaunchApplicationNotification, object: nil, queue: .main) { [weak self] _ in self?.busyUntil = min(self?.busyUntil ?? 0, CACurrentMediaTime() + 0.8) }]
        observers.append(nc.addObserver(forName: NSWorkspace.didTerminateApplicationNotification, object: nil, queue: .main) { [weak self] note in
            guard let app = note.userInfo?[NSWorkspace.applicationUserInfoKey] as? NSRunningApplication,
                  app.activationPolicy == .regular, app.processIdentifier != ProcessInfo.processInfo.processIdentifier else { return }
            self?.quitEvent = true
        })
        observers.append(nc.addObserver(forName: NSWorkspace.didWakeNotification, object: nil, queue: .main) { [weak self] _ in self?.wakeEvent = true })
        makeLink()
    }
    func stop() {
        guard running else { return }
        running = false; visit = nil; follower.anim.hush(); link?.invalidate(); link = nil
        monitors.forEach(NSEvent.removeMonitor); monitors = []
        observers.forEach(NSWorkspace.shared.notificationCenter.removeObserver); observers = []
        motionDistance = 0; motionEvents = 0; lastMotionPoint = nil
        for actor in cats { actor.hide() }; dotWin.orderOut(nil); yarn.remove(); SystemPointer.show()
        selection.reset(active: 0, optionCurrentlyHeld: NSEvent.modifierFlags.contains(.option)); dualMode = false; lastControlledSlot = 0
    }
    /// Walks to a corner, stretches and says it is time to move. The arrow comes back meanwhile, so you can go on working.
    func remind() {
        guard running, visit == nil, !dualMode || !selection.isReleased else { return }
        let k = CGFloat(model.size) / 100, p = NSEvent.mouseLocation, s = (NSScreen.screens.first { $0.frame.contains(p) } ?? NSScreen.main)?.visibleFrame ?? .zero
        let c = Visit.corner(s, pointer: p, k: k)
        if typingHidden { follower.jump(to: c.edge); typingHidden = false }       // it was away: come in from the side
        greeting = 0; visit = Visit(from: follower.pos, spot: c.spot, exit: c.edge, k: k)
    }
    /// Purrs, because you took your break.
    func welcome() {
        guard running, visit == nil, !dualMode || !selection.isReleased else { return }
        greet = true; greeting = 5; typingHidden = false; follower.anim.say(L("break.back"), after: 2.1, for: 2.7)
    }
    /// The visit takes the place of the mouse for a while. Also tells the time for breaks.
    private func breakTime(_ dt: Double, _ real: MouseSample) -> MouseSample {
        let moved = hypot(real.p.x - realP.x, real.p.y - realP.y) > 0.5 || real.leftClicks + real.rightClicks + real.otherClicks > 0 || real.scroll != 0; realP = real.p
        if moved { typedLast = false } else if real.typed { typedLast = true }
        if model.breaks {
            let held = real.left || real.right || real.other || real.small      // never in the middle of a drag or a menu
            switch breaks.step(Date().timeIntervalSinceReferenceDate, active: moved || real.typed, every: model.breakEvery * 60, quiet: model.quietToday || held || visit != nil) {
            case .remind: remind()
            case .welcome: welcome()
            case nil: break
            }
        } else { breaks.reset() }
        greeting = max(0, greeting - dt)
        if let v = visit {
            if let m = v.step(dt, hide: typedLast && model.hideTyping) { if m.order == .meow { follower.anim.say(L("break.move"), after: 1.2, for: 5.9) }; return m }
            visit = nil; follower.anim.hush()
            if v.left { follower.wait(at: real.p); typingHidden = true; fade = 0 }
        }
        var m = real; if greet { m.order = .purr; greet = false }
        return m
    }
    private func makeLink() {
        link?.invalidate()
        // The primary window is always present, even while the other cat is controlled.
        link = cats[0].window.displayLink(target: self, selector: #selector(frame(_:)))
        link?.add(to: .main, forMode: .common)       // .common keeps the cat alive while menus are open
    }

    private func readCounts() -> [UInt32] {
        [.leftMouseDown, .rightMouseDown, .otherMouseDown].map { CGEventSource.counterForEventType(.combinedSessionState, eventType: $0) }
    }
    private static func signature(_ c: NSCursor) -> String { "\(c.image.size)\(c.hotSpot)" }

    private func sample() -> MouseSample {
        var m = MouseSample(); m.p = NSEvent.mouseLocation
        m.motionDistance = motionDistance; m.motionEvents = motionEvents
        motionDistance = 0; motionEvents = 0
        let b = NSEvent.pressedMouseButtons; m.left = b & 1 != 0; m.right = b & 2 != 0; m.other = b & 4 != 0
        let c = readCounts()
        m.leftClicks = Int(c[0] &- counts[0]); m.rightClicks = Int(c[1] &- counts[1]); m.otherClicks = Int(c[2] &- counts[2]); counts = c
        m.scroll = scroll; scroll = 0; m.volume = volumeEvent; volumeEvent = nil
        m.battery = battery; m.output = audio?.output; m.uptime = CACurrentMediaTime()
        m.muted = muteEvent; m.quit = quitEvent; m.woke = wakeEvent
        muteEvent = false; quitEvent = false; wakeEvent = false
        m.hour = hour; m.day = day; m.screens = screens; m.hidden = typingHidden
        m.busy = CACurrentMediaTime() < busyUntil; m.small = menuOpen
        m.typed = CGEventSource.counterForEventType(.combinedSessionState, eventType: .keyDown) != keys
        return m
    }

    /// Another output that is already muted is a switch, not a mute.
    static func muted(_ old: SystemVolume.State?, _ new: SystemVolume.State) -> Bool { old?.output.id == new.output.id && old?.muted == false && new.muted == true }
    /// Napping costs next to nothing: drop the frame rate when little is happening. Extra acts are short and need every frame.
    static func rate(_ act: Act, idle: Double, still: Bool) -> Float {
        act == .sleep && idle > 45 ? 15 : (idle > 1.5 && still && act != .play && !act.extra ? 30 : 60)
    }

    private func recordMouseMove(_ e: NSEvent) {
        guard let p = e.cgEvent?.location else { return }
        if let previous = lastMotionPoint {
            motionDistance += hypot(p.x - previous.x, p.y - previous.y)
        }
        lastMotionPoint = p
        motionEvents += 1
    }

    /// Things that only need checking a few times a second.
    private func slowPoll() {
        readDate(); screens = NSScreen.screens.map(\.frame)
        if let state = SystemVolume.read() {
            if let v = state.volume { if let o = volume, abs(o - v) > 0.004 { volumeEvent = v }; volume = v }
            muteEvent = Self.muted(audio, state)
            audio = state
        }
        battery = readBattery()
        quietFullscreen = model.quietFullscreen && Fullscreen.active()
        quietSystemActive = model.quietSystem && SystemState.systemQuiet()
        autoPaused = SystemState.shouldPause(onBattery: SystemState.onBattery(), idle: SystemState.idleSeconds(), battery: model.pauseBattery, idleOn: model.pauseIdle)
        let list = CGWindowListCopyWindowInfo([.optionOnScreenOnly], kCGNullWindowID) as? [[String: Any]] ?? []
        menuOpen = list.contains { ($0[kCGWindowLayer as String] as? Int) == 101 }
        // Only the arrow is replaced. Text, hand and resize pointers carry meaning, so show those as they are.
        if model.showDot, let c = NSCursor.currentSystem {
            let sig = Self.signature(c)
            if sig != glyphSig {
                glyphSig = sig
                CATransaction.begin(); CATransaction.setDisableActions(true)
                if sig == arrowSig { glyph.isHidden = true; dot.isHidden = false }
                else {
                    var r = CGRect(origin: .zero, size: c.image.size)
                    glyph.contents = c.image.cgImage(forProposedRect: &r, context: nil, hints: [.ctm: NSAffineTransform(transform: AffineTransform(scale: 2))])
                    glyph.frame = CGRect(x: 48 - c.hotSpot.x, y: 48 - (c.image.size.height - c.hotSpot.y), width: c.image.size.width, height: c.image.size.height)
                    glyph.isHidden = false; dot.isHidden = true
                }
                CATransaction.commit()
            }
        }
    }

    private func screenNear(_ p: CGPoint) -> CGRect? {
        let screen = NSScreen.screens.first { $0.frame.contains(p) } ?? NSScreen.screens.min { a, b in
            hypot(a.frame.midX - p.x, a.frame.midY - p.y) < hypot(b.frame.midX - p.x, b.frame.midY - p.y)
        }
        return screen?.visibleFrame
    }
    private func separateFrom(_ base: CGPoint, size k: CGFloat) -> CGPoint {
        let offset = max(106, 115 * k)
        guard let screen = screenNear(base) else { return CGPoint(x: base.x + offset, y: base.y) }
        let candidates = [CGPoint(x: base.x + offset, y: base.y), CGPoint(x: base.x - offset, y: base.y),
                          CGPoint(x: base.x, y: base.y + offset), CGPoint(x: base.x, y: base.y - offset)]
            .map { parkedCatClamp($0, to: screen, size: k) }
        return candidates.max { a, b in hypot(a.x - base.x, a.y - base.y) < hypot(b.x - base.x, b.y - base.y) } ?? base
    }
    private func refreshDualMode(at pointer: CGPoint) {
        let want = script == nil && model.dualCatsEnabled && model.dualStyles.count == 2
        guard want != dualMode else { return }
        let oldPos = follower.pos, held = NSEvent.modifierFlags.contains(.option)
        for actor in cats { actor.hideTarget(); actor.power.hide() }
        selection.reset(active: 0, optionCurrentlyHeld: held); dualMode = want; lastControlledSlot = 0
        visit = nil; greet = false; greeting = 0; typingHidden = false; fade = 1; breaks.reset()
        if want {
            cats[1].park(at: separateFrom(cats[0].follower.pos, size: CGFloat(model.size) / 100))
            cats[1].window.orderFrontRegardless()
        } else {
            cats[1].hide(); cats[0].follower.resetForRestart(); cats[0].follower.jump(to: oldPos, pointer: pointer)
        }
        rebaseInput(at: pointer)
    }
    private func rebaseInput(at pointer: CGPoint) {
        counts = readCounts(); keys = CGEventSource.counterForEventType(.combinedSessionState, eventType: .keyDown)
        selectionCounts = counts; selectionKeys = keys
        scroll = 0; motionDistance = 0; motionEvents = 0; lastMotionPoint = nil
        volumeEvent = nil; muteEvent = false; quitEvent = false; wakeEvent = false
        realP = pointer; typedLast = false
    }
    private func observeSelectionInput(_ flags: NSEvent.ModifierFlags = NSEvent.modifierFlags) {
        guard running, dualMode, script == nil else { return }
        let kc = CGEventSource.counterForEventType(.combinedSessionState, eventType: .keyDown)
        if kc != selectionKeys { selection.keyActivity(); selectionKeys = kc }
        let c = readCounts()
        if c != selectionCounts { selection.buttonActivity(); selectionCounts = c }
        let other = !flags.intersection([.command, .control, .shift, .function]).isEmpty || menuOpen
        let old = selection.activeSlot
        if selection.optionFlags(flags.contains(.option), otherModifiers: other, anyButtons: NSEvent.pressedMouseButtons != 0), let slot = old {
            lastControlledSlot = slot; visit = nil; greet = false; greeting = 0; breaks.reset()
            typingHidden = false; fade = 1
            var parked = cats[slot].follower.pos
            let otherPos = cats[1 - slot].follower.pos, k = CGFloat(model.size) / 100
            if hypot(parked.x - otherPos.x, parked.y - otherPos.y) < 70 * k { parked = separateFrom(otherPos, size: k) }
            cats[slot].park(at: parked)
            rebaseInput(at: NSEvent.mouseLocation)
            // Release is immediate, not gated by the display-link hide throttle.
            dotWin.alphaValue = 0; SystemPointer.show()
        }
    }
    private func updateTargetInteraction(at point: CGPoint) {
        guard dualMode else { return }
        guard running, selection.isReleased, !quietFullscreen, !menuOpen else {
            for actor in cats { actor.hideTarget() }; selection.cancelSelection(); return
        }
        // Fail open if a mouse-up was lost (e.g. display disconnect). Allow
        // briefly for AppKit's queued up event before cancelling the gesture.
        if selection.pendingSlot != nil, NSEvent.pressedMouseButtons & 1 == 0,
           CACurrentMediaTime() - pendingSince > 0.15 { selection.cancelSelection() }
        // Isolate clicks to the foremost matching compact target; blank canvas
        // and all other windows keep receiving ordinary mouse input.
        let chosen = selection.pendingSlot ?? cats.indices.reversed().first { cats[$0].contains(point) }
        for i in cats.indices { cats[i].enableTarget(chosen == i) }
    }
    private func selectDown(_ i: Int, at point: CGPoint) {
        guard running, dualMode, selection.isReleased, !quietFullscreen, !menuOpen,
              cats[i].contains(point) else { selection.cancelSelection(); return }
        if selection.clickDown(slot: i, point: point) { pendingSince = CACurrentMediaTime() }
    }
    private func selectUp(_ i: Int, at point: CGPoint) {
        guard running, dualMode, !quietFullscreen, !menuOpen else { selection.cancelSelection(); return }
        guard selection.clickUp(slot: cats[i].contains(point) ? i : nil, point: point) else { updateTargetInteraction(at: point); return }
        lastControlledSlot = i
        for actor in cats { actor.hideTarget() }
        let p = follower.pos
        follower.resetForRestart(); follower.jump(to: p, pointer: point); follower.anim.hush(); follower.anim.held = false
        follower.morningDay = model.morningDay
        typingHidden = false; fade = 1; visit = nil; greet = false; greeting = 0; breaks.reset()
        rebaseInput(at: point)
        if model.hidePointer, !quietNow, !autoPaused { SystemPointer.hide() }
    }
    private func renderParkedCats(_ dt: Double, styles: [Style]) {
        guard dualMode, styles.count == 2 else { return }
        let k = CGFloat(model.size) / 100
        for i in cats.indices where selection.activeSlot != i {
            let actor = cats[i]
            actor.renderParked(dt, style: styles[i], size: k, opacity: CGFloat(model.opacity), screen: screenNear(actor.follower.pos))
        }
        if selection.isReleased, !quietFullscreen, !menuOpen {
            for i in cats.indices { cats[i].placeTarget(style: styles[i]) }
        }
        updateTargetInteraction(at: NSEvent.mouseLocation)
    }

    @objc private func frame(_ l: CADisplayLink) {
        let now = l.timestamp, dt = before == 0 ? 1 / 60.0 : min(0.05, now - before); before = now
        tick += 1; slow += dt
        if slow > 0.2 { slow = 0; if script == nil { slowPoll() } }
        refreshDualMode(at: NSEvent.mouseLocation)
        observeSelectionInput()
        let styles = model.dualStyles
        let activeStyle = dualMode && styles.count == 2 ? styles[selection.activeSlot ?? lastControlledSlot] : model.current
        var m: MouseSample
        if let s = script { scriptT += dt; guard let x = s(scriptT) else { NSApp.terminate(nil); return }; m = x } else { m = sample() }
        let real = m.p, held = m.left
        if dualMode && selection.isReleased {
            // Free cursor mode does not dispatch mouse/key/system gestures to either cat.
            SystemPointer.show(); dotWin.alphaValue = 0
            keys = CGEventSource.counterForEventType(.combinedSessionState, eventType: .keyDown)
            renderParkedCats(dt, styles: styles)
            if quietFullscreen { yarn.setQuiet(true) } else { yarn.setQuiet(false); yarn.step(dt, pointer: real, held: held, catDrag: false) }
            if l.preferredFrameRateRange.preferred != 60 { l.preferredFrameRateRange = CAFrameRateRange(minimum: 30, maximum: 120, preferred: 60) }
            return
        }
        if script == nil { m = breakTime(dt, m) }

        if model.hidePointer, script == nil, visit == nil, !autoPaused, !dualMode || !quietNow { if tick % 6 == 0 { SystemPointer.hide() } } else { SystemPointer.show() }
        let k = CGFloat(model.size) / 100
        follower.size = k; follower.allowSleep = model.naps && visit == nil; follower.toy = visit == nil ? model.toy : .none; follower.mutedMotions = model.mutedMotions
        follower.evolutionEnabled = activeStyle.animal == .cat && Renderer.shared.tigerAssetsAvailable(for: activeStyle.tigerPalette)
        follower.locateDelay = model.locateDelay
        follower.shakeToFind = model.shakeToFind
        let wasP = follower.pos
        follower.step(dt, m)
        if script == nil, !quietNow, !autoPaused, let c = follower.cue { model.sound(c, style: activeStyle, toy: follower.anim.toy) }

        // Step aside while typing, like the normal pointer does.
        let kc = CGEventSource.counterForEventType(.combinedSessionState, eventType: .keyDown)
        if kc != keys { keys = kc; if model.hideTyping, script == nil, visit == nil, greeting == 0, follower.idle > 0.3 { typingHidden = true } }
        if follower.idle < 0.05 && visit == nil || follower.calm > 30 && follower.anim.act == .play { typingHidden = false }      // the typing is long over: come back and play
        fade += ((typingHidden ? 0 : 1) - fade) * CGFloat(1 - exp(-10 * dt))
        win.alphaValue = fade * CGFloat(model.opacity)

        let visualScale = follower.shrink * follower.locateScale
        let sz = CGSize(width: CGFloat(canvasW) * k * visualScale, height: CGFloat(canvasH) * k * visualScale)
        let o = catOverlayOrigin(position: follower.pos, pointer: m.p, pawOffset: follower.pawOffset,
                                 rigOrigin: CGPoint(x: CGFloat(originU.x), y: CGFloat(originU.y)),
                                 baseScale: k * follower.shrink, locateScale: follower.locateScale)
        if win.frame.size != sz { win.setFrame(CGRect(origin: o, size: sz), display: false) }
        else if o != win.frame.origin { win.setFrameOrigin(o) }
        let baseScale = max(0.001, k * follower.shrink)
        let livePawAnchor = V2(originU.x + Float(follower.pawOffset.x / baseScale),
                               originU.y + Float(follower.pawOffset.y / baseScale))
        cat.render(follower.anim, activeStyle, effects: !quietNow, evolution: Float(follower.evolutionProgress), pawAnchor: livePawAnchor, morphHeading: follower.evolutionHeading, tigerMirror: follower.tigerMirrorBlend)
        let q = k * follower.shrink
        if quietNow || autoPaused { if power.showing { power.hide() } } else { power.step(dt, activeStyle, follower, k: q, alpha: win.alphaValue) }

        renderParkedCats(dt, styles: styles)
        let showDot = model.showDot && model.hidePointer && !typingHidden && visit == nil && !autoPaused && (!dualMode || !quietNow)
        dotWin.alphaValue = showDot ? 1 : 0
        dotWin.setFrameOrigin(CGPoint(x: real.x - 48, y: real.y - 48))
        if quietFullscreen { yarn.setQuiet(true) } else { yarn.setQuiet(false); yarn.step(dt, pointer: real, held: held, catDrag: false) }

        let want: Float = dualMode ? 60 : Self.rate(follower.anim.act, idle: follower.idle, still: hypot(follower.pos.x - wasP.x, follower.pos.y - wasP.y) < 0.05 && follower.locateScale < 1.01 && !yarn.moving && !power.showing)
        if l.preferredFrameRateRange.preferred != want { l.preferredFrameRateRange = CAFrameRateRange(minimum: min(15, want), maximum: want == 60 ? 120 : want, preferred: want) }
    }

    var windowNumber: Int { win.windowNumber }
    var frame: CGRect { win.frame }
}

/// A ball of yarn that lives on the screen. Drag it, throw it, or let the cat bump into it.
final class Yarn: NSObject {
    private var win: NSWindow?, view: YarnView?
    private var c = CGPoint.zero, v = CGVector.zero, spin: CGFloat = 0, grabbed = false, lastP = CGPoint.zero, quietHidden = false
    private let r: CGFloat = 17
    var moving: Bool { win != nil && (grabbed || hypot(v.dx, v.dy) > 3) }
    var present: Bool { win != nil }

    func toss(from p: CGPoint, quiet: Bool = false) {
        if win == nil {
            let w = overlayWindow(CGSize(width: 64, height: 64), level: 2000); w.ignoresMouseEvents = false
            let y = YarnView(frame: CGRect(x: 0, y: 0, width: 64, height: 64)); y.owner = self
            w.contentView = y; win = w; view = y
        }
        c = CGPoint(x: p.x, y: p.y); v = CGVector(dx: .random(in: 380...620) * (Bool.random() ? 1 : -1), dy: .random(in: -300...300))
        quietHidden = quiet
        if quiet { win?.orderOut(nil) } else { win?.orderFrontRegardless() }
        place()
    }
    func setQuiet(_ quiet: Bool) {
        if win == nil || quietHidden == quiet { quietHidden = quiet; return }
        quietHidden = quiet
        if quiet { win?.orderOut(nil) } else { place(); win?.orderFrontRegardless() }
    }
    func remove() { win?.orderOut(nil); win = nil; view = nil; quietHidden = false }
    func recolor() { view?.needsDisplay = true }
    func grab() { grabbed = true; v = .zero }
    private func place() { win?.setFrameOrigin(CGPoint(x: c.x - 32, y: c.y - 32)) }

    func step(_ dt: Double, pointer p: CGPoint, held: Bool, catDrag: Bool) {
        guard win != nil else { return }
        let d = CGFloat(dt), pv = CGVector(dx: (p.x - lastP.x) / d, dy: (p.y - lastP.y) / d); lastP = p
        if grabbed {
            if held {
                v.dx += (pv.dx - v.dx) * 0.35; v.dy += (pv.dy - v.dy) * 0.35
                spin -= (p.x - c.x) / r; c = p
            } else { grabbed = false; let s = hypot(v.dx, v.dy); if s > 1600 { v.dx *= 1600 / s; v.dy *= 1600 / s } }
        } else {
            let ox = c.x - p.x, oy = c.y - p.y, dd = hypot(ox, oy), sp = hypot(pv.dx, pv.dy)
            if !held, dd < r + 4, sp > 420 { let n = max(dd, 1), push = min(700, sp * 0.45); v = CGVector(dx: ox / n * push * 0.4 + pv.dx / sp * push, dy: oy / n * push * 0.4 + pv.dy / sp * push) }
            c.x += v.dx * d; c.y += v.dy * d; spin -= v.dx * d / r
            let f = CGFloat(exp(-1.5 * dt)); v.dx *= f; v.dy *= f
            if hypot(v.dx, v.dy) < 3 { v = .zero }
            let scr = (NSScreen.screens.first { $0.frame.contains(c) } ?? NSScreen.screens.min { a, b in hypot(a.frame.midX - c.x, a.frame.midY - c.y) < hypot(b.frame.midX - c.x, b.frame.midY - c.y) })?.visibleFrame ?? .zero
            let b = scr.insetBy(dx: r, dy: r)
            if c.x < b.minX { c.x = b.minX; v.dx = abs(v.dx) * 0.7 }; if c.x > b.maxX { c.x = b.maxX; v.dx = -abs(v.dx) * 0.7 }
            if c.y < b.minY { c.y = b.minY; v.dy = abs(v.dy) * 0.7 }; if c.y > b.maxY { c.y = b.maxY; v.dy = -abs(v.dy) * 0.7 }
        }
        if moving { place(); view?.spin = spin; view?.needsDisplay = true }
    }
}

final class YarnView: NSView {
    weak var owner: Yarn?
    var spin: CGFloat = 0
    override func acceptsFirstMouse(for e: NSEvent?) -> Bool { true }
    override func hitTest(_ p: NSPoint) -> NSView? { hypot(p.x - 32, p.y - 32) < 20 ? self : nil }
    override func mouseDown(with e: NSEvent) { owner?.grab() }
    override func rightMouseDown(with e: NSEvent) { owner?.remove() }
    override func draw(_ d: NSRect) {
        let c = NSGraphicsContext.current!.cgContext, r: CGFloat = 16, gold = NSColor(hex: Look.now.accentHex).cgColor, dark = NSColor(hex: Look.now == .yarn ? "8E2239" : "B98A1E").cgColor
        c.setFillColor(NSColor(white: 0, alpha: 0.14).cgColor); c.fillEllipse(in: CGRect(x: 20, y: 11, width: 34, height: 11))
        let tail = CGMutablePath(); tail.move(to: CGPoint(x: 38, y: 18)); tail.addCurve(to: CGPoint(x: 61, y: 15), control1: CGPoint(x: 48, y: 8), control2: CGPoint(x: 52, y: 22))
        c.setLineCap(.round)
        c.addPath(tail); c.setStrokeColor(.white); c.setLineWidth(4.6); c.strokePath()
        c.setFillColor(.white); c.fillEllipse(in: CGRect(x: 32 - r - 1.8, y: 32 - r - 1.8, width: 2 * r + 3.6, height: 2 * r + 3.6))
        c.addPath(tail); c.setStrokeColor(gold); c.setLineWidth(2); c.strokePath()
        c.translateBy(x: 32, y: 32); c.rotate(by: spin)
        c.addEllipse(in: CGRect(x: -r, y: -r, width: 2 * r, height: 2 * r)); c.clip(); c.setFillColor(gold); c.fill(CGRect(x: -r, y: -r, width: 2 * r, height: 2 * r))
        c.setStrokeColor(dark); c.setLineWidth(1.1)
        for (g, n) in [(0.5, 5), (-1.0, 4), (2.2, 4)] as [(CGFloat, Int)] {
            c.saveGState(); c.rotate(by: g)
            for i in 0..<n { let y = 3 + CGFloat(i) * 3.2; c.move(to: CGPoint(x: -r, y: y - 5)); c.addQuadCurve(to: CGPoint(x: r * 0.7, y: y - 3), control: CGPoint(x: 0, y: y + 7)); c.strokePath() }
            c.restoreGState()
        }
    }
}
