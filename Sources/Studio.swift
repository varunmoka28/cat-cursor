import SwiftUI
import UniformTypeIdentifiers

struct Pill: ButtonStyle {
    let look: Look
    var on = false, fill: Color? = nil
    func makeBody(configuration c: Configuration) -> some View {
        c.label.font(.system(size: 12, weight: on ? .semibold : .medium)).lineLimit(1).fixedSize()
            .padding(.horizontal, 12).frame(height: 28)
            .background(Capsule().fill(on ? look.accent : (fill ?? look.card))).overlay(Capsule().fill(.black.opacity(c.isPressed ? 0.12 : 0)))
            .foregroundStyle(on ? look.ink : .black).contentShape(Capsule())
    }
}

/// Drives the big preview.
final class Stage: ObservableObject {
    let anim = Animator()
    @Published var act = Act.idle
    @Published var bones = false
    var cue: Act?
    var toys = Plaything.yarn
    static weak var shown: Stage?          // for filming the window
    init() { Stage.shown = self }
    var gait: Float { act == .run ? 2.7 : 1.5 }
    func play(_ a: Act) { act = a; cue = a; if a == .play { anim.toys = toys };  anim.play(a, restart: true) }
}

struct StageView: NSViewRepresentable {
    let stage: Stage, model: Model
    final class Host: NSView {
        let cat = CatView(frame: .zero), sparks = SparkView(frame: .zero), powers = Powers(); var lit = false, link: CADisplayLink?, last: CFTimeInterval = 0, stage: Stage!, model: Model!
        override init(frame: NSRect) { super.init(frame: frame); addSubview(sparks); addSubview(cat) }
        required init?(coder: NSCoder) { fatalError() }
        override func layout() { super.layout(); cat.frame = bounds; sparks.frame = bounds }
        override func viewDidMoveToWindow() {
            link?.invalidate(); link = nil
            if window != nil { link = displayLink(target: self, selector: #selector(tick(_:))); link?.add(to: .main, forMode: .common) }
        }
        override func mouseDragged(with e: NSEvent) { stage.anim.heading = wrapAngle(stage.anim.heading + Float(e.deltaX) * 0.014) }
        override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
        override var mouseDownCanMoveWindow: Bool { false }
        @objc func tick(_ l: CADisplayLink) {
            let dt = last == 0 ? 1 / 60.0 : min(0.05, l.timestamp - last); last = l.timestamp
            stage.anim.gait = stage.gait
            if stage.anim.finished { stage.anim.play(stage.act, restart: true) }
            stage.anim.step(Float(dt)); cat.render(stage.anim, model.current, bones: stage.bones)
            // The preview runs on the spot, so its trail is carried backwards instead.
            let s = model.current, a = stage.anim, k = bounds.width / CGFloat(canvasW), h = CGFloat(a.heading), v: CGFloat = a.act == .run ? 420 : 0, feet = CGPoint(x: 120 * k, y: 58 * k)
            powers.step(dt, s.animal == .picture ? .none : s.power, style: s, feet: feet, k: k, act: a.act, cue: stage.cue, paw: CGPoint(x: feet.x + cos(h) * 33 * k, y: feet.y + sin(h) * 14 * k), drift: CGVector(dx: -cos(h) * v * k, dy: -sin(h) * v * 0.42 * k)); stage.cue = nil
            if !powers.empty || lit { lit = !powers.empty; sparks.show(powers.sparks(s, k: k), bounds) }
        }
    }
    func makeNSView(context: Context) -> Host { let h = Host(frame: .zero); h.stage = stage; h.model = model; return h }
    func updateNSView(_ v: Host, context: Context) {}
}

/// Left-aligned rows that wrap.
struct Flow: Layout {
    var gap: CGFloat = 6
    private func place(_ w: CGFloat, _ s: Subviews) -> (CGSize, [CGRect]) {
        var rows: [[(Int, CGSize)]] = [[]], x: CGFloat = 0
        for (i, v) in s.enumerated() { let z = v.sizeThatFits(.unspecified); if x + z.width > w, x > 0 { rows.append([]); x = 0 }; rows[rows.count - 1].append((i, z)); x += z.width + gap }
        var out = [CGRect](repeating: .zero, count: s.count), y: CGFloat = 0
        for r in rows {
            let total = r.reduce(0) { $0 + $1.1.width } + gap * CGFloat(max(0, r.count - 1)); var px = (w - total) / 2; let h = r.map(\.1.height).max() ?? 0
            for (i, z) in r { out[i] = CGRect(x: px, y: y, width: z.width, height: z.height); px += z.width + gap }
            y += h + gap
        }
        return (CGSize(width: w, height: max(0, y - gap)), out)
    }
    func sizeThatFits(proposal p: ProposedViewSize, subviews: Subviews, cache: inout ()) -> CGSize { place(p.width ?? 480, subviews).0 }
    func placeSubviews(in b: CGRect, proposal: ProposedViewSize, subviews: Subviews, cache: inout ()) {
        for (i, r) in place(b.width, subviews).1.enumerated() { subviews[i].place(at: CGPoint(x: b.minX + r.minX, y: b.minY + r.minY), proposal: .init(r.size)) }
    }
}

enum Thumbs {
    private static var cache: [String: NSImage] = [:]
    static func image(_ s: Style, _ side: CGFloat = 72) -> NSImage {
        var k = s; k.id = ""; k.name = ""; let key = "\(side) \(k)"; if let i = cache[key] { return i }
        if cache.count > 220 { cache.removeAll() }
        let i = draw(s, side); cache[key] = i; return i
    }
    private static func draw(_ s: Style, _ side: CGFloat) -> NSImage {
        let crop = s.animal == .picture ? CGRect(x: 52, y: 40, width: 136, height: 136) : CGRect(x: 52, y: 38, width: 142, height: 142)
        return Still.image(s, heading: -2.2, scale: 2 * side / crop.width, crop: crop).map { NSImage(cgImage: $0, size: NSSize(width: side, height: side)) } ?? NSImage()
    }
}

struct Studio: View {
    @ObservedObject var model: Model
    @StateObject var stage = Stage()
    @State var tab = CommandLine.arguments.contains("--cursortab") ? 5 : 0
    @State private var confirmDelete: Style?
    @State private var speaking = false
    var openCursorWindow: (() -> Void)? = nil

