import Foundation
import simd

/// One preloaded frame from the tiger action atlas.
///
/// `uvRect` is in Metal's bottom-left texture coordinates. `anchor` is the
/// point inside the 384x384 source cell that stays on the live paw anchor.
struct TigerFrameSpec {
    let uvRect: SIMD4<Float>       // x, y, width, height
    let anchor: V2                 // normalized inside the cell
    let index: Int
}

private struct TigerManifestFrame: Codable {
    let col: Int
    let row: Int                   // row 0 is the bottom row of the atlas
    let anchor: [Float]?
}

private struct TigerManifestClip: Codable {
    let fps: Float
    let loop: Bool
    let timeBased: Bool?
    let frames: [TigerManifestFrame]
}

private struct TigerManifest: Codable {
    let schema: Int
    let atlas: String
    let width: Int
    let height: Int
    let cell: [Int]
    let clips: [String: TigerManifestClip]
}

/// Maps the existing Animator phase to an atlas frame. The display loop only
/// asks this already-loaded catalog for a UV rectangle.
final class TigerAnimationCatalog {
    static let shared = TigerAnimationCatalog()

    private struct Clip {
        let frames: [TigerFrameSpec]
        let fps: Float
        let loop: Bool
        let timeBased: Bool
    }

    let atlasName: String
    let loadedManifest: Bool
    private var clips: [Act: Clip] = [:]

    init(manifestURL: URL? = nil) {
        var name = "tiger-actions.png"
        var loaded = false
        if let url = manifestURL ?? Self.findManifest(),
           let data = try? Data(contentsOf: url),
           let manifest = try? JSONDecoder().decode(TigerManifest.self, from: data),
           manifest.schema == 1, manifest.cell.count == 2,
           manifest.width > 0, manifest.height > 0, manifest.cell[0] > 0, manifest.cell[1] > 0 {
            name = manifest.atlas
            let w = Float(manifest.width), h = Float(manifest.height)
            let cw = Float(manifest.cell[0]), ch = Float(manifest.cell[1])
            for (key, clip) in manifest.clips {
                guard let act = Act(rawValue: key), !clip.frames.isEmpty else { continue }
                let frames = clip.frames.enumerated().compactMap { i, f -> TigerFrameSpec? in
                    guard f.col >= 0, f.row >= 0,
                          Float(f.col + 1) * cw <= w,
                          Float(f.row + 1) * ch <= h else { return nil }
                    let a = f.anchor ?? [0.70, 0.013]
                    // The manifest rows are counted from the bottom, matching
                    // the origin requested from MTKTextureLoader.
                    return TigerFrameSpec(
                        uvRect: SIMD4(Float(f.col) * cw / w, Float(f.row) * ch / h, cw / w, ch / h),
                        anchor: V2(a.count > 0 ? a[0] : 0.70, a.count > 1 ? a[1] : 0.013),
                        index: i
                    )
                }
                guard !frames.isEmpty else { continue }
                clips[act] = Clip(frames: frames, fps: max(0.1, clip.fps), loop: clip.loop, timeBased: clip.timeBased ?? false)
            }
            loaded = !clips.isEmpty
        }
        atlasName = name
        loadedManifest = loaded
        if clips.isEmpty { clips = Self.fallbackClips() }
    }

    func frame(for act: Act, phase: Float, time: Float? = nil, fallbackTime: Float? = nil) -> TigerFrameSpec? {
        // The atlas has explicit clips for the high-value reactions. Ordinary
        // tiger states such as idle, sit, loading and wake reuse the walk
        // frames with a time-driven phase, so the completed tiger never
        // freezes on one still image while the pointer is nearby.
        let fallback = clips[act] == nil
        let selected = fallback ? .walk : act
        guard let clip = clips[selected], !clip.frames.isEmpty else { return nil }
        let i: Int
        if clip.timeBased, let time {
            let position = max(0, time) * clip.fps
            if clip.loop {
                i = Int(position.rounded(.down)).quotientAndRemainder(dividingBy: clip.frames.count).remainder
            } else {
                i = min(clip.frames.count - 1, Int(position.rounded(.down)))
            }
        } else if fallback, let fallbackTime = fallbackTime ?? time {
            let position = max(0, fallbackTime) * clip.fps
            i = Int(position.rounded(.down)).quotientAndRemainder(dividingBy: clip.frames.count).remainder
        } else {
            i = min(clip.frames.count - 1, max(0, Int(frac(phase) * Float(clip.frames.count))))
        }
        return clip.frames[i]
    }

    func hasClip(for act: Act) -> Bool { clips[act] != nil }

    func frameCount(for act: Act) -> Int { clips[act]?.frames.count ?? 0 }

    private static func findManifest() -> URL? {
        if let path = ProcessInfo.processInfo.environment["CATCURSOR_TIGER_ACTIONS_MANIFEST"], !path.isEmpty {
            return URL(fileURLWithPath: path)
        }
        if let bundled = Bundle.main.url(forResource: "tiger-actions", withExtension: "json", subdirectory: "Tiger") {
            return bundled
        }
        return nil
    }

    private static func fallbackClips() -> [Act: Clip] {
        // Keep the fallback aligned with the packed atlas layout even when
        // the JSON manifest is unavailable. Rows are indexed from Metal's
        // bottom edge. The PNG contains 42 frames packed row-major from the
        // top edge, so walk, run and drag occupy non-contiguous source rows.
        func clip(_ cells: [(Int, Int)], _ anchors: [Float], fps: Float = 12, loop: Bool = true, timeBased: Bool = false) -> Clip {
            let frames = cells.enumerated().map { i, cell in
                TigerFrameSpec(
                    uvRect: SIMD4(Float(cell.0) / 4, Float(cell.1) / 11, 0.25, 1 / 11),
                    anchor: V2(anchors[i], 0.013), index: i
                )
            }
            return Clip(frames: frames, fps: fps, loop: loop, timeBased: timeBased)
        }
        return [
            .walk: clip([(0, 5), (1, 5), (2, 5), (0, 4), (1, 4), (2, 4), (0, 3), (1, 3)], [0.80, 0.77, 0.79, 0.82, 0.78, 0.80, 0.83, 0.84]),
            .run: clip([(2, 3), (3, 3), (0, 2), (1, 2), (2, 2), (3, 2), (0, 1), (1, 1)], [0.80, 0.83, 0.83, 0.81, 0.80, 0.82, 0.84, 0.84]),
            .drag: clip([(2, 1), (3, 1), (0, 0), (1, 0), (2, 0), (3, 0)], [0.82, 0.82, 0.84, 0.83, 0.86, 0.86]),
            .purr: clip([(0, 7), (1, 7), (2, 7), (3, 7), (0, 6), (1, 6), (2, 6), (3, 6)], [0.80, 0.80, 0.80, 0.82, 0.78, 0.80, 0.82, 0.83], fps: 4, loop: false, timeBased: true),
            .fall: clip([(0, 10), (1, 10), (2, 10), (3, 10), (0, 9), (1, 9), (2, 9), (3, 9), (0, 8), (1, 8), (2, 8), (3, 8)], [0.78, 0.76, 0.72, 0.68, 0.64, 0.58, 0.56, 0.60, 0.65, 0.72, 0.78, 0.80], fps: 5, loop: false, timeBased: true)
        ]
    }
}
