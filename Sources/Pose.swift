import Foundation
import simd

typealias V3 = SIMD3<Float>
typealias V2 = SIMD2<Float>

func mix(_ a: Float, _ b: Float, _ t: Float) -> Float { a + (b - a) * t }
func clamp01(_ x: Float) -> Float { min(max(x, 0), 1) }
func smooth(_ x: Float) -> Float { let t = clamp01(x); return t * t * (3 - 2 * t) }
func frac(_ x: Float) -> Float { x - floor(x) }
func wrapAngle(_ a: Float) -> Float { var x = a.truncatingRemainder(dividingBy: 2 * .pi); if x > .pi { x -= 2 * .pi }; if x < -.pi { x += 2 * .pi }; return x }

enum Act: String, CaseIterable, Identifiable {
    case idle, walk, run, sit, loading, sleep, wake, leftPaw, rightPaw, bothPaws, drag, fall, purr, stretch, meow, roll, play
    case lickPaw, washFace, scratchEar, lookAround, catchFly, bellyUp, sneeze
    case dream, turnOver, morningStretch, nodOff
    case pounce, knead, boxing, chaseTail, skid, buttWiggle, flop, pressGlass, peek
    case coverEars, puffUp, droop, eatBowl, bobHead, wave, bigYawn, breakTap

    static let mac: [Act] = [.coverEars, .puffUp, .droop, .eatBowl, .bobHead, .wave, .bigYawn, .breakTap]
    static let mouse: [Act] = [.pounce, .knead, .boxing, .chaseTail, .skid, .buttWiggle, .flop, .pressGlass, .peek]
    static let alone: [Act] = [.lickPaw, .washFace, .scratchEar, .lookAround, .catchFly, .bellyUp, .sneeze]
    static let groups: [(title: String, acts: [Act])] = [
        ("motions.alone", alone),
        ("motions.time", [.dream, .turnOver, .morningStretch, .nodOff]),
        ("motions.mouse", mouse),
        ("motions.mac", mac)
    ]
    static let motions = Set(groups.flatMap(\.acts))
    var extra: Bool { Self.motions.contains(self) }
    var dreaming: Bool { self == .dream || self == .turnOver }
    var rest: Act { dreaming ? .sleep : (Self.alone.contains(self) || self == .nodOff ? .sit : .idle) }
    var id: String { rawValue }
    var label: String {
        L("\(extra ? "motion" : "move").\(rawValue)")      // an extra act's text also names its trigger
    }
    /// Length of one play; nil = lasts as long as the situation does.
    var duration: Float? {
        switch self {
        case .leftPaw, .rightPaw: return 0.42
        case .bothPaws: return 0.5
        case .fall: return 2.6
        case .purr: return 2.0
        case .stretch: return 1.3
        case .wake: return 0.9
        case .meow: return 1.1
        case .lickPaw: return 2.4
        case .washFace: return 2.6
        case .scratchEar: return 1.8
        case .lookAround: return 3
        case .catchFly: return 2
        case .bellyUp: return 3.2
        case .sneeze: return 1.2
        case .dream: return 1.6
        case .turnOver: return 2
        case .morningStretch, .nodOff: return 3
        case .pounce: return 0.9
        case .knead, .flop, .peek: return 2
        case .boxing: return 1.4
        case .chaseTail: return 1.8
        case .skid: return 0.7
        case .buttWiggle: return 1.2
        case .pressGlass: return 1.6
        case .coverEars: return 1.5
        case .puffUp, .wave: return 1.4
        case .droop: return 2.4
        case .eatBowl: return 3
        case .bobHead: return 2.8
        case .bigYawn, .breakTap: return 2
        default: return nil
        }
    }
}

/// Joint positions in cat space: x forward, y left, z up, in units where a standing cat is about 100 tall.
/// Plain floats only, so the springs can walk over the memory.
struct Pose {
    var hip = V3(-17, 0, 33), chest = V3(11, 0, 34), head = V3(23, 0, 58)
    var fl = V3(13, 7, 5), fr = V3(13, -7, 5), hl = V3(-20, 7.5, 5), hr = V3(-20, -7.5, 5)
    var tailBase = V3(-11, 0, 7)
    var headYaw: Float = 0, headPitch: Float = 0.24, headRoll: Float = 0, earBack: Float = 0
    var tailUp: Float = 0.98, tailCurl: Float = 0.135, tailSide: Float = 0, tailSideCurl: Float = 0
    var rollX: Float = 0, rollY: Float = 0, lift: Float = 0, hipR: Float = 14.5
    var chestR: Float = 13.5, eyeOpen: Float = 1, mouth: Float = 0, tuck: Float = 0
    var pawLight: Float = 0, puff: Float = 0
    var squash: Float = 0, tailWave: Float = 0.1      // squash > 0 is tall and thin, < 0 is short and wide

