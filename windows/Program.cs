using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

static class Program
{
    public static readonly string Exe = Process.GetCurrentProcess().MainModule.FileName;
    const string Id = @"Local\CatCursor.App";
    static Tray tray;

    [DllImport("kernel32.dll")] static extern bool AttachConsole(int pid);
    [DllImport("kernel32.dll")] static extern bool SetDefaultDllDirectories(int flags);

    [STAThread]
    static int Main(string[] args)
    {
        SetDefaultDllDirectories(0x800 | 0x400);        // only Windows' own DLLs, never one that somebody left next to the app, for example in the Downloads folder
        string After(string flag) { int i = Array.IndexOf(args, flag); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
        if (After("--guard") is string pid) return Guard(int.Parse(pid));
        bool testing = args.Any(a => a.EndsWith("test") || a == "--sheet" || a == "--heroes" || a == "--creatures" || a == "--icon");
        try
        {
            if (After("--sheet") is string sheet) { Still.Sheet(sheet); Toys.Sheet(Path.ChangeExtension(sheet, null) + "-toys.png"); return 0; }
            if (After("--heroes") is string heroes) { Still.Heroes(heroes); return 0; }
            if (After("--creatures") is string creatures) { Still.Creatures(creatures); return 0; }
            if (After("--wardrobetest") is string look) return Lookbook.Write(look, args.Skip(Array.IndexOf(args, "--wardrobetest") + 2).ToArray()) ? 0 : 1;
            if (After("--pointers") is string arrows) { PointerFilm.Sheet(arrows); return 0; }
            if (After("--pointermoves") is string moves) { PointerFilm.Moves(moves); return 0; }
            if (After("--icon") is string icon) { Still.Ico(Style.Builtins[0], icon); return 0; }
            if (After("--logictest") is string log) return SelfTest.Logic(log) ? 0 : 1;
            if (After("--flocktest") is string herd) return SelfTest.Flocking(herd) ? 0 : 1;
            if (After("--screentest") is string shots) return SelfTest.Screen(shots) ? 0 : 1;
            if (After("--playtest") is string games) return SelfTest.PlayScreen(games) ? 0 : 1;
            if (After("--herotest") is string live) return SelfTest.HeroScreen(live) ? 0 : 1;
            if (After("--studiotest") is string win) return SelfTest.StudioTest(win) ? 0 : 1;
            return args.Contains("--studio") ? Window() : Run(args);
        }
        catch (Exception e)
        {
            SystemPointer.Restore();
            if (testing) { File.AppendAllText(Path.Combine(Path.GetTempPath(), "catcursor-error.txt"), e + "\n"); return 3; }
            Oops(e); return 2;
        }
    }

    static int Run(string[] args)
    {
        using (var one = new Mutex(true, Id, out bool first)) using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, Id + ".Show"))
        {
            if (!first) { Native.AllowSetForegroundWindow(-1); show.Set(); return 0; }       // already running: just open its window
            AppDomain.CurrentDomain.UnhandledException += (o, e) => SystemPointer.Restore(true);
            AppDomain.CurrentDomain.ProcessExit += (o, e) => SystemPointer.Restore();
            Process.Start(new ProcessStartInfo(Exe, "--guard " + Process.GetCurrentProcess().Id) { UseShellExecute = false });
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            // This process never loads WPF, which would double its memory. Posting fails once the app is quitting, and then nobody needs it any more.
            var ui = new WindowsFormsSynchronizationContext(); void Post(Action a) { try { ui.Post(_ => a(), null); } catch (InvalidOperationException) { } }
            var model = new Model(); var overlay = new Overlay(model); tray = new Tray(model, overlay, Post);
            model.Toggled += () => { if (model.set.enabled) overlay.Start(); else overlay.Stop(); };
            if (model.set.enabled) overlay.Start();
            if (!args.Contains("--background")) tray.OpenStudio();
            var wait = ThreadPool.RegisterWaitForSingleObject(show, (o, t) => Post(tray.OpenStudio), null, -1, false);
            Application.Run();
            wait.Unregister(null); overlay.Stop(); model.Save(); tray.Dispose(); return 0;
        }
    }

    /// The settings window, in a process of its own that ends with it. Tray.OpenStudio starts it and talks to it, see Link.
    static int Window()
    {
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        var app = new System.Windows.Application { ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown }; var model = new Model(true);
        var link = new Link(model, new StreamReader(Console.OpenStandardInput(), Encoding.UTF8), new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)), a => app.Dispatcher.BeginInvoke(a));
        if (!link.First()) return 0;        // somebody started this by hand
        model.link = link; var studio = new Studio(model); bool closed = false; studio.Closed += (o, e) => { closed = true; app.Shutdown(); };
        // Windows may refuse to give a new process the keyboard. The window still has to be on top, because somebody just asked for it.
        void Front() { if (studio.WindowState == System.Windows.WindowState.Minimized) studio.WindowState = System.Windows.WindowState.Normal; studio.Show(); if (!studio.Activate()) { studio.Topmost = true; studio.Topmost = false; } }
        link.Said += word => { if (closed) return; Front(); link.Send("here"); };        // no answer: the other side opens a new one
        link.Ended += studio.Close; link.Start(); Front(); app.Run(); link.Finish(); return 0;
    }

    /// A second, sleeping copy of the app that gives the arrow back if the first one is killed.
    static int Guard(int pid)
    {
        try { using (var p = Process.GetProcessById(pid)) p.WaitForExit(); } catch (ArgumentException) { }
        Thread.Sleep(150);
        if (!Mutex.TryOpenExisting(Id, out var again)) SystemPointer.Restore(true); else again.Dispose();     // unless it was started anew
        return 0;
    }

    static int told;
    public static void Oops(Exception e)
    {
        try { File.AppendAllText(Path.Combine(Store.Folder, "errors.txt"), DateTime.Now + " " + e + "\n\n"); } catch (IOException) { }
        if (Interlocked.Exchange(ref told, 1) == 0 && Environment.GetEnvironmentVariable("CATCURSOR_DIR") == null)
            MessageBox.Show(Lang.L("error.stopped", "reason", e.Message) + "\n\n" + Lang.L("error.details", "file", Path.Combine(Store.Folder, "errors.txt")), "Cat Cursor", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}

/// The icon in the corner of the taskbar, its menu, and the shortcut.
sealed class Tray : NativeWindow, IDisposable
{
    readonly Model model; readonly Overlay overlay; readonly Action<Action> post; readonly NotifyIcon icon; Link studio; bool asked; string drawn; IntPtr handle;

    public Tray(Model m, Overlay o, Action<Action> post)
    {
        model = m; overlay = o; this.post = post; CreateHandle(new CreateParams());
        Native.RegisterHotKey(Handle, 1, 0x4000 | 1 | 2 | 4, 'C'); Native.RegisterHotKey(Handle, 2, 0x4000 | 1 | 2 | 4, 'X');       // Ctrl + Alt + Shift + C, and X for a show
        icon = new NotifyIcon { Text = "Cat Cursor", ContextMenuStrip = new ContextMenuStrip { ImageScalingSize = new Size(28, 28) } };
        MenuLook.Dress(icon.ContextMenuStrip);
        icon.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) OpenStudio(); };
        icon.ContextMenuStrip.Opening += (s, e) => { Fill(icon.ContextMenuStrip.Items); e.Cancel = false; };
        Fill(icon.ContextMenuStrip.Items); Draw(); icon.Visible = true; model.Changed += Draw;
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x312) { if (m.WParam == (IntPtr)2) Perform(Stunt.none); else model.Toggle(!model.set.enabled); }
        if (m.Msg == 0x16 && m.WParam != IntPtr.Zero) { overlay.Stop(); model.Save(); }     // Windows is shutting down, and may end the app right after this
        base.WndProc(ref m);
    }

    /// A show, or any of them.
    void Perform(Stunt s) { var all = Theatre.All; overlay.Perform(s != Stunt.none ? s : all[Math.Min(all.Length - 1, (int)M.random(0, all.Length))]); }

    /// The icon follows the chosen style.
    void Draw()
    {
        var s = model.Current; if (drawn == s.Key) return; drawn = s.Key;
        using (var b = Still.Head(s, Math.Max(16, SystemInformation.SmallIconSize.Width))) { var h = b.GetHicon(); icon.Icon = Icon.FromHandle(h); if (handle != IntPtr.Zero) Native.DestroyIcon(handle); handle = h; }
    }
    void Fill(ToolStripItemCollection l)
    {
        void Add(string t, Action a, bool on = false, string keys = null, bool ok = true) => l.Add(new ToolStripMenuItem(t, null, (s, e) => a()) { Checked = on, ShortcutKeyDisplayString = keys, Enabled = ok });
        l.Clear();
        Add(Lang.L(model.set.enabled ? "menu.off" : "menu.on"), () => model.Toggle(!model.set.enabled), false, "Ctrl+Alt+Shift+C"); l.Add(new ToolStripSeparator());
        var styles = new ToolStripMenuItem(Lang.L("menu.style")); ((ToolStripDropDownMenu)styles.DropDown).ImageScalingSize = new Size(28, 28);
        foreach (var s in model.All) { string id = s.id; styles.DropDownItems.Add(new ToolStripMenuItem(s.Title.Replace("&", "&&"), Still.Thumb(s, 56), (o, e) => model.Select(id)) { Checked = id == model.Current.id }); }
        MenuLook.Dress(styles.DropDown); l.Add(styles);
        // The pictures are only made when somebody opens the list.
        var toys = new ToolStripMenuItem(Lang.L("menu.toys")) { Enabled = model.set.enabled }; var list = (ToolStripDropDownMenu)toys.DropDown; list.ImageScalingSize = new Size(28, 28); MenuLook.Dress(list); list.Items.Add(new ToolStripMenuItem("…"));
        toys.DropDownOpening += (s, e) =>
        {
            var there = overlay.Out; list.Items.Clear(); void Item(string t, Image i, Action a, bool on = false) => list.Items.Add(new ToolStripMenuItem(t, i, (x, y) => a()) { Checked = on });
            Item(Lang.L("toy.any"), Toys.Tile(Plaything.any), () => { var left = Toys.Thrown.Except(overlay.Out).ToArray(); if (left.Length > 0) overlay.Toss(left[Math.Min(left.Length - 1, (int)M.random(0, left.Length))]); });
            if (there.Length > 0) Item(Lang.L("menu.toysAway"), null, overlay.TidyUp); list.Items.Add(new ToolStripSeparator());
            foreach (var k in Toys.Thrown) Item(Lang.L("toy." + k), Toys.Tile(k), () => overlay.Toss(k), there.Contains(k));
        };
        l.Add(toys); var shows = new ToolStripMenuItem(Lang.L("stunt.title")) { Enabled = model.set.enabled }; MenuLook.Dress(shows.DropDown); shows.DropDownItems.Add(new ToolStripMenuItem(Lang.L("toy.any"), null, (s, e) => Perform(Stunt.none)) { ShortcutKeyDisplayString = "Ctrl+Alt+Shift+X" });
        foreach (var part in new[] { Theatre.Funny, Theatre.Cool }) { shows.DropDownItems.Add(new ToolStripSeparator()); foreach (var x in part) shows.DropDownItems.Add(new ToolStripMenuItem(Lang.L("stunt." + x), null, (s, e) => Perform(x))); } l.Add(shows);
        Add(Lang.L("flock.title"), () => { model.set.flock = !model.set.flock; model.SaveSoon(); }, model.set.flock, null, model.set.enabled);
        Add(Lang.L("menu.sounds"), () => { model.set.sounds = !model.set.sounds; model.SaveSoon(); model.Sound(Act.meow); }, model.set.sounds); l.Add(new ToolStripSeparator());
        Add(Lang.L("menu.customize"), OpenStudio); Add(Lang.L("menu.quit"), Application.ExitThread);
    }
    public void OpenStudio()
    {
        // Windows only lets a window come to the front if the program that was just clicked allows it
        if (studio != null) { Native.AllowSetForegroundWindow(-1); asked = true; studio.Send("show"); return; }
        asked = false; var p = Process.Start(new ProcessStartInfo(Program.Exe, "--studio") { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8 }); Native.AllowSetForegroundWindow(p.Id);
        studio = model.link = new Link(model, p.StandardOutput, new StreamWriter(p.StandardInput.BaseStream, new UTF8Encoding(false)), post); studio.Said += word => { asked = false; if (word.StartsWith("stunt:")) Perform(Flock.Read<Stunt>(word.Substring(6))); };
        studio.Ended += () => { studio = model.link = null; p.Dispose(); if (asked) OpenStudio(); };        // asked: it was just closing when somebody wanted it back
        studio.Send(); studio.Start();
    }
    public void Dispose() { Native.UnregisterHotKey(Handle, 1); Native.UnregisterHotKey(Handle, 2); icon.Visible = false; icon.Dispose(); DestroyHandle(); }
}
