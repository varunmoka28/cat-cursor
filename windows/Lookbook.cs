using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

/// Test pictures of hats, clothes and coats: one sheet for each, on every animal and in every move, and whether it stays inside the drawing.
static class Lookbook
{
    static readonly Act[] acts = (Act[])Enum.GetValues(typeof(Act));
    static Style Of(Animal a) => Style.Builtins.First(x => x.costume == null && (x.animal == a && x.hero == Power.none || x.animal == a && Style.Marked(a))).Copy();
    public static readonly Animal[] Bodies = ((Animal[])Enum.GetValues(typeof(Animal))).Where(a => a != Animal.picture).ToArray();

    /// "hat=visor", "wear=neon", "coat=galaxy", or several with a + between them.
    public static Style Wear(Style s, string what)
    {
        s = s.Copy(); s.hat = Hat.none; s.accessory = Accessory.none; if (!Style.Marked(s.animal)) s.pattern = Pattern.solid; s.id += what;
        foreach (var part in what.Split('+'))
        {
            var kv = part.Split('=');
            if (kv[0] == "hat") { s.hat = (Hat)Enum.Parse(typeof(Hat), kv[1]); s.hatColor = Style.HatTint(s.hat); }
            else if (kv[0] == "wear") { s.accessory = (Accessory)Enum.Parse(typeof(Accessory), kv[1]); if (Style.Tints.TryGetValue(s.accessory, out var c)) { if (Style.Drake(s.animal) || s.animal == Animal.phoenix) s.wings = s.accessoryColor; s.accessoryColor = c; } }
            else if (kv[0] == "set") s.PutSet(Costume.Find(kv[1]));
            else if (kv[0] == "coat") { s.pattern = (Pattern)Enum.Parse(typeof(Pattern), kv[1]); if (Style.Coats.TryGetValue(s.pattern, out var c)) { s.fur = c[0]; s.fur2 = c[1]; s.inner = c[2]; s.accent = c[3]; } }
            else throw new ArgumentException(part);
        }
        return s;
    }

    /// How far everything stays from the edge of the drawing, and how many bones it takes, over all moves and sides.
    public static float Room(Style s, out string where, out int most)
    {
        float room = 999; where = ""; most = 0;
        foreach (var act in acts) for (int h = 0; h < 8; h++) for (int i = 0; i < 12; i++)
        {
            var n = new Animator { heading = h * M.PI / 4 }; n.play(act); n.seek(i * 0.23f); var f = Rig.Build(n.pose, s, n.heading + n.spin, n.eyes, -1, n.time, 1, n.wind); most = Math.Max(most, f.prims.Count);
            foreach (var p in f.prims) foreach (var e in new[] { p.a, p.b }) { float m = new[] { e.x - e.w, Rig.CanvasW - e.x - e.w, e.y - e.w, Rig.CanvasH - e.y - e.w }.Min() - 3.4f * s.outlineWidth; if (!(m >= room)) { room = m; where = $"{act} {h * 45} deg {i * 0.23f:0.00} s, {(Part)(int)p.info.x}"; } }
        }
        return room;
    }

