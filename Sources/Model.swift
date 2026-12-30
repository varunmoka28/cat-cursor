import AppKit
import AVFoundation
import Combine
import ServiceManagement

final class Model: ObservableObject {
    static let defaultLocateDelay = 0.6
    static let locateDelayRange = 0.1...1.0
    /// Tests set CATCURSOR_DIR and get their own settings, so they never touch the real ones.
    private let d = ProcessInfo.processInfo.environment["CATCURSOR_DIR"] == nil ? UserDefaults.standard : UserDefaults(suiteName: "local.catcursor.test")!
    private let file = Store.folder.appendingPathComponent("styles.json")
    @Published var custom: [Style] = [] { didSet { scheduleSave() } }
    @Published var selected: String { didSet { d.set(selected, forKey: "selected"); changed() } }
    @Published var enabled: Bool { didSet { d.set(enabled, forKey: "enabled"); onToggle?(enabled) } }
    @Published var size: Double { didSet { d.set(size, forKey: "size") } }
    @Published var opacity: Double { didSet { d.set(opacity, forKey: "opacity") } }
    @Published var locateDelay: Double { didSet { d.set(locateDelay, forKey: "locateDelay") } }
    @Published var shakeToFind: Bool { didSet { d.set(shakeToFind, forKey: "shakeToFind") } }
    @Published var hidePointer: Bool { didSet { d.set(hidePointer, forKey: "hidePointer") } }
    @Published var showDot: Bool { didSet { d.set(showDot, forKey: "showDot") } }
    @Published var hideTyping: Bool { didSet { d.set(hideTyping, forKey: "hideTyping") } }
    @Published var naps: Bool { didSet { d.set(naps, forKey: "naps") } }
    @Published var quietFullscreen: Bool { didSet { d.set(quietFullscreen, forKey: "quietFullscreen") } }
    @Published var quietSystem: Bool { didSet { d.set(quietSystem, forKey: "quietSystem") } }
    @Published var pauseBattery: Bool { didSet { d.set(pauseBattery, forKey: "pauseBattery") } }
    @Published var pauseIdle: Bool { didSet { d.set(pauseIdle, forKey: "pauseIdle") } }
    @Published var sounds: Bool { didSet { d.set(sounds, forKey: "sounds"); if !sounds { Sounds.shared.hush() } } }
    @Published var soundVolume: Double { didSet { d.set(soundVolume, forKey: "soundVolume") } }
    @Published var muted: Set<Act> { didSet { d.set(muted.map(\.rawValue), forKey: "mutedSounds"); if muted.count > oldValue.count { Sounds.shared.hush() } } }      // sounds switched off one by one
    var morningDay: Int {
        get { d.integer(forKey: "morningDay") }
        set { d.set(newValue, forKey: "morningDay") }
    }
    @Published var mutedMotions: Set<Act> { didSet { d.set(mutedMotions.map(\.rawValue), forKey: "mutedMotions") } }
    @Published var language: String { didSet { d.set(language, forKey: "language"); Lang.use(language); onLanguage?() } }     // "" follows the computer
    @Published var look: Look { didSet { d.set(look.rawValue, forKey: "look"); Look.now = look; onLook?() } }
    @Published var toy: Plaything { didSet { d.set(toy.rawValue, forKey: "toy") } }      // what it plays with when left alone
    @Published var breaks: Bool { didSet { d.set(breaks, forKey: "breaks") } }                // reminds you to get up
    @Published var breakEvery: Double { didSet { d.set(breakEvery, forKey: "breakEvery") } }  // minutes
    @Published private var quietDay: String { didSet { d.set(quietDay, forKey: "quietDay") } }
    /// No reminders until tomorrow.
    var quietToday: Bool { get { quietDay == Model.today } set { quietDay = newValue ? Model.today : "" } }
    private static var today: String { let c = Calendar(identifier: .gregorian).dateComponents([.year, .month, .day], from: Date()); return "\(c.year ?? 0)-\(c.month ?? 0)-\(c.day ?? 0)" }
    @Published var loginError: String?
    var onToggle: ((Bool) -> Void)?, onStyle: (() -> Void)?, onLanguage: (() -> Void)?, onLook: (() -> Void)?, onTryBreak: (() -> Void)?
    private var saving: DispatchWorkItem?