    /// How fast each joint follows its target, and how much it swings past (1 = not at all). Loose parts swing most.
    static let speed: Pose = {
        var p = Pose(); let feet = V3(repeating: 1.5), one = V3(repeating: 1)
        p.pawLight = 1; p.puff = 1
        p.hip = one; p.chest = one; p.head = one * 0.82; p.fl = feet; p.fr = feet; p.hl = feet; p.hr = feet; p.tailBase = one
        p.headYaw = 0.8; p.headPitch = 0.8; p.headRoll = 0.7; p.earBack = 0.95; p.tailUp = 0.55; p.tailCurl = 0.42; p.tailSide = 0.5; p.tailSideCurl = 0.4
        p.rollX = 0.8; p.rollY = 0.8; p.lift = 1; p.hipR = 1; p.chestR = 1; p.eyeOpen = 2; p.mouth = 1.4; p.tuck = 1.2; p.squash = 0.9; p.tailWave = 0.6
        return p
    }()
    static let calm: Pose = {
        var p = Pose(); let feet = V3(repeating: 1), body = V3(repeating: 0.68)
        p.pawLight = 1; p.puff = 1
        p.hip = body; p.chest = body; p.head = V3(repeating: 0.55); p.fl = feet; p.fr = feet; p.hl = feet; p.hr = feet; p.tailBase = V3(repeating: 1)
        p.headYaw = 0.6; p.headPitch = 0.5; p.headRoll = 0.5; p.earBack = 0.35; p.tailUp = 0.75; p.tailCurl = 0.7; p.tailSide = 0.5; p.tailSideCurl = 0.55
        p.rollX = 0.8; p.rollY = 1; p.lift = 0.8; p.hipR = 0.6; p.chestR = 0.6; p.eyeOpen = 1; p.mouth = 0.7; p.tuck = 1; p.squash = 0.34; p.tailWave = 1
        return p
    }()

    /// Moves `a` towards `goal` as if every joint hung on a spring.
    static func spring(_ a: inout Pose, _ v: inout Pose, _ goal: Pose, _ rate: Float, _ dt: Float) {
        let steps = max(1, Int((dt * 240).rounded(.up))), h = dt / Float(steps)
        withUnsafeMutableBytes(of: &a) { ap in withUnsafeMutableBytes(of: &v) { vp in withUnsafeBytes(of: goal) { gp in withUnsafeBytes(of: speed) { sp in withUnsafeBytes(of: calm) { cp in
            let x = ap.bindMemory(to: Float.self), u = vp.bindMemory(to: Float.self), g = gp.bindMemory(to: Float.self), s = sp.bindMemory(to: Float.self), c = cp.bindMemory(to: Float.self)
            for i in 0..<x.count {
                let w = rate * s[i]
                for _ in 0..<steps { u[i] = (u[i] + w * w * h * (g[i] - x[i])) / (1 + 2 * c[i] * w * h); x[i] += u[i] * h }
            }
        } } } } }
    }
    static var still: Pose { var p = Pose(); withUnsafeMutableBytes(of: &p) { for i in $0.indices { $0[i] = 0 } }; return p }

    /// Component-wise interpolation used when the morph gradually neutralizes
    /// a procedural pose. Keeping this continuous avoids a hard pose pop at the
    /// silhouette-freeze boundary while preserving normal cat animation.
    static func interpolated(_ a: Pose, _ b: Pose, _ t: Float) -> Pose {
        var r = a, q = clamp01(t)
        withUnsafeMutableBytes(of: &r) { rb in
            withUnsafeBytes(of: a) { ab in
                withUnsafeBytes(of: b) { bb in
                    let x = rb.bindMemory(to: Float.self), y = ab.bindMemory(to: Float.self), z = bb.bindMemory(to: Float.self)
                    for i in x.indices { x[i] = y[i] + (z[i] - y[i]) * q }
                }
            }
        }
        return r
    }
}

enum EyeMode: Float { case open = 0, happy = 1, closed = 2, dizzy = 3 }

/// Turns "what the cat is doing" into a pose, blending smoothly between moves.
final class Animator {
    private(set) var act = Act.idle
    /// The visible tiger clip may use a different locomotion band from the
    /// procedural cat act. Ordinary cats keep using `act` directly.
    var tigerAct = Act.idle
    private(set) var t: Float = 0
    private(set) var time: Float = 0
    private(set) var pose = Pose()
    private var motion = Pose.still  // how fast every joint is moving
    var turnRate: Float = 0          // set by the follower: turning speed, and speeding up (+) or braking (-)
    var push: Float = 0
    var heading: Float = -2.3        // ground angle; 0 = right, -pi/2 = towards the viewer
    var phase: Float = 0             // walk cycle
    var gait: Float = 1.3            // cycles per second, set by the follower
    var held = false                 // button still down: keep the paw on the ground
    var rollAngle: Float = 0
    var rollSpeed: Float = 5
    var loudness: Float = 0.7
    private(set) var wind: Float = 0 // lifts a cape: 0 hangs, 1 flies straight back
    private var blinkAt: Float = 2, twitchAt: Float = 3
    var toys = Plaything.yarn        // what it may play with
    private(set) var note: (text: String, from: Float, to: Float)?      // a bubble with a message, on top of any move
    func say(_ s: String, after: Float, for long: Float) { note = (s, time + after, time + after + long) }
    func hush() { note = nil }
    private(set) var toy = Plaything.yarn, toyTime: Float = 0, toyShow: Float = 0      // the toy in use; it pops in, and shrinks away when play stops

