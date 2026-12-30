import AVFoundation

/// Short sounds for what the cat does. See promo/sound.py and sound-lab/finish.py.
final class Sounds {
    static let shared = Sounds()
    /// Cats have their own sound for these moves, and a choice of meows.
    static let cat: [Act] = [.purr, .fall, .drag, .loading, .stretch, .sleep, .wake], meows = ["kitten", "soft", "playful"]
    static let extraNames: [String] = ["voice-centaur", "voice-dragon", "voice-duck", "voice-food", "voice-goat", "voice-husky", "voice-leopard", "voice-lion", "voice-loong", "voice-mouse", "voice-panda", "voice-penguin", "voice-phoenix", "voice-pig", "voice-redpanda", "voice-tiger", "voice-wolf", "stunt-beam", "stunt-burp", "stunt-charge", "stunt-draw", "stunt-fart", "stunt-plop", "stunt-slash", "stunt-smash", "stunt-sneeze", "stunt-strain", "stunt-thunder"]
    static let names: [String] = {
        var n: [String] = ["tap", "tap2", "roll", "purr", "fall", "voice-cat"] + extraNames
        n += Animal.allCases.filter { $0 != .cat }.map { "voice-\($0.rawValue)" }
        n += cat.map { "cat-\($0.rawValue)" }
        n += meows.map { "cat-meow-\($0)" }
        n += Plaything.real.map { "cat-play-\($0.rawValue)" }
        return n
    }()
    /// The moves with a sound, and their texts in the settings.
    static let list: [(act: Act, text: String)] = [(.leftPaw, "audio.left"), (.rightPaw, "audio.right"), (.drag, "reacts.drag"), (.roll, "reacts.scroll"), (.meow, "audio.voice"), (.purr, "reacts.gentle"), (.fall, "reacts.hard"),
                                                     (.loading, "reacts.opening"), (.play, "audio.play"), (.stretch, "audio.stretch"), (.sleep, "audio.sleep"), (.wake, "audio.wake")]

    /// `voice` is one of the meows, or a recording of your own: a file in the app's folder.
    static func name(_ a: Act, _ animal: Animal, _ voice: String? = nil, toy: Plaything = .yarn) -> String? {
        if animal == .cat, a == .meow { let v = voice ?? meows[0]; return v.contains(".") ? v : "cat-meow-\(v)" }
        if animal == .cat, a == .play { return "cat-play-\(toy.rawValue)" }
        if animal == .cat, cat.contains(a) { return "cat-\(a.rawValue)" }
        switch a {
        case .leftPaw, .bothPaws: return "tap"
        case .rightPaw: return "tap2"
        case .roll, .purr, .fall: return a.rawValue
        case .meow: return "voice-\(animal.rawValue)"
        default: return nil
        }
    }

    private let queue = DispatchQueue(label: "sounds", qos: .userInteractive)   // waking the speakers must never stall the cat
    private var players: [String: [AVAudioPlayer]] = [:]
    private var last: [String: URL] = [:]

    static func takes(_ n: String) -> [URL] {
        if n.contains(".") { return [Store.folder.appendingPathComponent(n)] }
        var files: [URL] = []
        while let u = Bundle.main.url(forResource: files.isEmpty ? n : "\(n)-\(files.count + 1)", withExtension: "wav", subdirectory: "Sounds") { files.append(u) }
        return files
    }

    private func load(_ n: String) -> [AVAudioPlayer] {
        if let l = players[n] { return l }
        let copies = n == "tap" || n == "tap2" ? 4 : 1
        let l = Self.takes(n).flatMap { u in (0..<copies).compactMap { _ in try? AVAudioPlayer(contentsOf: u) } }
        players[n] = l
        return l
    }

    /// Returns whether the move has a sound.
    func play(_ a: Act, _ animal: Animal, _ voice: String?, toy: Plaything = .yarn, volume: Double) -> Bool {
        guard let n = Self.name(a, animal, voice, toy: toy) else { return false }
        queue.async { _ = self.start(n, Float(volume)) }
        return true
    }
    /// For the tests: loads and plays every sound silently, and returns the ones that failed.
    func broken() -> [String] { queue.sync {
        var bad: [String] = []
        for n in Self.names {
            let files = Self.takes(n), l = load(n)
            if files.isEmpty { bad.append(n) }
            for u in files {
                guard let p = l.first(where: { $0.url == u }) else { bad.append(u.lastPathComponent); continue }
                p.volume = 0
                if !p.play() { bad.append(u.lastPathComponent) }
                p.stop(); p.currentTime = 0
            }
        }
        return bad
    } }

    /// Before quitting: a sound cut off by the exit can leave a stream behind in the Mac's sound service.
    @discardableResult func stop() -> Bool { hush(); return !playing }
    /// When you switch a sound off, also the one that is playing.
    func hush() { queue.async { for p in self.players.values.joined() { p.stop(); p.currentTime = 0 } } }
    var active: [URL] { queue.sync { players.values.joined().filter(\.isPlaying).compactMap(\.url) } }
    var playing: Bool { !active.isEmpty }

    private func start(_ n: String, _ volume: Float) -> Bool {
        let l = load(n), tap = n == "tap" || n == "tap2"
        let playing = l.filter(\.isPlaying)
        if !tap, playing.contains(where: { $0.currentTime < 0.45 }) { return true }   // holding a volume key must not stutter
        if !tap || playing.count == 4, let old = playing.first { old.stop(); old.currentTime = 0 }
        let ready = l.filter { !$0.isPlaying }
        guard let p = ready.filter({ $0.url != last[n] }).randomElement() ?? ready.first else { return false }
        p.volume = volume
        guard p.play() else { return false }
        last[n] = p.url
        return true
    }
}