    init() {
        d.register(defaults: ["selected": "midnight", "enabled": true, "size": 72, "opacity": 1, "hidePointer": true, "showDot": true, "hideTyping": true, "naps": true, "quietSystem": true, "pauseBattery": true, "pauseIdle": true, "quietFullscreen": true, "sounds": true, "soundVolume": 0.5, "breakEvery": 50, "locateDelay": Self.defaultLocateDelay, "shakeToFind": false])
        selected = d.string(forKey: "selected") ?? "midnight"; enabled = d.bool(forKey: "enabled")
        size = d.double(forKey: "size"); opacity = d.double(forKey: "opacity"); locateDelay = d.double(forKey: "locateDelay")
        shakeToFind = d.bool(forKey: "shakeToFind")
        hidePointer = d.bool(forKey: "hidePointer"); showDot = d.bool(forKey: "showDot"); hideTyping = d.bool(forKey: "hideTyping"); naps = d.bool(forKey: "naps"); quietFullscreen = d.bool(forKey: "quietFullscreen")
        mutedMotions = Set((d.stringArray(forKey: "mutedMotions") ?? []).compactMap(Act.init(rawValue:)))
        sounds = d.bool(forKey: "sounds"); soundVolume = d.double(forKey: "soundVolume"); muted = Set((d.stringArray(forKey: "mutedSounds") ?? []).compactMap(Act.init(rawValue:)))
        breaks = d.bool(forKey: "breaks"); breakEvery = min(120, max(20, d.double(forKey: "breakEvery"))); quietDay = d.string(forKey: "quietDay") ?? ""
        quietSystem = d.bool(forKey: "quietSystem"); pauseBattery = d.bool(forKey: "pauseBattery"); pauseIdle = d.bool(forKey: "pauseIdle")
        look = Look(rawValue: d.string(forKey: "look") ?? "") ?? .yarn; toy = Plaything(rawValue: d.string(forKey: "toy") ?? "") ?? .yarn
        language = d.string(forKey: "language") ?? ""; Lang.use(language); Look.now = look
        if let x = try? Data(contentsOf: file) {
            if let l = try? JSONDecoder().decode([Style].self, from: x) { custom = l }
            else { try? FileManager.default.copyItem(at: file, to: Store.folder.appendingPathComponent("styles-unreadable-\(Int(Date().timeIntervalSince1970)).json")) }
        }
    }
    var all: [Style] { Style.builtins + custom }
    var current: Style { custom.first { $0.id == selected } ?? Style.builtins.first { $0.id == selected } ?? Style.builtins[0] }

    /// Changing a built-in style makes a copy first, so the originals always stay.
    func edit(_ change: (inout Style) -> Void) {
        var s = current; let old = s; change(&s)
        guard s != old else { return }
        if s.isBuiltin { s.id = UUID().uuidString; if s.name == old.name { s.name = L("edit.copyName", ["name": old.title]) }; custom.append(s); selected = s.id }
        else if let i = custom.firstIndex(where: { $0.id == s.id }) { custom[i] = s; changed() }
    }
    func add(_ s: Style) { custom.append(s); selected = s.id }
    func duplicate() { var s = current; s.id = UUID().uuidString; s.name = Model.copyName(current.title); add(s) }
    /// "My Fox", and not "My My Fox" for a copy of a copy.
    static func copyName(_ n: String) -> String {
        let around = L("edit.copyName").components(separatedBy: "{name}"), a = around.first ?? "", b = around.last ?? ""
        return !(a + b).isEmpty && n.hasPrefix(a) && n.hasSuffix(b) && n.count > a.count + b.count ? n : L("edit.copyName", ["name": n])
    }
    func remove(_ s: Style) { custom.removeAll { $0.id == s.id }; if selected == s.id { selected = "midnight" } }