    private var sleepClock: Float = 0, sleepHeading: Float = 0
    var asleep: Bool { act == .sleep || act.dreaming }
    var sleepTime: Float { act.dreaming ? sleepClock : t }

    var finished: Bool { act.duration.map { t >= $0 } ?? false }

    func play(_ a: Act, restart: Bool = false) {
        guard a != act || restart else { return }
        // A kick of squash and stretch sells the change of move.
        switch (act, a) {
        case (.run, .idle), (.run, .walk), (.roll, _): motion.squash -= 2.6
        case (_, .run): motion.squash -= 1.6
        case (_, .sit), (_, .sleep): motion.squash -= 1.4
        case (_, .meow), (_, .purr): motion.squash += 1.8
        case (_, .bothPaws): motion.squash += 2.4
        case (_, .stretch), (_, .wake): motion.squash += 1
        default: break
        }
        // The chase ends facing where it had spun to, not where it began. A fall sets its own heading.
        if act == .chaseTail, a != .fall { heading = wrapAngle(heading + spin) }
        // Keep the sleep clock running through each dream, including the Z animation.
        let resume = a == .sleep && act.dreaming
        if a == .turnOver { sleepHeading = heading }
        if a.dreaming { sleepClock = asleep ? sleepTime : 2 }
        t = resume ? sleepTime : 0; act = a
        if a == .play { toy = toys.pick }
        if a == .roll { rollAngle = 0 }
    }
    func snap() { pose = target(); motion = Pose.still }
    func seek(_ x: Float) { t = x; toyTime = x; toyShow = act == .play ? 1 : 0; time = x; phase = x * gait; rollAngle = x * rollSpeed; wind = act == .run ? 1 : act == .walk ? 0.45 : 0; snap() }

    func step(_ dt: Float) {
        time += dt
        if act.dreaming { sleepClock += dt }
        wind += ((act == .run ? 1 : act == .walk || act == .drag ? 0.45 : act == .fall ? 0.7 : 0) - wind) * (1 - exp(-7 * dt))
        let d = act.duration
        // While the button is held, freeze the tap at the moment of contact.
        if held, act == .leftPaw || act == .rightPaw || act == .bothPaws, t > 0.16 { t = 0.16 } else { t += dt }
        if let d, t > d { t = d }
        if act == .turnOver { heading = mix(sleepHeading, cos(sleepHeading) <= 0 ? -0.8 : -2.35, smooth((t - 0.4) / 1.2)) }
        if act == .play { toyTime = t }
        toyShow += ((act == .play ? 1 : 0) - toyShow) * (1 - exp(-(act == .play ? 9 : 16) * dt))
        phase = frac(phase + gait * dt)
        if act == .roll { rollAngle += rollSpeed * dt }
        if time > blinkAt + 0.16 { blinkAt = time + .random(in: 1.8...4.5) }
        if time > twitchAt + 0.25 { twitchAt = time + .random(in: 2.5...6) }
        let rate: Float
        switch act {
        case .leftPaw, .rightPaw, .bothPaws: rate = 46
        case .walk, .run, .drag, .roll: rate = 34
        case .sleep, .sit, .loading: rate = 11
        case .play: rate = 24
        case .lookAround, .bellyUp: rate = 13
        case .lickPaw, .washFace: rate = 16
        case .scratchEar, .catchFly, .sneeze: rate = 26
        case .dream, .nodOff: rate = 21
        case .turnOver, .morningStretch: rate = 14
        case .boxing, .buttWiggle, .knead, .chaseTail: rate = 24
        case .pounce, .skid, .pressGlass: rate = 21
        case .flop, .peek: rate = 15
        case .coverEars, .wave, .bigYawn: rate = 17
        case .bobHead, .breakTap, .puffUp: rate = 22
        case .droop, .eatBowl: rate = 13
        default: rate = 19
        }
        // Whole-body rotations wrap, so unwind them before blending back.
        if act != .roll, abs(pose.rollY) > .pi { pose.rollY = wrapAngle(pose.rollY); motion.rollY = 0 }
        let goal = target()
        let keepRoll = act == .roll
        Pose.spring(&pose, &motion, goal, rate, min(dt, 0.05))
        if keepRoll { pose.rollY = goal.rollY; motion.rollY = 0 }
        pose.squash = max(-0.22, min(0.2, pose.squash)); pose.eyeOpen = clamp01(pose.eyeOpen); pose.mouth = max(0, pose.mouth); pose.tuck = clamp01(pose.tuck)
        pose.earBack = max(-0.15, min(1, pose.earBack))
        if act != .roll { pose.tailUp = max(-0.35, pose.tailUp); pose.tailCurl = max(-0.12, pose.tailCurl) }
    }