    var body: some View {
        VStack(spacing: 0) {
            HStack(spacing: 10) {
                Image(nsImage: Still.badge(model.current, px: 72, look: model.look).map { NSImage(cgImage: $0, size: NSSize(width: 36, height: 36)) } ?? NSImage()).accessibilityHidden(true)
                Text("Cat Cursor").font(.system(size: 17, weight: .bold))
                Spacer()
                looks; languages
                Toggle(isOn: $model.enabled) { Text(L(model.enabled ? "state.on" : "state.off")).font(.system(size: 13, weight: .semibold)) }.toggleStyle(PlayToggle(look: model.look, style: model.current, plain: true))
                    .accessibilityLabel("Cat cursor")
            }.padding(.horizontal, 20).padding(.top, 14).padding(.bottom, 6)

            HStack(alignment: .top, spacing: 18) {
                VStack(spacing: 12) {
                    ZStack(alignment: .bottomTrailing) {
                        ZStack {
                            Ellipse().fill(Color.black.opacity(0.055)).frame(width: 300, height: 126).offset(y: 74)
                            StageView(stage: stage, model: model).frame(width: 436, height: 400).offset(y: -20)
                        }.frame(maxWidth: .infinity).frame(height: 326).clipped()
                        HStack(spacing: 6) {
                            Text(L("stage.turn")).font(.system(size: 11)).foregroundStyle(model.look.soft)
                            Button(L("stage.bones")) { stage.bones.toggle() }.buttonStyle(Pill(look: model.look, on: stage.bones)).disabled(model.current.animal == .picture)
                        }
                    }
                    Flow { ForEach(Act.allCases.filter { !$0.extra }) { a in Button(a.label) { stage.toys = model.toy; stage.play(a); model.sound(a, toy: stage.anim.toy) }.buttonStyle(Pill(look: model.look, on: stage.act == a)) } }
                }.frame(maxWidth: .infinity)

                Settings(model: model, tab: $tab, preview: stage.play, openWindow: openCursorWindow).frame(width: 330)
            }.padding(.horizontal, 20)

            gallery.padding(.top, 12)
        }
        .frame(minWidth: 860, minHeight: 690).background(model.look.page).preferredColorScheme(.light).tint(model.look.accent)
        .onChange(of: model.toy) { _, n in if n != .none { stage.toys = n; stage.play(.play) } }      // show it at once
        .confirmationDialog(L("delete.ask", ["name": confirmDelete?.name ?? ""]), isPresented: Binding(get: { confirmDelete != nil }, set: { if !$0 { confirmDelete = nil } })) {
            Button(L("delete.title"), role: .destructive) { if let s = confirmDelete { model.remove(s) }; confirmDelete = nil }
        } message: { Text(L("delete.warning")) }
    }

