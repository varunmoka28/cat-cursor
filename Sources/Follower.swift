import AppKit

/// One frame of mouse state. The live app reads it from the system; the self-test feeds a script.
struct MouseSample {
    var p = CGPoint.zero
    var left = false, right = false, other = false        // currently held
    var leftClicks = 0, rightClicks = 0, otherClicks = 0  // new presses since last frame
    var motionDistance: CGFloat = 0                       // path length from mouse-move events in this frame
    var motionEvents = 0                                  // zero means the frame used pointer polling only
    var scroll: CGFloat = 0
    var volume: Float? = nil                              // set when the volume just changed
    var busy = false, small = false, typed = false
    var hour = 12, day: Int?
    var screens: [CGRect] = []
    var battery: (level: Int, plugged: Bool)?, output: (id: UInt64, personal: Bool)?
    var muted = false, quit = false, woke = false
    var uptime: Double?
    var hidden = false                                    // faded out while you type
    var order: Act? = nil                                 // a move asked for by the app itself
}

/// Bounded histories: six clicks, five small reversals, a quarter second of travel and 2.5 s of turning.
private struct Gestures {
    private var clicks: [Double] = [], lastLeft: (Double, CGPoint)?, hold = 0.0, drag = 0.0
    private var tiny: [Double] = [], leg = CGPoint.zero
    private var travel: [(Double, CGPoint)] = [], crossed = false
    private var anchor: CGPoint?, direction: Double?, turns: [(at: Double, by: Double)] = [], rest = 0.0
    private var edgeTime = 0.0
    /// Two turns. The first and last chords each omit half a step, and a hand is never exact.
    private var circled: Bool { abs(turns.reduce(0) { $0 + $1.by }) + abs(turns.last?.by ?? 0) >= 4 * .pi - 0.5 }

    mutating func read(_ m: MouseSample, from: CGPoint, dt: Double, now: Double, dragging: Bool, shake: Bool) -> Act? {
        let p = m.p, dx = p.x - from.x, dy = p.y - from.y, distance = hypot(dx, dy)
        let count = m.leftClicks + m.rightClicks + m.otherClicks
        var result: Act?
        if m.leftClicks > 0 {
            if m.leftClicks > 1 || lastLeft.map({ now - $0.0 <= 0.350001 && hypot(p.x - $0.1.x, p.y - $0.1.y) <= 6 }) == true {
                result = .pounce
            }
            lastLeft = (now, p)
        }
        if count > 0 {
            clicks.removeAll { now - $0 > 1.500001 }
            clicks.append(contentsOf: repeatElement(now, count: min(6, count)))
            if clicks.count >= 6 { result = .boxing; clicks = Array(clicks.suffix(6)) }
        }
        if !m.left && drag >= 1.5 - 1e-6 { result = .flop }
        drag = dragging ? drag + dt : 0
        if !m.left || m.right || m.other || dragging || distance > 0.5 || count > 0 { hold = 0 }
        else { hold += dt; if hold >= 1 && hold - dt < 1 { result = .knead } }

        if count > 0 || m.left || m.right || m.other || m.scroll != 0 || shake {
            tiny.removeAll(); leg = .zero; travel.removeAll(); crossed = false
            anchor = nil; direction = nil; turns.removeAll(); edgeTime = 0
            return result
        }
        if distance > 0.5 {
            edgeTime = 0; rest = 0
            if dx * leg.x + dy * leg.y < 0 {
                tiny.removeAll { now - $0 > 1 }
                if hypot(leg.x, leg.y) < 10 && distance < 10 { tiny.append(now) } else { tiny.removeAll() }
                if tiny.count == 5 { result = .buttWiggle; tiny.removeAll() }
                leg = .zero
            }
            leg.x += dx; leg.y += dy

            // Chords of 6 points: per frame, whole-point positions and a shaky hand turn the angle back and forth.
            let start = anchor ?? from
            if anchor == nil { anchor = from }
            if hypot(p.x - start.x, p.y - start.y) >= 6 {
                let angle = atan2(Double(p.y - start.y), Double(p.x - start.x))
                if let before = direction {
                    let delta = atan2(sin(angle - before), cos(angle - before))
                    turns.removeAll { now - $0.at > 2.500001 }
                    if abs(delta) > 1.7 { turns.removeAll() } else { turns.append((now, delta)) }
                }
                direction = angle; anchor = p
            }

            if let screen = m.screens.first(where: { $0.contains(p) }), dt <= 0.25 {
                travel.removeAll { now - $0.0 > 0.250001 }
                if travel.count >= 64 { travel.removeFirst() }
                travel.append((now - dt, from))
                crossed = travel.contains { hypot(p.x - $0.1.x, p.y - $0.1.y) >= screen.width / 2 }
            }
        } else {
            if crossed && !circled { result = .skid }
            travel.removeAll(keepingCapacity: true); crossed = false
            rest += dt
            // A slow moment inside a circle also has frames without movement: only a real stop counts.
            if rest >= 0.1 {
                if circled { result = .chaseTail }
                anchor = nil; direction = nil; turns.removeAll(keepingCapacity: true)
            }
            edgeTime += dt
            if edgeTime >= 0.6 && edgeTime - dt < 0.6 { result = edge(p, m.screens) ?? result }
        }
        return result
    }