    var eyes: EyeMode {
        switch act {
        case .sleep: return t > 0.8 ? .closed : .open
        case .purr, .meow: return .happy
        case .play: return toy.happy(t) ? .happy : .open
        case .dream, .turnOver: return .closed
        case .morningStretch: return t < 2.6 ? .happy : .open
        case .nodOff: return t > 1.5 && t < 2.2 ? .closed : .open
        case .knead: return .happy
        case .flop: return t < 1.6 ? .closed : .open
        case .chaseTail: return t > 1.28 ? .dizzy : .open
        case .coverEars: return .closed
        case .bigYawn: return t < 0.32 || t > 1.74 ? .open : .closed
        case .wave, .bobHead: return .happy
        case .fall: return .dizzy
        case .washFace, .scratchEar, .bellyUp: return .happy
        case .sneeze: return t > 0.42 && t < 0.77 ? .closed : .open
        case .wake: return t < 0.55 ? .closed : .open
        case .stretch: return t > 0.35 && t < 0.95 ? .closed : .open
        default: return .open
        }
    }
    /// Extra turn on top of the heading (spinning, turning while purring).
    var spin: Float {
        switch act {
        case .purr: return smooth(t / 2) * 2 * .pi
        case .chaseTail: return smooth(t / 1.28) * 4 * .pi
        case .fall: return smooth(t / 0.8) * 4 * .pi
        default: return 0
        }
    }

    private var viewSide: Float { cos(heading) <= 0 ? 1 : -1 }
    private func foot(_ p: Float, _ amp: Float, _ lift: Float) -> V3 {
        let p = frac(p)
        if p < 0.55 { return V3(amp * (1 - 2 * p / 0.55), 0, 0) }
        let q = (p - 0.55) / 0.45
        return V3(amp * (-1 + 2 * smooth(q)), 0, lift * sin(.pi * q))
    }