    /// Which way the settings look and move.
    private var looks: some View {
        HStack(spacing: 2) {
            ForEach(Look.allCases) { k in
                Button { withAnimation(.easeOut(duration: 0.15)) { model.look = k } } label: {
                    Group { if k == .yarn { Ball(side: 22) } else { BitView(part: .ears, f: 0.8, style: model.current, side: 24) } }.frame(width: 36, height: 28).background(Capsule().fill(model.look == k ? .white : .clear).shadow(color: .black.opacity(model.look == k ? 0.2 : 0), radius: 1.5, y: 0.5)).contentShape(Capsule())
                }.buttonStyle(.plain).help(L("look.title") + ": " + L("look.\(k.rawValue)")).accessibilityLabel(L("look.title") + ": " + L("look.\(k.rawValue)")).accessibilityAddTraits(model.look == k ? .isSelected : [])
            }
        }.padding(2).background(Capsule().fill(.black.opacity(0.08)))
    }

    /// The cat says hello in the language it speaks. People who can't read the current one still find it by its name.
    private var languages: some View {
        Button { speaking.toggle() } label: {
            HStack(spacing: 6) {
                Text(L("word.meow")).font(.system(size: 11.5, weight: .black, design: .rounded)).lineLimit(1).padding(.horizontal, 9).padding(.bottom, 6).frame(height: 28).background(Bubble().fill(.white)).background(Bubble().stroke(.black.opacity(0.14), lineWidth: 1)).offset(y: 2)
                Text(Lang.now?.name ?? "English").font(.system(size: 13, weight: .semibold)).lineLimit(1)
            }.fixedSize().contentShape(Rectangle())
        }.buttonStyle(.plain).foregroundStyle(.black).padding(.horizontal, 6).accessibilityLabel(L("language.title") + ": " + (Lang.now?.name ?? "English"))
        .popover(isPresented: $speaking, arrowEdge: .bottom) { LanguagePicker(model: model) { speaking = false } }
    }

