using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

static class Native
{
    [StructLayout(LayoutKind.Sequential)] public struct BITMAPINFO { public int size, w, h; public short planes, bpp; public int compression, image, xppm, yppm, used, important, color; }
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x, y; }
    [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int w, h; }
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int l, t, r, b; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLEND { public byte op, flags, alpha, format; }
    [StructLayout(LayoutKind.Sequential)] public struct MSG { public IntPtr hwnd; public uint message; public IntPtr w, l; public uint time; public POINT p; public uint extra; }
    [StructLayout(LayoutKind.Sequential)] public struct CURSORINFO { public int size, flags; public IntPtr cursor; public POINT p; }
    [StructLayout(LayoutKind.Sequential)] public struct RAWDEVICE { public ushort page, usage; public int flags; public IntPtr target; }
    [StructLayout(LayoutKind.Sequential)] public struct LASTINPUT { public int size; public uint time; }
    [StructLayout(LayoutKind.Sequential)] public struct GUITHREAD { public int size, flags; public IntPtr active, focus, capture, menuOwner, moveSize, caret; public RECT rc; }
    [StructLayout(LayoutKind.Sequential)] public struct ICONINFO { public bool icon; public int x, y; public IntPtr mask, color; }
    [StructLayout(LayoutKind.Sequential)] public struct MOUSEINPUT { public IntPtr type; public int dx, dy, data, flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] public struct MONITORINFO { public int size; public RECT all, work; public int flags; }
    [StructLayout(LayoutKind.Sequential)] public struct POWERSTATUS { public byte acLine, batteryFlag, batteryPercent, systemStatus; public uint batteryLife, batteryFull; }

    [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFO bi, uint usage, out IntPtr bits, IntPtr section, uint offset);
    [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern bool GdiFlush();
    [DllImport("gdi32.dll")] public static extern IntPtr CreateBitmap(int w, int h, uint planes, uint bpp, byte[] bits);

    [DllImport("user32.dll", SetLastError = true)] public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr screen, ref POINT at, ref SIZE size, IntPtr src, ref POINT from, int key, ref BLEND b, int flags);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int how);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int ht, int flags);
    [DllImport("user32.dll")] public static extern bool PeekMessage(out MSG m, IntPtr h, uint a, uint b, uint remove);
    [DllImport("user32.dll")] public static extern bool TranslateMessage(ref MSG m);
    [DllImport("user32.dll")] public static extern IntPtr DispatchMessage(ref MSG m);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] public static extern bool GetCursorInfo(ref CURSORINFO c);
    [DllImport("user32.dll")] public static extern IntPtr LoadCursor(IntPtr inst, IntPtr name);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool SetSystemCursor(IntPtr cursor, uint id);
    [DllImport("user32.dll")] public static extern IntPtr CreateIconIndirect(ref ICONINFO i);
    [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr CreateIconFromResourceEx(byte[] bits, int size, bool icon, int version, int w, int h, int flags);
    [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr i);
    [DllImport("user32.dll")] public static extern bool DrawIconEx(IntPtr dc, int x, int y, IntPtr icon, int w, int h, int step, IntPtr brush, int flags);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool SystemParametersInfo(uint a, uint b, IntPtr c, uint d);
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int k);
    [DllImport("user32.dll")] public static extern int GetSystemMetrics(int i);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool RegisterRawInputDevices(RAWDEVICE[] d, int n, int size);
    [DllImport("user32.dll")] public static extern int GetRawInputData(IntPtr h, int cmd, byte[] data, ref int size, int header);
    [DllImport("user32.dll")] public static extern bool GetLastInputInfo(ref LASTINPUT l);
    [DllImport("user32.dll")] public static extern bool GetGUIThreadInfo(uint thread, ref GUITHREAD g);
    [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(int pid);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
<<<<<<< HEAD
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern IntPtr MonitorFromWindow(IntPtr h, int flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder b, int n);
=======
    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(POINT p);
    [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, int message, IntPtr w, IntPtr l);
>>>>>>> adi/main
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] public static extern IntPtr OpenInputDesktop(int flags, bool inherit, uint access);
    [DllImport("user32.dll")] public static extern bool CloseDesktop(IntPtr d);
    [DllImport("kernel32.dll")] public static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32.dll")] public static extern IntPtr GetCurrentProcess();
    [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
    [DllImport("advapi32.dll")] public static extern bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);
    [DllImport("advapi32.dll")] public static extern bool GetTokenInformation(IntPtr token, int what, out int value, int size, out int used);
    [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(POINT p, int flags);
    [DllImport("user32.dll")] public static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO i);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool RegisterHotKey(IntPtr h, int id, int mods, int key);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll", SetLastError = true)] public static extern int SendInput(int n, MOUSEINPUT[] i, int size);
    [DllImport("user32.dll")] public static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr m, int type, out uint x, out uint y);
    [DllImport("dwmapi.dll")] public static extern int DwmFlush();
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int attr, out RECT r, int size);
    [DllImport("shell32.dll")] public static extern int SHQueryUserNotificationState(out int state);
    [DllImport("winmm.dll")] public static extern uint timeBeginPeriod(uint ms);
    [DllImport("kernel32.dll")] public static extern bool GetSystemPowerStatus(out POWERSTATUS s);

    public static double Scale(POINT p) => GetDpiForMonitor(MonitorFromPoint(p, 2), 0, out var x, out _) == 0 && x > 0 ? x / 96.0 : 1;
    public static bool Remote => GetSystemMetrics(0x1000) != 0;

    /// Does this window fill the whole screen, the way games, videos and slide shows do? The desktop, Alt+Tab and Start fill it too, but don't count.
    public static bool FullScreen(IntPtr w, IntPtr monitor, bool told)
    {
        var i = new MONITORINFO { size = 40 }; if (w == IntPtr.Zero || !GetMonitorInfo(monitor, ref i) || !GetWindowRect(w, out var r) || !Fills(r, i.all, GetWindowLong(w, -16), told)) return false;
        GetWindowThreadProcessId(GetShellWindow(), out var shell); GetWindowThreadProcessId(w, out var owner); if (owner == shell) return false;
        var name = new StringBuilder(64); GetClassName(w, name, 64); return name.ToString() != "Windows.UI.Core.CoreWindow";
    }
    /// A maximized window can cover the screen as well when the taskbar is hidden, but it keeps its title bar or its edges. `told`: Windows says a full-screen app is running.
    public static bool Fills(RECT w, RECT screen, int style, bool told) => w.l <= screen.l && w.t <= screen.t && w.r >= screen.r && w.b >= screen.b && (told || (style & 0xC00000) != 0xC00000 && (style & 0x40000) == 0);
}