    private func target() -> Pose {
        var p = Pose()
        let breathe = sin(time * 2.4)
        switch act {
        case .idle, .purr, .meow, .leftPaw, .rightPaw, .bothPaws:
            p.head.z += breathe * 0.7; p.chest.z += breathe * 0.4
            p.tailUp += sin(time * 1.7) * 0.14; p.tailCurl += sin(time * 1.7 - 0.9) * 0.1; p.tailSide = sin(time * 1.1) * 0.3
        case .lickPaw, .washFace, .scratchEar, .lookAround, .catchFly, .bellyUp, .sneeze: sittingMotion(&p)
        case .dream, .turnOver:
            loaf(&p)
            p.headYaw = 0.5 * viewSide; p.tailSide *= viewSide; p.tailSideCurl *= viewSide
            if act == .dream {
                let twitch = sin(t * 25) * max(0, sin(t * 9))
                p.fl += V3(8, 0, 7) * max(0, twitch); p.fr.x -= 9 * twitch
                p.tailSideCurl += 0.3 * twitch; p.tailCurl = 0.11 * sin(t * 12)
                p.earBack = 0.3 * abs(twitch); p.mouth = 0.14
            } else {
                let turn = sin(.pi * t / 2)
                p.rollX = (cos(sleepHeading) <= 0 ? -1 : 1) * turn * 1.12; p.lift = 5 * turn
                p.head.z += 11 * turn; p.headRoll -= 0.42 * turn
                p.head.y -= 9 * turn; p.earBack = 0.55 * turn
                p.tailSide *= 1 - 2 * turn
            }
        case .morningStretch:
            if t < 1.5 { bow(&p); p.head.z -= 5 * sin(t * 2); p.fl.x += 6; p.fr.x += 4 }
            else {
                let back = sin((t - 1.5) * 2.094)
                p.hip.z -= 15 * back; p.hl.x -= 24 * back; p.hr.x -= 18 * back
                p.headPitch += 0.48 * back; p.head.z += 7 * back; p.tailUp -= 0.9 * back
            }
            p.earBack = 0.22; p.mouth = 0.35
        case .nodOff:
            sit(&p)
            let sink = smooth(t / 2.1) - smooth((t - 2.14) / 0.17)
            p.head += V3(12, 0, -26) * sink; p.headPitch -= 0.75 * sink; p.chest.z -= 10 * sink
            p.earBack = sink; p.eyeOpen = 1 - sink; p.headYaw = viewSide * 0.5
            p.lift = 5 * sin(.pi * clamp01((t - 2.18) / 0.34))
        case .pounce, .knead, .boxing, .chaseTail, .skid, .buttWiggle, .flop, .pressGlass, .peek: mouseMotion(&p)
        case .coverEars, .puffUp, .droop, .eatBowl, .bobHead, .wave, .bigYawn, .breakTap: macMotion(&p)
        case .walk: walk(&p)
        case .run: run(&p)
        case .sit: sit(&p)
        case .play: toy.pose(&p, t)
        case .loading:
            sit(&p)
            p.headRoll = sin(time * 2.6) * 0.2; p.head.y = -sin(time * 2.6) * 2.5
        case .sleep:
            if t < 0.45 { sit(&p) } else { loaf(&p) }
        case .wake:
            if t < 0.12 { loaf(&p) } else if t < 0.65 { bow(&p) }
        case .stretch: if t < 1.1 { bow(&p); p.tailUp += sin(time * 6) * 0.1 }
        case .drag:
            walk(&p)
            let hl = p.hl, hr = p.hr
            bow(&p)
            p.hl = hl; p.hr = hr
            p.hip = V3(-13, 0, 35); p.chest = V3(15, 0, 24); p.head = V3(25, 0, 41)
            p.fl = V3(32, 5, 7); p.fr = V3(32, -5, 7)
        case .roll:
            p.hip = V3(-6, 0, 21); p.chest = V3(6, 0, 23); p.head = V3(9, 0, 27); p.hipR = 18.5; p.chestR = 18
            p.fl = V3(12, 5, 11); p.fr = V3(12, -5, 11); p.hl = V3(3, 7, 7); p.hr = V3(3, -7, 7)
            p.headPitch = -0.7; p.earBack = 0.8; p.tuck = 1; p.tailBase = V3(-13, 0, -4); p.tailUp = -1.2; p.tailCurl = 0.62; p.tailWave = 0
            p.rollY = rollAngle
        case .fall:
            p.tailUp = 0.5
            if t < 0.8 {
                run(&p); p.head.z += 4
            } else if t < 2.15 {
                let k = sin(time * 9) * 1.5
                p.rollX = .pi * 0.9; p.lift = 2
                p.hip = V3(-16, 0, 33); p.chest = V3(12, 0, 34); p.head = V3(34, 0, 37); p.headPitch = -0.85; p.headYaw = 0.35 * viewSide
                p.fl = V3(14 + k, 8, 1); p.fr = V3(10 - k, -8, 1); p.hl = V3(-20 - k, 8, 1); p.hr = V3(-16 + k, -8, 1)
                p.tailUp = 0; p.tailCurl = 0.02
            } else { loaf(&p); p.head.z += 8 }
        }

        switch act {
        case .leftPaw, .rightPaw, .bothPaws:
            let both = act == .bothPaws, hit: Float = 0.07
            if t < hit {                                   // lift the paw
                let up = V3(25, 0, 32)
                p.squash = 0.07
                if both { p.lift = 9; p.fl = up + V3(4, 6, -6); p.fr = up + V3(4, -6, -6); p.chest.z += 6; p.head += V3(0, 0, 5) }
                else {
                    p.chest += V3(0, 0, 4); p.head += V3(-2, 0, 4)
                    if act == .leftPaw { p.fl = up + V3(0, 7, 0) } else { p.fr = up + V3(0, -7, 0) }
                }
            } else if t < 0.3 {                            // and slap it down on the pointer
                p.chest = V3(16, 0, 26); p.head = V3(28, 0, 45); p.headPitch = 0.05
                if both || act == .leftPaw { p.fl = V3(32, 4, 5) }
                if both || act == .rightPaw { p.fr = V3(32, -4, 5) }
                p.tailUp = 1.5; p.squash = both ? -0.12 : -0.07
            }
        case .meow:
            let k = smooth(t / 0.12) * (1 - smooth((t - 0.8) / 0.25))
            p.squash = 0.07 * k; p.headPitch = 0.24 + 0.3 * k; p.head.z += 3 * k; p.mouth = k; p.earBack = 0.35 * k
        case .purr:
            p.head.y = sin(time * 40) * 0.5; p.hip.y = -sin(time * 40) * 0.5; p.headPitch = 0.22
            let f = phase * 1
            p.fl += foot(f, 3, 4); p.hr += foot(f, 3, 4); p.fr += foot(f + 0.5, 3, 4); p.hl += foot(f + 0.5, 3, 4)
        default: break
        }

        if act.extra { p.pawLight = 1 }
        // At rest, look towards the person at the screen, and keep the resting tail on the visible side.
        let look = wrapAngle(-.pi / 2 - heading)
        switch act {
        case .sit, .loading, .sleep: p.headYaw = max(-0.5, min(0.5, look)); p.tailSide *= viewSide; p.tailSideCurl *= viewSide
        case .idle: p.headYaw = max(-0.25, min(0.25, look))
        default: break
        }
        if act == .idle || act == .walk || act == .run {
            let lean = push * 6, bend = max(-1, min(1, turnRate * 0.09))
            p.chest.x -= lean * 0.4; p.head.x -= lean; p.head.z -= abs(lean) * 0.3; p.hip.z -= max(0, -lean) * 0.6; p.earBack += max(0, push) * 0.5
            p.tailUp -= push * 0.12; p.tailSide -= bend * 0.8; p.tailSideCurl -= bend * 0.05
            p.headYaw += bend * 0.35; p.headRoll -= bend * 0.16; p.head.y += bend * 3; p.hip.y -= bend * 2
        }
        if [.idle, .sit, .walk, .loading, .play].contains(act) {
            if time > blinkAt { p.eyeOpen = 0 }
            if time > twitchAt { p.earBack += 0.3 }
        }
        return p
    }

