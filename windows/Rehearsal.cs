using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

/// A show (see Playground.cs) on a screen that is only imagined, for the tests and the pictures.
sealed class Rehearsal
{
    public readonly Follower f; public readonly Show show; public double age;
    Rehearsal(Plaything toy, int n, double size)
    {
        // Its settings are the ones that would get in the way: a vehicle, and a distance to the mouse.
        f = new Follower { size = size, ride = Ride.bicycle, distance = 60 }; f.jump(new P2(1850, -980)); double loose = toy.Loose() * Math.Max(1, 0.62 / size); show = new Show(toy, f, new V4(0, -1040, 1920, 0), new P2(1850, -1000), new P2(-900, 420), 20, loose, loose, n); f.stage = show.stage;
    }
    public static int Programs(Plaything toy) => toy == Plaything.yarn ? 3 : 2;

    /// Plays all of it, and says what was wrong: "" if everything was fine.
    public static string Run(Plaything toy, int n, double size, Action<Rehearsal> each = null, double dt = 1 / 60.0)
    {
        var r = new Rehearsal(toy, n, size); var s = r.show; var home = new P2(1500, -300); string why = "", where = ""; double jump = 0, step = 0, grow = 0, left = 9999, right = -9999;
        for (; r.age < 100; r.age += dt)
        {
            var p = s.p; double z = s.z, big = s.size; var c = r.f.pos; s.Step(dt, home); if (s.over) break; r.f.step(dt, new MouseSample { p = s.aim }); each?.Invoke(r);
            if (double.IsNaN(s.p.x + s.p.y + s.z + s.turn + s.size + r.f.pos.x)) { why += " not a number"; break; }
            double d = M.hypot(s.p.x - p.x, s.p.y - p.y + (s.z - z) * size * 0.9); if (toy != Plaything.bubbles && toy != Plaything.laser && d > jump) { jump = d; where = $"{r.age:0.00} s in {s.stage.trick}"; }
            step = Math.Max(step, M.hypot(r.f.pos.x - c.x, r.f.pos.y - c.y)); grow = Math.Max(grow, Math.Abs(s.size - big)); left = Math.Min(left, r.f.pos.x); right = Math.Max(right, r.f.pos.x); if (r.age < 1.5) continue;
            if (s.p.x < -1 || s.p.x > 1921 || s.p.y < -1041 || s.p.y > 1) { why += $" the toy left the screen at {r.age:0.0} s"; break; }
            if (r.f.pos.x < 5 || r.f.pos.x > 1915 || r.f.pos.y < -1040 || r.f.pos.y > -70 * size) { why += $" the character left the screen at {r.age:0.0} s"; break; }
        }
        if (!s.over) why += " never ends"; if (r.age < 8 || r.age > 50) why += $" takes {r.age:0.0} s"; if (jump / dt > 3900) why += $" the toy jumps {jump:0} at {where}"; if (step / dt > 3900) why += $" the character jumps {step:0}"; if (grow / dt > 20 && toy != Plaything.bubbles) why += $" the toy changes its size at once, {grow:0.00}";
        if (M.hypot(s.aim.x - home.x, s.aim.y - home.y) > 60) why += " does not come back"; if (right - left < 450) why += $" stays in one place, {right - left:0}"; if (r.f.anim.riding) why += " took the bicycle";
        r.f.stage = null; r.f.step(dt, new MouseSample { p = home }); if (r.f.anim.toyShow > 0) why += " keeps the toy"; return why;
    }

    /// Two moments of every second, and the ways they went: blue is the character, red the toy. "yarn.1.fox" is the second program with a fox.
    public static bool Film(string folder, string what, List<string> log)
    {
        var w = what.Split('.'); var toy = (Plaything)Enum.Parse(typeof(Plaything), w[0]); int n = w.Length > 1 ? int.Parse(w[1]) : 0; var s = Style.Builtins.First(x => x.id == (w.Length > 2 ? w[2] : "marmalade"));
        const int cw = 210, ch = 190, across = 9; const float zoom = 0.95f, unit = zoom * 0.72f; var shots = new List<Bitmap>(); var cat = new List<PointF>(); var way = new List<PointF>(); double next = 0, age = 0, far = 0;
        string wrong = Run(toy, n, 0.72, r =>
        {
            var x = r.show; var a = r.f.anim; age = r.age; far = x.Far; cat.Add(new PointF((float)r.f.pos.x, (float)-r.f.pos.y)); way.Add(new PointF((float)x.p.x, (float)-x.p.y)); if (r.age < next) return; next = r.age + 0.5;
            var b = new Bitmap(cw, ch, PixelFormat.Format32bppPArgb); shots.Add(b); using (var g = Graphics.FromImage(b)) using (var font = new Font("Segoe UI", 8))
            {
                g.Clear(Style.Rgb(shots.Count % 2 == 0 ? "ECECEA" : "DFE3E6")); float X(double v) => (float)((v - r.f.pos.x) * zoom + cw / 2.0); float Y(double v) => (float)(ch - 42 - (v - r.f.pos.y) * zoom);
                void Cat() { using (var to = new Surface((int)(240 * unit) + 1, (int)(220 * unit) + 1)) { Still.Live(to, a, s, unit); Native.GdiFlush(); g.DrawImage(to.bmp, X(r.f.pos.x) - Rig.OriginX * unit, Y(r.f.pos.y) - to.h + Rig.OriginY * unit, to.w, to.h); } }
                void Toy()
                {
                    if (x.stage.inside || x.size < 0.05) return; float u = unit * (float)x.size, z = (float)(x.z / x.size); int side = (int)(toy.Half() * 2 * unit * toy.Loose()) + 2;
                    using (var to = new Surface(side, side)) { Toys.Alone(to, toy, x.clock, x.heading, z, (float)x.turn, (float)x.flat, x.back, u, s); Native.GdiFlush(); g.DrawImage(to.bmp, X(x.p.x) - side / 2f, Y(x.p.y) - toy.Above(z) * u - side / 2f, side, side); }
                }
                if (x.p.y < r.f.pos.y) { Cat(); Toy(); } else { Toy(); Cat(); }
                g.DrawString($"{r.age:0.0} {a.act} {(a.act == Act.play ? a.toy + " " + a.t.ToString("0.0") : x.stage.carry.ToString())}", font, Brushes.Black, 2, 2);
            }
        });
        int rows = (shots.Count + across - 1) / across; using (var sheet = new Bitmap(cw * across, ch * rows + 300, PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(sheet)) using (var blue = new Pen(Color.SteelBlue, 5)) using (var red = new Pen(Color.Crimson, 5))
        {
            g.Clear(Color.White); for (int i = 0; i < shots.Count; i++) { g.DrawImage(shots[i], i % across * cw, i / across * ch, cw, ch); shots[i].Dispose(); }
            g.TranslateTransform(4, sheet.Height - 296); g.ScaleTransform(0.27f, 0.27f); g.FillRectangle(Brushes.WhiteSmoke, 0, 0, 1920, 1040); g.DrawLines(blue, cat.ToArray()); g.DrawLines(red, way.ToArray()); sheet.Save(Path.Combine(folder, "show-" + what + ".png"), ImageFormat.Png);
        }
        log.Add($"{(wrong == "" ? "PASS" : "FAIL")}  show={what}: {age:0.0} s, the toy went {far:0} points{wrong}"); return wrong == "";
    }
}