/// How much of the mouse Windows lets us hear right now.
enum Hearing { all, administrator, elsewhere }     // elsewhere: the permission, lock or sign-in screen
static class Reach
{
    static readonly bool weAreAdministrator = Administrator(Native.GetCurrentProcess()); static uint lastPid; static bool lastAnswer;
    public static Hearing Now()
    {
        var d = Native.OpenInputDesktop(0, false, 1); if (d == IntPtr.Zero) return Hearing.elsewhere; Native.CloseDesktop(d);
        if (weAreAdministrator) return Hearing.all;
        Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), out uint pid); if (pid == 0) return Hearing.all;
        if (pid != lastPid)
        {
            var p = Native.OpenProcess(0x1000, false, pid); lastAnswer = p == IntPtr.Zero || Administrator(p); lastPid = pid;
            if (p != IntPtr.Zero) Native.CloseHandle(p);
        }
        return lastAnswer ? Hearing.administrator : Hearing.all;
    }
    /// Being refused an answer also means the program stands above us.
    static bool Administrator(IntPtr process)
    {
        if (!Native.OpenProcessToken(process, 8, out var t)) return true;
        try { return !Native.GetTokenInformation(t, 20, out int on, 4, out _) || on != 0; } finally { Native.CloseHandle(t); }
    }
}

