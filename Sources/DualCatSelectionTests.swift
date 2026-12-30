import Foundation
import CoreGraphics

/// Pure logic cases, no window server, cursor visibility or live event injection.
enum DualCatSelectionTests {
    static func run() -> Bool {
        var ok = true
        func check(_ name: String, _ pass: Bool) {
            if !pass { ok = false }
            print(pass ? "PASS" : "FAIL", "dual cat: \(name)")
        }
        var state = DualCatSelection()
        check("first cat controlled and second cat parked initially", state.activeSlot == 0 && state.parkedSlots == [1])
        check("Option down doesn't take a chord prematurely", !state.optionFlags(true, otherModifiers: false, anyButtons: false) && state.activeSlot == 0)
        check("held repeat does not release", !state.optionFlags(true, otherModifiers: false, anyButtons: false) && state.activeSlot == 0)
        check("pure Option up releases both cats", state.optionFlags(false, otherModifiers: false, anyButtons: false) && state.parkedSlots == [0, 1])
        check("extra key-up is idempotent", !state.optionFlags(false, otherModifiers: false, anyButtons: false) && state.isReleased)
        check("outside mouse-down cannot select", !state.clickDown(slot: nil) && state.pendingSlot == nil)
        check("outside up cannot select", !state.clickUp(slot: 1) && state.isReleased)
        check("second cat down is pending only", state.clickDown(slot: 1, point: CGPoint(x: 10, y: 10)) && state.pendingSlot == 1 && state.isReleased)
        check("same target up selects second cat", state.clickUp(slot: 1, point: CGPoint(x: 12, y: 11)) && state.activeSlot == 1 && state.parkedSlots == [0] && state.pendingSlot == nil)
        check("controlled cat cannot switch without release", !state.clickDown(slot: 0) && !state.clickUp(slot: 0) && state.activeSlot == 1)

        _ = state.optionFlags(true, otherModifiers: false, anyButtons: false)
        state.keyActivity()
        check("Option-first keyboard shortcut cancels release", !state.optionFlags(false, otherModifiers: false, anyButtons: false) && state.activeSlot == 1)
        _ = state.optionFlags(true, otherModifiers: true, anyButtons: false)
        check("preheld modifier cannot release", !state.optionFlags(false, otherModifiers: false, anyButtons: false) && state.activeSlot == 1)
        _ = state.optionFlags(true, otherModifiers: false, anyButtons: false)
        _ = state.optionFlags(true, otherModifiers: true, anyButtons: false)
        _ = state.optionFlags(true, otherModifiers: false, anyButtons: false)
        check("modifier chord remains canceled after modifier is lifted", !state.optionFlags(false, otherModifiers: false, anyButtons: false) && state.activeSlot == 1)
        _ = state.optionFlags(true, otherModifiers: false, anyButtons: false)
        state.buttonActivity()
        check("button press during Option hold cancels release", !state.optionFlags(false, otherModifiers: false, anyButtons: false) && state.activeSlot == 1)
        _ = state.optionFlags(true, otherModifiers: false, anyButtons: true)
        check("button held at Option-down doesn't release", !state.optionFlags(false, otherModifiers: false, anyButtons: false) && state.activeSlot == 1)
        _ = state.optionFlags(true, otherModifiers: false, anyButtons: false)
        check("button held at Option-up doesn't release", !state.optionFlags(false, otherModifiers: false, anyButtons: true) && state.activeSlot == 1)
        _ = state.optionFlags(true, otherModifiers: false, anyButtons: false)
        check("second cat can be released independently", state.optionFlags(false, otherModifiers: false, anyButtons: false) && state.isReleased)

        _ = state.clickDown(slot: 0)
        check("mouseup on different cat cancels", !state.clickUp(slot: 1) && state.isReleased && state.pendingSlot == nil)
        _ = state.clickDown(slot: 0)
        check("mouseup outside cat cancels", !state.clickUp(slot: nil) && state.isReleased)
        _ = state.clickDown(slot: 0, point: CGPoint(x: 10, y: 10))
        state.clickDragged(to: CGPoint(x: 20, y: 10))
        check("dragged out and returned still cancels", !state.clickUp(slot: 0, point: CGPoint(x: 10, y: 10)) && state.isReleased)
        _ = state.clickDown(slot: 0)
        check("large displacement at up cancels even without drag events", !state.clickUp(slot: 0, point: CGPoint(x: 5.01, y: 0)) && state.isReleased)
        check("unknown slot cannot select", !state.clickDown(slot: 77) && !state.clickUp(slot: 77))
        check("non-finite click coordinates rejected", !state.clickDown(slot: 0, point: CGPoint(x: CGFloat.nan, y: 0)))
        _ = state.clickDown(slot: 0)
        state.cancelSelection()
        check("explicit cancel prevents late mouse-up", !state.clickUp(slot: 0) && state.isReleased)
        _ = state.clickDown(slot: 0)
        check("five-point click allowance selects first cat again", state.clickUp(slot: 0, point: CGPoint(x: 3, y: 4)) && state.activeSlot == 0)
        _ = state.optionFlags(true, otherModifiers: false, anyButtons: false)
        state.reset(active: 0, optionCurrentlyHeld: true)
        check("restart with held Option waits for a new tap", !state.optionFlags(false, otherModifiers: false, anyButtons: false) && state.activeSlot == 0)
        _ = state.optionFlags(true, otherModifiers: false, anyButtons: false)
        check("new tap after held-at-start releases", state.optionFlags(false, otherModifiers: false, anyButtons: false) && state.isReleased)
        _ = state.clickDown(slot: 1)
        state.reset(active: nil)
        check("stop cancels selection with no active owner", state.isReleased && state.pendingSlot == nil && !state.clickUp(slot: 1))
        state.reset(active: 9)
        check("invalid reset slot fails open released", state.isReleased)
        state.reset(active: 1)
        check("restart can retain explicitly chosen second cat", state.activeSlot == 1 && state.parkedSlots == [0])
        return ok
    }
}
