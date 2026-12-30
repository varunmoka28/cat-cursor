using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

/// Short shows on the screen: silly ones first, cool ones from slash on.
enum Stunt { none, fart, burp, sneeze, poop, slash, beam, smash, thunder }

/// A picture on the screen that is painted once and can then be moved and faded for next to nothing: half of a cut screen, a crack in the glass. Screen pixels, y down.
sealed class Sheet
{
    public int x, y, w, h; public double dx, dy, alpha = 1; public Action<Graphics, Surface> paint;      // paint: gets an empty picture, its top left corner is x, y
    internal Layer win; internal (int, int, double) at;
}

/// One show from beginning to end. Everything that is not said otherwise is in points, y up, like the Follower.
/// Step is called once per frame and sets what the frame looks like; it may only depend on t and on what it remembers, because frames can be long or short.
abstract class Scene : IDisposable
{
    public double t, dt, k, S = 1; public P2 feet; public float heading; public V4 area; public Style s; public bool light;       // k: points per rig unit, S: pixels per point, feet: where it stands when nothing moves it, area: the screen: left, bottom, right, top; light: over a network, where every changed pixel has to be sent
    public Action<string> sound = n => { }; public Action<Act, double> flock = (a, spread) => { };      // plays Sounds/stunt-<name>.wav; and makes the little ones do something within so many seconds
    /// Copies this part of the screen (pixels) into a picture of the same size.
    public Action<Surface, int, int> grab = (to, x, y) => { using (var g = Graphics.FromImage(to.bmp)) g.CopyFromScreen(x, y, 0, 0, new Size(to.w, to.h)); };

    /// Light behind and in front of the character. Emptied before every Step.
    public readonly List<Spark> back = new List<Spark>(), front = new List<Spark>();
    /// Pictures below the character, the first one furthest down.
    public readonly List<Sheet> sheets = new List<Sheet>();
    /// How far the character is from where it stands.
    public P2 shift;
    public abstract double Length { get; }
    public abstract void Step();
    /// Joints in rig units, like in Pose.cs. It starts as the character standing still; the springs smooth whatever comes out.
    public virtual void Pose(ref Pose p) { }
    public virtual EyeMode? Eyes => null;
    /// The way it wants to look, like Animator.heading. Null: towards you.
    public virtual float? Face => null;
    /// Things it holds, built from bones.
    public virtual void Build(Rig r) { }
    /// The part of the screen that Paint needs in this frame, or nothing. It lies over the character.
    public virtual RectangleF? Paper => null;
    /// Drawings and words. `g` works in points, y up; turn words the right way round with ScaleTransform(1, -1).
    public virtual void Paint(Graphics g) { }
    public virtual void Dispose() { }

    // ---- for all of them
    protected static double R(double a, double b) => M.random(a, b);
    protected static V4 C(string hex, double alpha = 1) { var c = Style.Vec(hex); c.w = (float)alpha; return c; }
    /// From 0 to 1 between two moments.
    protected float Between(double a, double b) => M.smooth((float)((t - a) / (b - a)));
    /// True in the one frame where this moment comes.
    protected bool Now(double at) => t >= at && t - dt < at;
    protected static void Put(List<Spark> to, Glow g, P2 a, P2 b, double ra, double rb, V4 c, double turn = 0) => to.Add(new Spark { ab = new V4((float)a.x, (float)a.y, (float)b.x, (float)b.y), color = c, shape = new V4((float)ra, (float)rb, (float)g, (float)turn) });
    protected static void Put(List<Spark> to, Glow g, P2 a, double r, V4 c, double turn = 0) => Put(to, g, a, a, r, r, c, turn);
    /// Where a point of the character is on the screen: forward, left and up in rig units.
    protected P2 At(double f, double l, double u) { double c = Math.Cos(heading), q = Math.Sin(heading); return new P2(feet.x + shift.x + (f * c - l * q) * k, feet.y + shift.y + ((f * q + l * c) * 0.42 + u * 0.9075) * k); }

    /// A word from a comic. x and y are its middle, `size` the height of its letters in points.
    protected static void Word(Graphics g, string text, double x, double y, double size, string fill, string edge, double alpha = 1, double turn = 0, double big = 1)
    {
        if (alpha <= 0.01 || big <= 0.02) return; using (var p = new System.Drawing.Drawing2D.GraphicsPath())
        {
            p.AddString(text, Effects.Letters(text), (int)FontStyle.Bold, (float)size, new PointF(0, 0), StringFormat.GenericTypographic); var b = p.GetBounds(); var st = g.Save();
            g.TranslateTransform((float)x, (float)y); g.RotateTransform((float)(turn * 57.29578)); g.ScaleTransform((float)big, -(float)big); g.TranslateTransform(-b.X - b.Width / 2, -b.Y - b.Height / 2);
            foreach (var (hex, w) in new[] { ("FFFFFF", 0.42f), (edge, 0.24f) }) using (var q = new Pen(Style.Rgb(hex, alpha), (float)size * w) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round }) g.DrawPath(q, p);
            using (var q = new SolidBrush(Style.Rgb(fill, alpha))) g.FillPath(q, p); g.Restore(st);
        }
    }
}

