import Foundation

/// Exercises the generic saved-style resolver with invented IDs only, without
/// constructing a Model, reading any real styles file or touching UserDefaults.
enum DualCatStyleTests {
    static func run() -> Bool {
        var ok = true
        func check(_ name: String, _ pass: Bool) {
            if !pass { ok = false }
            print(pass ? "PASS" : "FAIL", "dual cat style: \(name)")
        }
        let first = Style(id: "test-first", name: "First", fur: "71482B")
        let second = Style(id: "test-second", name: "Second", fur: "C0C0C0")
        let third = Style(id: "test-third", name: "Third")
        let source = [first, second, third]
        check("without preferences uses first two saved styles in order", Model.resolvedDualStyles(in: source) == [first, second])
        check("selected saved style is first and next saved style is second", Model.resolvedDualStyles(in: source, selectedID: second.id) == [second, third])
        check("selected last saved style wraps to first", Model.resolvedDualStyles(in: source, selectedID: third.id) == [third, first])
        check("unknown selected style falls back to saved order", Model.resolvedDualStyles(in: source, selectedID: "not-saved") == [first, second])
        check("valid explicit pair outranks selected style and preserves order", Model.resolvedDualStyles(in: source, preferredIDs: [third.id, first.id], selectedID: second.id) == [third, first])
        check("preferred IDs compare case-insensitively", Model.resolvedDualStyles(in: source, preferredIDs: [third.id.uppercased(), first.id.uppercased()]) == [third, first])
        check("invalid explicit pair falls back without guessing a missing ID", Model.resolvedDualStyles(in: source, preferredIDs: ["not-saved", first.id], selectedID: second.id) == [second, third])
        check("explicit pair cannot name same style twice", Model.resolvedDualStyles(in: source, preferredIDs: [third.id, third.id]) == [first, second])
        check("preferred list must contain exactly two IDs", Model.resolvedDualStyles(in: source, preferredIDs: [third.id]) == [first, second])
        check("resolver preserves colors, IDs and original styles", source == [first, second, third])
        check("one saved style keeps single-cat fallback", Model.resolvedDualStyles(in: [first]).isEmpty)
        check("empty style list keeps single-cat fallback", Model.resolvedDualStyles(in: []).isEmpty)
        let duplicate = Style(id: first.id.uppercased(), name: "Unrelated")
        check("ambiguous duplicate IDs cannot fill either slot", Model.resolvedDualStyles(in: [first, duplicate, second]).isEmpty)
        check("ambiguous IDs excluded when two other saved styles exist", Model.resolvedDualStyles(in: [first, duplicate, second, third]) == [second, third])
        check("invalid preferred duplicate falls back to unique eligible styles", Model.resolvedDualStyles(in: [first, duplicate, second, third], preferredIDs: [first.id, second.id]) == [second, third])
        var renamed = third
        renamed.name = "Renamed style"
        check("saved ID remains stable after rename", Model.resolvedDualStyles(in: [first, second, renamed], preferredIDs: [third.id, first.id]) == [renamed, first])
        check("new preference keeps existing single mode until opt-in", !Model.dualCatsPreference(nil))
        check("explicit opt-out remains off", !Model.dualCatsPreference(false))
        check("explicit opt-in is remembered", Model.dualCatsPreference(true))
        return ok
    }
}