    private func sittingMotion(_ p: inout Pose) {
        sit(&p)
        let side = viewSide, end = act.duration! - t
        p.tailSide *= side; p.tailSideCurl *= side
        p.headYaw = side * 0.35
        func nearPaw(_ v: V3) { if side > 0 { p.fl = v } else { p.fr = v } }
        switch act {
        case .lickPaw:
            let lick = sin(t * 11)
            nearPaw(V3(34, side * 6, 43 + 2 * lick))
            p.head = V3(12, 0, 57 - 3 * lick); p.headPitch = 0.11 - 0.13 * lick
            p.mouth = 0.55 + 0.3 * lick; p.eyeOpen = 0.5; p.earBack = 0.2
        case .washFace:
            let w = 8 * t
            p.headRoll = -0.32 * side; p.head.z = 54; p.earBack = 0.38 + 0.22 * sin(w)
            nearPaw(V3(23 + 13 * cos(w), side * 21, 58 + 17 * sin(w)))
        case .scratchEar:
            let scratch = sin(t * 32)
            p.head = V3(5, side * 4, 51); p.headRoll = -side * (0.46 + 0.08 * scratch)
            p.earBack = 0.68; p.mouth = 0.2
            let lift = smooth(t / 0.26) * smooth(end / 0.25)
            let paw = V3(5, side * 11, 5) + V3(-9, side * 18, 50 + 12 * scratch) * lift
            if side > 0 { p.hl = paw } else { p.hr = paw }
        case .lookAround:
            let turn = sin(t * 3.1), up = smooth((t - 1.95) / 0.45)
            p.headYaw += turn * (1 - up); p.head.y = turn * 5; p.headPitch += 0.62 * up
            p.earBack = abs(turn) * 0.45; p.headRoll = -turn * 0.16
        case .catchFly:
            let hop = sin(.pi * clamp01((t - 1.05) / 0.62)), snap = smooth((t - 1.26) / 0.11)
            p.headYaw += sin(t * 6) * (1 - hop) * 0.58; p.headPitch += 0.4 * sin(t * 1.8)
            p.lift = 21 * hop; p.squash = 0.09 * hop; p.earBack = 0.42 * hop
            let y = 30 - 23 * snap
            p.fl += V3(35, y - 5, 71) * hop; p.fr += V3(35, 5 - y, 71) * hop
        case .bellyUp:
            let roll = smooth(t / 0.72) * smooth(end / 0.86)
            p.rollX = side * 3.05 * roll; p.lift = 4 * roll; p.earBack = 0.65
            p.hip = V3(-15, 0, 32); p.chest = V3(12, 0, 32); p.head = V3(34, 0, 30)
            p.headPitch = -0.73; p.headYaw = -side * 0.45
            p.fl = V3(20, 7, 4); p.fr = V3(20, -7, 4); p.hl = V3(-11, 10, 0); p.hr = V3(-11, -10, 0)
            p.tailBase = V3(-12, 0, 0); p.tailUp = 0; p.tailCurl = 0.02; p.tailSide = sin(t * 5) * 0.88; p.tailSideCurl = 0
        case .sneeze:
            let back = smooth(t / 0.38) - smooth((t - 0.42) / 0.1)
            let achoo = smooth((t - 0.42) / 0.1) - smooth((t - 0.58) / 0.28)
            p.head += V3(13, 0, -18) * achoo - V3(6, 0, -4) * back
            p.headPitch += back * 0.55 - achoo * 0.7; p.mouth = back * 0.4 + achoo
            p.earBack = achoo; p.squash = -0.16 * achoo
        default: break
        }
    }

