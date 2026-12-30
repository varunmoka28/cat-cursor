import AppKit
import AVFoundation
import Combine
import ServiceManagement

final class Model: ObservableObject {
    static let defaultLocateDelay = 0.6
    static let locateDelayRange = 0.1...1.0
    /// Tests set CATCURSOR_DIR and get their own settings, so they never touch the real ones.
    private let d: UserDefaults = {
        let env = ProcessInfo.processInfo.environment
        guard env["CATCURSOR_DIR"] != nil else { return .standard }
        // Independent previews can use a separate test-domain name without
        // touching the legacy test suite or the running Cat Cursor's settings.
        let requested = env["CATCURSOR_DEFAULTS_SUITE"] ?? ""
        let suite = requested.hasPrefix("local.catcursor.test.") ? requested : "local.catcursor.test"
        return UserDefaults(suiteName: suite)!
    }()
    private let file = Store.folder.appendingPathComponent("styles.json")
    @Published var custom: [Style] = [] { didSet { scheduleSave(); if dualCatsEnabled { reconcileDualStyles() } } }
    @Published var selected: String { didSet { d.set(selected, forKey: "selected"); changed() } }
    @Published var enabled: Bool { didSet { d.set(enabled, forKey: "enabled"); onToggle?(enabled) } }
    @Published var dualCatsEnabled: Bool { didSet {
        d.set(dualCatsEnabled, forKey: "dualCatsEnabled")
        if dualCatsEnabled { preferredDualIDs = dualStyles.map(\.id) }
    } }
    @Published private(set) var preferredDualIDs: [String] { didSet { d.set(preferredDualIDs, forKey: "dualStyleIDs") } }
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
        let selectedID = d.string(forKey: "selected") ?? "midnight"
        selected = selectedID; enabled = d.bool(forKey: "enabled")
        size = d.double(forKey: "size"); opacity = d.double(forKey: "opacity"); locateDelay = d.double(forKey: "locateDelay")
        shakeToFind = d.bool(forKey: "shakeToFind")
        hidePointer = d.bool(forKey: "hidePointer"); showDot = d.bool(forKey: "showDot"); hideTyping = d.bool(forKey: "hideTyping"); naps = d.bool(forKey: "naps"); quietFullscreen = d.bool(forKey: "quietFullscreen")
        mutedMotions = Set((d.stringArray(forKey: "mutedMotions") ?? []).compactMap(Act.init(rawValue:)))
        sounds = d.bool(forKey: "sounds"); soundVolume = d.double(forKey: "soundVolume"); muted = Set((d.stringArray(forKey: "mutedSounds") ?? []).compactMap(Act.init(rawValue:)))
        breaks = d.bool(forKey: "breaks"); breakEvery = min(120, max(20, d.double(forKey: "breakEvery"))); quietDay = d.string(forKey: "quietDay") ?? ""
        quietSystem = d.bool(forKey: "quietSystem"); pauseBattery = d.bool(forKey: "pauseBattery"); pauseIdle = d.bool(forKey: "pauseIdle")
        look = Look(rawValue: d.string(forKey: "look") ?? "") ?? .yarn; toy = Plaything(rawValue: d.string(forKey: "toy") ?? "") ?? .yarn
        language = d.string(forKey: "language") ?? ""
        var loadedStyles: [Style]? = nil
        if let x = try? Data(contentsOf: file) {
            if let l = try? JSONDecoder().decode([Style].self, from: x) { loadedStyles = l }
            else { try? FileManager.default.copyItem(at: file, to: Store.folder.appendingPathComponent("styles-unreadable-\(Int(Date().timeIntervalSince1970)).json")) }
        }
        let savedPair = d.stringArray(forKey: "dualStyleIDs") ?? []
        let savedMode = Self.dualCatsPreference(d.object(forKey: "dualCatsEnabled") as? Bool)
        let resolved = Self.resolvedDualStyles(in: loadedStyles ?? [], preferredIDs: savedPair, selectedID: selectedID).map(\.id)
        // Before opt-in, an unchosen pair remains unlatched. Enabling the mode
        // latches the current default; a saved preference wins over later editor changes.
        preferredDualIDs = savedMode || !savedPair.isEmpty ? resolved : []
        dualCatsEnabled = savedMode
        Lang.use(language); Look.now = look
        if let l = loadedStyles { custom = l }
        if dualCatsEnabled && preferredDualIDs != savedPair { d.set(preferredDualIDs, forKey: "dualStyleIDs") }
    }
    var all: [Style] { Style.builtins + custom }
    var current: Style { custom.first { $0.id == selected } ?? Style.builtins.first { $0.id == selected } ?? Style.builtins[0] }

    /// Exclude ambiguous IDs rather than choosing an arbitrary copy of a style.
    static func eligibleDualStyles(in styles: [Style]) -> [Style] {
        let groups = Dictionary(grouping: styles) { $0.id.lowercased() }
        return styles.filter { !$0.id.isEmpty && groups[$0.id.lowercased()]?.count == 1 }
    }

    /// Keep a user's explicitly chosen ordered pair. Otherwise use the selected
    /// saved style and its next distinct neighbour, wrapping at the end of the list.
    static func resolvedDualStyles(in styles: [Style], preferredIDs: [String] = [], selectedID: String? = nil) -> [Style] {
        let eligible = eligibleDualStyles(in: styles)
        guard eligible.count >= 2 else { return [] }
        func index(_ id: String) -> Int? {
            eligible.firstIndex { $0.id.caseInsensitiveCompare(id) == .orderedSame }
        }
        if preferredIDs.count == 2, let first = index(preferredIDs[0]), let second = index(preferredIDs[1]), first != second {
            return [eligible[first], eligible[second]]
        }
        let first = selectedID.flatMap(index) ?? 0
        return [eligible[first], eligible[(first + 1) % eligible.count]]
    }
    static func dualCatsPreference(_ saved: Bool?) -> Bool { saved ?? false }
    var dualStyleOptions: [Style] { Self.eligibleDualStyles(in: custom) }
    var dualStyles: [Style] { Self.resolvedDualStyles(in: custom, preferredIDs: preferredDualIDs, selectedID: selected) }

    /// Latch a resolved pair so editing a different style does not swap the pets.
    private func reconcileDualStyles() {
        let ids = dualStyles.map(\.id)
        if ids != preferredDualIDs { preferredDualIDs = ids }
    }
    func chooseDualStyle(_ id: String, slot: Int) {
        guard slot == 0 || slot == 1,
              let pick = dualStyleOptions.first(where: { $0.id == id }) else { return }
        var ids = dualStyles.map(\.id)
        guard ids.count == 2 else { return }
        // Picking the other pet swaps the two positions, never duplicates it.
        if ids[1 - slot] == pick.id { ids.swapAt(0, 1) }
        else { ids[slot] = pick.id }
        preferredDualIDs = ids
    }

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
    @discardableResult func sound(_ a: Act, toy: Plaything = .yarn) -> Bool { sound(a, style: current, toy: toy) }
    @discardableResult func sound(_ a: Act, style: Style, toy: Plaything = .yarn) -> Bool {
        audible(a) && Sounds.shared.play(a, style.animal, style.voice, toy: toy, volume: soundVolume)
    }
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