    private var gallery: some View {
        VStack(alignment: .leading, spacing: 6) {
            HStack(spacing: 8) {
                Text(L("gallery.title")).font(.system(size: 13, weight: .bold))
                Spacer()
                Button(L("gallery.surprise")) { model.add(.random()) }.buttonStyle(Pill(look: model.look))
                Button(L("gallery.copy")) { model.duplicate() }.buttonStyle(Pill(look: model.look))
                if !model.current.isBuiltin { Button(L("gallery.delete")) { confirmDelete = model.current }.buttonStyle(Pill(look: model.look)) }
            }.padding(.horizontal, 20)
            ScrollViewReader { sc in
                ScrollView(.horizontal, showsIndicators: false) {
                    HStack(spacing: 8) {
                        ForEach(model.custom.reversed() + Style.builtins) { s in
                            Button { model.selected = s.id } label: {
                                VStack(spacing: 2) {
                                    Image(nsImage: Thumbs.image(s)).frame(width: 78, height: 72)
                                    Text(s.title).font(.system(size: 11, weight: s.id == model.selected ? .bold : .regular)).lineLimit(1).frame(width: 78).foregroundStyle(s.id == model.selected ? model.look.ink : .black)
                                }.padding(.vertical, 6).padding(.horizontal, 4)
                                .background(RoundedRectangle(cornerRadius: 12).fill(s.id == model.selected ? model.look.accent : model.look.card)).contentShape(Rectangle())
                            }.buttonStyle(.plain).id(s.id).accessibilityLabel(s.title).accessibilityAddTraits(s.id == model.selected ? .isSelected : [])
                        }
                    }.padding(.horizontal, 20).padding(.bottom, 16)
                }.onAppear { let first = CommandLine.arguments.contains("--film") ? "voltpaw" : model.selected; DispatchQueue.main.async { sc.scrollTo(first, anchor: .center) } }
                .onChange(of: model.selected) { _, n in withAnimation { sc.scrollTo(n, anchor: .center) } }
            }
        }
    }
}

/// The settings, a few at a time. The tabs are drawn from the character itself.
struct Settings: View {
    @ObservedObject var model: Model
    @Binding var tab: Int
    let preview: (Act) -> Void
    var openWindow: (() -> Void)? = nil
    static let tabs: [(key: String, part: Bit)] = [("edit.coat", .coat), ("edit.face", .pupilSize), ("edit.shape", .ears), ("edit.extras", .extras), ("edit.sticker", .edge), ("tab.cursor", .size), ("tab.breaks", .clock)]
    var body: some View {
        let pic = model.current.animal == .picture, open = pic && (1...3).contains(tab) ? 0 : tab, look = model.look
        VStack(alignment: .leading, spacing: 8) {
            HStack(spacing: 6) {
                ForEach(Array(Self.tabs.enumerated()).filter { !pic || !(1...3).contains($0.offset) }, id: \.offset) { i, t in
                    Button { tab = i } label: { BitView(part: t.part, f: 0.62, style: model.current, side: 34).frame(maxWidth: .infinity).frame(height: 44).background(RoundedRectangle(cornerRadius: 14).fill(open == i ? look.accent : look.card)).contentShape(Rectangle()) }
                        .buttonStyle(.plain).help(L(t.key)).accessibilityLabel(L(t.key)).accessibilityAddTraits(open == i ? .isSelected : [])
                }
            }
            VStack(alignment: .leading, spacing: 0) {
                Text(L(Self.tabs[open].key)).font(.system(size: 15, weight: .bold)).padding(.horizontal, 14).padding(.top, 12).padding(.bottom, 6).accessibilityAddTraits(.isHeader)
                Divider().opacity(0.35).padding(.horizontal, 14)
                ScrollViewReader { sc in
                    ScrollView {
                        VStack(alignment: .leading, spacing: 0) {
                            Color.clear.frame(height: 1).id("top")
                            settingsPane(open).padding(14).id(open)
                        }
                    }
                    .onAppear { sc.scrollTo("top", anchor: .top) }
                    .onChange(of: open) { _, _ in sc.scrollTo("top", anchor: .top) }
                }
            }.background(RoundedRectangle(cornerRadius: 16).fill(look.card)).clipShape(RoundedRectangle(cornerRadius: 16))
        }
    }
    @ViewBuilder private func settingsPane(_ open: Int) -> some View {
        if open == 5 { CursorSettingsContent(model: model, preview: preview, openWindow: openWindow) }
        else if open == 6 { BreakSettings(model: model) }
        else { StyleEditor(model: model, tab: open) }
    }
}

struct StyleEditor: View {
    @ObservedObject var model: Model
    let tab: Int
    @State private var shown: Style?
    @State private var wait: DispatchWorkItem?       // the pictures on the tiles follow a moment later, so dragging stays smooth
    private func bind<T>(_ k: WritableKeyPath<Style, T>) -> Binding<T> { Binding(get: { model.current[keyPath: k] }, set: { v in model.edit { $0[keyPath: k] = v } }) }
    private func color(_ t: String, _ k: WritableKeyPath<Style, String>) -> some View { Swatches(label: t, look: model.look, hex: bind(k)) }
    private func slider(_ t: String, _ p: Bit, _ k: WritableKeyPath<Style, Float>, _ r: ClosedRange<Double>) -> some View {
        PlaySlider(label: t, part: p, look: model.look, style: model.current, range: r, value: Binding(get: { Double(model.current[keyPath: k]) }, set: { v in model.edit { $0[keyPath: k] = Float(v) } }))
    }
    private func field(_ t: String, _ b: Binding<String>, _ hint: String) -> some View {
        VStack(alignment: .leading, spacing: 5) { Text(t).font(.system(size: 12.5, weight: .semibold)); TextField(hint, text: b).textFieldStyle(.plain).font(.system(size: 13)).padding(.horizontal, 10).frame(height: 32).background(RoundedRectangle(cornerRadius: 10).fill(.white)).overlay(RoundedRectangle(cornerRadius: 10).stroke(.black.opacity(0.16))).accessibilityLabel(t) }
    }
    private func tiles<T: Identifiable & Equatable>(_ t: String, _ all: [T], _ now: T, _ label: (T) -> String, _ picture: (inout Style, T) -> Void, _ put: @escaping (inout Style, T) -> Void) -> some View where T.ID: LosslessStringConvertible {
        let base = shown ?? model.current
        return Tiles(label: t, look: model.look, tint: .black, items: all.map { x in var p = base; picture(&p, x); return .init(id: String(x.id), label: label(x), style: p, on: x == now, pick: { model.edit { put(&$0, x) } }) })
    }
    private static let powers: [Power: String] = [.none: "circle.slash", .lightning: "bolt.fill", .fire: "flame.fill", .ice: "snowflake", .quake: "mountain.2.fill", .shadow: "cloud.fill", .stars: "sparkles"]

