using System;
using System.Collections.Generic;
using System.Linq;

/// How the little ones walk behind the big one.
enum FlockForm { line, pairs, crowd }
/// Where they get their colours from. natural: every animal in its own, so a litter of kittens is a mixed one.
enum FlockColour { same, natural, pastel, rainbow, own }

/// Little ones that follow the character over the screen. They walk where it walked, gather beside it when it stops, and jump after it through a portal.
/// Works in points, y up, like the Follower. Step moves them, Show draws them; the tests use only the first.
sealed class Flock : IDisposable
{
    public sealed class Baby
    {
        public Style style; public string name = ""; public readonly Animator anim = new Animator(); public P2 pos, spot; public double grown; public bool leaving, there;       // there: it has reached its place beside the parent
        internal int n; internal double s, join, begin, wait = -1, doing, bored, sitAt, dozeAt, rested, skip = 9, due; internal P2 from, off, v; internal float look, wanted = -0.8f; internal readonly Hop hop = new Hop(); internal Rand r;
        internal Layer win; internal Surface pic; internal bool shown; internal int x, y; internal double alpha = -1; internal double Fx, Fy;
        public bool Popping => wait >= 0 || hop.Busy;
    }
    /// Everybody has some dice of their own, so nobody does the same at the same time.
    internal sealed class Rand { readonly Random r; public Rand(int seed) { r = new Random(seed * 7919 + 17); } public double In(double a, double b) => a + (b - a) * r.NextDouble(); public bool Luck(double p) => r.NextDouble() < p; }

    public readonly List<Baby> all = new List<Baby>(); readonly bool seen;
    /// `seen` false: the windows are made, but never shown. For the tests.
    public Flock(bool seen = true) { this.seen = seen; }

    // ---- who they are
    public const int Most = 10;
    public static readonly string[] Kinds = new[] { "same", "mix" }.Concat(Enum.GetNames(typeof(Animal)).Where(a => a != nameof(Animal.picture))).ToArray();
    public static T Read<T>(string s) where T : struct => Enum.TryParse(s, out T v) && Enum.IsDefined(typeof(T), v) && Enum.GetNames(typeof(T)).Contains(s) ? v : default(T);
    static readonly Style[] plain = Style.Builtins.Where(x => x.costume == null && x.animal != Animal.picture && (x.hero == Power.none || Style.Marked(x.animal))).ToArray();
    static readonly string[] Pastels = { "FFC9D9", "BFE3FF", "FFF0B3", "CDEFC4", "DCCBFF", "FFD9B8", "BFF1E6", "F6C6F2" }, Bow = { "FF5A5F", "FF9F43", "FFDB3D", "5BD66F", "3FC6E8", "5B8CFF", "A06BFF", "FF6FB8" };
    static string Blend(string a, string b, double t) { var p = Style.Rgb(a); var q = Style.Rgb(b); int L(int x, int y) => (int)Math.Round(x + (y - x) * t); return Style.Hex(L(p.R, q.R), L(p.G, q.G), L(p.B, q.B)); }
    static double Light(string c) { var p = Style.Rgb(c); return (p.R * 0.3 + p.G * 0.59 + p.B * 0.11) / 255; }