/// Puts our own pointers in the place of those of Windows, or nothing at all.
static class SystemPointer
{
    public static readonly IntPtr Starting = Native.LoadCursor(IntPtr.Zero, (IntPtr)32650), Wait = Native.LoadCursor(IntPtr.Zero, (IntPtr)32514);
    static readonly object gate = new object(); static readonly HashSet<PointerState> given = new HashSet<PointerState>(); static long mine; static string arrow, rest, coming; static int next;

    static void Give(PointerState s, IntPtr c) { if (c != IntPtr.Zero && !Native.SetSystemCursor(c, (uint)s)) Native.DestroyIcon(c); else given.Add(s); }        // Windows takes over the pointer it is given
    /// The arrow is hidden when `a` is null. While something is dragged the arrow looks different, if that was asked for.
    public static void Replace(PointerArt a, bool drag = false)
    {
        lock (gate)
        {
            if (given.Count > 0 && Fingerprint() != mine) Forget();     // somebody else changed them
            if (a == null) { foreach (var s in new[] { PointerState.arrow, PointerState.starting }) Give(s, Nothing()); arrow = "none"; mine = Fingerprint(); return; }
            // One that shall be Windows' own again comes back only together with all the others.
            if (given.Any(x => x != PointerState.arrow && !a.spec.states.Contains(x))) { Native.SystemParametersInfo(0x57, 0, IntPtr.Zero, 0); Forget(); }
            string now = a.key + (drag ? " drag" : ""); if (arrow != now) { bool hidden = arrow == "none"; Give(PointerState.arrow, ((drag ? a[PointerState.drag] : null) ?? a[PointerState.arrow]).Cursor()); if (hidden && a.whole && a[PointerState.starting] is PointerFilm f) Give(PointerState.starting, f.Cursor()); arrow = now; mine = Fingerprint(); }
        }
    }
    /// The other states follow one at a time, so that the cat doesn't stop for them. False when there are no more.
    public static bool More(PointerArt a)
    {
        lock (gate)
        {
            if (!a.whole || rest == a.key || arrow == null || arrow == "none") return false; if (coming != a.key) { coming = a.key; next = 0; }
            while (next < a.spec.states.Count && a.spec.states[next] == PointerState.drag) next++; if (next < a.spec.states.Count) { var s = a.spec.states[next++]; Give(s, a[s].Cursor()); return true; }
            rest = a.key; return false;
        }
    }
    static void Forget() { given.Clear(); arrow = rest = coming = null; }
    /// False when somebody else changed the pointers, as Windows does when its theme changes.
    public static bool Ours { get { lock (gate) return given.Count > 0 && Fingerprint() == mine; } }
    public static void Restore(bool force = false) { lock (gate) { if (given.Count == 0 && !force) return; Native.SystemParametersInfo(0x57, 0, IntPtr.Zero, 0); Forget(); } }   // reload the user's own set

    static IntPtr Nothing()
    {
        const int n = 32; var mask = new byte[n * n / 8]; for (int i = 0; i < mask.Length; i++) mask[i] = 255;
        var info = new Native.ICONINFO { mask = Native.CreateBitmap(n, n, 1, 1, mask), color = Native.CreateBitmap(n, n, 1, 32, new byte[n * n * 4]) }; var c = Native.CreateIconIndirect(ref info); Native.DeleteObject(info.mask); Native.DeleteObject(info.color); return c;
    }
    /// What the arrow looks like right now, as a number.
    public static unsafe long Fingerprint(int id = 32512)
    {
        using (var s = new Surface(64, 64))
        {
            s.Clear(); Native.DrawIconEx(s.dc, 0, 0, Native.LoadCursor(IntPtr.Zero, (IntPtr)id), 64, 64, 0, IntPtr.Zero, 3); Native.GdiFlush();
            long h = 17; var p = (uint*)s.bits; for (int i = 0; i < 64 * 64; i++) h = h * 31 + p[i]; return h;
        }
    }
}