    var body: some View {
        let s = model.current, pic = s.animal == .picture
        VStack(alignment: .leading, spacing: 13) {
            switch tab {
            case 0:
                VStack(alignment: .leading, spacing: 5) {
                    field(L("edit.name"), Binding(get: { model.current.title }, set: { v in if v != model.current.title { model.edit { $0.name = v } } }), L("edit.name"))
                    if s.isBuiltin { Text(L("edit.copyNote")).font(.system(size: 11)).foregroundStyle(.black.opacity(0.6)) }
                }
                tiles(L("edit.character"), Animal.allCases, s.animal, \.label, { $0.animal = $1; if $1 == .picture, $0.imageFile == nil, $0.emoji.isEmpty { $0.emoji = "🐸" } }) { let old = $0.animal; if $0.word == old.word { $0.word = $1.word }; $0.animal = $1; if $1 == .fox { $0.fluff = 2.4 } else if old == .fox { $0.fluff = 1 } }
                if pic {
                    HStack(alignment: .bottom) { field(L("edit.emoji"), Binding(get: { s.emoji }, set: { v in model.edit { $0.emoji = v.last.map(String.init) ?? ""; $0.imageFile = nil } }), "🐸").frame(width: 90); Button(L("edit.emojiList")) { NSApp.orderFrontCharacterPalette(nil) }.buttonStyle(Pill(look: model.look)) }
                    Button(L("edit.ownPicture")) { model.choosePicture() }.buttonStyle(Pill(look: model.look, fill: .black.opacity(0.08)))
                } else {
                    tiles(L("edit.pattern"), Pattern.allCases, s.pattern, \.label, { $0.pattern = $1 }) { $0.pattern = $1 }
                    color(L("edit.mainColour"), \.fur)
                    if s.pattern != .solid || s.animal == .bear { color(L("edit.secondColour"), \.fur2) }
                    color(L("edit.insideEars"), \.inner)
                }
            case 1:
                slider(L("edit.eyeSize"), .eyeSize, \.eyeSize, 0.6...1.4); slider(L("edit.pupilSize"), .pupilSize, \.pupilSize, 0.3...0.95)
                color(L("edit.eyes"), \.eye); color(L("edit.pupils"), \.pupil)
                if s.animal == .cat || s.animal == .bunny || s.animal == .bear { Toggle(isOn: bind(\.nose)) { Text(L("edit.nose")).font(.system(size: 12.5, weight: .semibold)) }.toggleStyle(PlayToggle(look: model.look, style: s)) }
            case 2:
                slider(L("edit.body"), .body, \.chub, 0.8...1.35); slider(L("edit.head"), .head, \.head, 0.8...1.25); slider(L("edit.ears"), .ears, \.ears, 0.5...1.5); slider(L("edit.tail"), .tail, \.tail, 0.4...1.3)
                if s.animal != .bunny && s.animal != .bear { slider(L("edit.fluff"), .fluff, \.fluff, 0.8...3) }
            case 3:
                tiles(L("edit.wearing"), Accessory.allCases, s.accessory, \.label, { $0.accessory = $1 }) { $0.accessory = $1 }
                if s.accessory != .none || s.pattern.rawValue >= 6 { color(L("edit.itsColour"), \.accessoryColor) }
                Tiles(label: L("edit.power"), look: model.look, tint: .hex(s.accent), items: Power.allCases.map { p in .init(id: "\(p)", label: p.label, symbol: Self.powers[p], on: p == s.power, pick: { model.edit { $0.power = p } }) })
                if s.power != .none { color(L("edit.powerColour"), \.accent) }
            default:
                slider(L("edit.edgeWidth"), .edge, \.outlineWidth, 0...2); color(L("edit.edgeColour"), \.outline)
                field(L("edit.says"), Binding(get: { model.current.says }, set: { v in if v != model.current.says { model.edit { $0.word = String(v.prefix(10)) } } }), L("word.meow"))
                if s.power == .none { color(L("edit.hearts"), \.accent) }
            }
        }.font(.system(size: 12.5)).foregroundStyle(.black).frame(maxWidth: .infinity, alignment: .leading)
        .onChange(of: model.current, initial: true) { _, n in
            guard shown != nil else { shown = n; return }
            wait?.cancel(); let w = DispatchWorkItem { shown = n }; wait = w; DispatchQueue.main.asyncAfter(deadline: .now() + 0.18, execute: w)
        }
    }
}

/// Every sound the character makes: play it, or switch it off on its own.
struct AudioFeatures: View {
    @ObservedObject var model: Model
    var body: some View {
        VStack(alignment: .leading, spacing: 10) {
            Text(L("audio.title")).font(.system(size: 15, weight: .bold))
            ForEach(Sounds.list.filter { Sounds.name($0.act, model.current.animal) != nil }, id: \.act) { s in
                let text = L(s.text, ["word": model.current.says])
                HStack(spacing: 10) {
                    Button { model.play(s.act, toy: model.toy.pick) } label: { Label(text, systemImage: "play.fill").labelStyle(.iconOnly).font(.system(size: 11)).foregroundStyle(model.look.ink).frame(width: 28, height: 28).background(Circle().fill(model.look.accent)).contentShape(Circle()) }.buttonStyle(.plain)
                    Toggle(isOn: Binding(get: { !model.muted.contains(s.act) }, set: { if $0 { model.muted.remove(s.act) } else { model.muted.insert(s.act) } })) { Text(text).fixedSize(horizontal: false, vertical: true) }
                        .toggleStyle(PlayToggle(look: model.look, style: model.current)).disabled(!model.sounds)
                }
                if s.act == .meow, model.current.animal == .cat { meows }
            }
        }.font(.system(size: 12.5, weight: .medium)).padding(16).frame(width: 350).background(model.look.card).foregroundStyle(.black).preferredColorScheme(.light)
    }
    /// A cat's meow: one of ours, or a recording of your own.
    private var meows: some View {
        let now = model.current.voice ?? Sounds.meows[0]
        return Flow {
            ForEach(Sounds.meows, id: \.self) { m in Button(L("meow.\(m)")) { model.choose(m == Sounds.meows[0] ? nil : m) }.buttonStyle(Pill(look: model.look, on: now == m, fill: .black.opacity(0.08))) }
            Button(L("audio.own")) { if let r = model.current.recording, r != now { model.choose(r) } else { model.chooseMeow() } }.buttonStyle(Pill(look: model.look, on: now.contains("."), fill: .black.opacity(0.08)))
        }
    }
}

struct Motions: View {
    @ObservedObject var model: Model
    let preview: (Act) -> Void
    var body: some View {
        ScrollView {
            VStack(alignment: .leading, spacing: 9) {
                ForEach(Act.groups, id: \.title) { group in
                    Text(L(group.title)).font(.system(size: 15, weight: .bold)).padding(.top, 5).accessibilityAddTraits(.isHeader)
                    ForEach(group.acts) { a in
                        HStack(spacing: 10) {
                            Button { preview(a) } label: {
                                Label(a.label, systemImage: "play.fill").labelStyle(.iconOnly).font(.system(size: 11))
                                    .foregroundStyle(model.look.ink).frame(width: 28, height: 28).background(Circle().fill(model.look.accent)).contentShape(Circle())
                            }.buttonStyle(.plain)
                            Toggle(isOn: Binding(get: { !model.mutedMotions.contains(a) }, set: {
                                if $0 { model.mutedMotions.remove(a) } else { model.mutedMotions.insert(a) }
                            })) { Text(a.label).fixedSize(horizontal: false, vertical: true) }
                                .toggleStyle(PlayToggle(look: model.look, style: model.current))
                        }
                    }
                }
            }.padding(16)
        }.font(.system(size: 12.5, weight: .medium)).frame(width: 340, height: 430).background(model.look.card).foregroundStyle(.black).preferredColorScheme(.light)
    }
}

struct BreakSettings: View {
    @ObservedObject var model: Model
    private func toggle(_ t: String, _ b: Binding<Bool>) -> some View { Toggle(isOn: b) { Text(L(t)) }.toggleStyle(PlayToggle(look: model.look, style: model.current)) }
    private func small(_ t: String) -> some View { Text(L(t)).font(.system(size: 11.5)).foregroundStyle(.black.opacity(0.65)).fixedSize(horizontal: false, vertical: true) }
    var body: some View {
        VStack(alignment: .leading, spacing: 12) {
            toggle("break.on", $model.breaks); small("break.note")
            Divider()
            PlaySlider(label: L("break.every", ["minutes": "\(Int(model.breakEvery))"]), part: .clock, look: model.look, style: model.current, range: 20...120, value: Binding(get: { model.breakEvery }, set: { model.breakEvery = ($0 / 5).rounded() * 5 })).disabled(!model.breaks).opacity(model.breaks ? 1 : 0.45)
            toggle("break.quiet", $model.quietToday).disabled(!model.breaks)
            Divider()
            Button(L("break.try")) { model.onTryBreak?() }.buttonStyle(Pill(look: model.look, fill: .black.opacity(0.08))).disabled(!model.enabled)
            if !model.enabled { small("break.needsCat") }
            Divider()
            small("break.private")
        }.font(.system(size: 12.5, weight: .medium)).foregroundStyle(.black).frame(maxWidth: .infinity, alignment: .leading)
    }
}

/// The Cursor settings as a separate window. The Studio tab uses the content in its own scroll view.
struct CursorSettingsView: View {
    @ObservedObject var model: Model
    @StateObject private var stage = Stage()
    var body: some View {
        ScrollView {
            CursorSettingsContent(model: model, preview: stage.play, previewStage: stage, showsTitle: true).padding(20)
        }
        .background(model.look.page)
        .preferredColorScheme(.light).tint(model.look.accent)
        .frame(minWidth: 460, minHeight: 600)
    }
}

/// Every Cursor setting in one scroll view. `openWindow` adds the button that opens the separate window.
struct CursorSettingsContent: View {
    @ObservedObject var model: Model
    var preview: (Act) -> Void = { _ in }
    var previewStage: Stage? = nil
    var openWindow: (() -> Void)? = nil
    var showsTitle = false
    @State private var listing = false
    @State private var motions = false