    /// What number `n` looks like. No hats, clothes or powers: those are for grown-ups.
    public static Style Look(Settings set, Style parent, int n)
    {
        Style s; var colour = Read<FlockColour>(set.flockColour); string kind = Kinds.Contains(set.flockKind) ? set.flockKind : "same"; bool pic = kind == "same" && parent.animal == Animal.picture;
        var bare = parent.Copy(); bare.PutSet(null); bare.PutWear(Accessory.none); bare.hat = Hat.none; bare.hero = Power.none; if (Style.Suit(bare.pattern)) bare.pattern = Pattern.solid;
        if (kind == "same") { var own = plain.Where(x => x.animal == parent.animal).ToArray(); s = colour == FlockColour.same || pic || own.Length == 0 ? bare.Copy() : (parent.animal == Animal.food ? Array.Find(own, x => x.dish == parent.dish) ?? own[0] : own[n % own.Length]).Copy(); }
        else
        {
            // Mixed: a step that has nothing in common with their number, so neighbours in the list don't walk together.
            if (kind == "mix") { int step = 7; while (Gcd(step, plain.Length) != 1) step++; s = plain[(n * step + 1) % plain.Length].Copy(); } else { var a = Read<Animal>(kind); var own = plain.Where(x => x.animal == a).ToArray(); s = own[n % own.Length].Copy(); }
            if (colour == FlockColour.same && parent.animal != Animal.picture) { s.fur = bare.fur; s.fur2 = bare.fur2; s.outline = bare.outline; if (bare.pattern == Pattern.solid || Style.Special(bare.pattern)) { if (!Style.Marked(parent.animal) && !Style.Special(bare.pattern)) s.fur2 = Second(s, bare.fur); } else if (!Style.Marked(s.animal)) s.pattern = bare.pattern; if (s.animal == Animal.phoenix || Style.Drake(s.animal)) s.wings = Blend(bare.fur, "FFFFFF", 0.35); }
        }
        if (!pic && colour >= FlockColour.pastel)
        {
            string c = colour == FlockColour.pastel ? Pastels[n % Pastels.Length] : colour == FlockColour.rainbow ? Bow[n % Bow.Length] : Blend(set.flockTint, n % 2 == 0 ? "FFFFFF" : "000000", new[] { 0, 0.10, 0.20, 0.06 }[n % 4]);
            s.fur2 = Second(s, c); s.fur = c; if (s.animal == Animal.phoenix || Style.Drake(s.animal)) s.wings = Blend(c, "FFFFFF", 0.35);
        }
        s.accessory = Accessory.none; s.hat = Hat.none; s.hero = Power.none; s.costume = s.before = null; s.id = "baby" + n; s.name = "";
        s.chub = Fit(s.chub * set.flockRound, 0.8, 1.35); s.head = Fit(s.head * set.flockHead, 0.8, 1.3); s.ears = Fit(s.ears * set.flockEars, 0.5, s.animal == Animal.bunny ? 1.12 / s.head : 1.5); s.tail = Fit(s.tail * 0.82, 0.4, 1.1); return s;
    }
    static float Fit(double v, double lo, double hi) => (float)Math.Max(lo, Math.Min(hi, v));
    static int Gcd(int a, int b) => b == 0 ? a : Gcd(b, a % b);
    /// The markings stay as light or as dark beside the new colour as they were beside the old one.
    static string Second(Style s, string c) => Light(s.fur2) >= Light(s.fur) ? Blend(c, "FFFFFF", 0.62) : Blend(c, "1A1420", 0.62);

    string tuned = "\n"; Style from; double size = 0.42, gap = 1; FlockForm form; int want;
    /// Reads the settings. Cheap when nothing changed.
    public void Tune(Settings set, Style parent)
    {
        size = set.flockSize; gap = set.flockGap; var f = Read<FlockForm>(set.flockForm); if (f != form) { form = f; moved = true; } if (gap != gapped || size != sized) { gapped = gap; sized = size; moved = true; }
        want = set.flock ? Math.Max(1, Math.Min(Most, set.flockCount)) : 0; string now = FormattableString.Invariant($"{set.flockKind}|{set.flockColour}|{set.flockTint}|{set.flockRound}|{set.flockHead}|{set.flockEars}|{set.names}|{set.flockNames}");
        if (now != tuned || !ReferenceEquals(parent, from)) { tuned = now; from = parent; foreach (var b in all) { b.style = Look(set, parent, b.n); b.name = set.names ? set.BabyName(b.n) : ""; b.due = 9; } }
        int here = all.Count(b => !b.leaving); if (here == want) return; moved = true;
        foreach (var b in all) b.leaving = b.n >= want;
        for (int n = 0; n < want; n++) if (all.All(b => b.n != n)) { var b = new Baby { n = n, r = new Rand(n + 1), style = Look(set, parent, n), name = set.names ? set.BabyName(n) : "", due = 9 }; b.anim.time = (float)b.r.In(0, 60); b.anim.phase = (float)b.r.In(0, 1); b.sitAt = b.r.In(1, 3.5); b.bored = b.r.In(4, 12); fresh.Add(b); all.Add(b); }
        all.Sort((x, y) => x.n.CompareTo(y.n));
    }
    double gapped = 1, sized = 0.42; bool moved; readonly List<Baby> fresh = new List<Baby>();