    private func mouseMotion(_ p: inout Pose) {
        let side = viewSide
        switch act {
        case .pounce:
            bow(&p)
            let leap = sin(.pi * clamp01((t - 0.18) / 0.39))
            let forward = smooth((t - 0.18) / 0.32)
            p.head += V3(-7 + 11 * forward, 0, 15 * leap)
            p.chest.z += 13 * leap; p.hip.z -= 11 * (1 - forward); p.lift = 22 * leap
            p.fl = V3(20 + 13 * forward, 5, 5 + 15 * leap); p.fr = p.fl - V3(0, 10, 0)
            p.tailUp -= 0.8 * leap; p.tailCurl = 0.025
            p.squash = 0.18 * leap - 0.1; p.earBack = 0.5 * leap; p.headPitch = -0.1
        case .knead:
            let push = sin(2 * .pi * t)
            p.fl = V3(31, 8, 6 + 14 * max(0, push)); p.fr = V3(31, -8, 6 + 14 * max(0, -push))
            p.chest = V3(14, -3 * push, 27); p.head.z = 46 + abs(push) * 3; p.headRoll = push * 0.14
            p.headYaw = side * 0.5; p.earBack = 0.26; p.tailSide = push * 0.4
        case .boxing:
            let jab = sin(20 * t), up = smooth(t / 0.2) * smooth((1.4 - t) / 0.23)
            p.hip = V3(-10, 0, 31); p.chest = V3(-2, 0, 49); p.head = V3(2, 0, 72)
            p.hl.x = -9; p.hr.x = -9; p.headYaw = -jab * 0.25; p.earBack = 0.58
            p.fl += V3(16 + 17 * jab, 4, 42 + 7 * jab) * up
            p.fr += V3(16 - 17 * jab, -4, 42 - 7 * jab) * up
            p.mouth = 0.33 * abs(jab); p.tailUp = 0.2
        case .chaseTail:
            if t < 1.28 {
                run(&p); p.headYaw = 1.1; p.head.y = 13; p.hip.y = 6
                p.tailUp = 0.42; p.tailSide = 1.1; p.tailSideCurl = 0.27; p.earBack = 0.32
            } else { sit(&p); p.headRoll = 0.34 * sin(t * 12); p.headYaw = 0.48 * side; p.mouth = 0.28 }
        case .skid:
            let slide = 1 - smooth(t / 0.58)
            p.hip = V3(-18 - 14 * slide, 0, 19); p.chest = V3(-4 - 15 * slide, 0, 38)
            p.head = V3(-7 - 14 * slide, 0, 60); p.headPitch = 0.55
            p.fl.x = 29 - 12 * slide; p.fr.x = p.fl.x; p.tailUp = 1.35; p.earBack = 0.84; p.mouth = 0.43
        case .buttWiggle:
            bow(&p)
            p.hip.y = 10 * sin(t * 21); p.tailSide = sin(t * 16); p.headPitch = -0.14; p.earBack = 0.36
            p.hl.y += p.hip.y; p.hr.y += p.hip.y
        case .flop:
            let down = smooth(t / 0.32) * smooth((2 - t) / 0.47)
            p.rollX = -side * 1.55 * down; p.lift = -5 * down
            p.head = V3(34, 0, 36); p.headRoll = 0.3 * side; p.headPitch = 0.72; p.headYaw = side * 0.45
            p.chestR += 3 * sin(.pi * t / 2); p.earBack = 0.58
            p.tailUp = 0; p.tailCurl = 0.05; p.tailSide = 0.1
        case .pressGlass:
            let up = smooth(t / 0.24) * smooth((1.6 - t) / 0.24)
            p.hip = V3(-6, 0, 28); p.hl.x = -7; p.hr.x = -7
            p.chest = V3(10, 0, 48); p.head = V3(15, 0, 69)
            p.fl += V3(15 - 17 * side, 14 + 10 * side, 66) * up
            p.fr += V3(15 + 17 * side, -14 + 10 * side, 66) * up
            p.headYaw = side * 0.49; p.squash = -0.17; p.earBack = 0.54; p.eyeOpen = 0.57; p.mouth = 0.22
        case .peek:
            loaf(&p)
            let rise = sin(.pi * clamp01((t - 0.32) / 1.56))
            p.chest.z += 18 * rise; p.head.z += 34 * rise; p.headRoll = side * rise * 0.27
            p.headYaw = side * 0.58; p.earBack = 0.65 * (1 - rise)
        default: break
        }
    }

    private func macMotion(_ p: inout Pose) {
        let side = viewSide, end = act.duration! - t
        let up = smooth(t / 0.3) * smooth(end / 0.29)
        switch act {
        case .coverEars:
            sit(&p)
            p.head.z = 49; p.headPitch = 0.05; p.earBack = 0.7
            p.fl += V3(-1, 16, 61) * up; p.fr += V3(-1, -16, 61) * up
        case .puffUp:
            p.hip.z += 11 * up; p.chest.z += 8 * up; p.hipR += 5 * up; p.chestR += 4 * up
            p.tailUp = 0.95; p.tailCurl = 0.02; p.puff = up; p.earBack = 0.86 * up
            p.head = V3(30, 0, 47); p.headYaw = side * 0.4; p.mouth = 0.52 * up; p.squash = 0.1 * up
        case .droop:
            let sink = smooth(t / 1.45)
            p.hip.z -= 17 * sink; p.chest.z -= 14 * sink; p.head.z -= 30 * sink
            p.headPitch -= 0.48 * sink; p.headYaw = side * 0.46; p.eyeOpen = 1 - sink * 0.62
            p.earBack = sink; p.tailUp -= 1.32 * sink; p.tailCurl *= 1 - sink
        case .eatBowl:
            bow(&p)
            let bite = sin(t * 11)
            p.head = V3(29, 0, 32 - 6 * bite); p.headPitch = -0.5 - 0.23 * bite
            p.earBack = 0.26; p.mouth = 0.42 + 0.38 * bite; p.eyeOpen = 0.7 - 0.25 * bite; p.headYaw = side * 0.27
            p.fl.x = 23; p.fr.x = 23; p.tailSide = sin(t * 4) * 0.5
        case .bobHead:
            sit(&p)
            let beat = sin(t * 11.22)
            p.head.z += 6 * beat; p.headRoll = sin(t * 5.61) * 0.29
            p.headPitch += beat * 0.28; p.headYaw = side * 0.6
            p.earBack = 0.2 - beat * 0.19; p.mouth = max(0, beat) * 0.32
        case .wave, .breakTap:
            sit(&p)
            p.headYaw = max(-1, min(1, wrapAngle(-.pi / 2 - heading))); p.earBack = 0.12
            var paw = V3(12, 5 * side, 5)
            if act == .wave {
                paw += V3(-12, side * (35 + 11 * sin(t * 16)), 57 + 6 * cos(t * 16)) * up
                p.headRoll = side * 0.18; p.mouth = 0.46 * up
            } else {
                let taps = abs(sin(3 * .pi * clamp01((t - 0.32) / 1.35)))
                paw += V3(8 * up, 23 * side * up, 30 * taps)
                p.headPitch -= 0.19 * taps
            }
            if side > 0 { p.fl = paw } else { p.fr = paw }
        case .bigYawn:
            sit(&p)
            let open = smooth((t - 0.12) / 0.65) * smooth(end / 0.62)
            p.headPitch += 0.55 * open; p.headYaw = side * 0.68; p.head.z += open * 5
            p.mouth = 1.48 * open; p.earBack = 0.65 * open
        default: break
        }
    }