static class SystemVolume
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IEnumerator { [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IntPtr list); [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IDevice d); [PreserveSig] int GetDevice(IntPtr id, out IntPtr d); [PreserveSig] int RegisterEndpointNotificationCallback(INews n); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevice { [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr n); [PreserveSig] int UnregisterControlChangeNotify(IntPtr n); [PreserveSig] int GetChannelCount(out int n);
        [PreserveSig] int SetMasterVolumeLevel(float db, IntPtr ctx); [PreserveSig] int SetMasterVolumeLevelScalar(float v, IntPtr ctx); [PreserveSig] int GetMasterVolumeLevel(out float db); [PreserveSig] int GetMasterVolumeLevelScalar(out float v);
        [PreserveSig] int SetChannelVolumeLevel(int c, float db, IntPtr ctx); [PreserveSig] int SetChannelVolumeLevelScalar(int c, float v, IntPtr ctx); [PreserveSig] int GetChannelVolumeLevel(int c, out float db); [PreserveSig] int GetChannelVolumeLevelScalar(int c, out float v);
        [PreserveSig] int SetMute(bool m, IntPtr ctx); [PreserveSig] int GetMute(out bool m);
    }
    [ComVisible(true), Guid("7991EEC9-7E89-4D85-8390-6C703CEC60C0"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface INews
    {
        [PreserveSig] int State([MarshalAs(UnmanagedType.LPWStr)] string id, int state); [PreserveSig] int Added([MarshalAs(UnmanagedType.LPWStr)] string id); [PreserveSig] int Removed([MarshalAs(UnmanagedType.LPWStr)] string id);
        [PreserveSig] int Default(int flow, int role, [MarshalAs(UnmanagedType.LPWStr)] string id); [PreserveSig] int Property([MarshalAs(UnmanagedType.LPWStr)] string id, Key key);
    }
    [StructLayout(LayoutKind.Sequential)] public struct Key { public Guid set; public int id; }
    /// Windows tells when other speakers are used, on a thread of its own.
    [ComVisible(true), ClassInterface(ClassInterfaceType.None)]
    public sealed class News : INews { public int State(string id, int state) => 0; public int Added(string id) => 0; public int Removed(string id) => 0; public int Default(int flow, int role, string id) { changed = true; return 0; } public int Property(string id, Key key) => 0; }

    // Every time the speakers are asked for, Windows loses a bit of memory. So they are kept, until there are others or they stop answering.
    [ThreadStatic] static IEnumerator all; [ThreadStatic] static IVolume now; [ThreadStatic] static int again; [ThreadStatic] static bool waiting; static readonly News news = new News(); static volatile bool changed;
    public static float? Read()
    {
        try
        {
            if (changed) { changed = false; Drop(); waiting = false; }
            if (now == null)
            {
                if (waiting && Environment.TickCount - again < 0) return null;
                waiting = true; again = Environment.TickCount + 10000;       // no speakers: not again for a while, unless Windows tells of some
                if (all == null) { all = (IEnumerator)new Enumerator(); all.RegisterEndpointNotificationCallback(news); }
                if (all.GetDefaultAudioEndpoint(0, 1, out var d) != 0) return null;
                var iid = typeof(IVolume).GUID; int hr = d.Activate(ref iid, 23, IntPtr.Zero, out var o); Marshal.ReleaseComObject(d);
                if (hr != 0) return null;
                now = (IVolume)o; waiting = false;
            }
            if (now.GetMute(out var mute) < 0 || now.GetMasterVolumeLevelScalar(out var x) < 0) { Drop(); return null; }
            return mute ? 0 : x;
        }
        catch (Exception e) when (e is COMException || e is InvalidComObjectException || e is InvalidCastException) { now = null; all = null; return null; }
    }
    static void Drop() { if (now != null) Marshal.ReleaseComObject(now); now = null; }
}