    /// The same for a toy: played with the real springs, 16 moments of it, and whether it stays inside the drawing with every animal.
    static bool Play(string folder, Plaything toy, List<string> log)
    {
        using (var sheet = new Bitmap(4 * 480, 440 * 4, PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(sheet)) using (var dark = new SolidBrush(Style.Rgb("23252B"))) using (var to = new Surface(480, 440))
        {
            g.Clear(Style.Rgb("ECECEA")); g.FillRectangle(dark, 0, 880, 1920, 880);
            for (int n = 0; n < 2; n++)
            {
                var s = Style.Builtins.First(x => x.id == (n == 0 ? "marmalade" : "husky")); var a = new Animator { heading = n == 0 ? -2.2f : -0.9f, toys = toy }; a.play(Act.play);
                for (int k = 0; k < 8; k++) { for (int i = 0; i < 51; i++) a.step(1 / 60f); Still.Live(to, a, s, 2); Native.GdiFlush(); g.DrawImage(to.bmp, k % 4 * 480, (n * 2 + k / 4) * 440); }
            }
            sheet.Save(Path.Combine(folder, "toy-" + toy + ".png"), ImageFormat.Png);
        }
        float room = 999; string where = ""; int most = 0;
        foreach (var b in Bodies) for (int h = 0; h < 8; h++)
        {
            var s = Of(b); var a = new Animator { heading = h * M.PI / 4, toys = toy }; a.play(Act.play);
            for (int i = 0; i < 540; i++) { a.step(1 / 60f); if (i % 3 != 0) continue; var f = Rig.Build(a.pose, s, a.heading, a.eyes, -1, a.time, 1, a.wind, a.kit); most = Math.Max(most, f.prims.Count); foreach (var p in f.prims) foreach (var e in new[] { p.a, p.b }) { float m = new[] { e.x - e.w, Rig.CanvasW - e.x - e.w, e.y - e.w, Rig.CanvasH - e.y - e.w }.Min() - 3.4f; if (m < room) { room = m; where = $"{b} {h * 45} deg {a.t:0.0} s, {(Part)(int)p.info.x}"; } } }
        }
        bool good = room >= -0.05f && most <= Rig.Most; log.Add($"{(good ? "PASS" : "FAIL")}  toy={toy}: {room:0.0} units of room ({where}), at most {most} bones"); return good;
    }

    /// The same for a ride: every animal on it, and the cat from all sides.
    static bool Drive(string folder, Ride ride, List<string> log)
    {
        Animator On(float h, float t, float lean = 0) { var a = new Animator { heading = h, ride = ride, rideShow = 1, turnRate = lean }; a.play(Act.run); a.seek(t); a.rolled = t * 300; return a; }
        using (var sheet = new Bitmap(1920, 220 * 7, PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(sheet)) using (var dark = new SolidBrush(Style.Rgb("23252B"))) using (var to = new Surface(240, 220)) using (var large = new Surface(480, 440))
        {
            g.Clear(Style.Rgb("ECECEA")); g.FillRectangle(dark, 0, 220, 1920, 220); g.FillRectangle(dark, 960, 1100, 960, 440); int n = 0;
            foreach (var b in Bodies) { Still.Live(to, On(-2.2f, 0.1f * n), Of(b), 1); Native.GdiFlush(); g.DrawImage(to.bmp, n % 8 * 240, n / 8 * 220); n++; }
            for (int k = 0; k < 8; k++) { Still.Live(to, On(k * M.PI / 4, 0.1f * k), Style.Builtins[1], 1); Native.GdiFlush(); g.DrawImage(to.bmp, k * 240, 660); Still.Live(to, On(-2.2f + k * 0.4f, 0.06f * k, k % 2 == 0 ? 5 : -5), Style.Builtins[0], 1); Native.GdiFlush(); g.DrawImage(to.bmp, k * 240, 880); }
            foreach (var (id, h, k) in new[] { ("calico", -2.3f, 0), ("bunny", -0.8f, 1), ("smoke", -0.5f, 2), ("penguin", -2.4f, 3) }) { Still.Live(large, On(h, 0.2f), Style.Builtins.First(x => x.id == id), 2); Native.GdiFlush(); g.DrawImage(large.bmp, k * 480, 1100); }
            sheet.Save(Path.Combine(folder, "ride-" + ride + ".png"), ImageFormat.Png);
        }
        float room = 999; string where = ""; int most = 0;
        foreach (var b in Bodies) for (int h = 0; h < 8; h++) for (int i = 0; i < 24; i++)
        { var a = On(h * M.PI / 4, i * 0.11f, i % 3 * 5 - 5); var f = Rig.Build(a.pose, Of(b), a.heading, a.eyes, -1, a.time, 1, a.wind, a.kit); most = Math.Max(most, f.prims.Count); foreach (var p in f.prims) foreach (var e in new[] { p.a, p.b }) { float m = new[] { e.x - e.w, Rig.CanvasW - e.x - e.w, e.y - e.w, Rig.CanvasH - e.y - e.w }.Min() - 3.4f; if (m < room) { room = m; where = $"{b} {h * 45} deg {a.t:0.0} s, {(Part)(int)p.info.x}"; } } }
        bool good = room >= -0.05f && most <= Rig.Most; log.Add($"{(good ? "PASS" : "FAIL")}  ride={ride}: {room:0.0} units of room ({where}), at most {most} bones"); return good;
    }

    /// A ride as it looks on the screen: eight moments of a mouse that sets off, turns and stops.
    static void Film(string folder, Ride ride)
    {
        const int W = 620, H = 270; const double k = 0.8, dt = 1 / 120.0; var s = Style.Builtins.First(x => x.id == (ride == Ride.portal ? "neo" : ride == Ride.ghosts ? "voltpaw" : "marmalade"));
        using (var sheet = new Bitmap(W * 3, H * 3, PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(sheet)) using (var dark = new SolidBrush(Style.Rgb("23252B"))) using (var cat = new Surface((int)(240 * k) + 1, (int)(220 * k) + 1)) using (var glow = new Surface(W, H))
        {
            g.Clear(Style.Rgb("F4F4F2")); g.FillRectangle(dark, 0, H, W * 3, H); var f = new Follower { size = k, ride = ride }; f.jump(new P2(110, 70)); f.hop.t = -1; var t = new Travel(); var gates = new List<(P2 p, double age)>(); var old = new List<(Bitmap b, P2 p, double age)>(); double since = 0; int shot = 0;
            var at = ride.Jumps() ? new[] { 1.02, 1.08, 1.13, 1.17, 1.22, 1.30, 1.40, 1.60, 1.95 } : new[] { 1.05, 1.12, 1.2, 1.32, 1.5, 1.7, 1.9, 2.2, 2.7 };
            for (double c = 0; shot < 9; c += dt)
            {
                double m = Math.Max(0, c - 1); var p = m == 0 ? new P2(135, 85) : ride.Jumps() ? new P2(480, 150) : new P2(135 + 370 * M.smooth((float)(m / 0.75)), 85 + 90 * Math.Sin(Math.Min(m, 1) * 3)); f.step(dt, new MouseSample { p = p });
                if (f.left is P2 l) gates.Add((l, 0)); if (f.came is P2 q) gates.Add((q, 0)); for (int i = 0; i < gates.Count; i++) gates[i] = (gates[i].p, gates[i].age + dt); for (int i = 0; i < old.Count; i++) old[i] = (old[i].b, old[i].p, old[i].age + dt);
                t.Step(dt, f.anim.ride, s, f.pos, k, f.hop.Busy ? 0 : f.anim.speed, f.anim.heading, default, PowerLevel.full); since += dt;
                if (ride == Ride.ghosts && f.anim.speed > 130 && since > 0.05) { since = 0; Still.Live(cat, f.anim, s, (float)k); Native.GdiFlush(); old.Add((new Bitmap(cat.bmp), f.pos, 0)); }
                if (c < at[shot]) continue; int ox = shot % 3 * W, oy = shot / 3 * H; shot++; var all = new List<Spark>(); t.Into(all, k); foreach (var x in gates) Gate.Sparks(all, ride, x.p, x.age, Style.Vec(s.accent), k, 1);
                if (all.Count > 0) { Renderer.Shared.Draw(all, glow, W, H, new V4(0, 0, W, H)); Native.GdiFlush(); g.DrawImageUnscaled(glow.bmp, ox, oy); }
                foreach (var x in old) if (x.age < 0.3) using (var i = new ImageAttributes()) { i.SetColorMatrix(new ColorMatrix { Matrix33 = (float)(0.55 * (1 - x.age / 0.3)) }); g.DrawImage(x.b, new Rectangle((int)(ox + x.p.x - 120 * k), (int)(oy + H - x.p.y + 58 * k - x.b.Height), x.b.Width, x.b.Height), 0, 0, x.b.Width, x.b.Height, GraphicsUnit.Pixel, i); }
                Still.Live(cat, f.anim, s, (float)k); Native.GdiFlush(); g.DrawImage(cat.bmp, (float)(ox + f.pos.x - 120 * k), (float)(oy + H - f.pos.y + 58 * k - cat.h), cat.w, cat.h); using (var b = new SolidBrush(Color.Red)) g.FillEllipse(b, (float)(ox + p.x - 3), (float)(oy + H - p.y - 3), 6, 6);
            }
            sheet.Save(Path.Combine(folder, "film-" + ride + ".png"), ImageFormat.Png); foreach (var x in old) x.b.Dispose();
        }
    }

    /// Everything about one character: "who=pig". All moves, all sides, close up, and with hats, clothes and special coats on.
    static bool Who(string folder, string id, List<string> log)
    {
        var s = Style.Builtins.First(x => x.id == id); const int cw = 240, ch = 220; int n = 0;
        using (var sheet = new Bitmap(cw * 8, ch * 9, PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(sheet)) using (var dark = new SolidBrush(Style.Rgb("23252B")))
        {
            g.Clear(Style.Rgb("ECECEA")); g.FillRectangle(dark, 0, ch * 4, sheet.Width, ch); void Put(Bitmap i) { using (i) g.DrawImage(i, new Rectangle(n % 8 * cw, n / 8 * ch, cw, ch)); n++; }
            var at = new Dictionary<Act, float> { { Act.idle, 0.6f }, { Act.walk, 0.2f }, { Act.run, 0.15f }, { Act.sit, 0.8f }, { Act.loading, 0.9f }, { Act.sleep, 1.6f }, { Act.wake, 0.3f }, { Act.fall, 1.4f }, { Act.purr, 0.2f }, { Act.stretch, 0.5f }, { Act.meow, 0.3f }, { Act.roll, 0.3f }, { Act.drag, 0.2f } };
            foreach (var a in acts.Take(16)) Put(Still.Image(s, a, at.TryGetValue(a, out var t) ? t : 0.12f, scale: 1));                          // rows 1 and 2: every move
            foreach (var act in new[] { Act.idle, Act.walk, Act.run }) for (int k = 0; k < 8; k++) Put(Still.Image(s, act, 0.2f + 0.05f * k, k * M.PI / 4, 1));    // rows 3 to 5: from all sides
            foreach (var h in new[] { Hat.santa, Hat.crown, Hat.beanie, Hat.headphones, Hat.shades, Hat.astronaut, Hat.ninja, Hat.frog }) Put(Still.Image(Wear(s, "hat=" + h), Act.idle, 0.6f, -2.2f, 1));
            foreach (var c in new[] { Accessory.collar, Accessory.bow, Accessory.scarf, Accessory.cape, Accessory.sweater, Accessory.skirt, Accessory.armour, Accessory.kimono }) Put(Still.Image(Wear(s, "wear=" + c), Act.idle, 0.6f, -2.2f, 1));
            foreach (var c in new[] { Pattern.galaxy, Pattern.lava, Pattern.robot, Pattern.gold, Pattern.tabby, Pattern.tuxedo, Pattern.spots, Pattern.bee }) Put(Still.Image(Wear(s, "coat=" + c), Act.idle, 0.6f, -2.2f, 1));
            foreach (var r in new[] { Ride.bicycle, Ride.vacuum, Ride.kart, Ride.broom, Ride.rocket, Ride.cloud }) using (var to = new Surface(cw, ch)) { var a = new Animator { heading = -2.2f, ride = r, rideShow = 1 }; a.play(Act.run); a.seek(0.2f); Still.Live(to, a, s, 1); Native.GdiFlush(); Put(new Bitmap(to.bmp)); }
            sheet.Save(Path.Combine(folder, "who-" + id + ".png"), ImageFormat.Png);
        }
        using (var sheet = new Bitmap(4 * 480, 440 * 2, PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(sheet)) using (var dark = new SolidBrush(Style.Rgb("23252B")))
        {
            g.Clear(Style.Rgb("ECECEA")); g.FillRectangle(dark, 1440, 0, 480, 880); n = 0;
            foreach (var (act, t, h) in new[] { (Act.idle, 0.3f, -2.2f), (Act.sit, 0.8f, -1.6f), (Act.run, 0.15f, -0.5f), (Act.idle, 0.3f, -0.9f), (Act.walk, 0.2f, -2.8f), (Act.idle, 0.3f, 0.9f), (Act.meow, 0.3f, -2.0f), (Act.run, 0.3f, -2.6f) })
            { using (var i = Still.Image(s, act, t, h, 2)) g.DrawImage(i, new Rectangle(n % 4 * 480, n / 4 * 440, 480, 440)); n++; }
            sheet.Save(Path.Combine(folder, "who-" + id + "-large.png"), ImageFormat.Png);
        }
        float room = Room(s, out var where, out int most); var big = s.Copy(); big.tail = 1.2f; big.ears = 1.25f; big.head = 1.15f; big.chub = 1.22f; big.fluff = 1.9f; float grown = Room(big, out var there, out int more), cat = Math.Min(0, Room(new Style { tail = 1.2f, ears = 1.25f, head = 1.15f, chub = 1.22f, fluff = 1.9f }, out _, out _));
        int full = 0; string heavy = ""; foreach (Hat h in Enum.GetValues(typeof(Hat))) foreach (var c in Style.Clothes) foreach (var act in new[] { Act.idle, Act.run }) { var a = new Animator(); a.play(act); a.seek(0.2f); var x = s.Copy(); x.hat = h; x.accessory = c; int k = Rig.Build(a.pose, x, a.heading, a.eyes, -1, 0.2f, 1, a.wind).prims.Count; if (k > full) { full = k; heavy = h + " and " + c; } }
        bool good = room >= 0 && grown >= cat && full <= Rig.Most; log.Add($"{(good ? "PASS" : "FAIL")}  who={id}: {room:0.0} units of room ({where}); a big one {grown:0.0} ({there}), it needs {cat:0.0}; {most} bones, dressed at most {full} of {Rig.Most} ({heavy})"); return good;
    }

    /// The little ones as they look on the screen, twelve moments of a trip: "flock=line.same.same.5.marmalade.none" is the form, the kind, the colours, how many, who leads and how it gets around. Anything after that shows their names.
    static void Herd(string folder, string what)
    {
        string[] given = what.Split('.'), own = { "line", "same", "same", "5", "marmalade", "none" }; string Of(int i) => i < given.Length && given[i] != "" ? given[i] : own[i]; const int W = 900, H = 330; const double k = 0.8, dt = 1 / 120.0; var s = Style.Builtins.First(x => x.id == Of(4)); var ride = Rides.Read(Of(5));
        var set = new Settings { flock = true, flockForm = Of(0), flockKind = Of(1), flockColour = Of(2), flockCount = int.Parse(Of(3)), names = given.Length > 6, flockNames = "Bông, Mít, Ổi, Đậu, Ken, Tí, Tèo" }; set.Check(); var f = new Follower { size = k, ride = ride }; f.jump(new P2(190, 120)); double kb = k * set.flockSize;
        using (var sheet = new Bitmap(W * 2, H * 6, PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(sheet)) using (var dark = new SolidBrush(Style.Rgb("23252B"))) using (var rim = new Pen(Color.Gray)) using (var cat = new Surface((int)(240 * k) + 1, (int)(220 * k) + 1)) using (var kid = new Surface((int)(240 * kb) + 1, (int)(220 * kb) + 1)) using (var flock = new Flock(false))
        {
            g.Clear(Style.Rgb("F4F4F2")); int shot = 0; var at = new[] { 1.95, 2.15, 2.35, 2.6, 2.9, 3.3, 4.2, 5.4, 6.9, 7.12, 7.3, 9.5 };
            for (double c = 0; shot < 12; c += dt)
            {
                // It waits, runs a curve to the right, rests, goes a little way back, and then is called to the other end.
                double m = Math.Max(0, c - 1.8); var p = c < 1.8 ? new P2(215, 130) : c < 5.6 ? new P2(215 + 480 * M.smooth((float)(m / 0.9)), 130 + 95 * Math.Sin(Math.Min(m / 0.9, 1) * 5)) : c < 6.8 ? new P2(695 - 260 * M.smooth((float)((c - 5.6) / 1.0)), 130 + 95 * Math.Sin(5)) : new P2(150, 90);
                f.step(dt, new MouseSample { p = p }); flock.Tune(set, s); flock.Step(dt, f, p, 1, new V4(0, 0, W, H)); if (c < at[shot]) continue; int ox = shot % 2 * W, oy = shot / 2 * H; shot++; g.SetClip(new Rectangle(ox, oy, W, H));
                foreach (var b in flock.all.OrderByDescending(x => x.pos.y)) { Still.Live(kid, b.anim, b.style, (float)kb, 0, 0, false, b.name, 11); Native.GdiFlush(); g.DrawImage(kid.bmp, (float)(ox + b.pos.x - 120 * kb), (float)(oy + H - b.pos.y + 58 * kb - kid.h), kid.w, kid.h); }
                Still.Live(cat, f.anim, s, (float)k, 0, 0, false, set.names ? s.Title : null, 13); Native.GdiFlush(); g.DrawImage(cat.bmp, (float)(ox + f.pos.x - 120 * k), (float)(oy + H - f.pos.y + 58 * k - cat.h), cat.w, cat.h); using (var b = new SolidBrush(Color.Red)) g.FillEllipse(b, (float)(ox + p.x - 3), (float)(oy + H - p.y - 3), 6, 6); g.ResetClip(); g.DrawRectangle(rim, ox, oy, W - 1, H - 1);
            }
            sheet.Save(Path.Combine(folder, "flock-" + what + ".png"), ImageFormat.Png);
        }
    }

    /// A show as it looks on the screen, 16 moments of it over a page that is half light and half dark: "stunt=fart.duck.1.light.right" is the show, who, how big (1 = usual), over a network or not (full), and which way it looks.
    static bool Perform(string folder, string what, List<string> log)
    {
        string[] given = what.Split('.'), own = { "fart", "marmalade", "1", "full", "left" }; string Of(int i) => i < given.Length && given[i] != "" ? given[i] : own[i]; const int W = 960, H = 540; var s = Style.Builtins.First(x => x.id == Of(1)); double k = 0.8 * double.Parse(Of(2), System.Globalization.CultureInfo.InvariantCulture); const double dt = 1 / 120.0; bool right = Of(4) == "right";
        var heard = new List<string>(); float room = 999; string where = ""; int most = 0; double slow = 0, total = 0; int frames = 0; var clock = new System.Diagnostics.Stopwatch();
        using (var page = new Surface(W, H)) using (var sheet = new Bitmap(W * 4, H * 4, PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(sheet)) using (var glow = new Surface(W, H)) using (var cat = new Surface((int)(240 * k) + 1, (int)(220 * k) + 1)) using (var x = Theatre.New((Stunt)Enum.Parse(typeof(Stunt), Of(0))))
        {
            using (var p = Graphics.FromImage(page.bmp)) using (var font = new Font("Segoe UI", 15))
            { p.Clear(Style.Rgb("F4F4F2")); using (var d = new SolidBrush(Style.Rgb("23252B"))) p.FillRectangle(d, W / 2, 0, W / 2, H); for (int i = 0; i < 15; i++) { p.DrawString("The quick brown fox jumps over the lazy dog", font, Brushes.Gray, 30, 20 + i * 34); p.DrawString("The quick brown fox jumps over the lazy dog", font, Brushes.Gray, W / 2 + 30, 20 + i * 34); } }
            Native.GdiFlush(); var a = new Animator { heading = right ? -0.8f : -2.35f, scene = x }; for (int i = 0; i < 60; i++) a.step((float)dt); x.area = new V4(0, 0, W, H); x.S = 1; x.k = k; x.s = s; x.light = Of(3) == "light"; x.feet = new P2(right ? 330 : 630, 150); x.sound = n => { heard.Add($"{n} at {x.t:0.00}"); if (!Sounds.Names.Contains("stunt-" + n)) throw new ArgumentException(n); };
            unsafe { x.grab = (to, l, t) => { for (int y = 0; y < to.h; y++) for (int i = 0; i < to.w; i++) ((uint*)to.bits)[y * to.w + i] = l + i >= 0 && l + i < W && t + y >= -H && t + y < 0 ? ((uint*)page.bits)[(t + y + H) * W + l + i] : 0xFF000000; }; }
            int shot = 0; float turn = a.heading; var made = new Dictionary<Sheet, Surface>();
            while (x.t < x.Length)
            {
                x.dt = dt; x.t += dt; x.back.Clear(); x.front.Clear(); x.heading = a.heading; clock.Restart(); x.Step(); double took = clock.Elapsed.TotalMilliseconds; slow = Math.Max(slow, took); total += took; frames++; float go = M.wrapAngle((x.Face ?? turn) - a.heading); a.heading = M.wrapAngle(a.heading + go * (1 - (float)Math.Exp(-18 * dt))); a.step((float)dt);
                var f = Rig.Build(a.pose, s, a.heading, a.eyes, -1, a.time, 1, a.wind, a.kit); most = Math.Max(most, f.prims.Count); foreach (var p in f.prims) foreach (var e in new[] { p.a, p.b }) { float m = new[] { e.x - e.w, Rig.CanvasW - e.x - e.w, e.y - e.w, Rig.CanvasH - e.y - e.w }.Min() - 3.4f * s.outlineWidth; if (!(m >= room)) { room = m; where = $"{x.t:0.00} s, {(Part)(int)p.info.x}"; } }
                foreach (var q in x.sheets) if (!made.ContainsKey(q)) { var c = made[q] = new Surface(q.w, q.h); c.Clear(); using (var p = Graphics.FromImage(c.bmp)) q.paint(p, c); }
                if (shot >= 16 || x.t < (shot + 0.7) * x.Length / 16.2) continue; int ox = shot % 4 * W, oy = shot / 4 * H; shot++; g.ResetTransform(); g.SetClip(new Rectangle(ox, oy, W, H)); Native.GdiFlush(); g.DrawImageUnscaled(page.bmp, ox, oy);
                foreach (var q in x.sheets) using (var i = new ImageAttributes()) { i.SetColorMatrix(new ColorMatrix { Matrix33 = (float)q.alpha }); g.DrawImage(made[q].bmp, new Rectangle((int)(ox + q.x + q.dx), (int)(oy + H + q.y + q.dy), q.w, q.h), 0, 0, q.w, q.h, GraphicsUnit.Pixel, i); }
                void Light(List<Spark> all) { if (all.Count == 0) return; Renderer.Shared.Draw(all, glow, W, H, new V4(0, 0, W, H)); Native.GdiFlush(); g.DrawImageUnscaled(glow.bmp, ox, oy); }
                Light(x.back); Still.Live(cat, a, s, (float)k); Native.GdiFlush(); g.DrawImage(cat.bmp, (float)(ox + x.feet.x + x.shift.x - 120 * k), (float)(oy + H - x.feet.y - x.shift.y + 58 * k - cat.h), cat.w, cat.h); Light(x.front);
                if (x.Paper is RectangleF r) { using (var c = new Surface(W, H)) { c.Clear(); using (var p = Graphics.FromImage(c.bmp)) { Theatre.Points(p, 1, 0, -H); p.SetClip(r); x.Paint(p); } Native.GdiFlush(); g.DrawImageUnscaled(c.bmp, ox, oy); } }
                g.DrawRectangle(Pens.Gray, ox, oy, W - 1, H - 1);
            }
            foreach (var c in made.Values) c.Dispose(); using (var small = new Bitmap(sheet, W * 2, H * 2)) small.Save(Path.Combine(folder, "stunt-" + what + ".png"), ImageFormat.Png); sheet.Save(Path.Combine(folder, "stunt-" + what + "-large.png"), ImageFormat.Png);
        }
        bool good = room >= -0.05f && most <= Rig.Most; log.Add($"{(good ? "PASS" : "FAIL")}  stunt={what}: {room:0.0} units of room ({where}), at most {most} bones, sounds: {string.Join(", ", heard)}; Step takes {total / frames:0.00} ms, longest {slow:0.0}"); return good;
    }

    public static bool Write(string folder, string[] list)
    {
        Directory.CreateDirectory(folder); bool ok = true; var log = new List<string>();
        foreach (var what in list)
        {
            if (what.StartsWith("who=")) { ok &= Who(folder, what.Substring(4), log); continue; }
            if (what.StartsWith("stunt=")) { ok &= Perform(folder, what.Substring(6), log); continue; }
            if (what.StartsWith("flock=")) { Herd(folder, what.Substring(6)); continue; }
            if (what.StartsWith("show=")) { ok &= Rehearsal.Film(folder, what.Substring(5), log); continue; }
            if (what.StartsWith("toy=")) { ok &= Play(folder, (Plaything)Enum.Parse(typeof(Plaything), what.Substring(4)), log); continue; }
            if (what.StartsWith("ride=")) { ok &= Drive(folder, (Ride)Enum.Parse(typeof(Ride), what.Substring(5)), log); continue; }
            if (what.StartsWith("film=")) { Film(folder, (Ride)Enum.Parse(typeof(Ride), what.Substring(5))); continue; }
            if (what == "tiles") { using (var all = new Bitmap(17 * 110, 220, PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(all)) { g.Clear(Style.Rgb("2A2622")); for (int i = 0; i < Rides.Real.Length; i++) using (var p = Rides.Picture(Rides.Real[i], Style.Builtins[i % 2 == 0 ? 1 : 5], 104)) g.DrawImageUnscaled(p, i * 110, 3); for (int i = 0; i < Toys.Real.Length; i++) using (var p = Toys.Picture(Toys.Real[i], 104)) g.DrawImageUnscaled(p, i * 110, 113); all.Save(Path.Combine(folder, "tiles.png"), ImageFormat.Png); } continue; }
            const int cw = 240, ch = 220, cols = 8; int row = 0, col = 0; var at = new Dictionary<Act, float> { { Act.idle, 0.6f }, { Act.walk, 0.2f }, { Act.run, 0.15f }, { Act.sit, 0.8f }, { Act.loading, 0.9f }, { Act.sleep, 1.6f }, { Act.wake, 0.3f }, { Act.fall, 1.4f }, { Act.purr, 0.2f }, { Act.stretch, 0.5f }, { Act.meow, 0.3f }, { Act.roll, 0.3f }, { Act.drag, 0.2f } };
            using (var sheet = new Bitmap(cw * cols, ch * 10, PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(sheet)) using (var dark = new SolidBrush(Style.Rgb("23252B")))
            {
                g.Clear(Style.Rgb("ECECEA")); g.FillRectangle(dark, 0, ch * 3, sheet.Width, ch * 3); g.FillRectangle(dark, 0, ch * 9, sheet.Width, ch);
                void Put(Bitmap i) { using (i) g.DrawImage(i, new Rectangle(col * cw, row * ch, cw, ch)); if (++col == cols) { col = 0; row++; } }
                void Next() { if (col > 0) { col = 0; row++; } }
                foreach (var a in Bodies) Put(Still.Image(Wear(Of(a), what), Act.idle, 0.6f, -2.2f, 1)); Next();                // rows 1 to 3: everybody, standing
                foreach (var a in Bodies) Put(Still.Image(Wear(Of(a), what), Act.sit, 0.8f, -1.75f, 1)); Next();               // rows 4 to 6: everybody, sitting and facing you, in the dark
                foreach (var a in acts.Take(16)) Put(Still.Image(Wear(Style.Builtins[1], what), a, at.TryGetValue(a, out var t) ? t : 0.12f, scale: 1));      // rows 7 and 8: every move
                for (int k = 0; k < cols; k++) Put(Still.Image(Wear(Style.Builtins[0], what), Act.idle, 0.2f, k * M.PI / 4, 1));     // row 9: from all sides
                for (int k = 0; k < cols; k++) Put(Still.Image(Wear(Style.Builtins[3], what), Act.run, 0.1f * k, k * M.PI / 4, 1));  // row 10: running, in the dark
                sheet.Save(Path.Combine(folder, what.Replace("=", "-") + ".png"), ImageFormat.Png);
            }
            // The same, large: four animals to look at closely.
            using (var sheet = new Bitmap(4 * 480, 440 * 2, PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(sheet)) using (var dark = new SolidBrush(Style.Rgb("23252B")))
            {
                g.Clear(Style.Rgb("ECECEA")); g.FillRectangle(dark, 960, 0, 960, 880); int n = 0;
                foreach (var (a, act, h) in new[] { (Animal.cat, Act.idle, -2.2f), (Animal.bunny, Act.sit, -1.9f), (Animal.dragon, Act.idle, -0.9f), (Animal.wolf, Act.run, -0.5f), (Animal.cat, Act.sit, -1.6f), (Animal.panda, Act.idle, -2.5f), (Animal.penguin, Act.idle, -2.0f), (Animal.lion, Act.idle, -1.1f) })
                { using (var i = Still.Image(Wear(Of(a), what), act, 0.3f, h, 2)) g.DrawImage(i, new Rectangle(n % 4 * 480, n / 4 * 440, 480, 440)); n++; }
                sheet.Save(Path.Combine(folder, what.Replace("=", "-") + "-large.png"), ImageFormat.Png);
            }
            float least = 999; string worst = ""; int bones = 0; var lk = new object();
            System.Threading.Tasks.Parallel.ForEach(Bodies, a =>
            {
                // The ears of a falling bunny leave the picture anyway: only what is worn counts.
                float r = Room(Wear(Of(a), what), out var where, out int most) - Math.Min(0, Room(Of(a), out _, out _)); lock (lk) { bones = Math.Max(bones, most); if (r < least) { least = r; worst = $"{a}: {where}"; } }
            });
            bool good = least >= -0.05f && bones <= Rig.Most; ok &= good; log.Add($"{(good ? "PASS" : "FAIL")}  {what}: {least:0.0} units of room ({worst}), at most {bones} bones");
        }
        File.WriteAllLines(Path.Combine(folder, "fit.txt"), log); return ok;
    }
}