    /// The fixed labels this view draws. The self test checks every one of them in every language.
    static let keys: [String] = [
        "cursor.settingsTitle", "cursor.openWindow",
        "cursor.section.pointer", "cursor.section.play", "cursor.section.quiet", "cursor.section.power", "cursor.section.sound", "cursor.section.reacts",
        "cursor.size", "cursor.opacity", "cursor.hideArrow", "cursor.hideArrow.note", "cursor.dot", "cursor.dot.note",
        "cursor.dualCats", "cursor.dualCatsHint", "cursor.dualCatsMissing", "cursor.dualCatFirst", "cursor.dualCatSecond",
        "cursor.typing", "cursor.typing.note", "cursor.naps", "cursor.naps.note", "cursor.quiet", "cursor.quiet.note",
        "cursor.quietSystem", "cursor.quietSystem.note", "cursor.pauseBattery", "cursor.pauseBattery.note",
        "cursor.pauseIdle", "cursor.pauseIdle.note", "cursor.sounds", "cursor.sounds.note", "cursor.volume",
        "cursor.login", "cursor.login.note", "cursor.reactsTitle", "cursor.shortcut",
        "toy.title", "toy.note", "audio.title", "motions.title",
        "reacts.click", "reacts.drag", "reacts.scroll", "reacts.volume", "reacts.gentle", "reacts.hard", "reacts.opening", "reacts.alone"
    ]

