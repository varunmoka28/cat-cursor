using System;
using System.Runtime.InteropServices;
using System.Text;

/// Sees whether the foreground app covers a whole monitor. The desktop and our own windows never count.
static class Fullscreen
{
    const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;

    /// A window covering the monitor, with a little slack for invisible resize borders.
    public static bool Covers(Native.RECT w, Native.RECT m, int slack = 2) =>
        w.l <= m.l + slack && w.t <= m.t + slack && w.r >= m.r - slack && w.b >= m.b - slack;

    public static bool Active()
    {
        var fg = Native.GetForegroundWindow();
        if (fg == IntPtr.Zero || !Native.IsWindowVisible(fg) || Native.IsIconic(fg)) return false;
        Native.GetWindowThreadProcessId(fg, out uint pid);
        if (pid == (uint)System.Diagnostics.Process.GetCurrentProcess().Id) return false;
        var cls = new StringBuilder(64);
        if (Native.GetClassName(fg, cls, cls.Capacity) > 0)
        {
            string name = cls.ToString();
            if (name == "Progman" || name == "WorkerW" || name == "Shell_TrayWnd" || name == "Shell_SecondaryTrayWnd") return false;
        }
        Native.RECT r;
        if (Native.DwmGetWindowAttribute(fg, DWMWA_EXTENDED_FRAME_BOUNDS, out r, Marshal.SizeOf(typeof(Native.RECT))) != 0 && !Native.GetWindowRect(fg, out r)) return false;
        var mon = Native.MonitorFromWindow(fg, 2);
        if (mon != IntPtr.Zero)
        {
            var info = new Native.MONITORINFO { size = Marshal.SizeOf(typeof(Native.MONITORINFO)) };
            if (Native.GetMonitorInfo(mon, ref info) && Covers(r, info.all)) return true;
        }
        return Native.SHQueryUserNotificationState(out int q) == 0 && (q == 2 || q == 3);
    }
}