/// Which shows there are, and the one that is on. Lives on the cat's thread.
sealed class Theatre : IDisposable
{
    public static readonly Stunt[] Funny = { Stunt.fart, Stunt.burp, Stunt.sneeze, Stunt.poop }, Cool = { Stunt.slash, Stunt.beam, Stunt.smash, Stunt.thunder }, All = Funny.Concat(Cool).ToArray();
    public static Stunt[] Mix(string s) => s == "funny" ? Funny : s == "cool" ? Cool : s == "all" ? All : new Stunt[0];
    public static readonly string[] Mixes = { "none", "funny", "cool", "all" };
    public static Scene New(Stunt s)
    {
        switch (s)
        {
            case Stunt.fart: return new Fart(); case Stunt.burp: return new Burp(); case Stunt.sneeze: return new Sneeze(); case Stunt.poop: return new Poop();
            case Stunt.slash: return new Slash(); case Stunt.beam: return new Beam(); case Stunt.smash: return new Smash(); case Stunt.thunder: return new Thunder(); default: return null;
        }
    }

    /// Light of any size on the screen, in a window that is only as big as what it shows.
    sealed class Pane : IDisposable
    {
        readonly Layer win = new Layer(false); int cw, ch; bool shown;
        public void Show(List<Spark> all, double S, Native.RECT m, double alpha, Action<Layer> order)
        {
            int w = 0, tall = 0, l = 0, t = 0;
            if (all.Count > 0 && alpha > 0.01)
            {
                var box = Powers.Bounds(all); double Px(double v, int lo, int hi) => Math.Max(lo, Math.Min(hi, v * S)); l = (int)Math.Floor(Px(box.l, m.l, m.r)); t = (int)Math.Floor(Px(-box.t, m.t, m.b)); w = (int)Math.Ceiling(Px(box.r, m.l, m.r)) - l; tall = (int)Math.Ceiling(Px(-box.b, m.t, m.b)) - t;
            }
            if (w <= 0 || tall <= 0) { Hide(); return; }
            if (w > cw || tall > ch) { cw = Math.Max(cw, (w + 255) / 256 * 256); ch = Math.Max(ch, (tall + 255) / 256 * 256); } var c = win.Canvas(cw, ch);
            Renderer.Shared.Draw(all, c, w, tall, new V4((float)(l / S), (float)(-(t + tall) / S), (float)(w / S), (float)(tall / S))); win.Present(l, t, alpha, w, tall); if (!shown) { shown = true; win.Show(true); order(win); }
        }
        public void Paint(RectangleF? part, Action<Graphics> draw, double S, Native.RECT m, double alpha, Action<Layer> order)
        {
            if (!(part is RectangleF r) || alpha <= 0.01) { Hide(); return; }
            int l = (int)Math.Max(m.l, Math.Floor(r.Left * S)), t = (int)Math.Max(m.t, Math.Floor(-r.Bottom * S)), w = (int)Math.Min(m.r, Math.Ceiling(r.Right * S)) - l, tall = (int)Math.Min(m.b, Math.Ceiling(-r.Top * S)) - t; if (w <= 0 || tall <= 0) { Hide(); return; }
            if (w > cw || tall > ch) { cw = Math.Max(cw, (w + 255) / 256 * 256); ch = Math.Max(ch, (tall + 255) / 256 * 256); } var c = win.Canvas(cw, ch); Native.GdiFlush(); c.Clear();
            using (var g = Graphics.FromImage(c.bmp)) { g.SetClip(new Rectangle(0, 0, w, tall)); Points(g, S, l, t); draw(g); } win.Present(l, t, alpha, w, tall); if (!shown) { shown = true; win.Show(true); order(win); }
        }
        public void Hide() { if (!shown) return; shown = false; win.Show(false); }
        public void Forget() { Hide(); cw = ch = 0; win.Forget(); }
        public void Dispose() => win.Dispose();
    }
    /// Points, y up, on a picture whose top left corner is at pixel (left, top).
    public static void Points(Graphics g, double S, double left, double top) { g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half; g.ResetTransform(); g.TranslateTransform((float)-left, (float)-top); g.ScaleTransform((float)S, (float)-S); }

