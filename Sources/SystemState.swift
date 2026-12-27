import AVFoundation
import CoreAudio
import Foundation
import IOKit
import IOKit.ps

/// System-wide signs that the cat should stay quiet or pause, without reading any user content.
enum SystemState {
    static let idleLimit: TimeInterval = 120

    static func shouldPause(onBattery: Bool, idle: TimeInterval, battery: Bool, idleOn: Bool) -> Bool {
        (battery && onBattery) || (idleOn && idle >= idleLimit)
    }

    static func onBattery() -> Bool {
        guard let blob = IOPSCopyPowerSourcesInfo()?.takeRetainedValue(),
              let source = IOPSGetProvidingPowerSourceType(blob)?.takeUnretainedValue() else { return false }
        return (source as String) == (kIOPSBatteryPower as String)
    }

    /// Seconds since the last keyboard or mouse input, from IOHIDSystem.
    static func idleSeconds() -> TimeInterval {
        guard let match = IOServiceMatching("IOHIDSystem") else { return 0 }
        var iterator: io_iterator_t = 0
        guard IOServiceGetMatchingServices(kIOMainPortDefault, match, &iterator) == KERN_SUCCESS else { return 0 }
        defer { IOObjectRelease(iterator) }
        let entry = IOIteratorNext(iterator)
        guard entry != 0 else { return 0 }
        defer { IOObjectRelease(entry) }
        guard let value = IORegistryEntryCreateCFProperty(entry, "HIDIdleTime" as CFString, kCFAllocatorDefault, 0)?.takeRetainedValue() as? NSNumber else { return 0 }
        return value.doubleValue / 1_000_000_000
    }

    /// Some app is listening to a microphone or using the camera.
    static func systemQuiet() -> Bool { microphoneInUse() || cameraInUse() }

    static func microphoneInUse() -> Bool {
        var addr = AudioObjectPropertyAddress(mSelector: kAudioHardwarePropertyDevices, mScope: kAudioObjectPropertyScopeGlobal, mElement: kAudioObjectPropertyElementMain)
        var size: UInt32 = 0
        guard AudioObjectGetPropertyDataSize(AudioObjectID(kAudioObjectSystemObject), &addr, 0, nil, &size) == noErr, size > 0 else { return false }
        var devices = [AudioDeviceID](repeating: 0, count: Int(size) / MemoryLayout<AudioDeviceID>.size)
        guard AudioObjectGetPropertyData(AudioObjectID(kAudioObjectSystemObject), &addr, 0, nil, &size, &devices) == noErr else { return false }
        for dev in devices {
            var streams = AudioObjectPropertyAddress(mSelector: kAudioDevicePropertyStreams, mScope: kAudioDevicePropertyScopeInput, mElement: kAudioObjectPropertyElementMain)
            var streamSize: UInt32 = 0
            if AudioObjectGetPropertyDataSize(dev, &streams, 0, nil, &streamSize) != noErr || streamSize == 0 { continue }
            var runningAddr = AudioObjectPropertyAddress(mSelector: kAudioDevicePropertyDeviceIsRunningSomewhere, mScope: kAudioObjectPropertyScopeGlobal, mElement: kAudioObjectPropertyElementMain)
            var running: UInt32 = 0, runningSize = UInt32(MemoryLayout<UInt32>.size)
            if AudioObjectGetPropertyData(dev, &runningAddr, 0, nil, &runningSize, &running) == noErr, running != 0 { return true }
        }
        return false
    }

    static func cameraInUse() -> Bool {
        AVCaptureDevice.devices(for: .video).contains { $0.isInUseByAnotherApplication }
    }
}