    // ---- where they go
    readonly List<(P2 p, double s)> path = new List<(P2, double)>(); double way, still, flip; bool trip; P2 anchor, at; bool known; double zoom, k = 0.72, small = 1; int side = 1; Act parent; double alone;
    public bool Walking => trip;
    /// Somebody is on the way or doing something, so the picture has to change quickly.
    public bool Busy => trip || all.Any(b => b.leaving || b.grown < 1 || b.Popping || !b.there || b.anim.act.Duration() != null || b.anim.act == Act.roll || b.anim.act == Act.run || b.anim.act == Act.walk);
    public int Count => all.Count;
    double Wide => 70 * k * size * gap;
    double Behind(Baby b)
    {
        double lead = 40 * k + 22 * k * size; switch (form) { case FlockForm.pairs: return lead + (b.n / 2 + 0.15) * Wide * 1.25; case FlockForm.crowd: return lead + (b.n / 3 + 0.2 + 0.28 * Jit(b.n)) * Wide * 1.25; default: return lead + (b.n + 0.15) * Wide; }
    }
    double Beside(Baby b) => form == FlockForm.pairs ? (b.n % 2 == 0 ? 0.42 : -0.42) * Wide : form == FlockForm.crowd ? ((b.n + 1) % 3 - 1) * 0.62 * Wide + 0.2 * Wide * Jit(b.n + 20) : 0.05 * Wide * Jit(b.n);
    static double Jit(int n) => 2 * M.frac((float)Math.Abs(Math.Sin(n * 12.9898 + 4.1)) * 43758.547f) - 1;       // the same for the same number, -1 to 1

    P2 On(double s)
    {
        if (path.Count == 0) return at; if (s >= path[path.Count - 1].s) return path[path.Count - 1].p; if (s <= path[0].s) return path[0].p;
        int lo = 0, hi = path.Count - 1; while (hi - lo > 1) { int m = (lo + hi) / 2; if (path[m].s <= s) lo = m; else hi = m; } var a = path[lo]; var b = path[hi]; double t = b.s > a.s ? (s - a.s) / (b.s - a.s) : 0; return new P2(a.p.x + (b.p.x - a.p.x) * t, a.p.y + (b.p.y - a.p.y) * t);
    }
    /// The way of one of them: straight from where it was to where the parent set off, and then after it.
    P2 On(Baby b, double s) { if (s >= b.join) return On(s); var q = On(b.join); double t = b.join > b.begin ? Math.Max(0, (s - b.begin) / (b.join - b.begin)) : 1; return new P2(b.from.x + (q.x - b.from.x) * t, b.from.y + (q.y - b.from.y) * t); }
    void SetOff(Baby b) { b.from = b.pos; b.off = new P2(); var q = On(way); b.join = way; b.begin = b.s = way - M.hypot(q.x - b.pos.x, q.y - b.pos.y); b.there = false; }

    /// Beside the parent, on the side that is turned away from the pointer. In rows when there is no room for a long one. `area` is the screen: left, bottom, right, top.
    void Settle(P2 pointer, V4? area)
    {
        anchor = at; moved = false; if (want == 0) return; double w = Wide * (form == FlockForm.line ? 1 : 1.18), tall = 78 * k * size, half = 32 * k * size, near = 34 * k + 30 * k * size; int rows = form == FlockForm.line ? 1 : form == FlockForm.pairs ? 2 : 3, to = side, most = 99;
        double Room(int d) => area is V4 a ? (d > 0 ? a.z - at.x : at.x - a.x) - Start(d) - half : 1e9; double Start(int d) => (pointer.x - at.x) * d > 4 ? Math.Max(near, Math.Min(400, (pointer.x - at.x) * d) + 16 + half) : near;
        int Fits(int d) => (int)Math.Floor(Math.Max(0, Room(d) + w) / w); int long_ = (want + rows - 1) / rows; if (Fits(to) < Math.Min(long_, 3) && Fits(-to) > Fits(to)) to = -to; most = Math.Max(1, Fits(to)); if (long_ > most) rows = (want + most - 1) / most;
        double begin = Start(to), up = Math.Min(tall * 0.62, 34 * k), low = rows == 1 ? 0 : -Math.Min(9 * k, up * 0.3), wild = form == FlockForm.crowd ? 0.15 * up : 3 * k;
        if (area is V4 e) { low = Math.Min(low, e.w - tall - wild - (rows - 1) * up - at.y); low = Math.Max(low, e.y + 3 + wild - at.y); }        // near the edge all rows move, so they never end up in one place
        foreach (var b in all)
        {
            int col = b.n / rows, row = b.n % rows; double x = begin + (col + (row % 2 == 1 ? 0.45 : 0)) * w, y = low + row * up; if (form == FlockForm.line && rows == 1) y += (b.n % 2 == 0 ? -2.5 : 2.5) * k; if (form == FlockForm.crowd) { x += 0.17 * w * Jit(b.n + 3); y += 0.15 * up * Jit(b.n + 9); }
            var p = new P2(at.x + to * x, at.y + y); if (area is V4 r) { p.x = Math.Max(r.x + half, Math.Min(r.z - half, p.x)); p.y = Math.Max(r.y + 3, Math.Min(r.w - tall, p.y)); }
            if (!(Math.Abs(p.x - b.spot.x) < 3 * k && Math.Abs(p.y - b.spot.y) < 3 * k)) { b.spot = p; b.there = false; b.rested = 0; } b.look = to > 0 ? -2.35f + 0.22f * (float)Jit(b.n + 40) : -0.8f + 0.22f * (float)Jit(b.n + 40);
        }
    }