    private func edge(_ p: CGPoint, _ screens: [CGRect]) -> Act? {
        // The pointer's top row is maxY, which contains() leaves out. The neighbour probe stays inside the row.
        guard let r = screens.first(where: { NSMouseInRect(p, $0, false) }) ?? screens.first(where: { $0.contains(p) }) else { return nil }
        let x = min(p.x - r.minX, r.maxX - p.x), y = min(p.y - r.minY, r.maxY - p.y)
        let outsideX = CGPoint(x: p.x < r.midX ? r.minX - 1 : r.maxX, y: min(p.y, r.maxY - 1))
        let outsideY = CGPoint(x: p.x, y: p.y < r.midY ? r.minY - 1 : r.maxY)
        let freeX = !screens.contains { $0.contains(outsideX) }, freeY = !screens.contains { $0.contains(outsideY) }
        if hypot(x, y) <= 8 && freeX && freeY { return .peek }
        if (x <= 1 && freeX) || (p.y - r.minY <= 1 && freeY) { return .pressGlass }
        return nil
    }
}

/// Decides what the cat does and where it stands. Position is the cat's feet, in screen points.
final class Follower {
    let anim = Animator()
    var pos = CGPoint(x: 400, y: 400)
    var size: CGFloat = 1                 // points per rig unit
    var allowSleep = true
    var toy = Plaything.none              // what it plays with when nothing happens
    /// Only cat skins opt into the tiger evolution. The overlay updates this
    /// when the selected style changes, while tests can keep the default.
    var evolutionEnabled = true
    private(set) var shrink: CGFloat = 1
    private(set) var locateScale: CGFloat = 1
    private(set) var pawOffset: CGPoint = .zero
    private(set) var idle: Double = 0
    private(set) var gap: CGFloat = 0
    private(set) var cue: Act?            // set for the one frame where a move with a sound begins
    /// The visual morph is a spatial mapping of the existing locate scale.
    /// It has no second trigger, hold timer or recovery policy.
    private(set) var evolutionProgress: CGFloat = 0
    /// The tiger target keeps the direction captured when the locate morph
    /// starts. A moving pointer may turn the cat while the morph is active,
    /// but the target artwork must not mirror halfway through one transition.
    private(set) var evolutionHeading: Float?
    /// Continuous mirror blend used by the tiger renderer. It keeps the last
    /// facing side while the pointer is vertical, then eases across the side-on
    /// boundary so a direction change does not flip on one display frame.
    private(set) var tigerMirrorBlend: Float = 0
    private var tigerMirrorTarget: Float = 0
    private var last: CGPoint?
    private var trail: CGPoint?           // dragged behind the pointer like a leash, so the cat faces where it is going
    private var velocity = 0.0
    private var locateSpeed = 0.0         // smoothed pointer speed, independent of direction
    private var locateActivity = 0.0      // direction-independent shake activity, 0...1
    private var locateActive = false
    private var locateQuiet = 0.0         // hysteresis keeps the effect alive across a missed frame
    private var locateCandidate = 0.0     // continuous fast-motion time before magnification starts
    var locateDelay = 0.6                // seconds, supplied by Model
    private var wanted: Float = -2.3
    private var downAt: CGPoint?, dragging = false, scrollIdle: Double = 9
    private var reversals: [(at: Double, speed: Double)] = [], dirX: CGFloat = 0, runX: CGFloat = 0, runStart: Double = 0
    private var dirY: CGFloat = 0, runY: CGFloat = 0, runStartY: Double = 0
    private var tigerDragLatched = false, tigerDragQuiet = 0.0
    private var tigerLoco: Act = .walk
    private var clock: Double = 0, cooldown: Double = 0, nextStretch = 14.0
    private(set) var calm: Double = 0
    private var quiet: [Act: Double] = [:]          // when a small sound may come again
    private var playFrom = 4.0, playFor = 15.0     // calm: no mouse and no keyboard
    private var playCued = false

