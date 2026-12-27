using System;
using System.IO;
using System.Security;
using Microsoft.Win32;

/// System-wide signs that the cat should stay quiet or pause, without reading any user content.
static class SystemState
{
    public const double IdleSeconds = 120;

    public static bool OnBattery()
    {
        if (!Native.GetSystemPowerStatus(out var s)) return false;
        return s.acLine == 0;       // 0 = running on battery, 1 = plugged in, 255 = unknown
    }

    public static bool ShouldPause(bool onBattery, double idleSeconds, bool pauseBattery, bool pauseIdle) =>
        (pauseBattery && onBattery) || (pauseIdle && idleSeconds >= IdleSeconds);

    public static double IdleForSeconds(uint lastInputTick)
    {
        uint now = unchecked((uint)Environment.TickCount);
        return unchecked(now - lastInputTick) / 1000.0;
    }

    /// Calls, screen sharing, presentation mode and quiet hours.
    public static bool SystemQuietActive()
    {
        if (Native.SHQueryUserNotificationState(out int q) == 0 && (q == 4 || q == 6)) return true;
        return CaptureActive("microphone") || CaptureActive("webcam") || CaptureActive("graphicsCaptureWithoutBorder") || CaptureActive("graphicsCaptureProgrammatic");
    }

    static bool CaptureActive(string capability)
    {
        try
        {
            using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\" + capability))
                return key != null && AnyActive(key);
        }
        catch (Exception e) when (e is SecurityException || e is UnauthorizedAccessException || e is IOException) { return false; }
    }

    static bool AnyActive(RegistryKey key)
    {
        if (IsActive(key)) return true;
        foreach (string name in key.GetSubKeyNames())
        {
            try { using (var sub = key.OpenSubKey(name)) if (sub != null && AnyActive(sub)) return true; }
            catch (Exception e) when (e is SecurityException || e is UnauthorizedAccessException || e is IOException) { }
        }
        return false;
    }

    static bool IsActive(RegistryKey key)
    {
        object start = key.GetValue("LastUsedTimeStart"), stop = key.GetValue("LastUsedTimeStop");
        if (start == null) return false;
        long a = ToLong(start), b = stop == null ? 0 : ToLong(stop);
        return a > 0 && b == 0;
    }

    static long ToLong(object value)
    {
        if (value is byte[] bytes && bytes.Length >= 8) return BitConverter.ToInt64(bytes, 0);
        try { return Convert.ToInt64(value); }
        catch (Exception e) when (e is InvalidCastException || e is FormatException || e is OverflowException) { return 0; }
    }
}