    /// `pointer` is where the mouse is; what the parent does is read from `f`. S: pixels per point. After Follower.step, once per frame.
    public void Step(double dt, Follower f, P2 pointer, double S, V4? area = null)
    {
        if (want == 0 && all.Count == 0) { known = false; return; }
        k = f.size; small = f.shrink; parent = f.anim.act;
        if (known && S != zoom && zoom > 0) { double q = zoom / S; P2 Z(P2 p) => new P2(p.x * q, p.y * q); at = Z(at); anchor = Z(anchor); for (int i = 0; i < path.Count; i++) path[i] = (Z(path[i].p), path[i].s * q); way *= q; foreach (var b in all) { b.pos = Z(b.pos); b.spot = Z(b.spot); b.from = Z(b.from); b.off = Z(b.off); b.v = Z(b.v); b.s *= q; b.join *= q; b.begin *= q; b.alpha = -1; } }
        zoom = S; if (!known) { known = true; at = anchor = f.pos; trip = false; way = 0; path.Clear(); still = 9; side = M.cos(f.anim.heading) <= 0 ? 1 : -1; Settle(pointer, area); }

        // The parent: on its way, or resting?
        double step = M.hypot(f.pos.x - at.x, f.pos.y - at.y); at = f.pos; bool jumped = false;
        if (f.left != null || f.came != null || step > 900 * k) { jumped = f.left != null || f.came == null; if (jumped) { trip = false; path.Clear(); foreach (var b in all) { b.wait = 0.05 + 0.055 * b.n + b.r.In(0, 0.03); b.hop.t = -1; b.hop.ride = f.hop.ride.Jumps() ? f.hop.ride : Ride.blink; } } if (f.came != null || f.left == null) { trip = false; still = 9; side = M.cos(f.anim.heading) <= 0 ? 1 : -1; Settle(pointer, area); } }
        else if (!trip && !f.hop.Busy && M.hypot(at.x - anchor.x, at.y - anchor.y) > 24 * k) { trip = true; still = 0; path.Clear(); path.Add((anchor, way)); double d = M.hypot(at.x - anchor.x, at.y - anchor.y); foreach (var b in all) SetOff(b); way += d; path.Add((at, way)); }
        else if (trip && step > 0)
        {
            way += step; if (path.Count > 1 && way - path[path.Count - 2].s < 2.5 * k) path[path.Count - 1] = (at, way); else path.Add((at, way));
            double keep = all.Count == 0 ? way : all.Min(b => b.s) - 30 * k; int cut = 0; while (cut < path.Count - 2 && path[cut + 1].s < keep) cut++; if (cut > 60) path.RemoveRange(0, cut);
        }
        still = step / dt < 26 * k ? still + dt : 0; int now = M.cos(f.anim.heading) <= 0 ? 1 : -1;
        if (trip && still > 0.28) { trip = false; side = now; Settle(pointer, area); }
        else if (!trip) { flip = now != side ? flip + dt : 0; if (flip > 0.6 && parent != Act.play && parent != Act.fall && parent != Act.purr) { side = now; flip = 0; moved = true; } if (moved && !f.hop.Busy) Settle(pointer, area); }
        foreach (var b in fresh) { b.pos = b.spot; if (trip) SetOff(b); else b.there = true; } fresh.Clear();

        alone = parent == Act.sleep ? alone + dt : 0;
        if (f.cue is Act cue && cue != Act.roll) foreach (var b in all) if (b.there && !b.Popping && b.anim.act != Act.sleep) { if (cue == Act.meow && b.r.Luck(0.4)) { b.bored = b.r.In(0.25, 0.9); b.doing = -1; } else if (cue == Act.fall && b.r.Luck(0.35)) { b.bored = b.r.In(0.2, 0.7); b.doing = -2; } else if (b.r.Luck(0.12)) { b.bored = b.r.In(0.1, 0.4); b.doing = -3; } }
        foreach (var b in all) Move(b, dt, f);
        for (int i = all.Count - 1; i >= 0; i--) if (all[i].leaving && all[i].grown <= 0.02) { Drop(all[i]); all.RemoveAt(i); }
    }

