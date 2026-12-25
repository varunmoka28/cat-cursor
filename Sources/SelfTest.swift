import AppKit
import QuartzCore
import SwiftUI
import simd

/// Tests that use a scripted mouse, so the real pointer is never moved.
enum SelfTest {
    /// Runs the follower without any window and checks each reaction.
    static func logic() -> Bool {
        var ok = true
        func check(_ n: String, _ b: Bool, _ note: String = "") { print(b ? "PASS" : "FAIL", n, note); ok = ok && b }
        check("default locate delay is 0.6 seconds", Model.defaultLocateDelay == 0.6)
        func run(_ secs: Double, _ f: Follower, _ g: (Double, Int) -> MouseSample) -> Set<Act> { var s = Set<Act>(); for i in 0..<Int(secs * 60) { f.step(1 / 60, g(Double(i) / 60, i)); s.insert(f.anim.act) }; return s }
        func peakLocate(_ secs: Double, _ f: Follower, _ g: (Double, Int) -> MouseSample) -> CGFloat {
            var peak: CGFloat = 1
            for i in 0..<Int(secs * 60) { f.step(1 / 60, g(Double(i) / 60, i)); peak = max(peak, f.locateScale) }
            return peak
        }
        func traceLocate(_ secs: Double, _ f: Follower, _ g: (Double, Int) -> MouseSample) -> [CGFloat] {
            (0..<Int(secs * 60)).map { i in f.step(1 / 60, g(Double(i) / 60, i)); return f.locateScale }
        }
        func at(_ x: CGFloat, _ y: CGFloat) -> MouseSample { var m = MouseSample(); m.p = CGPoint(x: x, y: y); return m }
        func fresh() -> Follower { let f = Follower(); f.size = 0.72; f.jump(to: CGPoint(x: 500, y: 500)); _ = run(1.5, f) { _, _ in at(500, 500) }; return f }

        let alone = ["lickPaw", "washFace", "scratchEar", "lookAround", "catchFly", "bellyUp", "sneeze"]
        let sitter = fresh(); sitter.allowSleep = false
        var order = alone
        sitter.pick = { pool in pool.first { $0.rawValue == order.first }.map { a in order.removeFirst(); return a } ?? pool[0] }
        let acts = run(600, sitter) { _, _ in at(500, 500) }
        for name in alone { check("sitting break: \(name)", acts.contains { $0.rawValue == name }) }
        let still = at(500, 500)
        func sample(_ a: Act, _ start: Act) -> (safe: Bool, jump: Float) {
            let b = Animator(); b.play(start); b.seek(5); b.play(a)
            let frames = Int((60 * (a.duration ?? 3)).rounded(.up))
            var peak: Float = 0
            for i in 0..<(frames + 60) {
                if i == frames { b.play(start) }
                let old = b.pose; b.step(1 / 60); let p = b.pose
                guard withUnsafeBytes(of: p, { $0.bindMemory(to: Float.self).allSatisfy(\.isFinite) }) else { return (false, .infinity) }
                for joint in [\Pose.head, \.hip, \.chest, \.fl, \.fr, \.hl, \.hr, \.tailBase] {
                    guard simd_length(p[keyPath: joint]) < 95 else { return (false, .infinity) }
                    peak = max(peak, simd_distance(p[keyPath: joint], old[keyPath: joint]))
                }
            }
            return (true, peak)
        }
        let limit = Act.allCases.prefix(17).map { sample($0, .idle).jump }.max()!
        let motions = Act.groups.flatMap(\.acts)
        check("one group per new motion", Set(motions) == Set(Act.allCases.dropFirst(17)) && Set(motions).count == motions.count)
        for a in motions {
            let stage = Stage(); stage.play(a)
            check("\(a) preview", stage.anim.act == a && stage.act == a)
            let result = sample(a, a.rest)
            check("\(a) springs", result.safe && result.jump <= limit, "\(result.jump) <= \(limit)")
            for (input, response) in [(MouseSample(p: still.p, leftClicks: 1), Act.leftPaw), (at(600, 500), .run),
                                      (MouseSample(p: still.p, scroll: 3), .roll), (MouseSample(p: still.p, volume: 0.4), .meow),
                                      (MouseSample(p: still.p, busy: true), .loading)] {
                let f = fresh(); f.anim.play(a); f.anim.step(0.05)
                f.step(1 / 60, input)
                check("\(response) interrupts \(a)", f.anim.act == response, f.anim.act.rawValue)
            }
        }
        if ProcessInfo.processInfo.environment["CATCURSOR_DIR"] != nil {
            let model = Model(), before = model.mutedMotions
            model.mutedMotions = Set(motions)
            check("motion switches survive a restart", Model().mutedMotions == Set(motions))
            model.mutedMotions = before
        }
        let texts = ["motions.title"] + Act.groups.map(\.title) + motions.map { "motion.\($0.rawValue)" }
        // "What it reacts to" and the Motions popover both walk Act.groups and write out Act.label.
        check("every extra act is written out from the one list", Set(motions) == Set(Act.allCases.filter(\.extra)) && motions.allSatisfy { $0.label == L("motion.\($0.rawValue)") })
        for lang in Lang.all where lang.file == nil {
            check("\(lang.id) motion labels", texts.allSatisfy { lang.texts[$0]?.isEmpty == false })
            check("\(lang.id) motions name their trigger", motions.allSatisfy { lang.texts["motion.\($0.rawValue)"]?.contains { ":：".contains($0) } == true })
        }
        for a in Act.alone {
            let f = fresh(); f.allowSleep = false; f.mutedMotions = [a]
            check("muted \(a)", !run(300, f) { _, _ in still }.contains(a))
        }
        let typing = fresh()
        let typed = run(130, typing) { _, i in MouseSample(p: still.p, typed: i % 60 == 0) }
        check("no sitting or sleeping extras during typing", typed.isDisjoint(with: motions))
        let playing = fresh(); playing.toy = .yarn; playing.allowSleep = false
        check("sitting breaks between toys", !run(120, playing) { _, _ in still }.isDisjoint(with: Act.alone))
        let nap = fresh()
        var sleepStarts: [Double] = [], closed = true, continuous = true
        var prev: Act = .idle, elapsed: Float = 0
        for i in 0..<9000 {
            nap.step(1 / 60, still)
            let a = nap.anim
            if a.act == .sleep || ["dream", "turnOver"].contains(a.act.rawValue) {
                if prev != a.act { sleepStarts.append(Double(i) / 60) }
                if elapsed > 1 { closed = closed && a.eyes == .closed && Effects.active(a) }
                elapsed += 1 / 60
            } else if elapsed > 1 { continuous = false }
            prev = a.act
        }
        check("sleep alternates with dreams", sleepStarts.count >= 5 && continuous && closed, "\(sleepStarts)")
        for act in [Act.dream, .turnOver] {
            for muted in [false, true] {
                let f = fresh(); f.pick = { $0.contains(act) ? act : $0[0] }
                if muted { f.mutedMotions = [act] }
                var seen = false, stable = true, last: Float = 0
                for _ in 0..<9000 {
                    f.step(1 / 60, still)
                    if f.anim.act == act { seen = true }
                    if f.anim.asleep {
                        if last > 1 { stable = stable && f.anim.eyes == .closed && abs(f.anim.sleepTime - last - 1 / 60) < 0.001 }
                        last = f.anim.sleepTime
                    }
                }
                check("\(act) keeps sleeping, muted \(muted)", stable && seen != muted)
            }
        }
        check("sleep cadence", zip(sleepStarts, sleepStarts.dropFirst()).enumerated().allSatisfy { i, pair in
            let diff = pair.1 - pair.0
            return i.isMultiple(of: 2) ? (20...40.1).contains(diff) : (1.59...2.05).contains(diff)
        })
        let morning = fresh()
        func greet(_ f: Follower, _ hour: Int, _ day: Int, _ active: Bool = true) -> Bool {
            run(5, f) { _, i in MouseSample(p: still.p, leftClicks: active && i == 0 ? 1 : 0, hour: hour, day: day) }.contains(.morningStretch)
        }
        check("no greeting before five, at eleven or without activity", !greet(morning, 4, 1) && !greet(morning, 11, 1) && !greet(morning, 6, 1, false))
        check("first activity each morning", greet(morning, 5, 1) && !greet(morning, 10, 1) && greet(morning, 10, 2))
        morning.mutedMotions = [.morningStretch]
        check("muted morning", (3...20).allSatisfy { !greet(morning, 7, $0) })
        if ProcessInfo.processInfo.environment["CATCURSOR_DIR"] != nil {
            let m = Model(), old = m.morningDay
            m.morningDay = 42; let f = fresh(); f.morningDay = Model().morningDay
            check("morning survives restart", !greet(f, 8, 42)); m.morningDay = old
        }
        for hour in [5, 23, 3] {
            let f = fresh(); f.allowSleep = false
            f.pick = { $0.contains(.nodOff) ? .nodOff : $0[0] }
            var starts: [Int] = []
            for i in 0..<26000 {
                let old = f.anim.act
                f.step(0.05, MouseSample(p: still.p, hour: hour))
                if old != .nodOff && f.anim.act == .nodOff { starts.append(i) }
            }
            check("nod off at \(hour)", hour == 5 ? starts.isEmpty : starts.count == 2 && starts[1] - starts[0] >= 24000)
            let off = fresh(); off.mutedMotions = [.nodOff]; off.pick = f.pick
            check("muted nod at \(hour)", !run(90, off) { _, _ in MouseSample(p: still.p, hour: hour) }.contains(.nodOff))
        }
        func clicks(_ n: Int, _ step: Int = 10, _ dx: CGFloat = 0) -> [Act] {
            var out: [Act] = []; let f = fresh()
            for i in 0..<(n * step + 100) {
                f.step(1 / 60, MouseSample(p: CGPoint(x: 500 + (i >= step ? dx : 0), y: 500), leftClicks: i < n * step && i % step == 0 ? 1 : 0))
                if let a = f.cue { out.append(a) }
                if f.anim.act.extra && out.last != f.anim.act { out.append(f.anim.act) }
            }
            return out
        }
        check("two taps then pounce", clicks(2).map(\.rawValue) == ["leftPaw", "leftPaw", "pounce"])
        check("one tap, late tap and distant tap", clicks(1) == [.leftPaw] && clicks(2, 22) == [.leftPaw, .leftPaw] && clicks(2, 12, 7) == [.leftPaw, .leftPaw])
        check("six clicks replace pounce with boxing", clicks(6) == Array(repeating: .leftPaw, count: 6) + [.boxing] && !clicks(5).contains(.boxing))
        let screen = CGRect(x: 0, y: 0, width: 1000, height: 800)
        func gesture(_ act: Act, _ near: Bool, _ off: Bool = false) -> Set<Act> {
            let f = fresh()
            if off { f.mutedMotions = [act] }
            return run(off ? 30 : 6, f) { _, i in
                var m = MouseSample(p: still.p, screens: [screen])
                switch act {
                case .pounce, .boxing:
                    m.leftClicks = i % 10 == 0 && i < (act == .pounce ? 20 : 60) ? 1 : 0
                case .knead, .flop:
                    m.left = i < (near ? 30 : 105); m.leftClicks = i == 0 ? 1 : 0
                    if act == .flop { m.p.x += CGFloat(min(i, 30) * 2) }
                case .chaseTail:
                    let n = near ? 192 : 120, angle = 4 * CGFloat.pi * CGFloat(min(i, n)) / CGFloat(n)
                    m.p = CGPoint(x: 450 + 50 * cos(angle), y: 500 + 50 * sin(angle))
                case .skid: m.p.x = 150 + CGFloat(min(i, 13)) * (near ? 38 : 40)
                case .buttWiggle: m.p.x += min(i / 4, near ? 5 : 6).isMultiple(of: 2) ? 0 : 7
                case .pressGlass: m.p = CGPoint(x: 0, y: 400); if near { m.screens.append(screen.offsetBy(dx: -1000, dy: 0)) }
                case .peek: m.p = CGPoint(x: near ? 9 : 4, y: 4)
                default: break
                }
                return m
            }
        }
        for a in Act.mouse {
            let seen = gesture(a, false)
            check("\(a) gesture", seen.contains(a), "\(seen)")
            if a != .boxing && a != .pounce { check("\(a) near miss", !gesture(a, true).contains(a)) }
            check("\(a) muted", !gesture(a, false, true).contains(a))
        }
        let held = fresh()
        let pressing = MouseSample(p: still.p, left: true)
        held.step(1 / 60, MouseSample(p: still.p, left: true, leftClicks: 1))
        _ = run(6, held) { _, _ in pressing }
        check("kneads past one cycle", held.anim.act == .knead)
        held.step(1 / 60, still); check("release ends kneading", held.anim.act != .knead)
        for point in [CGPoint(x: 999, y: 380), CGPoint(x: 400, y: 0)] {
            let f = fresh()
            let edge = MouseSample(p: point, screens: [screen])
            check("glass waits for a pause", !run(0.55, f) { _, _ in edge }.contains(.pressGlass))
            check("outside edge \(point)", run(1, f) { _, _ in edge }.contains(.pressGlass))
        }
        let top = fresh()
        check("menu bar is not glass", !run(4, top) { _, _ in MouseSample(p: CGPoint(x: 500, y: 799), screens: [screen]) }.contains(.pressGlass))
        for a in motions {
            let f = fresh()
            f.step(1 / 60, MouseSample(p: still.p, left: true, leftClicks: 1)); f.anim.play(a)
            f.step(1 / 60, MouseSample(p: CGPoint(x: 510, y: 500), left: true))
            check("drag interrupts \(a)", f.anim.act == .drag)
        }
        let stale = fresh()
        stale.step(1 / 60, MouseSample(p: still.p, leftClicks: 2))
        check("mouse wishes expire", !run(4, stale) { t, _ in MouseSample(p: still.p, busy: t < 2.2) }.contains(.pounce))
        let full = fresh()
        var volumeOrder: [String] = []
        for i in 0..<200 {
            let old = full.anim.act
            full.step(1 / 60, MouseSample(p: still.p, volume: i == 0 ? 1 : nil))
            if full.anim.act != old { volumeOrder.append(full.anim.act.rawValue) }
        }
        check("full volume meows before puffing", volumeOrder.prefix(2) == ["meow", "puffUp"], "\(volumeOrder)")
        func mac(_ a: Act, _ near: Bool, _ off: Bool = false) -> Set<Act> {
            let f = fresh()
            if off { f.mutedMotions = [a] }
            var trace = Set<Act>()
            for i in 0..<(off ? 1200 : 360) {
                var m = still
                switch a {
                case .coverEars: if i == 1 { m.muted = !near; m.volume = near ? 0.1 : 0 }
                case .puffUp: if i == 1 { m.volume = near ? 0.99 : 1 }
                case .droop: m.battery = (i == 0 ? 21 : 20, near)
                case .eatBowl: m.battery = (72, i > 0 && !near)
                case .bobHead: m.output = (i == 0 ? 1 : 2, !near)
                case .wave: m.quit = !near && i == 1
                case .bigYawn: m.woke = !near && i == 1
                case .breakTap:
                    m.uptime = Double(min(i, 60)) * 60
                    m.typed = i <= 60 && (!near || !(20...24).contains(i))
                default: break
                }
                f.step(1 / 60, m); trace.insert(f.anim.act)
            }
            return trace
        }
        for a in Act.mac {
            check("\(a) event", mac(a, false).contains(a))
            check("\(a) near miss", !mac(a, true).contains(a))
            check("\(a) muted", !mac(a, false, true).contains(a))
        }
        let boot = fresh()
        let launch = run(18, boot) { _, _ in MouseSample(p: still.p, battery: (12, false), output: (12, true)) }
        check("no Mac events at launch", launch.isDisjoint(with: Act.mac))
        let mutedBoot = fresh()
        let alreadyPlugged = run(12, mutedBoot) { _, _ in MouseSample(p: still.p, battery: (100, true), output: (12, true)) }
        check("initial charger and headphones stay quiet", alreadyPlugged.isDisjoint(with: Act.mac))
        let power = fresh()
        func battery(_ v: Int, _ ac: Bool) -> Set<Act> { run(4, power) { _, _ in MouseSample(p: still.p, battery: (v, ac)) } }
        check("one droop per discharge", !battery(25, false).contains(.droop) && battery(20, false).contains(.droop)
              && !battery(21, false).contains(.droop) && !battery(19, false).contains(.droop)
              && battery(25, true).contains(.eatBowl) && battery(19, false).contains(.droop))
        let quit = fresh()
        func wave(_ seconds: Double) -> Bool { run(seconds, quit) { _, i in MouseSample(p: still.p, quit: i == 0) }.contains(.wave) }
        check("wave waits 20 seconds", wave(18) && !wave(2.1) && wave(2))
        let late = fresh()
        check("Mac wish expires after ten seconds", !run(14, late) { t, i in MouseSample(p: still.p, busy: t < 10.1, woke: i == 0) }.contains(.bigYawn))
        for reaction in [Act.leftPaw, .rightPaw, .bothPaws, .drag, .roll, .meow, .loading, .purr, .fall, .run, .sit] {
            let f = fresh()
            if reaction == .sit { f.toy = .yarn }
            if reaction == .drag { f.step(1 / 60, MouseSample(p: still.p, left: true, leftClicks: 1)) }
            let trace = run(reaction == .sit ? 36 : 5, f) { t, i in
                var m = MouseSample(p: still.p, woke: i == 0)
                switch reaction {
                case .leftPaw: m.leftClicks = i == 0 ? 1 : 0
                case .rightPaw: m.rightClicks = i == 0 ? 1 : 0
                case .bothPaws: m.otherClicks = i == 0 ? 1 : 0
                case .drag: m.left = t < 0.6; m.p.x += 20
                case .roll: m.scroll = t < 0.2 ? 3 : 0
                case .meow: m.volume = i == 0 ? 0.4 : nil
                case .loading: m.busy = t < 0.5
                case .purr, .fall:
                    let hard = reaction == .fall
                    m.p.x += (hard ? 150 : 35) * sin(min(t, 1.0) * 2 * .pi * (hard ? 4 : 3))
                    m.busy = t < 0.1
                case .run: m.p.x += 150
                case .sit: m.woke = i == 720
                default: break
                }
                return m
            }
            check("existing \(reaction) wins with pending wish", trace.contains(reaction) && (reaction == .sit ? trace.contains(.play) : trace.contains(.bigYawn)), "\(trace)")
        }
        let circling = fresh()
        _ = run(5, circling) { _, _ in still }
        let circle = run(5, circling) { _, i in
            let angle = -4 * CGFloat.pi * CGFloat(min(i, 120)) / 120
            return at(450 + 50 * cos(angle), 500 + 50 * sin(angle))
        }
        check("clockwise circles after a pause", circle.contains(.chaseTail) && !circle.contains(.purr))
        /// A hand's circles: whole points, half a point of jitter, uneven speed.
        func hand(_ turns: Double, _ dir: Double, _ secs: Double, _ r: Double = 50, rough: Bool = true) -> Set<Act> {
            let f = fresh(); _ = run(5, f) { _, _ in still }
            var end = CGPoint.zero
            return run(secs + 3, f) { t, i in
                let u = min(1, t / secs), a = dir * 2 * .pi * turns * (u + (rough ? 0.12 * sin(u * 2 * .pi * turns) / turns : 0))
                let j = rough ? (0.5 * sin(Double(i) * 12.9898), 0.5 * sin(Double(i) * 78.233)) : (0, 0)
                if u < 1 || i == 0 { end = CGPoint(x: (500 - r + r * cos(a) + j.0).rounded(), y: (500 + r * sin(a) + j.1).rounded()) }
                return at(end.x, end.y)
            }
        }
        for turns in 2...6 { for dir in [1.0, -1] { for r in [30.0, 50, 120] { for rough in [false, true] {
            let s = hand(Double(turns), dir, Double(turns) * 1.05, r, rough: rough)
            check("\(turns) turns, direction \(Int(dir)), radius \(Int(r)), rough \(rough)", s.contains(.chaseTail) && !s.contains(.purr) && !s.contains(.fall), "\(s)")
        } } } }
        check("one turn and slow circles do not chase", [1.0, -1].allSatisfy { !hand(1.4, $0, 1.5).contains(.chaseTail) && !hand(4, $0, 6.4).contains(.chaseTail) })
        for (n, w, h, hz) in [("zigzag", 60.0, 50.0, 2.0), ("gentle shake", 35, 0, 3), ("hard shake", 150, 0, 4)] {
            let f = fresh()
            let s = run(8, f) { t, i in
                let t = min(t, 5), x = 500 + w * sin(t * 2 * .pi * hz) + 0.5 * sin(Double(i) * 12.9898), y = 500 + h * t + 0.5 * sin(Double(i) * 78.233)
                return t < 5 ? at(x.rounded(), y.rounded()) : at(500, (500 + h * 5).rounded())
            }
            check("\(n) is no circle", !s.contains(.chaseTail), "\(s)")
        }
        let eight = fresh()
        check("a figure eight is no circle", !run(7, eight) { t, _ in let a = min(t, 4) * 2 * .pi; return at((500 + 60 * sin(a)).rounded(), (500 + 40 * sin(2 * a)).rounded()) }.contains(.chaseTail))
        for t in [0.3, 0.64, 1.0] {
            let f = fresh(); f.anim.play(.chaseTail); while Double(f.anim.t) < t { f.anim.step(1 / 60) }
            let old = f.anim.heading + f.anim.spin
            f.step(1 / 60, at(510, 500))
            check("leaving the chase at \(t) keeps the direction", f.anim.act != .chaseTail && abs(wrapAngle(f.anim.heading + f.anim.spin - old)) < 0.6, "\(wrapAngle(f.anim.heading + f.anim.spin - old))")
        }
        let wide = CGRect(x: 0, y: 0, width: 1000, height: 800)
        func corner(_ x: CGFloat, _ y: CGFloat, _ more: [CGRect] = []) -> Bool { run(4, fresh()) { _, _ in MouseSample(p: CGPoint(x: x, y: y), screens: [wide] + more) }.contains(.peek) }
        check("peeks in all four corners", corner(0, 800) && corner(999, 800) && corner(0, 1) && corner(999, 1))
        check("a corner shared with another screen is no corner", !corner(999, 800, [wide.offsetBy(dx: 1000, dy: 0)]) && !corner(0, 800, [wide.offsetBy(dx: 0, dy: 800)]))
        /// Keys every 0.3 s, then a rest.
        func keys(_ f: Follower, _ secs: Double, then pause: Double, _ first: MouseSample) -> (typing: Set<Act>, after: Set<Act>) {
            var s = first; s.quit = false; s.woke = false
            let a = run(secs, f) { _, i in var m = i == 0 ? first : s; m.typed = i % 18 == 0; return m }
            return (a, run(pause, f) { _, _ in s })
        }
        do {
            var m = still; m.quit = true
            let k = keys(fresh(), 3, then: 2, m); check("a wish waits for a pause in typing", k.typing.isDisjoint(with: motions) && k.after.contains(.wave), "\(k)")
            m = still; m.hour = 8; m.day = 7
            var f = fresh(), g = keys(f, 25, then: 0.3, m)
            check("no stretch and no date while typing", !g.typing.contains(.morningStretch) && !g.after.contains(.morningStretch) && f.morningDay == 0)
            g = keys(f, 1, then: 5, m); check("the morning stretch comes after the typing", g.after.contains(.morningStretch) && f.morningDay == 7)
            check("and only once", !keys(f, 1, then: 5, m).after.contains(.morningStretch))
            f = fresh(); let shown = f.anim
            f.step(1 / 60, MouseSample(p: still.p, typed: true, uptime: 0))
            for i in 1...20 { f.step(1 / 60, MouseSample(p: still.p, typed: true, uptime: Double(i) * 200)) }
            var seen = false
            for i in 0..<900 { f.step(1 / 60, MouseSample(p: still.p, typed: i % 18 == 0, uptime: 4000 + Double(i) / 60)); seen = seen || shown.act == .breakTap }
            check("no break tap between keys", !seen)
            check("an unseen break tap comes back", run(3, f) { t, _ in MouseSample(p: still.p, uptime: 4015 + t) }.contains(.breakTap))
            // Hidden while typing: a motion nobody can see must not start, nor count as done.
            for a in [Act.morningStretch, .breakTap] {
                let f = fresh(), start = a == .breakTap ? 4000.0 : 0
                func now(_ t: Double, _ hidden: Bool, typed: Bool = false, x: CGFloat = 500) -> MouseSample { MouseSample(p: CGPoint(x: x, y: 500), typed: typed, hour: a == .morningStretch ? 8 : 12, day: 7, uptime: start + t, hidden: hidden) }
                if a == .breakTap { for i in 0...20 { f.step(1 / 60, MouseSample(p: still.p, typed: true, uptime: Double(i) * 200, hidden: true)) } }
                let away = run(14, f) { t, i in now(t, true, typed: i == 0) }
                check("\(a) waits while the cat is hidden", away.isDisjoint(with: motions) && f.morningDay == 0, "\(away)")
                check("\(a) plays when the cat is back", run(4, f) { t, _ in now(14 + t, false, x: 503) }.contains(a) && f.morningDay == (a == .morningStretch ? 7 : 0))
            }
            for hidden in [false, true] {
                var m = still; m.hidden = hidden; let g = fresh()
                check("only extras wait, hidden \(hidden)", run(4, g) { _, i in var n = m; n.woke = i == 0; return n }.contains(.bigYawn) != hidden
                      && run(0.1, g) { _, i in var n = m; n.leftClicks = i == 0 ? 1 : 0; return n }.contains(.leftPaw) && run(0.5, g) { _, _ in var n = m; n.scroll = 3; return n }.contains(.roll) && run(60, g) { _, _ in m }.contains(.sleep))
            }
        }
        for at in [0.1, 0.5, 0.9, 1.3, 1.9] {
            let f = fresh(); f.pick = { $0.contains(.turnOver) ? .turnOver : $0[0] }
            for _ in 0..<6000 where f.anim.act != .turnOver || Double(f.anim.t) < at { f.step(1 / 60, still) }
            let began = f.anim.act == .turnOver
            f.step(1 / 60, MouseSample(p: still.p, typed: true)); let kept = f.anim.act == .turnOver
            let after = run(4, f) { _, i in MouseSample(p: still.p, typed: i % 9 == 0) }
            check("a key at \(at) s does not wake a turning cat", began && kept && after.isSubset(of: [.turnOver, .sleep]), "\(after)")
        }
        check("extra acts keep the full rate", motions.allSatisfy { Overlay.rate($0, idle: 60, still: true) == 60 } && Overlay.rate(.play, idle: 9, still: true) == 60)
        check("resting still saves power", Overlay.rate(.sit, idle: 9, still: true) == 30 && Overlay.rate(.idle, idle: 1, still: true) == 60 && Overlay.rate(.sit, idle: 9, still: false) == 60 && Overlay.rate(.sleep, idle: 46, still: true) == 15)
        func sound(_ id: UInt64, _ muted: Bool?) -> SystemVolume.State { SystemVolume.State(volume: 0.5, muted: muted, output: (id, false)) }
        check("only a mute of the same output counts", Overlay.muted(sound(1, false), sound(1, true)) && !Overlay.muted(sound(1, false), sound(2, true)) && !Overlay.muted(nil, sound(1, true)) && !Overlay.muted(sound(1, true), sound(1, true)))
        /// The same pose with and without the lighter paws: which pixels change?
        func paint(_ s: Style, _ counts: (Int, Int, Int) -> Bool) -> (all: Int, changed: Int) {
            func bytes(_ light: Float) -> [UInt8] {
                var p = Pose(); p.fl = V3(30, 7, 50); p.pawLight = light
                let i = Renderer.shared.image(buildRig(p, style: s, heading: -0.8, eyes: .open, spinner: -1, time: 0), crop: CGRect(x: 0, y: 0, width: 240, height: 220), scale: 1)
                return i?.dataProvider?.data.map { [UInt8]($0 as Data) } ?? []
            }
            let a = bytes(0), b = bytes(1); var all = 0, changed = 0
            for i in stride(from: 0, to: a.count, by: 4) where counts(Int(a[i + 2]), Int(a[i + 1]), Int(a[i])) {     // stored as blue, green, red
                all += 1; if (0..<3).contains(where: { abs(Int(a[i + $0]) - Int(b[i + $0])) > 2 }) { changed += 1 }
            }
            return (all, changed)
        }
        let tan = paint(Style(id: "tan", pattern: .tuxedo, fur: "2B2422", fur2: "BF8650")) { r, _, b in r - b > 80 }
        check("tan paws stay tan", tan.all > 100 && tan.changed == 0, "\(tan)")
        for s in Style.builtins where ["marmalade", "calico", "bunny", "siamese"].contains(s.id) { let p = paint(s) { _, _, _ in true }; check("\(s.name) keeps its paws", p.changed < 20, "\(p)") }
        let black = paint(Style.builtins[0]) { _, _, _ in true }; check("black paws still get lighter", black.changed > 100, "\(black)")
        let resting = fresh(); resting.allowSleep = false
        var lastRest: Act?, repeated = false, choices = 0
        for _ in 0..<12000 {
            let old = resting.anim.act
            resting.step(0.05, still)
            let a = resting.anim.act
            if a != old, a == .stretch || Act.alone.contains(a) {
                repeated = repeated || lastRest == a; lastRest = a; choices += 1
            }
        }
        check("no repeat in sitting breaks", choices > 20 && !repeated)
        let turn = fresh()
        turn.pick = { $0.contains(.turnOver) ? .turnOver : $0[0] }
        let startSide = cos(turn.anim.heading)
        _ = run(80, turn) { _, _ in still }
        check("turn settles on the other side", turn.anim.act == .sleep && cos(turn.anim.heading) * startSide < 0)
        let hours = fresh()
        var taps = 0
        for i in 0...120 {
            hours.step(1 / 60, MouseSample(p: still.p, typed: true, uptime: Double(i * 60)))
            if run(2.5, hours, { _, _ in still }).contains(.breakTap) { taps += 1 }
        }
        check("two hours of work give two reminders", taps == 2, "\(taps)")
        var f = fresh(); check("settles to idle", f.anim.act == .idle, f.anim.act.rawValue)
        let paw = projectGround(cos(f.anim.heading) * 33, sin(f.anim.heading) * 33)
        check("paws rest on the pointer", hypot(f.pos.x + CGFloat(paw.x) * 0.72 - 500, f.pos.y + CGFloat(paw.y) * 0.72 - 501) < 2)
        for (n, x, y) in [("right", 900.0, 500.0), ("left", 100, 500), ("up", 500, 900), ("down", 500, 100)] {
            f = fresh(); let s = run(0.6, f) { _, _ in at(x, y) }
            check("runs \(n)", s.contains(.run)); check("catches up \(n)", hypot(f.pos.x - x, f.pos.y - y) < 45, "gap \(Int(f.gap))")
        }
        for (n, a) in [("right", Float(0)), ("left", .pi), ("up", .pi / 2), ("down", -.pi / 2)] { for v in [60.0, 150, 400] {
            f = fresh(); _ = run(1, f) { t, _ in at(500 + CGFloat(cos(a)) * v * t, 500 + CGFloat(sin(a)) * v * t) }
            check("faces \(n) when going \(n) at \(Int(v))", abs(wrapAngle(f.anim.heading - a)) < 0.3, "\(f.anim.heading)")
        } }
        f = fresh(); var worst: Float = 0; _ = run(20, f) { t, i in   // frantic use: the springs must never fly apart
            var m = at(500 + 380 * CGFloat(sin(t * 3.1) * cos(t * 1.7)), 500 + 300 * CGFloat(sin(t * 2.3))); m.leftClicks = i % 47 == 0 ? 1 : 0; m.scroll = i % 200 < 30 ? 6 : 0
            let p = f.anim.pose; worst = max(worst, simd_length(p.head), simd_length(p.hip), simd_length(p.chest), simd_length(p.fl)); if worst.isNaN { worst = 999 }; return m }
        check("body holds together", worst < 95, "\(worst)")
        f = fresh(); for _ in 0..<40 { var m = at(900, 500); m.leftClicks = 1; f.step(0.5, m) }
        check("survives a slow computer", simd_length(f.anim.pose.head) < 95)
        f = fresh(); check("slow move walks", run(1, f) { t, _ in at(500 + 90 * t, 500) }.contains(.walk))
        f = fresh(); check("left click", run(0.1, f) { _, i in var m = at(500, 500); m.leftClicks = i == 2 ? 1 : 0; return m }.contains(.leftPaw))
        f = fresh(); check("right click", run(0.1, f) { _, i in var m = at(500, 500); m.rightClicks = i == 2 ? 1 : 0; return m }.contains(.rightPaw))
        f = fresh(); check("middle click", run(0.1, f) { _, i in var m = at(500, 500); m.otherClicks = i == 2 ? 1 : 0; return m }.contains(.bothPaws))
        f = fresh(); check("drag", run(0.5, f) { t, i in var m = at(500 + 100 * t, 500); m.left = true; m.leftClicks = i == 0 ? 1 : 0; return m }.contains(.drag))
        _ = run(1, f) { _, _ in at(550, 500) }; check("drag ends", f.anim.act == .idle, f.anim.act.rawValue)
        f = fresh(); check("scroll rolls", run(0.4, f) { _, _ in var m = at(500, 500); m.scroll = 4; return m }.contains(.roll))
        _ = run(1, f) { _, _ in at(500, 500) }; check("roll ends", f.anim.act == .idle, f.anim.act.rawValue)
        f = fresh(); check("volume talks", run(0.1, f) { _, i in var m = at(500, 500); m.volume = i == 1 ? 0.5 : nil; return m }.contains(.meow))
        f = fresh(); check("busy waits", run(0.2, f) { _, _ in var m = at(500, 500); m.busy = true; return m }.contains(.loading))
        f = fresh(); var s = run(1.6, f) { t, _ in at(500 + 35 * CGFloat(sin(t * 2 * .pi * 3)), 500) }; check("gentle shake purrs", s.contains(.purr) && !s.contains(.fall))
        f = fresh(); s = run(1.6, f) { t, _ in at(500 + 150 * CGFloat(sin(t * 2 * .pi * 4)), 500) }; check("hard shake falls", s.contains(.fall) && !s.contains(.purr))
        for (n, wide, fast, a) in [("spinning", 150.0, 4.0, Act.fall), ("purring", 35.0, 3.0, Act.purr)] {
            f = fresh()
            for i in 0..<200 where f.anim.act != a { f.step(1 / 60.0, at(500 + CGFloat(wide * sin(Double(i) / 60 * 2 * .pi * fast)), 500)) }
            var stalls = 0, busy = 0, far: CGFloat = 0
            for i in 0..<100 {
                let q = Double(i) / 60 * 2.2, p = f.pos
                f.step(1 / 60.0, at(500 + CGFloat(400 * sin(q)), 900 - CGFloat(400 * cos(q))))
                if f.anim.act == a { busy += 1 }
                if i > 30 { far = max(far, f.gap); if hypot(f.pos.x - p.x, f.pos.y - p.y) < 2 { stalls += 1 } }
            }
            check("glides along while \(n)", stalls == 0 && busy == 100 && far < 260)
        }
        f = fresh(); let gentleLocate = peakLocate(1.6, f) { t, _ in at(500 + 35 * CGFloat(sin(t * 2 * .pi * 3)), 500) }; check("gentle shake magnifies", gentleLocate > 1.05 && gentleLocate <= 2.05, "peak \(gentleLocate)")
        f = fresh(); let hardLocate = peakLocate(1.6, f) { t, _ in at(500 + 150 * CGFloat(sin(t * 2 * .pi * 4)), 500) }; check("hard shake magnifies", hardLocate > 1.05 && hardLocate <= 2.05, "peak \(hardLocate)")
        f = fresh(); _ = peakLocate(1.2, f) { t, _ in at(500 + 150 * t, 500) }; check("straight movement does not magnify", f.locateScale < 1.05, "scale \(f.locateScale)")
        f = fresh(); _ = peakLocate(1.6, f) { t, _ in at(500 + 150 * CGFloat(sin(t * 2 * .pi * 4)), 500) }; _ = run(1.5, f) { _, _ in at(500, 500) }; check("magnification settles", f.locateScale < 1.02, "scale \(f.locateScale)")
        f = fresh(); let circleLocate = traceLocate(3, f) { t, _ in at(500 + 120 * CGFloat(cos(t * 4 * .pi)), 500 + 120 * CGFloat(sin(t * 4 * .pi))) }; check("circular shake holds magnification", (circleLocate.suffix(60).min() ?? 0) > 1.85, "min \(circleLocate.suffix(60).min() ?? 0)")
        f = fresh(); let slowCircleLocate = traceLocate(3, f) { t, _ in at(500 + 120 * CGFloat(cos(t * 3 * .pi)), 500 + 120 * CGFloat(sin(t * 3 * .pi))) }; check("slow circular shake holds magnification", (slowCircleLocate.suffix(60).min() ?? 0) > 1.7, "min \(slowCircleLocate.suffix(60).min() ?? 0)")
        f = fresh(); let mediumLocate = traceLocate(3, f) { t, _ in at(500 + 150 * CGFloat(sin(t * 2 * .pi * 2.5)), 500) }; check("medium back and forth holds magnification", (mediumLocate.suffix(60).min() ?? 0) > 1.85, "min \(mediumLocate.suffix(60).min() ?? 0)")
        f = fresh(); let verticalLocate = traceLocate(3, f) { t, _ in at(500, 500 + 150 * CGFloat(sin(t * 2 * .pi * 4))) }; check("vertical shake holds magnification", (verticalLocate.suffix(60).min() ?? 0) > 1.85, "min \(verticalLocate.suffix(60).min() ?? 0)")
        f = fresh(); let irregularLocate = traceLocate(3, f) { t, _ in at(500 + 120 * CGFloat(sin(t * 2 * .pi * 3.3)) + 40 * CGFloat(sin(t * 2 * .pi * 8.1 + 0.7)), 500 + 90 * CGFloat(sin(t * 2 * .pi * 5.9 + 2.1))) }; check("irregular shake holds magnification", (irregularLocate.suffix(60).min() ?? 0) > 1.85, "min \(irregularLocate.suffix(60).min() ?? 0)")
        f = fresh(); let fastSweep = traceLocate(1.2, f) { t, _ in at(500 + 1000 * t, 500) }; check("fast straight movement magnifies", (fastSweep.max() ?? 1) > 1.5, "peak \(fastSweep.max() ?? 1)")
        f = fresh(); let vigorousLocate = traceLocate(3, f) { t, _ in at(500 + 250 * CGFloat(sin(t * 2 * .pi * 4)), 500) }; check("vigorous shake survives high speed", (vigorousLocate.suffix(60).min() ?? 0) > 1.85, "min \(vigorousLocate.suffix(60).min() ?? 0)")
        f = fresh(); f.locateDelay = 0.3
        let earlyFast = traceLocate(0.24, f) { t, _ in at(500 + 900 * t, 500) }
        check("fast motion waits for locate delay", (earlyFast.max() ?? 1) < 1.05, "peak \(earlyFast.max() ?? 1)")
        let afterDelay = traceLocate(0.20, f) { t, _ in at(500 + 900 * (0.24 + t), 500) }
        check("locate delay then magnifies", (afterDelay.max() ?? 1) > 1.05, "peak \(afterDelay.max() ?? 1)")
        f = fresh(); f.locateDelay = 0.8
        _ = traceLocate(0.35, f) { t, _ in at(500 + 900 * t, 500) }
        check("custom locate delay is respected", f.locateScale < 1.05, "scale \(f.locateScale)")
        f = fresh(); var sampledFastPeak: CGFloat = 1
        for i in 0..<24 {
            f.step(0.035, at(i.isMultiple(of: 2) ? 760 : 1040, 500))
            sampledFastPeak = max(sampledFastPeak, f.locateScale)
        }
        check("fast sampled shake magnifies", sampledFastPeak > 1.5, "peak \(sampledFastPeak)")
        f = fresh(); var activeFast: [CGFloat] = []
        for i in 0..<24 {
            f.step(0.035, at(i.isMultiple(of: 2) ? 760 : 1040, 500))
            activeFast.append(f.locateScale)
        }
        f.step(0.035, at(500, 500))
        f.step(0.035, at(1100, 500))
        check("active locate survives a large sample", f.locateScale > (activeFast.suffix(6).min() ?? 1) * 0.7, "scale \(f.locateScale)")
        f = fresh(); var eventBacked: [CGFloat] = []
        for i in 0..<120 {
            var m = at(500, 500); m.motionDistance = 80; m.motionEvents = 4
            if i % 30 >= 18 && i % 30 < 21 { m.motionDistance = 0; m.motionEvents = 0 }
            f.step(1 / 60, m); eventBacked.append(f.locateScale)
        }
        check("event path keeps magnification through missed frames", (eventBacked.suffix(60).min() ?? 0) > 1.7, "min \(eventBacked.suffix(60).min() ?? 0)")
        f = fresh(); let flick = traceLocate(0.8, f) { t, _ in at(t < 0.3 ? 500 + 1000 * t : t < 0.6 ? 800 - 1000 * (t - 0.3) : 500, 500) }; check("quick flick magnifies", (flick.max() ?? 1) > 1.5, "peak \(flick.max() ?? 1)")
        f = fresh(); let inMotionJump = traceLocate(1.2, f) { t, _ in
            if t < 0.6 { return at(500 + 900 * t, 500) }
            return at(1040 + 900 * (t - 0.6), 500)
        }; check("in-motion straight jump magnifies", (inMotionJump.max() ?? 1) > 1.5, "peak \(inMotionJump.max() ?? 1)")
        let curvedRadius = CGFloat(1000 * 0.15 / Double.pi)
        f = fresh(); f.locateDelay = 0.3; let curvedFlick = traceLocate(0.8, f) { t, _ in
            if t < 0.3 { return at(500 + 1000 * t, 500) }
            if t < 0.45 {
                let a = Double.pi * (t - 0.3) / 0.15
                return at(800 + curvedRadius * CGFloat(sin(a)), 500 + curvedRadius * CGFloat(1 - cos(a)))
            }
            return at(800, 500 + 2 * curvedRadius)
        }; check("single curved reversal magnifies", (curvedFlick.max() ?? 1) > 1.5, "peak \(curvedFlick.max() ?? 1)")
        f = fresh(); let dragLocate = peakLocate(1.6, f) { t, _ in var m = at(500 + 150 * CGFloat(sin(t * 2 * .pi * 4)), 500); m.left = true; return m }; check("held drag does not magnify", dragLocate < 1.05, "peak \(dragLocate)")
        f = fresh(); let menuLocate = peakLocate(1.6, f) { t, _ in var m = at(500 + 150 * CGFloat(sin(t * 2 * .pi * 4)), 500); m.small = true; return m }; check("menu does not magnify", menuLocate < 1.05, "peak \(menuLocate)")
        f = fresh(); for x in [900.0, 500, 900] {
            _ = run(0.22, f) { _, _ in at(x, 500) }
            _ = run(0.22, f) { _, _ in at(x, 500) }
        }
        check("paused pointer jumps do not magnify", f.locateScale < 1.05, "scale \(f.locateScale)")
        let pointer = CGPoint(x: 500, y: 500), pawOffset = CGPoint(x: 24, y: -1), baseScale: CGFloat = 0.72, locate: CGFloat = 1.8
        let rigOrigin = CGPoint(x: CGFloat(originU.x), y: CGFloat(originU.y)), windowOrigin = catOverlayOrigin(position: CGPoint(x: pointer.x - pawOffset.x, y: pointer.y - pawOffset.y), pointer: pointer, pawOffset: pawOffset, rigOrigin: rigOrigin, baseScale: baseScale, locateScale: locate)
        let anchor = CGPoint(x: rigOrigin.x * baseScale + pawOffset.x, y: rigOrigin.y * baseScale + pawOffset.y)
        let renderedPaw = CGPoint(x: windowOrigin.x + anchor.x * locate, y: windowOrigin.y + anchor.y * locate)
        check("magnified paws stay anchored", hypot(renderedPaw.x - pointer.x, renderedPaw.y - pointer.y) < 0.01)
        let lagged = CGPoint(x: 470, y: 480), baseOrigin = catOverlayOrigin(position: lagged, pointer: pointer, pawOffset: pawOffset, rigOrigin: rigOrigin, baseScale: baseScale, locateScale: 1)
        check("normal chase keeps its smooth position", hypot(baseOrigin.x - (lagged.x - rigOrigin.x * baseScale), baseOrigin.y - (lagged.y - rigOrigin.y * baseScale)) < 0.01)
        let laggedMagnifiedOrigin = catOverlayOrigin(position: lagged, pointer: pointer, pawOffset: pawOffset, rigOrigin: rigOrigin, baseScale: baseScale, locateScale: locate)
        let scaledPointer = CGPoint(x: laggedMagnifiedOrigin.x + (pointer.x - baseOrigin.x) * locate,
                                    y: laggedMagnifiedOrigin.y + (pointer.y - baseOrigin.y) * locate)
        check("magnification centers on the pointer", hypot(scaledPointer.x - pointer.x, scaledPointer.y - pointer.y) < 0.01)
        f = fresh(); s = run(60, f) { _, _ in at(500, 500) }; check("sits, then sleeps", s.contains(.sit) && f.anim.act == .sleep)
        check("wakes", run(0.3, f) { _, _ in at(530, 500) }.contains(.wake))
        f = fresh(); f.allowSleep = false; check("no nap when off", !run(60, f) { _, _ in at(500, 500) }.contains(.sleep))
        func left(_ toy: Plaything) -> Follower { let f = fresh(); f.toy = toy; return f }
        f = left(.yarn); check("does not play too soon", !run(2, f) { _, _ in at(500, 500) }.contains(.play)); s = run(40, f) { _, _ in at(500, 500) }
        check("plays when left alone, with breaks", s.contains(.play) && s.contains(.sit) && !s.contains(.sleep)); _ = run(40, f) { _, _ in at(500, 500) }; check("sleeps after playing", f.anim.act == .sleep)
        // Breaks
        func work(_ b: inout BreakTimer, _ from: Double, _ to: Double, quiet: Bool = false) -> [(Double, BreakTimer.Event)] { var l: [(Double, BreakTimer.Event)] = []; var i = from; while i < to { if let e = b.step(i, active: true, every: 3000, quiet: quiet) { l.append((i, e)) }; i += 10 }; return l }
        var b = BreakTimer(); var e = work(&b, 0, 20000); check("reminds once, after 50 minutes", e.count == 1 && e[0].1 == .remind && e[0].0 == 3000, "\(e)")
        e = work(&b, 20400, 23390); check("welcomes you back after a break, and starts over", e.count == 1 && e[0].1 == .welcome); e = work(&b, 23390, 24000); check("reminds again after the next 50 minutes", e.count == 1 && e[0].1 == .remind && e[0].0 == 23400, "\(e)")
        b = BreakTimer(); e = work(&b, 0, 2000) + work(&b, 2280, 4000); check("a short pause is not a break", e.count == 1 && e[0].1 == .remind && e[0].0 < 3011, "\(e)")
        b = BreakTimer(); e = work(&b, 0, 2000) + work(&b, 2310, 5300); check("a real break starts over, silently", e.isEmpty, "\(e)")
        b = BreakTimer(); e = work(&b, 0, 9000, quiet: true); check("says nothing on a quiet day", e.isEmpty)
        b = BreakTimer(); _ = work(&b, 0, 2990); check("does not remind an empty chair", b.step(3100, active: false, every: 3000, quiet: false) == nil)
        for typing in [false, true] {
            f = fresh(); f.toy = .none; f.allowSleep = false; let screen = CGRect(x: 0, y: 0, width: 1470, height: 900), c = Visit.corner(screen, pointer: CGPoint(x: 500, y: 500), k: 0.72), v = Visit(from: f.pos, spot: c.spot, exit: c.edge, k: 0.72)
            var acts = Set<Act>(), calls: [Act] = [], wrong = 0, far: CGFloat = 0, secs = 0.0, t = 0.0
            while let m = v.step(1 / 60, hide: typing) { f.step(1 / 60, m); t += 1 / 60; acts.insert(f.anim.act); if let c = f.cue { calls.append(c) }; if [.fall, .purr, .play, .sleep].contains(f.anim.act) { wrong += 1 }; if f.anim.act == .meow || f.anim.act == .stretch { secs += 1 / 60; far = max(far, hypot(f.pos.x - c.spot.x, f.pos.y - c.spot.y)) } }
            check("the visit stretches, talks once and ends\(typing ? " off the screen" : "")", acts.isSuperset(of: [.meow, .stretch, .sit]) && calls.filter { $0 == .meow }.count == 1 && wrong == 0 && far < 40 && secs > 3 && v.left == typing && (f.pos.x > 1470) == typing && t < 16, "far \(far) t \(t) x \(f.pos.x) \(calls)")
        }
        check("moves over for the pointer", Visit.corner(CGRect(x: 0, y: 0, width: 1470, height: 900), pointer: CGPoint(x: 1400, y: 60), k: 0.72).spot.x < 200)
        f = left(.fish); check("plays nothing while you type", !run(60, f) { _, i in var m = at(500, 500); m.typed = i % 60 == 0; return m }.contains(.play))
        for toy in Plaything.real {
            f = left(toy); _ = run(10, f) { _, _ in at(500, 500) }; check("plays with \(toy.rawValue)", f.anim.act == .play && f.anim.toy == toy && f.anim.toyShow > 0.95)
            var jump: Float = 0, body: Float = 0, was = toy.spot(0).p; for i in 1..<3000 { let p = toy.spot(Float(i) / 120).p; jump = max(jump, simd_length(p - was)); was = p }
            let a = Animator(); a.toys = toy; a.play(.play); for _ in 0..<1500 { a.step(1 / 60); body = max(body, simd_length(a.pose.head), simd_length(a.pose.fl), simd_length(a.pose.hl)) }
            check("\(toy.rawValue) moves smoothly", jump < 5 && body < 95, "\(jump) \(body)")
            _ = run(0.1, f) { _, _ in at(560, 500) }; check("drops the \(toy.rawValue) when the mouse moves", f.anim.act != .play); _ = run(0.4, f) { _, _ in at(560, 500) }; check("and it is gone", f.anim.toyShow < 0.02)
        }
        f = left(.none); check("no toy, no play", !run(39, f) { _, _ in at(500, 500) }.contains(.play)); f = left(.any); _ = run(10, f) { _, _ in at(500, 500) }; check("surprise picks a real toy", Plaything.real.contains(f.anim.toy) && f.anim.act == .play)
        func cues(_ secs: Double, _ g: (Double, Int) -> MouseSample) -> [Act] { let f = fresh(); var l: [Act] = []; for i in 0..<Int(secs * 60) { f.step(1 / 60, g(Double(i) / 60, i)); if let c = f.cue { l.append(c) } }; return l }
        check("one sound per click", cues(1) { _, i in var m = at(500, 500); m.leftClicks = i == 2 ? 1 : 0; return m } == [.leftPaw])
        check("one sound per scroll", cues(1) { _, _ in var m = at(500, 500); m.scroll = 4; return m } == [.roll])
        check("one sound per volume change", cues(1) { _, i in var m = at(500, 500); m.volume = i == 1 ? 0.5 : nil; return m } == [.meow])
        check("hard shake sounds once", cues(1.6) { t, _ in at(500 + 150 * CGFloat(sin(t * 2 * .pi * 4)), 500) } == [.fall])
        check("moving is silent", cues(2) { t, _ in at(500 + 200 * t, 500) }.isEmpty)
        let rest = cues(60) { _, _ in at(500, 500) }; check("resting only murmurs now and then", Set(rest) == [.stretch, .sleep] && rest.filter { $0 == .sleep }.count == 1 && rest.count < 5, "\(rest)")
        check("no murmurs while you type", cues(60) { _, i in var m = at(500, 500); m.typed = i % 60 == 0; return m }.isEmpty)
        check("wakes up with a sound", cues(61) { t, _ in at(t > 60 ? 530 : 500, 500) }.last == .wake)
        check("a drag squeaks once in a while", cues(4) { t, i in var m = at(500 + 100 * t.truncatingRemainder(dividingBy: 2), 500); m.left = t.truncatingRemainder(dividingBy: 2) < 1; m.leftClicks = i % 120 == 0 ? 1 : 0; return m } == [.leftPaw, .drag, .leftPaw])
        check("asks once when an app opens", cues(3) { t, _ in var m = at(500, 500); m.busy = t > 0.5; return m } == [.loading])
        do { let f = left(.yarn); var n = 0; for _ in 0..<(18 * 60) { f.step(1 / 60, at(500, 500)); if f.cue == .play { n += 1 } }; check("one sound when it starts to play", n == 1, "\(n)") }
        let moments: [Plaything: Float] = [.yarn: 3, .mouse: 3.1, .feather: 2.1, .fish: 2.5]
        for toy in Plaything.real {
            let f = left(toy), moment = moments[toy]!
            check("sound for \(toy.rawValue)", Sounds.name(.play, .cat, toy: toy) == "cat-play-\(toy.rawValue)")
            var times: [Float] = []
            for i in 0..<1200 {
                f.step(i % 2 == 0 ? 0.012 : 0.038, at(500, 500))
                if f.cue == .play { times.append(f.anim.t) }
            }
            check("one \(toy.rawValue) cue at \(moment) s", times.count == 1 && times[0] >= moment && times[0] - moment < 0.1, "\(times)")
        }
        do {
            let f = left(.any); f.allowSleep = false
            var cues: [Int] = [], onTime = true
            for i in 0..<(120 * 30) {
                f.step(1 / 30, at(500, 500))
                if f.cue == .play { cues.append(i); onTime = onTime && abs(f.anim.t - moments[f.anim.toy]!) < 0.1 }
            }
            check("later play sessions respect the 45 s limit and the chosen toy", cues.count >= 2 && onTime && zip(cues, cues.dropFirst()).allSatisfy { $1 - $0 >= 45 * 30 }, "\(cues)")
        }
        let cats = Sounds.names.filter { $0.hasPrefix("cat-") }
        check("all cat sounds have multiple takes", cats.count == 14 && cats.allSatisfy { Bundle.main.url(forResource: "\($0)-2", withExtension: "wav", subdirectory: "Sounds") != nil })
        let files = Bundle.main.urls(forResourcesWithExtension: "wav", subdirectory: "Sounds") ?? []
        // Bundle lists relative URLs but looks up absolute URLs for the same files.
        check("every bundled take is in the sound list", files.map(\.path).sorted() == Sounds.names.flatMap(Sounds.takes).map(\.path).sorted())
        let broken = Sounds.shared.broken(); check("every sound file plays", broken.isEmpty, broken.joined(separator: " "))
        check("the audio list has every sound once", Animal.allCases.allSatisfy { a in Sounds.list.compactMap { Sounds.name($0.act, a) }.sorted() == Set(Act.allCases.compactMap { Sounds.name($0, a) }).sorted() })
        check("cats have a sound for every line of the list, the others for six", Animal.allCases.allSatisfy { a in Sounds.list.filter { Sounds.name($0.act, a) != nil }.count == (a == .cat ? Sounds.list.count : 6) })
        check("a cat can have its own meow", Sounds.name(.meow, .cat) == "cat-meow-kitten" && Sounds.name(.meow, .cat, "soft") == "cat-meow-soft" && Sounds.name(.meow, .cat, "mine.m4a") == "mine.m4a" && Sounds.name(.meow, .dog, "soft") == "voice-dog")
        _ = Sounds.shared.play(.purr, .cat, nil, volume: 0)
        check("nothing keeps playing after stop", Sounds.shared.stop())
        do { let s = Sounds.shared; _ = s.play(.purr, .cat, nil, volume: 0); let on = s.playing; s.hush(); check("switching off also stops what is playing", on && !s.playing) }
        do {
            let s = Sounds.shared
            func purr() -> [URL] { _ = s.play(.purr, .cat, nil, volume: 0); return s.active }
            var picks: [URL] = []
            for _ in 0..<50 { picks += purr(); s.hush() }
            check("50 purrs use all takes without adjacent repeats", picks.count == 50 && Set(picks) == Set(Sounds.takes("cat-purr")) && zip(picks, picks.dropFirst()).allSatisfy { $0 != $1 })
            let first = purr()
            check("a quick repeat leaves the same take playing alone", first.count == 1 && purr() == first)
            Thread.sleep(forTimeInterval: 0.55)
            let next = purr()
            check("a later repeat replaces the take without overlap", next.count == 1 && next != first)
            s.hush()
        }
        for _ in 0..<200 { let r = Style.random(); if (try? JSONDecoder().decode(Style.self, from: JSONEncoder().encode(r))) != r { check("style round trip", false) } }
        f = fresh(); _ = run(0.6, f) { _, _ in at(900, 500) }; _ = run(1.5, f) { _, _ in at(900, 500) }
        check("turns back to face you", abs(wrapAngle(f.anim.heading + 0.8)) < 0.1, "\(f.anim.heading)")
        if ProcessInfo.processInfo.environment["CATCURSOR_DIR"] != nil {
            let q = Model(), was = (q.sounds, q.soundVolume); q.sounds = false; q.soundVolume = 0.3
            check("sound settings are remembered", { let r = Model(); return !r.sounds && r.soundVolume == 0.3 }()); (q.sounds, q.soundVolume) = was
            q.muted = [.leftPaw, .purr]; q.sounds = true
            check("a sound can be off on its own", [Act.leftPaw, .bothPaws, .purr].allSatisfy { !q.audible($0) } && [Act.rightPaw, .roll, .fall, .meow].allSatisfy { q.audible($0) })
            check("and is still off after a restart", Model().muted == [.leftPaw, .purr])
            q.soundVolume = 0; check("a sound that is off is not played", !q.sound(.purr) && !q.sound(.walk) && q.sound(.meow))
            check("the volume sample skips what is off", q.sample == .meow && { q.muted.insert(.meow); return q.sample == .rightPaw }())
            q.sounds = false; check("the main switch turns them all off", Sounds.list.allSatisfy { !q.audible($0.act) }); q.muted = []
            q.selected = "midnight"; q.sounds = true
            for _ in 0..<2 {
                q.sound(.play, toy: .fish)
                let active = Sounds.shared.active
                q.muted.insert(.play)
                check("the play switch stops the current fish take", active.count == 1 && Sounds.takes("cat-play-fish").contains(active[0]) && !Sounds.shared.playing)
                q.muted.remove(.play)
            }
            check("a recording of your own becomes the cat's meow", (try? q.useMeow(Bundle.main.url(forResource: "tap", withExtension: "wav", subdirectory: "Sounds")!)) != nil && q.current.voice?.hasSuffix(".wav") == true && !q.current.isBuiltin && q.sound(.meow))
            let kept = q.current.voice; q.choose("soft"); check("another meow does not forget it", q.current.voice == "soft" && q.current.recording == kept); q.choose(kept)
            check("a file that is no sound is refused", (try? q.useMeow(Bundle.main.url(forResource: "en", withExtension: "json", subdirectory: "Languages")!)) == nil && q.current.voice == kept)
            q.remove(q.current); q.save(); (q.sounds, q.soundVolume) = was
            let q = Model(), was = (q.sounds, q.soundVolume, q.locateDelay); q.sounds = false; q.soundVolume = 0.3; q.locateDelay = 0.55
            check("sound settings are remembered", { let r = Model(); return !r.sounds && r.soundVolume == 0.3 }()); q.sounds = was.0; q.soundVolume = was.1
            check("locate delay is remembered", Model().locateDelay == 0.55)
            q.locateDelay = Model.defaultLocateDelay
            check("locate delay restores its default", Model().locateDelay == Model.defaultLocateDelay)
            let a = Model(); a.selected = "marmalade"; a.edit { $0.fur = "3366FF" }; a.edit { $0.name = "Blue" }
            check("editing a built-in makes one copy", a.custom.count == 1 && a.current.name == "Blue" && Style.builtins[1].fur == "F08C2E")
            a.save(); let b = Model(); check("custom style survives a restart", b.custom == a.custom && b.current == a.current)
            b.remove(b.current); check("delete falls back to Midnight", b.custom.isEmpty && b.current.id == "midnight")
        }
        if let en = Lang.english {     // only inside the finished app, where the language files are
            let ids = Lang.all.filter { $0.file == nil }.map(\.id); check("ships five languages", Set(ids).isSuperset(of: ["en", "zh-Hans", "fr", "ja", "es"]), "\(ids)")
            for l in Lang.all where l.file == nil && l.id != "en" { let gone = en.texts.keys.filter { Language.base($0) == $0 && l.texts[$0] == nil }; check("\(l.name) is complete", gone.isEmpty, gone.joined(separator: " ")) }
            var missing: [String] = []; func need(_ k: String) { if en.texts[k] == nil { missing.append(k) } }
            Act.allCases.forEach { need("\($0.extra ? "motion" : "move").\($0.rawValue)") }; Plaything.allCases.forEach { need("toy.\($0.rawValue)") }; Animal.allCases.forEach { need("animal.\($0.rawValue)") }; Pattern.allCases.forEach { need("pattern.\($0)") }; Accessory.allCases.forEach { need("wear.\($0.rawValue)") }; Power.allCases.forEach { need("power.\($0.rawValue)") }; Style.builtins.forEach { need("style.\($0.id)") }; Sounds.list.forEach { need($0.text) }; Sounds.meows.forEach { need("meow.\($0)") }
            check("every move and style has a text", missing.isEmpty, missing.joined(separator: " "))
            Lang.use("en"); check("English stays as it was", Style.builtins.allSatisfy { $0.title == $0.name && $0.says == $0.word } && Animal.cat.label == "Cat" && L("menu.off") == "Turn Off" && L("cursor.login") == "Open when I log in")
            func finds(_ w: [String]) -> String? { Lang.match(w)?.id }
            check("follows the computer", finds(["fr-CA"]) == "fr" && finds(["zh-CN"]) == "zh-Hans" && finds(["zh-Hans-SG"]) == "zh-Hans" && finds(["es_MX"]) == "es" && finds(["ja"]) == "ja" && finds(["xx", "ja-JP"]) == "ja" && finds(["en-GB", "fr"]) == "en")
            check("Traditional Chinese readers don't get Simplified", finds(["zh-Hant-TW"]) == nil && finds(["zh-HK"]) == nil)
            Lang.use("fr"); var mine = Style.builtins[8]; let shown = mine.title; mine.id = "X"; mine.name = "Bear"; mine.word = "Hello"
            check("built-in styles are translated, own names and words are not", shown == "Ours" && mine.title == "Bear" && mine.says == "Hello" && Style.builtins[8].says == "GROAR !")
            check("a copy of a copy keeps its name", Model.copyName("Ours") == "Ours à moi" && Model.copyName("Ours à moi") == "Ours à moi")
            check("fills in words", L("delete.ask", ["name": "{name} $1"]) == "Supprimer « {name} $1 » ?")
            func read(_ s: String) -> Language? { try? Language(Data(s.utf8), id: "t", english: en.texts) }
            let bits = read(#"{"language":"Test","code":"xx","texts":{"tab.style":"Look","delete.ask":"Gone?","nonsense":"x","tab.cursor":5,"edit.nose":" ","menu.off.mac":"Uit"}}"#)
            check("keeps only the good lines of a file", bits?.texts == ["tab.style": "Look", "menu.off.mac": "Uit"], "\(bits?.texts ?? [:])")
            check("refuses broken files", read("{") == nil && read("[]") == nil && read(#"{"texts":{"tab.style":"x"}}"#) == nil && read(#"{"language":"A","texts":{}}"#) == nil)
            check("the file to translate opens again", read(Lang.template())?.texts.count == en.texts.count && Lang.template().contains("My language"))
            if ProcessInfo.processInfo.environment["CATCURSOR_DIR"] != nil {
                let u = Store.folder.appendingPathComponent("in.json"); try? #"{"language":"Nederlands","code":"nl","author":"../../An na","texts":{"tab.style":"Stijl"}}"#.write(to: u, atomically: true, encoding: .utf8)
                let l = try? Lang.add(u), m = Model(); m.language = l?.id ?? ""
                check("somebody's own language works", L("tab.style") == "Stijl" && L("tab.cursor") == "Cursor" && finds(["nl-BE"]) == l?.id, l?.id ?? "")
                check("its file stays in its folder", l?.file?.deletingLastPathComponent().resolvingSymlinksInPath().path == Lang.folder.resolvingSymlinksInPath().path)
                check("the language is remembered", { _ = Model(); return Lang.now?.id == l?.id }()); let had = Lang.all.count; _ = try? Lang.add(u); check("adding it again replaces it", Lang.all.count == had)
                try? FileManager.default.removeItem(at: Lang.folder); m.language = ""
                check("yarn is the first design", m.look == .yarn); m.look = .parts; check("the chosen design is remembered", Model().look == .parts); m.look = .yarn
                _ = NSApplication.shared   // --logictest runs before main initializes the window server connection.
                var gone = 0; let bar = NSStatusBar.system.statusItem(withLength: 24); var p: MenuPanel? = bar.button.map { MenuPanel(CatMenu(model: m, yarnOut: false, throwYarn: {}, customize: {}, quit: {}), under: $0) { gone += 1 } }
                let z = p?.frame.size ?? .zero; check("the menu has a size and can take keys", z.width == 336 && z.height > 400 && z.height < 620 && p?.canBecomeKey == true, "\(z)")
                p?.close(); p?.close(); check("the menu closes once", gone == 1, "\(gone)"); p = nil; NSStatusBar.system.removeStatusItem(bar)
            }
            Lang.use("en")
        }
        // Heroes
        check("six heroes", Style.builtins.filter { $0.power != .none }.count == 6)
        let old = #"{"pattern":1,"name":"Old","accent":"E5B437","accessory":"collar","fluff":1,"outline":"FAFAF7","ears":1,"word":"MEOW!","head":1,"emoji":"🐸","pupil":"15181C","eye":"F2D24B","accessoryColor":"D8392F","animal":"cat","eyeSize":1,"outlineWidth":1,"fur2":"59626F","pupilSize":0.8,"inner":"C8A3A6","nose":true,"chub":1,"tail":1,"id":"OLD","fur":"8E97A3"}"#
        check("styles saved before heroes still open", (try? JSONDecoder().decode(Style.self, from: Data(old.utf8)))?.power == Power.none)
        for s in Style.builtins {
            let p = Powers(), hero = s.power != .none; f = fresh(); var most = 0, slow = 0.0
            func go(_ secs: Double, _ g: (Double, Int) -> MouseSample) { for i in 0..<Int(secs * 60) { f.step(1 / 60, g(Double(i) / 60, i)); let t = CACurrentMediaTime(); p.step(1 / 60, s.power, style: s, feet: f.pos, k: 0.72, act: f.anim.act, cue: f.cue, paw: f.pos); most = max(most, p.sparks(s, k: 0.72).count); slow = max(slow, CACurrentMediaTime() - t) } }
            go(3) { t, _ in at(500 + 700 * sin(t * 4), 500 + 300 * cos(t * 5)) }; let trail = most
            most = 0; go(3) { _, _ in at(500, 500) }; most = 0; go(0.4) { _, i in var m = at(500, 500); m.leftClicks = i == 2 ? 1 : 0; return m }
            check("\(s.name): trail and tap", hero ? trail > 15 && most > 3 : trail == 0 && most == 0, "trail \(trail), tap \(most), slowest \(String(format: "%.2f", slow * 1000)) ms")
            go(45) { _, _ in at(500, 500) }; check("\(s.name): nothing left while asleep", p.empty)
            _ = trail
        }
        return ok
    }

    /// Plays every reaction on screen with a scripted pointer, saving pictures of the overlay window only.
    static func run(_ o: Overlay, _ m: Model) {
        let s = NSScreen.main!.frame, c = CGPoint(x: s.midX, y: s.midY)
        o.script = { t in
            var x = MouseSample(); x.p = c
            switch t {
            case ..<1.5: x.p = CGPoint(x: c.x + 300 * cos(t * 3), y: c.y + 160 * sin(t * 3))
            case ..<3: x.leftClicks = 0; if abs(t - 2.2) < 0.009 { x.leftClicks = 1 }
            case ..<4: x.scroll = 5
            case ..<5.5: if abs(t - 4.4) < 0.009 { x.volume = 0.8 }
            case ..<7: x.p = CGPoint(x: c.x + 160 * sin(t * 25), y: c.y)
            case ..<(CommandLine.arguments.contains("--long") ? 25 : 10): break       // "--long" also waits for the toy
            default: return nil
            }
            return x
        }
        o.start()
        guard let i = CommandLine.arguments.firstIndex(of: "--selftest"), CommandLine.arguments.count > i + 1 else { return }
        let dir = CommandLine.arguments[i + 1]; var n = 0
        Timer.scheduledTimer(withTimeInterval: 0.31, repeats: true) { _ in n += 1; snap(o.windowNumber, "\(dir)/f\(n).png"); if o.power.showing { snap(o.power.windowNumber, "\(dir)/p\(n).png") } }
    }

    /// Plays the reminder on screen and saves pictures of the overlay window only.
    static func breakTest(_ o: Overlay, _ dir: String) {
        o.start(); var n = 0
        DispatchQueue.main.asyncAfter(deadline: .now() + 1) { o.remind() }; DispatchQueue.main.asyncAfter(deadline: .now() + 15) { o.welcome() }
        Timer.scheduledTimer(withTimeInterval: 0.5, repeats: true) { _ in n += 1; let w = o.frame; print(n, Int(w.midX), Int(w.minY), o.follower.anim.act, "arrow", SystemPointer.visible); snap(o.windowNumber, "\(dir)/b\(n).png"); if n == 42 { NSApp.terminate(nil) } }
    }

    /// Films the real window for the promo while styles are picked in it: 30 pictures a second, 8 seconds.
    static func film(_ a: App, _ dir: String) {
        a.model.selected = "midnight"; a.model.sounds = false
        var todo: [(Double, () -> Void)] = [(1.55, { a.model.selected = "voltpaw" }), (2.4, { Stage.shown?.play(.run) }), (4.4, { a.model.selected = "emberfox" }), (4.95, { a.model.selected = "frostbun" }), (5.5, { a.model.selected = "bouldor" }), (6.05, { a.model.selected = "duskclaw" }), (6.6, { a.model.selected = "novahound" })]
        DispatchQueue.main.asyncAfter(deadline: .now() + 1.5) {
            typealias Fn = @convention(c) (CGRect, UInt32, UInt32, UInt32) -> Unmanaged<CGImage>?
            let f = unsafeBitCast(dlsym(dlopen(nil, RTLD_NOW), "CGWindowListCreateImage"), to: Fn.self), id = UInt32(a.window!.windowNumber), t0 = CACurrentMediaTime(); var shots: [CGImage] = []
            Timer.scheduledTimer(withTimeInterval: 1 / 120, repeats: true) { tm in
                let t = CACurrentMediaTime() - t0
                while let n = todo.first, t >= n.0 { n.1(); todo.removeFirst() }
                while Double(shots.count) / 30 <= t, shots.count < 240 { if let i = f(.null, CGWindowListOption.optionIncludingWindow.rawValue, id, CGWindowImageOption.boundsIgnoreFraming.rawValue)?.takeRetainedValue() { shots.append(i) } else { break } }
                if shots.count >= 240 { tm.invalidate(); a.window?.orderOut(nil); DispatchQueue.concurrentPerform(iterations: shots.count) { n in autoreleasepool { try? NSBitmapImageRep(cgImage: shots[n]).representation(using: .png, properties: [.compressionFactor: 0.2])?.write(to: URL(fileURLWithPath: String(format: "%@/ui%03d.png", dir, n))) } }; NSApp.terminate(nil) }
            }
        }
    }

    /// Pictures of the settings, the language picker and the menu in every language, drawn without showing a window. "--quick" does English only.
    static func langSheet(_ dir: String) {
        let m = Model(), was = (m.language, m.selected, m.look), quick = CommandLine.arguments.contains("--quick")
        func shot<V: View>(_ v: V, _ name: String, _ size: CGSize? = nil, then: () -> Void = {}) {
            let h = NSHostingView(rootView: v), z = size ?? h.fittingSize, w = NSWindow(contentRect: CGRect(origin: .zero, size: z), styleMask: size == nil ? [.borderless] : [.titled, .fullSizeContentView], backing: .buffered, defer: false)
            w.isReleasedWhenClosed = false; w.contentView = h; h.layoutSubtreeIfNeeded(); RunLoop.main.run(until: Date() + 0.12); then(); RunLoop.main.run(until: Date() + 0.3)
            if let r = h.bitmapImageRepForCachingDisplay(in: h.bounds) { h.cacheDisplay(in: h.bounds, to: r); try? r.representation(using: .png, properties: [:])?.write(to: URL(fileURLWithPath: "\(dir)/\(name).png")) }
            w.contentView = nil
        }
        for l in Lang.all where !quick || l.id == "en" {
            for k in Look.allCases { for tab in 0..<7 where l.id == "en" || (k == .yarn) == (tab % 2 == 0) || tab >= 5 {
                m.look = k; m.selected = ["bear", "fox", "marmalade", "voltpaw", "midnight", "smoke", "siamese"][tab]; m.language = l.id == "en" ? "fr" : "en"
                shot(Studio(model: m, tab: tab), "\(l.id)-\(k.rawValue)-\(tab)", CGSize(width: 940, height: 730)) { m.language = l.id }       // switched while open
            } }
            m.selected = "frog"; shot(Studio(model: m, tab: 2), "\(l.id)-emoji", CGSize(width: 940, height: 730))
            for (k, id) in [(Look.yarn, "marmalade"), (.parts, "midnight")] { m.look = k; m.selected = id; shot(LanguagePicker(model: m) {}, "\(l.id)-picker-\(k.rawValue)"); shot(CatMenu(model: m, yarnOut: false, throwYarn: {}, customize: {}, quit: {}), "\(l.id)-menu-\(k.rawValue)"); shot(AudioFeatures(model: m), "\(l.id)-audio-\(k.rawValue)") }
            for s in [Style.builtins[0], Style.builtins[12], Style.builtins[17]] { if let i = Still.image(s, act: .meow, t: 0.5, scale: 2) { Still.png(i, "\(dir)/\(l.id)-says-\(s.id).png") } }
        }
        (m.language, m.selected, m.look) = was
    }

    /// Picture of one of this app's own windows (needs no Screen Recording permission).
    static func snap(_ id: Int, _ path: String) {
        typealias Fn = @convention(c) (CGRect, UInt32, UInt32, UInt32) -> Unmanaged<CGImage>?
        guard let f = dlsym(dlopen(nil, RTLD_NOW), "CGWindowListCreateImage") else { return }
        if let i = unsafeBitCast(f, to: Fn.self)(.null, CGWindowListOption.optionIncludingWindow.rawValue, UInt32(id), CGWindowImageOption.boundsIgnoreFraming.rawValue)?.takeRetainedValue() { Still.png(i, path) }
    }
}