    private func walk(_ p: inout Pose) {
        let a: Float = 11, w = phase * 2 * .pi
        p.fl += foot(phase, a, 8); p.hr += foot(phase + 0.08, a, 7); p.fr += foot(phase + 0.5, a, 8); p.hl += foot(phase + 0.58, a, 7)
        let bob = sin(w * 2) * 1.6
        p.hip.z += bob; p.chest.z -= bob * 0.6; p.head.z -= bob * 0.5; p.head.x += sin(w * 2 + 0.6) * 0.9
        p.hip.y = sin(w) * 1.2; p.chest.y = -sin(w) * 1
        p.tailUp = 0.95 + sin(w * 2) * 0.07; p.tailSide = sin(w) * 0.32; p.tailCurl = 0.15; p.tailWave = 0.14; p.squash = sin(w * 2 + 0.5) * 0.022; p.headRoll = sin(w) * 0.045
    }
    private func run(_ p: inout Pose) {
        let w = phase * 2 * .pi, s = sin(w), c = cos(w)
        p.hip = V3(-18 - s * 4, 0, 29 + c * 4); p.chest = V3(12 + s * 4, 0, 30 - c * 3); p.head = V3(27 + s * 3, 0, 50 - c * 2.5)
        p.lift = max(0, s) * 7
        p.fl = V3(14 + s * 20, 6, 5 + max(0, c) * 9); p.fr = V3(14 + sin(w - 0.5) * 20, -6, 5 + max(0, cos(w - 0.5)) * 9)
        p.hl = V3(-17 - s * 19, 6.5, 5 + max(0, -c) * 7); p.hr = V3(-17 - sin(w - 0.4) * 19, -6.5, 5 + max(0, -cos(w - 0.4)) * 7)
        p.squash = s * 0.05; p.tailUp = 0.6 + c * 0.2; p.tailCurl = 0.07 + s * 0.05; p.tailWave = 0.16; p.earBack = 0.35; p.hipR = 13.5; p.chestR = 12.5
    }
    private func sit(_ p: inout Pose) {
        let b = sin(time * 2.1)
        p.hip = V3(-8, 0, 17); p.chest = V3(4, 0, 38 + b * 0.5); p.head = V3(9, 0, 63 + b * 0.8); p.hipR = 18.5 + b * 0.2; p.chestR = 14.5
        p.fl = V3(12, 5, 5); p.fr = V3(12, -5, 5); p.hl = V3(5, 11, 5); p.hr = V3(5, -11, 5)
        p.tailBase = V3(-13, 0, -10); p.tailUp = -0.1; p.tailCurl = 0.07 + max(0, sin(time * 1.3)) * 0.09
        p.tailSide = 0.85 + sin(time * 0.9) * 0.12; p.tailSideCurl = 0.25 + sin(time * 0.9 - 0.8) * 0.07; p.tailWave = 0
    }
    private func loaf(_ p: inout Pose) {
        let b = sin(time * 1.6)
        p.hip = V3(-12, 0, 15 + b * 0.5); p.chest = V3(6, 0, 14); p.head = V3(17, 3, 20 + b * 0.5); p.hipR = 16 + b * 0.5; p.chestR = 14
        p.fl = V3(14, 7, 5); p.fr = V3(14, -7, 5); p.hl = V3(-6, 11, 5); p.hr = V3(-6, -11, 5)
        p.headPitch = 0.1; p.headRoll = 0.13; p.tailBase = V3(-13, 0, -9); p.tailUp = 0; p.tailCurl = 0; p.tailSide = 1; p.tailSideCurl = 0.42; p.tailWave = 0
    }
    private func bow(_ p: inout Pose) {
        p.hip = V3(-14, 0, 37); p.chest = V3(15, 0, 19); p.head = V3(24, 0, 34); p.headPitch = 0.2
        p.fl = V3(35, 6, 5); p.fr = V3(35, -6, 5); p.tailUp = 1.2; p.tailCurl = 0.1
    }
}