    private var gestures = Gestures()
    var morningDay = 0
    private var nextDream = Double.infinity, nextNod = 0.0
    var mutedMotions = Set<Act>()
    var pick: ([Act]) -> Act = { $0.randomElement()! }
    private var wish: (act: Act, until: Double)?
    private var lastBreak: Act?, stretched = false

    private func request(_ a: Act, for seconds: Double = 2) {
        if !mutedMotions.contains(a) { wish = (a, clock + seconds) }
    }

    private var battery: (level: Int, plugged: Bool)?, output: UInt64?
    private var warned = false, waveAfter = 0.0
    private var workStart: Double?, lastUse: Double?
    private var keyless = 1.0                       // seconds since the last key

    private func macEvents(_ m: MouseSample, active: Bool) {
        let now = m.uptime ?? clock
        if let b = m.battery {
            if b.plugged { warned = false }
            if let old = battery {
                if b.plugged && !old.plugged { request(.eatBowl, for: 10) }
                if !b.plugged && old.level > 20 && b.level <= 20 && !warned {
                    warned = true; request(.droop, for: 10)
                }
            }
            battery = b
        }
        if let route = m.output {
            if let old = output, route.id != old, route.personal { request(.bobHead, for: 10) }
            output = route.id
        }
        if m.volume == 1 { request(.puffUp, for: 10) }
        if m.muted { request(.coverEars, for: 10) }
        if m.quit && now >= waveAfter { request(.wave, for: 10); waveAfter = now + 20 }
        if m.woke { workStart = nil; request(.bigYawn, for: 10) }
        if active {
            if let lastUse, now - lastUse >= 300 { workStart = nil }
            lastUse = now
            if workStart == nil { workStart = now }
            if let start = workStart, now - start >= 3600, wish == nil { request(.breakTap, for: 10) }     // asks again until it is seen
        }
    }

    private func sittingBreak(_ hour: Int) -> Act {
        var pool = Act.alone.filter { $0 != lastBreak && !mutedMotions.contains($0) }
        if (hour < 5 || hour >= 23), clock >= nextNod, !mutedMotions.contains(.nodOff) { pool.append(.nodOff) }
        // Keep a stretch in the first two breaks before a nap, as in the original sound schedule.
        if lastBreak != .stretch { pool.append(.stretch) }
        let a = pool.isEmpty || (!stretched && lastBreak != nil && lastBreak != .stretch) ? .stretch : pick(pool)
        lastBreak = a; stretched = stretched || a == .stretch
        return a
    }
    private var evolutionHandoffDone = false