    private func slider(_ t: String, _ p: Bit, _ b: Binding<Double>, _ r: ClosedRange<Double>, _ done: (() -> Void)? = nil) -> some View { PlaySlider(label: L(t), part: p, look: model.look, style: model.current, range: r, value: b, done: done) }
    private func toggle(_ t: String, _ note: String, _ b: Binding<Bool>) -> some View {
        VStack(alignment: .leading, spacing: 3) {
            Toggle(isOn: b) { Text(L(t)).font(.system(size: 12.5, weight: .semibold)) }.toggleStyle(PlayToggle(look: model.look, style: model.current))
            Text(L(note)).font(.system(size: 11)).foregroundStyle(.black.opacity(0.62)).fixedSize(horizontal: false, vertical: true)
        }
    }
    private func petPicker(_ label: String, slot: Int) -> some View {
        let selection = Binding(get: {
            let pair = model.dualStyles
            return pair.indices.contains(slot) ? pair[slot].id : ""
        }, set: { model.chooseDualStyle($0, slot: slot) })
        return Picker(L(label), selection: selection) {
            ForEach(model.dualStyleOptions) { style in Text(style.title).tag(style.id) }
        }.pickerStyle(.menu)
    }
    private func section<C: View>(_ title: String, @ViewBuilder _ content: () -> C) -> some View {
        VStack(alignment: .leading, spacing: 10) {
            Text(L(title)).font(.system(size: 12.5, weight: .bold)).foregroundStyle(.black.opacity(0.78)).accessibilityAddTraits(.isHeader)
            content()
        }
        .padding(showsTitle ? 14 : 0)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background(RoundedRectangle(cornerRadius: 16).fill(showsTitle ? model.look.card : Color.clear))
    }
    var body: some View {
        VStack(alignment: .leading, spacing: 18) {
            if showsTitle {
                HStack(spacing: 10) {
                    Image(nsImage: Still.badge(model.current, px: 72, look: model.look).map { NSImage(cgImage: $0, size: NSSize(width: 36, height: 36)) } ?? NSImage()).accessibilityHidden(true)
                    Text(L("cursor.settingsTitle")).font(.system(size: 20, weight: .bold))
                    Spacer(minLength: 0)
                    if let previewStage { StageView(stage: previewStage, model: model).frame(width: 104, height: 96) }
                }
            }
            if let openWindow {
                Button(action: openWindow) {
                    HStack(spacing: 7) {
                        Image(systemName: "macwindow.on.rectangle").font(.system(size: 12, weight: .semibold))
                        Text(L("cursor.openWindow")).font(.system(size: 12.5, weight: .bold))
                    }.frame(maxWidth: .infinity).frame(height: 36).background(RoundedRectangle(cornerRadius: 12).fill(model.look.accent)).foregroundStyle(model.look.ink).contentShape(Rectangle())
                }.buttonStyle(.plain).accessibilityLabel(L("cursor.openWindow"))
            }
            section("cursor.section.pointer") {
                slider("cursor.size", .size, $model.size, 36...150)
                slider("cursor.opacity", .opacity, $model.opacity, 0.3...1)
                toggle("cursor.dualCats", model.dualStyles.count == 2 ? "cursor.dualCatsHint" : "cursor.dualCatsMissing", $model.dualCatsEnabled)
                    .disabled(model.dualStyles.count != 2 && !model.dualCatsEnabled)
                if model.dualCatsEnabled && model.dualStyles.count == 2 {
                    petPicker("cursor.dualCatFirst", slot: 0)
                    petPicker("cursor.dualCatSecond", slot: 1)
                }
                toggle("cursor.hideArrow", "cursor.hideArrow.note", $model.hidePointer)
                toggle("cursor.dot", "cursor.dot.note", $model.showDot).disabled(!model.hidePointer)
                toggle("cursor.typing", "cursor.typing.note", $model.hideTyping)
            }
            section("cursor.section.play") {
                Tiles(label: L("toy.title"), look: model.look, tint: model.look.accent, items: Plaything.allCases.map { k in .init(id: k.rawValue, label: k.label, picture: Plaything.picture(k, 46), on: k == model.toy, pick: { model.toy = k }) }, across: 3)
                Text(L("toy.note")).font(.system(size: 11.5)).foregroundStyle(.black.opacity(0.65)).fixedSize(horizontal: false, vertical: true)
                toggle("cursor.naps", "cursor.naps.note", $model.naps)
            }
            section("cursor.section.quiet") {
                toggle("cursor.quiet", "cursor.quiet.note", $model.quietFullscreen)
                toggle("cursor.quietSystem", "cursor.quietSystem.note", $model.quietSystem)
            }
            section("cursor.section.power") {
                toggle("cursor.pauseBattery", "cursor.pauseBattery.note", $model.pauseBattery)
                toggle("cursor.pauseIdle", "cursor.pauseIdle.note", $model.pauseIdle)
            }
            section("cursor.section.sound") {
                toggle("cursor.sounds", "cursor.sounds.note", Binding(get: { model.sounds }, set: { model.sounds = $0; model.hear() }))
                slider("cursor.volume", .volume, $model.soundVolume, 0.05...1) { model.hear() }.disabled(!model.sounds).opacity(model.sounds ? 1 : 0.45)
                HStack(spacing: 8) {
                    Button(L("audio.title")) { listing.toggle() }.buttonStyle(Pill(look: model.look, fill: .black.opacity(0.08)))
                        .popover(isPresented: $listing, arrowEdge: .leading) { AudioFeatures(model: model) }
                    Button(L("motions.title")) { motions.toggle() }.buttonStyle(Pill(look: model.look, fill: .black.opacity(0.08)))
                        .popover(isPresented: $motions, arrowEdge: .leading) { Motions(model: model, preview: preview) }
                }
            }
            section("cursor.section.reacts") {
                toggle("cursor.login", "cursor.login.note", Binding(get: { model.atLogin }, set: { model.atLogin = $0 }))
                if let e = model.loginError { Text(e).font(.system(size: 11)).foregroundStyle(.red) }
                Text(L("cursor.reactsTitle")).font(.system(size: 12.5, weight: .bold))
                VStack(alignment: .leading, spacing: 4) {
                    Text(["click", "drag", "scroll", "volume", "gentle", "hard", "opening", "alone"].map { L("reacts.\($0)") }.joined(separator: "\n"))
                    ForEach(Act.groups, id: \.title) { group in
                        Text(L(group.title)).bold().accessibilityAddTraits(.isHeader)
                        Text(group.acts.map(\.label).joined(separator: "\n"))
                    }
                }.font(.system(size: 12)).lineSpacing(4).foregroundStyle(.black.opacity(0.65)).fixedSize(horizontal: false, vertical: true)
                Text(L("cursor.shortcut", ["keys": "Control-Option-Command-C"])).font(.system(size: 12)).foregroundStyle(.black.opacity(0.65))
            }
        }.font(.system(size: 12.5, weight: .medium)).foregroundStyle(.black).frame(maxWidth: .infinity, alignment: .leading)
    }
}