    readonly Follower f; Pane back, front, paper; Scene now; Stunt next; P2 goal, held; double waited, wait = M.random(18, 40), since = 99; Native.RECT screen;
    public P2 shift;
    public Theatre(Follower f) { this.f = f; }
    public bool Busy => now != null || next != Stunt.none || Math.Abs(shift.x) + Math.Abs(shift.y) > 0.5;
    public bool Playing => now != null;
    public void Play(Stunt s) { if (s == Stunt.none || now != null) return; next = s; waited = 0; }
    public void End() { next = Stunt.none; if (now == null) return; foreach (var x in now.sheets) x.win?.Dispose(); now.Dispose(); now = null; f.anim.scene = null; f.face = null; back.Forget(); front.Forget(); paper.Forget(); }

    /// Before the follower moves: what it should look at instead of the mouse. It walks away from the edge of the screen first, then it stands still.
    public MouseSample? Direct(double dt, P2 mouse, double S, double k, bool away, string mix)
    {
        if (away) { End(); shift = new P2(); return null; }
        since = now == null ? since + dt : 0; var some = Mix(mix); if (now == null && next == Stunt.none && some.Length > 0 && since > 60 && f.calm > wait && (f.anim.act == Act.idle || f.anim.act == Act.sit)) { Play(some[Math.Min(some.Length - 1, (int)M.random(0, some.Length))]); } if (f.calm == 0) wait = M.random(18, 40);
        if (now == null && next == Stunt.none) return null; f.idle = 0;       // whoever sleeps wakes up for it
        if (now != null) return new MouseSample { p = held, typed = true };
        if (waited == 0)
        {
            var i = new Native.MONITORINFO { size = 40 }; Native.GetMonitorInfo(Native.MonitorFromPoint(new Native.POINT { x = (int)(mouse.x * S), y = (int)(-mouse.y * S) }, 2), ref i); screen = i.all; double In(double v, double lo, double hi, double edge) => hi - lo < 2 * edge ? (lo + hi) / 2 : Math.Max(lo + edge, Math.Min(hi - edge, v));
            goal = new P2(In(mouse.x, screen.l / S, screen.r / S, 330), In(mouse.y, -screen.b / S, -screen.t / S, 190));
        }
        waited += dt; var g = Rig.ProjectGround(M.cos(f.anim.heading) * 33, M.sin(f.anim.heading) * 33); bool there = M.hypot(f.pos.x + g.x * k - goal.x, f.pos.y + g.y * k - goal.y) < 6;
        if (there && waited > 0.35 && !f.hop.Busy && f.anim.act == Act.idle || waited > 3.5) { now = New(next); next = Stunt.none; held = goal; if (now == null) return null; if (back == null) { back = new Pane(); front = new Pane(); paper = new Pane(); } f.anim.scene = now; }
        return new MouseSample { p = goal, typed = true };
    }
    /// After the follower moved and before the character is drawn.
    public void Step(double dt, Style s, double S, double k, bool light, Action<string> sound, Action<Act, double> flock)
    {
        if (now == null) { double e = Math.Exp(-9 * dt); shift = new P2(shift.x * e, shift.y * e); if (Math.Abs(shift.x) + Math.Abs(shift.y) < 0.3) shift = new P2(); return; }
        now.dt = dt; now.t += dt; now.k = k; now.S = S; now.s = s; now.light = light; now.feet = f.pos; now.heading = f.anim.heading; now.sound = sound; now.flock = flock; now.area = new V4((float)(screen.l / S), (float)(-screen.b / S), (float)(screen.r / S), (float)(-screen.t / S));
        now.back.Clear(); now.front.Clear(); now.Step(); shift = now.shift; f.face = now.Face; if (now.t >= now.Length) End();
    }
    /// After the character was drawn.
    public void Show(double S, double alpha, IntPtr cat)
    {
        if (now == null) return; IntPtr under = cat;
        back.Show(now.back, S, screen, alpha, w => w.Below(cat)); front.Show(now.front, S, screen, alpha, w => w.Raise()); paper.Paint(now.Paper, now.Paint, S, screen, alpha, w => w.Raise());
        for (int i = now.sheets.Count - 1; i >= 0; i--)
        {
            var x = now.sheets[i]; var at = ((int)Math.Round(x.x + x.dx), (int)Math.Round(x.y + x.dy), x.alpha * alpha);
            if (x.win == null) { x.win = new Layer(false); var c = x.win.Canvas(x.w, x.h); c.Clear(); using (var g = Graphics.FromImage(c.bmp)) x.paint(g, c); Native.GdiFlush(); x.at = at; x.win.Present(at.Item1, at.Item2, at.Item3); x.win.Show(true); x.win.Below(under); }
            else if (at.Item3 != x.at.Item3) { x.at = at; x.win.Present(at.Item1, at.Item2, at.Item3); } else if (at != x.at) { x.at = at; x.win.Move(at.Item1, at.Item2); }
            under = x.win.Handle;
        }
    }
    public void Dispose() { End(); back?.Dispose(); front?.Dispose(); paper?.Dispose(); }
}