    func step(_ dt: Double, _ m: MouseSample) {
        clock += dt; cooldown -= dt; cue = nil
        let from = last ?? m.p; last = m.p
        let dx = m.p.x - from.x, dy = m.p.y - from.y, moved = hypot(dx, dy)
        let wasIdle = idle
        if moved > 0.5 || m.leftClicks + m.rightClicks + m.otherClicks > 0 || m.scroll != 0 { idle = 0 } else { idle += dt }
        keyless = m.typed ? 0 : keyless + dt
        if idle < wasIdle { stretched = false; nextStretch = .random(in: 12...17) }
        let rested = calm > 5
        /// The small sounds of a cat that is left alone: each once in a while, and never while you type.
        func murmur(_ a: Act, _ ok: Bool) { if ok, a == .play || anim.act != a, clock > quiet[a] ?? 0 { cue = a; quiet[a] = clock + 45 } }
        if idle == 0 || m.typed { if calm > 0 { playFrom = 4; playFor = .random(in: 14...20) }; calm = 0 } else { calm += dt }
        shrink += ((m.small ? 0.62 : 1) - shrink) * CGFloat(1 - exp(-12 * dt))
        let k = size * shrink, act = anim.act
        // A normal cat drag still cancels locating. Once the tiger is fully
        // evolved, latch the locate state for a held drag so a slow hand does
        // not immediately turn the tiger back into a cat. The short quiet
        // timeout prevents a motionless held button from pinning the target.
        if !m.left || m.right || m.other {
            tigerDragLatched = false; tigerDragQuiet = 0
        } else if evolutionEnabled && evolutionProgress >= 0.995 {
            tigerDragLatched = true
        }
        if tigerDragLatched {
            if moved > 0.5 { tigerDragQuiet = 0 } else { tigerDragQuiet += dt }
            if tigerDragQuiet > 0.5 { tigerDragLatched = false }
        }
        if tigerDragLatched {
            // A completed tiger drag is already a valid locate state. Keep it
            // active even if the preceding pointer sample briefly fell below
            // the normal speed gate.
            locateActive = true; locateQuiet = 0; locateCandidate = 0
        }
        let locateAllowed = (!m.left && !m.right && !m.other || tigerDragLatched) && !m.small

        // Shake: several quick left-right reversals. Speed tells petting from shaking.
        let pointerSpeed = moved / CGFloat(max(0.001, dt))
        // Keep the old warp rule for purr/fall. Locate treats a large sample as
        // a jump only for the legacy shake reactions. The locate effect uses the
        // mouse-move path below, so a fast circle is not mistaken for a stationary
        // pointer just because its endpoints are close together.
        let warp = moved > 300 || pointerSpeed > 6000
        if !locateAllowed {
            // A held button or an open menu has priority over locating the pointer.
            // Clear the detector as well, so releasing the button/menu cannot replay
            // a shake assembled from those unrelated frames.
            runX = 0; dirX = 0; runStart = clock
            runY = 0; dirY = 0; runStartY = clock; reversals.removeAll()
            locateSpeed = 0; locateActivity = 0; locateActive = false; locateQuiet = 0; locateCandidate = 0
        }
        if !locateAllowed || warp {
            runX = 0; dirX = 0; runStart = clock
            runY = 0; dirY = 0; runStartY = clock; reversals.removeAll()
        } else {
            // Count reversals on both axes. The x-only detector sees only two
            // turns per circle, which can miss the existing five-reversal
            // threshold. Independent axis crossings keep straight shakes
            // unchanged and make circular shakes enter the same state machine.
            func accumulate(_ delta: CGFloat, _ direction: inout CGFloat, _ distance: inout CGFloat, _ started: inout Double) {
                guard delta != 0 else { return }
                if delta * direction < 0 {
                    let runTime = clock - started
                    if abs(distance) > 14, runTime < 0.6 {
                        reversals.append((clock, Double(abs(distance)) / max(0.01, runTime)))
                    }
                    distance = 0; started = clock
                }
                if distance == 0 { started = clock - dt }
                distance += delta; direction = delta
            }
            accumulate(dx, &dirX, &runX, &runStart)
            accumulate(dy, &dirY, &runY, &runStartY)
        }
        reversals.removeAll { clock - $0.at > 1.3 }

        // Locate magnification follows the observable macOS rule: fast motion in
        // any direction enlarges the pointer. Overlay supplies the path length
        // from mouse-move events, which keeps circles and rapid reversals visible
        // even when their net displacement in one display frame is small. The
        // polling fallback remains useful when an event monitor has no sample.
        let eventPath = m.motionEvents > 0 ? max(m.motionDistance, moved) : moved
        let eventSpeed = eventPath / CGFloat(max(0.001, dt))
        // A very large polling jump after a pause is usually a stale sample. An
        // event-backed sample is trusted, and an already active burst may bridge
        // one large frame without collapsing the effect.
        let continuousMotion = m.motionEvents > 0 || moved <= 300 || (locateActive && locateQuiet < 0.20)
        let delay = max(0.1, min(1.0, locateDelay))
        if locateAllowed {
            if continuousMotion {
                locateSpeed += (Double(eventSpeed) - locateSpeed) * (1 - exp(-dt / 0.08))
            } else {
                locateSpeed *= exp(-dt / 0.12)
            }
            let entering = continuousMotion && (locateSpeed > 300 || eventSpeed > 600)
            let continuing = continuousMotion && (locateSpeed > 180 || eventSpeed > 280)
            if locateActive {
                if continuing { locateQuiet = 0 } else { locateQuiet += dt }
                if locateQuiet > 0.22 { locateActive = false; locateCandidate = 0 }
            } else if entering {
                locateCandidate += dt; locateQuiet = 0
                if locateCandidate >= delay { locateActive = true; locateCandidate = 0 }
            } else {
                locateQuiet += dt
                if locateQuiet > 0.08 { locateCandidate = 0 }
            }
        }
        let speedGate = max(0.0, min(1.0, (locateSpeed - 180) / 900))
        let targetActivity = locateActive ? max(0.68, speedGate) : 0
        let activityTau = targetActivity > locateActivity ? 0.07 : 0.22
        locateActivity += (targetActivity - locateActivity) * (1 - exp(-dt / activityTau))
        let locateTarget = 1 + CGFloat(locateActivity) * 0.95
        locateScale += (locateTarget - locateScale) * CGFloat(1 - exp(-16 * dt))

        // The locate detector remains the sole source of truth. The 0.68
        // floor is the detector's active minimum, so the first visible locate
        // enlargement also reaches the complete tiger target. The rig applies
        // one spatial smoothstep, while this value follows locateScale
        // directly so no second time constant can make the form lag or blink.
        if !evolutionEnabled {
            // A skin or resource fallback must not leave a stale tiger state
            // waiting to reappear when the user switches back to a cat.
            evolutionProgress = 0
            evolutionHeading = nil
            evolutionHandoffDone = false
        }
        let morphTarget = evolutionEnabled ? max(0, min(1, (locateScale - 1) / (0.95 * 0.68))) : 0
        // Keep the existing locate state and window scale unchanged. The
        // visual target is rate-limited so a very fast pointer sample cannot
        // skip the silhouette stages in a single display interval. This is a
        // fixed implementation rate, with no second trigger, hold policy or
        // user-facing parameter. It is deliberately shared by rise and fall
        // so the tiger returns to the cat with the same smoothness. The rate
        // is intentionally below the display-rate jump threshold, giving the
        // black silhouette a visible sequence of intermediate shapes while
        // leaving locate's trigger and window scale unchanged.
        // Ease the last spatial interval so the real tiger frame has time to
        // replace the stable contour over several display samples. This is a
        // fixed progress curve, not a second trigger or user-facing timer, and
        // it applies symmetrically while the tiger returns to the cat.
        let morphRate = (morphTarget > 0.86 || evolutionProgress > 0.86) ? 0.9 : 1.8
        let morphStep = CGFloat(dt) * morphRate
        evolutionProgress += max(-morphStep, min(morphStep, morphTarget - evolutionProgress))
        var shake: Act?
        if reversals.count >= 5, cooldown <= 0, !m.left {
            let v = reversals.map(\.speed).reduce(0, +) / Double(reversals.count)
            // The combined x/y detector gives a circle four crossings per
            // revolution. A 3 rev/s, 60 pt circle is already the fast class,
            // while a 1 rev/s, 120 pt circle stays in the purr class.
            shake = v > 600 ? .fall : .purr
            reversals.removeAll(); cooldown = 3
        }

        // Where to look and stand: paws just behind the pointer.
        let reach: Float = 33
        func paw(_ h: Float) -> CGPoint { let g = projectGround(cos(h) * reach, sin(h) * reach); return CGPoint(x: CGFloat(g.x) * k, y: CGFloat(g.y) * k - 1) }
        let to = CGPoint(x: m.p.x - pos.x, y: m.p.y - pos.y), dist = hypot(to.x, to.y)
        let tail = trail ?? m.p, pull = CGPoint(x: m.p.x - tail.x, y: m.p.y - tail.y), leash = hypot(pull.x, pull.y), reachLeash = 12 * k
        trail = tail
        if leash > reachLeash {
            trail = CGPoint(x: m.p.x - pull.x / leash * reachLeash, y: m.p.y - pull.y / leash * reachLeash)
            wanted = atan2(Float(pull.y) / 0.62, Float(pull.x))
        }
        else if idle > 0.35, !m.left, act != .fall, act != .purr {
            // Settle facing the viewer, so the body never hides what the pointer is on for long.
            wanted = cos(wanted) <= 0 ? -2.35 : -0.8
        }
        let locked = (act == .fall || act == .purr) && !anim.finished
        if act == .turnOver, moved <= 0.5 { wanted = anim.heading }
        if !locked {
            var turn = wrapAngle(wanted - anim.heading)
            // Turn around through the front, so the face stays in view.
            if abs(turn) > 2.2, sin(wanted) < 0.4, sin(anim.heading + turn / 2) > 0.1 { turn -= turn > 0 ? 2 * .pi : -2 * .pi }
            let maxTurn = Float(dt) * 15, now = max(-maxTurn, min(maxTurn, turn * Float(1 - exp(-18 * dt))))
            anim.heading = wrapAngle(anim.heading + now)
            anim.turnRate += (now / Float(dt) - anim.turnRate) * Float(1 - exp(-20 * dt))
        } else { anim.turnRate = 0 }
        // Keep the visual heading continuous at both ends of the morph. The
        // target can change direction while the tiger is fully visible, so the
        // old lock is handed back to the live heading over a short blend
        // instead of being dropped on one frame. During the tiny final cat
        // interval, follow the cat's purr/fall spin for a smooth recovery.
        let spinningAct = act == .fall || act == .purr
        let catVisualHeading = wrapAngle(anim.heading + (spinningAct ? anim.spin : 0))
        if evolutionEnabled && evolutionProgress > 0.02 && evolutionProgress < 0.999 {
            if evolutionHeading == nil { evolutionHeading = catVisualHeading }
            evolutionHandoffDone = false
        } else if evolutionEnabled && evolutionProgress >= 0.999 {
            if !evolutionHandoffDone {
                if evolutionHeading == nil { evolutionHeading = anim.heading }
                if let h = evolutionHeading {
                    let delta = wrapAngle(anim.heading - h)
                    let blend = Float(1 - exp(-dt / 0.18))
                    evolutionHeading = wrapAngle(h + delta * blend)
                    if abs(wrapAngle(anim.heading - evolutionHeading!)) < 0.035 {
                        evolutionHeading = nil
                        evolutionHandoffDone = true
                    }
                }
            }
        } else if evolutionEnabled {
            // Keep the heading override through the last transparent tiger
            // samples and blend it toward the cat's live purr/fall heading.
            // CatView also honors this override when progress reaches zero,
            // so the procedural spin can finish without a one-frame snap.
            if let h = evolutionHeading {
                let delta = wrapAngle(catVisualHeading - h)
                let blend = Float(1 - exp(-dt / 0.12))
                evolutionHeading = wrapAngle(h + delta * blend)
                if abs(wrapAngle(catVisualHeading - evolutionHeading!)) < 0.035 {
                    evolutionHeading = nil
                    evolutionHandoffDone = false
                }
            } else {
                evolutionHandoffDone = false
            }
        } else {
            evolutionHeading = nil
            evolutionHandoffDone = false
        }
        let anchorHeading = evolutionHeading ?? anim.heading
        let q = paw(anchorHeading); pawOffset = q
        let headingCos = cos(anchorHeading)
        if headingCos > 0.35 { tigerMirrorTarget = 1 }
        else if headingCos < -0.35 { tigerMirrorTarget = 0 }
        tigerMirrorBlend += (tigerMirrorTarget - tigerMirrorBlend) * Float(1 - exp(-dt / 0.08))
        let goal = CGPoint(x: m.p.x - q.x, y: m.p.y - q.y)
        let ex = goal.x - pos.x, ey = goal.y - pos.y, err = hypot(ex, ey)
        gap = dist
        var speed: CGFloat = 0
        // Busy spinning or purring: stay put, but glide along if the pointer leaves.
        let pullIn = locked ? max(0, 1 - 90 / max(err, 1)) : 1
        if pullIn > 0 {
            let f = CGFloat(1 - exp(-(m.left ? 22.0 : 11.0) * dt)) * pullIn
            pos.x += ex * f; pos.y += ey * f
            speed = err * f / CGFloat(dt)
        }
        let unit = speed / k   // rig units per second
        let push = (Double(unit) - velocity) * (1 - exp(-9 * dt)); velocity += push
        anim.push = max(-1, min(1, Float(push / dt) / 2200))

        // Pick the move, most urgent first.
        anim.held = m.left || m.right || m.other
        if m.leftClicks > 0 { downAt = m.p }
        if !m.left { downAt = nil; dragging = false } else if let d = downAt, hypot(m.p.x - d.x, m.p.y - d.y) > 6 { dragging = true }
        scrollIdle = m.scroll != 0 ? 0 : scrollIdle + dt
        // Turning in sleep shifts the paw anchor. Only the pointer can wake this pose.
        let moving = (unit > 26 || err > 9 * k) && !(act == .turnOver && moved <= 0.5)
        let activity = idle == 0 || m.typed || m.volume != nil
        if activity, (5..<11).contains(m.hour), let day = m.day, morningDay != day, wish == nil {
            request(.morningStretch, for: 10)
        }
        macEvents(m, active: activity || dragging)
        if let a = gestures.read(m, from: from, dt: dt, now: clock, dragging: dragging, shake: shake != nil) { request(a) }
        if wish?.act == .knead && (!m.left || dragging || moved > 0.5) { wish = nil }
        let napDue = idle > (toy == .none ? 40 : 80) && allowSleep
        if act == .sleep, napDue, calm > 5, !anim.held, !m.busy, m.volume == nil, wish == nil, clock >= nextDream {
            let pool = [Act.dream, .turnOver].filter { !mutedMotions.contains($0) }
            if !pool.isEmpty { request(pick(pool)) }
            nextDream = clock + .random(in: 20...37)
        }
        let interrupted = moved > 0.5 || m.scroll != 0 || m.busy || (m.typed && !act.dreaming)     // typing does not wake a dreaming cat
        if let w = wish, clock >= w.until || mutedMotions.contains(w.act) || (w.act.dreaming && !napDue) { wish = nil }
        let kneading = wish?.act == .knead && m.left
        if let s = shake {
            if s == .fall { anim.heading = cos(anim.heading) <= 0 ? -2.75 : -0.4; wanted = anim.heading }
            anim.play(s, restart: true); cue = s
        }
        else if let o = m.order { anim.play(o, restart: true); cue = o }
        else if m.leftClicks > 0 { anim.play(.leftPaw, restart: true); cue = .leftPaw }
        else if m.rightClicks > 0 { anim.play(.rightPaw, restart: true); cue = .rightPaw }
        else if m.otherClicks > 0 { anim.play(.bothPaws, restart: true); cue = .bothPaws }
        else if dragging { murmur(.drag, true); anim.play(.drag) }
        else if let v = m.volume {
            anim.loudness = v
            let again = act == .meow
            anim.play(.meow, restart: true); cue = .meow
            if again { anim.step(0.13) }          // already talking: skip the pop-in
        }
        else if !act.extra, !(act == .leftPaw && kneading), act.duration != nil, !anim.finished, !(moving && (act == .stretch || act == .wake) && dist > 70 * k) { }
        else if scrollIdle < 0.32, abs(m.scroll) > 0 || act == .roll { if act != .roll { cue = .roll }; anim.play(.roll) }
        else if moving || (act.extra && moved > 0.5) {
            if anim.asleep, anim.sleepTime > 3, dist < 90 * k { murmur(.wake, rested); anim.play(.wake) }
            else { anim.play(unit > (act == .run ? 190 : 260) ? .run : .walk) }
        }
        else if m.busy { murmur(.loading, true); anim.play(.loading) }
        else if anim.asleep, idle < 0.1 { murmur(.wake, rested); anim.play(.wake) }
        else if act.extra, !interrupted, !mutedMotions.contains(act), act == .knead ? m.left : !anim.finished {
            if act == .knead && anim.finished { anim.play(.knead, restart: true) }
        }
        else if !napDue, toy != .none, calm > playFrom {
            anim.toys = toy
            if calm < playFrom + playFor { if act != .play { playCued = false }; anim.play(.play) } else { playFrom = calm + .random(in: 8...14); playFor = .random(in: 14...20); anim.play(.sit) }
        }
        else {
            var base: Act = napDue ? .sleep : (idle > 2 ? .sit : .idle)
            if base == .sit, idle > nextStretch, wish == nil {
                nextStretch = idle + .random(in: 14...24)
                let a = rested && calm > 5 && !anim.held ? sittingBreak(m.hour) : .stretch
                if a == .stretch { murmur(.stretch, rested); base = .stretch }
                else if !m.hidden { request(a) }       // unseen, it would only stand in the way of a wish that matters
            }
            // Only here, after the original reactions, can a wish start. Not between two keys: the next one would end it.
            // Nor while the cat is hidden: a motion nobody saw would count as done.
            if let w = wish, !interrupted, !m.hidden, keyless >= 0.6, !anim.held || kneading {
                if w.act == .nodOff { nextNod = clock + 1200 }
                // Counted as done only now, so a wish nobody saw comes back.
                if w.act == .morningStretch, let day = m.day { morningDay = day }
                if w.act == .breakTap { workStart = lastUse }
                anim.play(w.act, restart: true); wish = nil
            } else {
                if base == .sleep, act.dreaming { nextDream = clock + .random(in: 20...37) }
                if base == .sleep, !anim.asleep {
                    murmur(.sleep, rested)
                    nextDream = clock + .random(in: 22...37)
                }
                anim.play(base)
            }
        }

        // The ordinary cat act remains driven by body speed. The tiger gets a
        // separate visible locomotion band because the locate effect itself
        // filters out very slow pointer motion. This keeps walk available in
        // the lower locate band and prevents entering run from pinning it.
        if anim.act == .walk || anim.act == .run {
            if tigerLoco == .run {
                if locateSpeed < 360 { tigerLoco = .walk }
            } else if locateSpeed > 420 {
                tigerLoco = .run
            }
            anim.tigerAct = tigerLoco
        } else {
            anim.tigerAct = anim.act
        }
        anim.gait = anim.act == .run ? Float(min(3.4, max(2, unit / 120))) : Float(min(2.6, max(1.1, unit / 55)))
        if m.scroll != 0 { anim.rollSpeed = max(4, min(16, Float(abs(m.scroll)) * 1.1 + 4)) * (m.scroll > 0 ? -1 : 1) }
        anim.step(Float(dt))
        // Consume the moment even during cooldown, so the sound never comes late.
        if anim.act == .play, !playCued, anim.t >= anim.toy.soundAt { playCued = true; murmur(.play, rested) }
    }
    func jump(to p: CGPoint, pointer: CGPoint? = nil) {
        pos = p; last = pointer ?? p; trail = nil
        gestures = Gestures(); wish = nil; battery = nil; output = nil; workStart = nil
    }
    func wait(at p: CGPoint) { jump(to: p); idle = 1 }
    func resetForRestart() {
        shrink = 1; locateScale = 1; pawOffset = .zero; idle = 0; gap = 0; cue = nil
        evolutionProgress = 0; evolutionHeading = nil; tigerMirrorBlend = 0; tigerMirrorTarget = 0
        locateSpeed = 0; locateActivity = 0; locateActive = false; locateQuiet = 0; locateCandidate = 0
        tigerDragLatched = false; tigerDragQuiet = 0; tigerLoco = .walk; evolutionHandoffDone = false
        last = nil; trail = nil; velocity = 0; reversals.removeAll(); dirX = 0; runX = 0; dirY = 0; runY = 0
        downAt = nil; dragging = false; scrollIdle = 9; cooldown = 0
        anim.play(.idle, restart: true)
    }

    func jump(to p: CGPoint) { pos = p; last = p }
}
