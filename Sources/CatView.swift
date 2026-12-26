import AppKit
import QuartzCore

private final class FXLayer: CALayer {
    var paint: ((CGContext) -> Void)?
    override func draw(in c: CGContext) { c.scaleBy(x: bounds.width / CGFloat(canvasW), y: bounds.height / CGFloat(canvasH)); paint?(c) }
}

/// Draws one live character. Used by the cursor overlay and by the big preview.
final class CatView: NSView {
    private let metal = CAMetalLayer(), sticker = CALayer(), stickerShadow = CAShapeLayer(), fx = FXLayer()
    private var fxShown = false
    private var lastTigerFrame: TigerFrameSpec?

    override init(frame: NSRect) {
        super.init(frame: frame)
        wantsLayer = true
        metal.device = Renderer.shared.device; metal.pixelFormat = .bgra8Unorm; metal.isOpaque = false; metal.framebufferOnly = true
        metal.maximumDrawableCount = 3; metal.allowsNextDrawableTimeout = true
        metal.colorspace = CGColorSpace(name: CGColorSpace.sRGB)
        stickerShadow.fillColor = NSColor(white: 0, alpha: 0.13).cgColor
        for l in [metal, stickerShadow, sticker, fx] as [CALayer] { l.actions = ["contents": NSNull(), "bounds": NSNull(), "position": NSNull(), "transform": NSNull(), "hidden": NSNull(), "path": NSNull()]; layer!.addSublayer(l) }
    }
    required init?(coder: NSCoder) { fatalError() }
    override func hitTest(_ point: NSPoint) -> NSView? { nil }

    private func arrange() {
        let k = window?.backingScaleFactor ?? 2, size = CGSize(width: bounds.width * k, height: bounds.height * k)
        guard metal.frame != bounds || metal.drawableSize != size else { return }
        metal.frame = bounds; metal.contentsScale = k; metal.drawableSize = size
        fx.frame = bounds; fx.contentsScale = k
    }

    func render(_ a: Animator, _ s: Style, bones: Bool = false, effects: Bool = true, evolution: Float = 0, pawAnchor: V2? = nil, morphHeading: Float? = nil, tigerMirror: Float? = nil) {
        guard bounds.width > 4 else { return }
        CATransaction.begin(); CATransaction.setDisableActions(true); defer { CATransaction.commit() }
        arrange()
        // During the transition the silhouette is intentionally stable. Once
        // the transition completes, the normal cat pose continues advancing
        // and the tiger atlas owns the visible tiger motion.
        let canMorph = s.animal == .cat && Renderer.shared.tigerAssetsAvailable(for: s.tigerPalette)
        let visualEvolution = canMorph ? evolution : 0
        // Lock the target direction as soon as the morph starts. Neutralize the
        // procedural pose gradually over the early silhouette stages, so a
        // walking cat does not pop into a default pose at one threshold.
        let poseNeutral = smooth((visualEvolution - 0.08) / 0.16)
        // Keep the follower's handoff heading through the full tiger stage.
        // Dropping it exactly at 0.999 flips the silhouette and moves the paw
        // on one frame. Once the handoff is complete, the follower passes nil
        // and the live heading takes over naturally.
        let catHeading = morphHeading ?? (visualEvolution > 0 ? a.heading : a.heading + a.spin)
        let renderPose = Pose.interpolated(a.pose, Pose(), poseNeutral)
        if visualEvolution < 0.94 || !canMorph { lastTigerFrame = nil }
        let catalog = TigerAnimationCatalog.shared
        let tigerFrame: TigerFrameSpec?
        if canMorph && visualEvolution >= 0.94 {
            if let frame = catalog.frame(for: a.tigerAct, phase: a.phase, time: a.t, fallbackTime: a.time) {
                lastTigerFrame = frame; tigerFrame = frame
            } else {
                // A malformed or incomplete manifest still keeps the last
                // valid frame instead of snapping to a static hero.
                tigerFrame = lastTigerFrame ?? catalog.frame(for: .walk, phase: 0)
            }
        } else { tigerFrame = nil }
        let f = buildRig(renderPose, style: s, heading: catHeading, eyes: a.eyes, spinner: a.act == .loading ? frac(a.time * 1.1) : -1, time: a.time, wind: a.wind, evolution: visualEvolution, tigerAnchor: pawAnchor, tigerHeading: morphHeading ?? a.heading, tigerRotation: 0, tigerTurnRate: 0, tigerFrame: tigerFrame, tigerMirror: tigerMirror)
        let pic = s.animal == .picture
        metal.isHidden = pic; sticker.isHidden = !pic; stickerShadow.isHidden = !pic
        if pic { drawSticker(a, s) } else { Renderer.shared.draw(f, in: metal) }
        let want = effects && (Effects.active(a) || (bones && !pic))
        if want { fx.paint = { Effects.draw($0, a, f, s, bones: bones && !pic) }; fx.setNeedsDisplay(); fx.displayIfNeeded() }
        else if fxShown { fx.paint = nil; fx.setNeedsDisplay(); fx.displayIfNeeded() }
        fx.zPosition = (a.act == .play || a.act == .eatBowl) && sin(a.heading) > 0.1 ? -1 : 1      // a toy on the far side goes behind the cat
        fxShown = want
    }