    /// Something happened that they all saw. Each does this within `spread` seconds.
    public void React(Act a, double spread) { foreach (var b in all) if (b.there && !b.Popping) { b.bored = b.r.In(0, spread); b.doing = a == Act.meow ? -1 : a == Act.fall ? -2 : -3; } }
    void Move(Baby b, double dt, Follower f)
    {
        b.grown += ((b.leaving ? 0 : 1.02) - b.grown) * (1 - Math.Exp(-9 * dt)); if (b.grown > 1) b.grown = 1; double kb = k * size; var was = b.pos; var a = b.anim;
        if (b.wait >= 0) { b.wait -= dt; if (b.wait < 0) b.hop.t = 0; }
        else if (b.hop.Busy) { if (b.hop.Step(dt)) { if (trip) { b.s = Math.Max(path.Count > 0 ? path[0].s : 0, way - Behind(b)); b.join = b.begin = double.MinValue; b.off = new P2(); b.pos = On(b.s); } else { b.pos = b.spot; b.there = true; b.rested = 0; } was = b.pos; b.v = new P2(); a.heading = b.look; b.wanted = b.look; } }
        else if (trip)
        {
            double goal = way - Behind(b); if (goal > b.s) b.s += (goal - b.s) * (1 - Math.Exp(-7.5 * dt)); var p = On(b, b.s); var p0 = On(b, b.s - 14 * k); var p1 = On(b, b.s + 14 * k); double gx = p1.x - p0.x, gy = (p1.y - p0.y) / 0.42, l = M.hypot(gx, gy), e = b.s > b.join ? Beside(b) : 0;
            var side = l > 0.5 ? new P2(-gy / l * e, gx / l * e * 0.5) : b.off; double q = 1 - Math.Exp(-5 * dt); b.off = new P2(b.off.x + (side.x - b.off.x) * q, b.off.y + (side.y - b.off.y) * q); b.pos = new P2(p.x + b.off.x, p.y + b.off.y);
        }
        else if (!b.there)
        {
            // Quickly at first, then with small steps.
            double dx = b.spot.x - b.pos.x, dy = b.spot.y - b.pos.y, d = M.hypot(dx, dy); if (d < 0.6) { b.pos = b.spot; b.there = true; b.rested = 0; b.sitAt = b.r.In(0.8, 3.2); b.bored = b.r.In(3, 11); }
            else { double go = Math.Min(d, Math.Min(d * 6 + 14 * k, (300 + 3 * d) * k) * dt) / d; b.pos = new P2(b.pos.x + dx * go, b.pos.y + dy * go); }
        }
        double mx = (b.pos.x - was.x) / dt, my = (b.pos.y - was.y) / dt, ease = 1 - Math.Exp(-14 * dt); b.v = new P2(b.v.x + (mx - b.v.x) * ease, b.v.y + (my - b.v.y) * ease); double unit = M.hypot(b.v.x, b.v.y) / kb; bool moving = unit > 30;

        if (moving) b.wanted = (float)Math.Atan2(b.v.y / 0.62, b.v.x); else if (b.there && b.doing <= 0) b.wanted = b.look;
        bool locked = (a.act == Act.fall || a.act == Act.purr) && !a.finished;
        if (!locked)
        {
            float turn = M.wrapAngle(b.wanted - a.heading); if (M.abs(turn) > 2.2f && M.sin(b.wanted) < 0.4f && M.sin(a.heading + turn / 2) > 0.1f) turn -= turn > 0 ? 2 * M.PI : -2 * M.PI;
            float most = (float)dt * 13, go = M.clamp(turn * (float)(1 - Math.Exp(-14 * dt)), -most, most); a.heading = M.wrapAngle(a.heading + go); a.turnRate += (go / (float)dt - a.turnRate) * (float)(1 - Math.Exp(-20 * dt));
        }
        else a.turnRate = 0;
        Do(b, dt, unit, moving);
        // A happy skip now and then.
        b.skip += dt; if (moving && b.skip > 2.5 && b.r.Luck(dt * 0.45)) b.skip = 0; a.leap = b.skip < 0.36 ? 15 * M.sin((float)(b.skip / 0.36) * M.PI) : 0;
        a.gait = a.act == Act.run ? (float)Math.Min(4.3, Math.Max(2.2, unit / 130)) : (float)Math.Min(3, Math.Max(1.2, unit / 55)); a.warp = b.hop.Warp; a.step((float)dt);
    }

