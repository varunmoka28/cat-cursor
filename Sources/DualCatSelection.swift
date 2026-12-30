import Foundation
import CoreGraphics

/// Mouse ownership only; deliberately has no AppKit window/cursor effects or event hooks.
/// The presenter selects which cat sees the physical mouse. Both cats remain visible.
struct DualCatSelection {
    static let slots = [0, 1]
    static let maxClickTravel: CGFloat = 5

    private(set) var activeSlot: Int? = 0
    private(set) var pendingSlot: Int?
    private var optionHeld = false
    private var optionEligible = false
    private var downPoint: CGPoint?
    private var dragged = false

    var isReleased: Bool { activeSlot == nil }
    var parkedSlots: [Int] { Self.slots.filter { $0 != activeSlot } }

    /// Observes modifier state. A standalone Option tap releases on key-up;
    /// pressing Option as part of a chord or holding a mouse button does not.
    /// Input events are never consumed here. Returns true iff ownership changed.
    @discardableResult
    mutating func optionFlags(_ option: Bool, otherModifiers: Bool, anyButtons: Bool) -> Bool {
        if option {
            if !optionHeld {
                optionHeld = true
                optionEligible = !otherModifiers && !anyButtons
            } else if otherModifiers || anyButtons {
                optionEligible = false
            }
            return false
        }
        guard optionHeld else { return false }
        let release = optionEligible && !otherModifiers && !anyButtons && activeSlot != nil
        optionHeld = false
        optionEligible = false
        if release {
            activeSlot = nil
            cancelSelection()
        }
        return release
    }

    /// Report any non-modifier keyDown (including repeats) and mouse button
    /// press observed during an Option hold. This prevents Option-first chords
    /// and clicks from being mistaken for a standalone release tap.
    mutating func keyActivity() { if optionHeld { optionEligible = false } }
    mutating func buttonActivity() { if optionHeld { optionEligible = false } }

    /// Begin a left-click gesture only on an explicit cat hit while released.
    /// The caller handles hit tests, nonactivating panels and event delivery.
    @discardableResult
    mutating func clickDown(slot: Int?, point: CGPoint = .zero) -> Bool {
        buttonActivity()
        cancelSelection()
        guard isReleased, let slot, Self.slots.contains(slot), point.x.isFinite, point.y.isFinite else { return false }
        pendingSlot = slot
        downPoint = point
        return true
    }

    /// Pointer displacement is measured from the original down point, not just
    /// the final location. Returning to the cat after a drag does not select it.
    mutating func clickDragged(to point: CGPoint) {
        guard let downPoint else { return }
        let distance = hypot(point.x - downPoint.x, point.y - downPoint.y)
        if !distance.isFinite || distance > Self.maxClickTravel { dragged = true }
    }

    /// Commit only after a short click ends on the same selectable cat.
    /// Returns true iff ownership changed; an invalid up cancels the gesture.
    @discardableResult
    mutating func clickUp(slot: Int?, point: CGPoint = .zero) -> Bool {
        clickDragged(to: point)
        defer { cancelSelection() }
        guard isReleased, !dragged, let pendingSlot, pendingSlot == slot else { return false }
        activeSlot = pendingSlot
        return true
    }

    mutating func cancelSelection() {
        pendingSlot = nil
        downPoint = nil
        dragged = false
    }

    /// A stop may explicitly reset to nil; on start the app chooses its default
    /// active slot. An already-held Option is never eligible for a release tap.
    mutating func reset(active: Int? = 0, optionCurrentlyHeld: Bool = false) {
        activeSlot = active.flatMap { Self.slots.contains($0) ? $0 : nil }
        cancelSelection()
        optionHeld = optionCurrentlyHeld
        optionEligible = false
    }
}