    private func drawSticker(_ a: Animator, _ s: Style) {
        let u = bounds.width / CGFloat(canvasW), t = CGFloat(a.t), T = CGFloat(a.time), w = CGFloat(a.phase) * 2 * .pi
        let img = Sticker.image(s); if sticker.contents as AnyObject? !== img { sticker.contents = img }
        let left: CGFloat = cos(a.heading) <= 0 ? 1 : -1
        var x: CGFloat = 0, y: CGFloat = 0, rot: CGFloat = 0, sx: CGFloat = 1, sy: CGFloat = 1
        switch a.act {
        case .walk, .drag: y = abs(sin(w)) * 9; rot = sin(w) * 0.12; sy = 1 + sin(w * 2) * 0.05; sx = 2 - sy
        case .run: y = abs(sin(w)) * 16; rot = left * 0.2 + sin(w) * 0.08; sy = 1 + abs(sin(w)) * 0.1; sx = 2 - sy
        case .leftPaw, .rightPaw, .bothPaws: let k = t < 0.07 ? t / 0.07 : max(0, 1 - (t - 0.07) / 0.3); sy = 1 - 0.25 * k; sx = 1 + 0.2 * k; rot = left * 0.18 * k
        case .fall: rot = t < 0.8 ? t / 0.8 * 4 * .pi : .pi * 0.5 * left * min(1, max(0, (2.6 - t) * 3)); y = t < 0.8 ? 8 : 0
        case .purr: rot = sin(T * 12) * 0.12; x = sin(T * 40) * 0.8
        case .roll: rot = CGFloat(a.rollAngle) * left
        case .sleep: let k = min(1, t * 2); sy = 1 - 0.28 * k + sin(T * 1.6) * 0.03; sx = 1 + 0.14 * k
        case .meow: sy = 1 + sin(min(1, t) * .pi) * 0.14; sx = 2 - sy
        case .stretch, .wake: sx = 1 + sin(min(1, t) * .pi) * 0.22; sy = 2 - sx
        case .lickPaw: rot = left * (0.18 + sin(t * 11) * 0.09)
        case .washFace: rot = left * 0.22 + cos(t * 8) * 0.14; y = sin(t * 8) * 4
        case .scratchEar: rot = left * 0.28 + sin(t * 32) * 0.06
        case .lookAround: rot = sin(t * 3.1) * 0.21; y = max(0, t - 2) * 6
        case .catchFly: y = CGFloat(a.pose.lift); rot = sin(t * 6) * 0.1
        case .bellyUp: rot = CGFloat(a.pose.rollX)
        case .sneeze: sy += CGFloat(a.pose.squash); sx = 2 - sy; rot = left * (1 - sy)
        case .dream, .turnOver:
            sy = 0.72 + sin(T * 1.6) * 0.03; sx = 1.14
            rot = a.act == .dream ? sin(t * 25) * 0.04 : sin(t * .pi / 2) * 0.52 * left
        case .morningStretch: sx += sin(t * 2.094) * 0.22; sy = 2 - sx
        case .nodOff: rot = left * (63 - CGFloat(a.pose.head.z)) / 65; y = CGFloat(a.pose.lift)
        case .pounce: y = CGFloat(a.pose.lift); sy += CGFloat(a.pose.squash); sx = 2 - sy
        case .knead: rot = sin(t * 2 * .pi) * 0.13; sy -= abs(sin(t * 2 * .pi)) * 0.1
        case .boxing: y = abs(sin(t * 20)) * 6; rot = sin(t * 20) * 0.2
        case .chaseTail: rot = CGFloat(a.spin) * left + sin(t * 13) * 0.1
        case .skid: rot = -left * 0.34; x = left * max(0, 20 - 40 * t)
        case .buttWiggle: x = sin(t * 21) * 7; sy = 0.8; sx = 1.12
        case .flop: rot = CGFloat(a.pose.rollX); sx += sin(t * .pi / 2) * 0.1
        case .pressGlass: sx = 1.22; sy = 0.82; rot = left * 0.16
        case .peek: sy = 0.54 + CGFloat(a.pose.head.z) / 110
        case .coverEars: sy -= 0.2; sx += 0.12; rot = sin(t * 16) * 0.04
        case .puffUp: sy += 0.18 * CGFloat(a.pose.puff); sx = sy
        case .droop: sy -= min(1, t / 1.5) * 0.28; rot = left * (1 - sy)
        case .eatBowl: sy = 0.81 - 0.08 * sin(t * 11); rot = left * 0.24
        case .bobHead: y = sin(t * 11.22) * 6; rot = sin(t * 5.61) * 0.22
        case .wave: rot = sin(t * 16) * 0.2
        case .bigYawn: sy += 0.17 * CGFloat(a.pose.mouth); sx = 2 - sy
        case .breakTap: y = 9 * abs(sin(3 * .pi * max(0, min(1, (t - 0.32) / 1.35))))
        case .loading: rot = sin(T * 3) * 0.15
        case .play: rot = left * 0.08 + sin(T * 8) * 0.1; y = abs(sin(T * 4)) * 7; sy = 1 + sin(T * 8) * 0.05; sx = 2 - sy
        default: sy = 1 + sin(T * 2.4) * 0.025; sx = 2 - sy
        }
        let D: CGFloat = 78 * u
        stickerShadow.path = CGPath(ellipseIn: CGRect(x: 122 * u - 28 * u * sx, y: 50 * u, width: 60 * u * sx, height: 16 * u), transform: nil)
        sticker.bounds = CGRect(x: 0, y: 0, width: D, height: D)
        let spin = a.act == .roll || a.act == .fall || a.act == .bellyUp || a.act == .flop || a.act == .chaseTail
        sticker.anchorPoint = CGPoint(x: 0.5, y: spin ? 0.5 : (s.imageFile == nil ? 0.2 : 0.08))
        sticker.position = CGPoint(x: (120 + x) * u, y: (58 + y) * u + (spin ? D * 0.42 : 0))
        sticker.transform = CATransform3DScale(CATransform3DMakeRotation(rot, 0, 0, 1), sx, sy, 1)
    }
}