    static readonly Act[] Little = { Act.stretch, Act.leftPaw, Act.rightPaw, Act.bothPaws, Act.bothPaws, Act.roll, Act.roll, Act.purr, Act.meow };
    void Do(Baby b, double dt, double unit, bool moving)
    {
        var a = b.anim; if (b.Popping) { a.play(Act.run); return; }
        if (moving || !b.there) { b.rested = 0; if (b.doing > 0) b.doing = 0; a.play(unit > (a.act == Act.run ? 170 : 240) ? Act.run : unit > 22 ? Act.walk : a.act == Act.run || a.act == Act.walk ? Act.walk : Act.idle); return; }
        b.rested += dt; bool doze = parent == Act.sleep;
        if (a.act == Act.roll) { b.doing -= dt; if (b.doing > 0) return; b.doing = 0; a.play(Act.idle); b.rested = 0; }
        if (a.act.Duration() != null && !a.finished) return;
        if (doze) { if (alone > 1.2 + 0.9 * b.n % 5 + 0.5 * (1 + Jit(b.n + 60))) { a.play(Act.sleep); return; } }
        else if (a.act == Act.sleep) { b.dozeAt -= dt; if (b.dozeAt < 0) { b.dozeAt = b.r.In(0.1, 0.9); a.play(Act.wake); b.rested = 0; b.bored = b.r.In(4, 12); } return; }
        b.bored -= parent == Act.play ? 2 * dt : dt;
        if (b.bored <= 0 && !doze)
        {
            var x = b.doing == -1 ? Act.meow : b.doing == -2 ? Act.fall : b.doing == -3 ? Act.bothPaws : Little[(int)b.r.In(0, Little.Length - 0.001)]; b.bored = b.r.In(6, 17); b.doing = 0; b.sitAt = b.rested + b.r.In(1.5, 4);
            if (x == Act.roll) { b.doing = b.r.In(0.7, 1.3); a.rollSpeed = b.r.Luck(0.5) ? 7 : -7; } a.loudness = 0.5f; a.play(x, true); return;
        }
        a.play(b.rested > b.sitAt ? Act.sit : Act.idle);
    }