    func choosePicture() {
        let p = NSOpenPanel(); p.allowedContentTypes = [.png, .jpeg, .gif, .webP, .heic, .tiff]; p.message = L("picture.pick")
        guard p.runModal() == .OK, let u = p.url else { return }
        let name = UUID().uuidString + "." + u.pathExtension
        do { try FileManager.default.copyItem(at: u, to: Store.folder.appendingPathComponent(name)); edit { $0.animal = .picture; $0.imageFile = name } }
        catch { NSAlert(error: error).runModal() }
    }

    // ---- languages
    func addLanguage() {
        let p = NSOpenPanel(); p.allowedContentTypes = [.json]; p.message = L("language.pick")
        guard p.runModal() == .OK, let u = p.url else { return }
        do {
            let l = try Lang.add(u), e = Lang.english?.texts ?? [:], total = e.keys.filter { Language.base($0) == $0 }.count
            language = l.id; tell(L("language.added", ["name": l.name, "done": "\(l.texts.keys.filter { e[$0] != nil && Language.base($0) == $0 }.count)", "total": "\(total)"]))
        } catch { tell(L("language.bad", ["reason": (error as? Language.Problem).map { L($0 == .json ? "language.badJson" : "language.badEmpty") } ?? error.localizedDescription])) }
    }
    func createLanguage() {
        let p = NSSavePanel(); p.allowedContentTypes = [.json]; p.nameFieldStringValue = "my-language.json"
        guard p.runModal() == .OK, let u = p.url else { return }
        do { try Lang.template().write(to: u, atomically: true, encoding: .utf8); NSWorkspace.shared.activateFileViewerSelecting([u]); tell(L("language.created")) } catch { NSAlert(error: error).runModal() }
    }
    func removeLanguage() { if let l = Lang.now, l.file != nil { do { try Lang.remove(l); language = "" } catch { NSAlert(error: error).runModal() } } }
    private func tell(_ s: String) { let a = NSAlert(); a.messageText = s; a.runModal() }

    var atLogin: Bool {
        get { SMAppService.mainApp.status == .enabled }
        set {
            objectWillChange.send(); loginError = nil
            do { if newValue { try SMAppService.mainApp.register() } else { try SMAppService.mainApp.unregister() } } catch { loginError = error.localizedDescription }
        }
    }
    /// Both paws tap with the left paw's sound, so they share its switch.
    func audible(_ a: Act) -> Bool { sounds && !muted.contains(a == .bothPaws ? .leftPaw : a) }
    @discardableResult func sound(_ a: Act, toy: Plaything = .yarn) -> Bool { audible(a) && play(a, toy: toy) }
    @discardableResult func play(_ a: Act, toy: Plaything = .yarn) -> Bool { Sounds.shared.play(a, current.animal, current.voice, toy: toy, volume: soundVolume) }
    /// What lets you hear the volume you set: the voice, or the first sound that is not switched off.
    var sample: Act? { ([.meow] + Sounds.list.map(\.act)).first { audible($0) && Sounds.name($0, current.animal) != nil } }
    func hear() { if let a = sample { play(a, toy: toy.pick) } }

    func chooseMeow() {
        let p = NSOpenPanel(); p.allowedContentTypes = [.wav, .aiff, .mp3, .mpeg4Audio]; p.message = L("audio.pick")
        guard p.runModal() == .OK, let u = p.url else { return }
        do { try useMeow(u) } catch { NSAlert(error: error).runModal() }
    }
    /// Keeps its own copy, so the recording itself can move or go.
    func useMeow(_ u: URL) throws {
        _ = try AVAudioPlayer(contentsOf: u)       // stops here if it is not a sound
        let name = UUID().uuidString + "." + u.pathExtension
        try FileManager.default.copyItem(at: u, to: Store.folder.appendingPathComponent(name)); edit { $0.recording = name }; choose(name)
    }
    func choose(_ meow: String?) { edit { $0.voice = meow }; Sounds.shared.hush(); play(.meow) }
    private func changed() { onStyle?() }
    private func scheduleSave() {
        saving?.cancel(); let w = DispatchWorkItem { [weak self] in self?.save() }; saving = w
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.4, execute: w)
    }
    func save() { if let x = try? JSONEncoder().encode(custom) { try? x.write(to: file, options: .atomic) } }
}