    // ---- on the screen
    /// Round ones with big heads need more room than the picture of a grown-up has.
    public const int Edge = 28;
    double credit = 8; readonly System.Diagnostics.Stopwatch clock = new System.Diagnostics.Stopwatch();        // milliseconds it may still spend on drawing
    double turn; bool odd; IntPtr[] order = new IntPtr[0];
    /// Moves the windows with every frame, but draws only some of them again: each one about 30 times a second while it moves, and much less often when it sits.
    public void Show(double dt, double S, double alpha, IntPtr over, bool raised, bool remote)
    {
        if (all.Count == 0) { if (order.Length > 0) order = new IntPtr[0]; return; }
        bool hidden = alpha < 0.01; double full = S * k * size; int w = ((int)Math.Ceiling((Rig.CanvasW + 2 * Edge) * full) + 23) / 16 * 16, h = ((int)Math.Ceiling((Rig.CanvasH + 2 * Edge) * full) + 23) / 16 * 16; turn += dt; bool move = !remote || turn > 0.03; if (move) turn = 0; int left = 0;
        foreach (var b in all)
        {
            if (hidden) { if (b.shown) { b.shown = false; if (seen) b.win.Show(false); } b.due = 9; b.alpha = -1; continue; }
            if (b.win == null) b.win = new Layer(false); b.due += dt / Every(b, remote); if (b.pic == null || b.pic.w != w || b.pic.h != h) { b.due = 9; b.pic = b.win.Canvas(w, h); } if (b.due >= 1) left++;
        }
        if (hidden) return;
        // The longest overdue go first. In a quick loop one or two at a time are enough for all of them.
        // Without a graphics card one picture can take as long as a whole frame. They may use four tenths of the time at most, or the big one would stutter: then each is drawn less often, but still moves smoothly.
        credit = Math.Min(8, credit + dt * 400);
        int turns = left == 0 ? 0 : (int)Math.Ceiling(all.Count * dt / (all[0].style.animal == Animal.picture ? 0.045 : 0.030)); foreach (var b in left > turns ? all.Where(x => x.due >= 1).OrderByDescending(x => x.due).Take(turns).ToList() : all.Where(x => x.due >= 1).ToList())
        {
            if (credit <= 0) break; clock.Restart();
            double z = full * small * Math.Max(0.03, b.grown); b.Fx = (Rig.OriginX + Edge) * full; b.Fy = (Rig.OriginY + Edge) * full; b.due = 0;
            Still.Live(b.pic, b.anim, b.style, (float)z, (float)(Rig.OriginX - b.Fx / z), (float)(Rig.OriginY - b.Fy / z), false, b.grown > 0.7 ? b.name : null, (float)(11 * S)); Native.GdiFlush(); Spot(b, S, h, out b.x, out b.y); b.win.Present(b.x, b.y, alpha); b.alpha = alpha; if (!b.shown) { b.shown = true; if (seen) b.win.Show(true); order = new IntPtr[0]; }
            credit -= clock.Elapsed.TotalMilliseconds;
        }
        odd = !odd; bool half = dt < 0.006;        // on a very quick screen every window moves in every other frame, because each call takes a while
        foreach (var b in all)
        {
            if (!b.shown) continue; Spot(b, S, h, out int x, out int y); if (Math.Abs(alpha - b.alpha) > 0.003) { b.x = x; b.y = y; b.alpha = alpha; b.win.Present(x, y, alpha); } else if (move && !(half && b.n % 2 == 0 == odd) && (x != b.x || y != b.y)) { b.x = x; b.y = y; b.win.Move(x, y); }
        }
        // Whoever stands further down is in front. All of them are behind the parent.
        since += dt; lifted += dt; if (raised && lifted > 1) { lifted = 0; order = new IntPtr[0]; } if (since < 0.1 && order.Length > 0) return; since = 0; var front = all.Where(b => b.shown).OrderBy(b => Math.Round(b.pos.y / 3)).ThenBy(b => b.n).Select(b => b.win.Handle).ToArray(); if (front.SequenceEqual(order)) return; order = front;
        if (seen) foreach (var x in front) { Native.SetWindowPos(x, over, 0, 0, 0, 0, 0x413); over = x; }
    }
    double since, lifted;
    static void Spot(Baby b, double S, int h, out int x, out int y) { x = (int)Math.Round(b.pos.x * S - b.Fx); y = (int)Math.Round(-b.pos.y * S + b.Fy) - h; }
    static double Every(Baby b, bool remote)
    {
        var x = b.anim.act; double e = b.grown < 1 || b.Popping ? 1 / 40.0 : x == Act.sleep ? (b.anim.t > 1.2f ? 1 / 9.0 : 1 / 25.0) : b.there && (x == Act.sit || x == Act.idle) && b.rested > 1 ? (b.anim.time % 1 < 0.02f || b.anim.t < 0.8f ? 1 / 30.0 : 1 / 14.0) : 1 / 30.0; return remote ? 2 * e : e;
    }
    void Drop(Baby b) { b.win?.Dispose(); b.win = null; b.pic = null; b.shown = false; order = new IntPtr[0]; }
    /// All of them at once, for a character that is turned off.
    public void Clear() { foreach (var b in all) Drop(b); all.Clear(); fresh.Clear(); known = false; }
    public void Dispose() => Clear();
}
