using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static M;

enum Carry { none, mouth, head }

/// What the character does while it plays on the screen. Show fills it in, the follower and the animator read it.
sealed class Stage
{
    public Plaything? trick;            // one of the games from Toys.cs, on the spot or on the move
    public Plaything skin;              // what it is played with: yarn can be headed like a football
    public float t;                     // the clock of that game
    public bool inside;                 // the toy is drawn together with the character, not in its own window
    public Carry carry; public float bounce;
    public Act? act;                    // do this once, now
    public float? face; public float leap; public Ride trail;
}

/// One visit to a toy that lies on the screen: the character runs there, plays, and comes back to the mouse. This is only the script and the physics,
/// without any window, so it can be tested. Points, y up. Heights are in units of the character.
sealed class Show
{
    public readonly Plaything toy; public readonly Stage stage; public P2 aim; public bool over;        // aim: where its paws should go, like the mouse otherwise
    public P2 p, v; public double z, vz, turn, flat, size; public bool back; public float clock, heading = -2.2f;       // the toy: the point it stands on, its speed, how high, how it is turned
    public double Far { get; private set; }     // how far the toy has come, for the tests
    readonly Follower f; readonly double l, r, b, t, loose; readonly IEnumerator<bool> script; double dt, k, age; float way; P2 goal, home; int taps;

    /// `area` is the part of the screen without the taskbar: left, bottom, right, top. `turnNo` picks the program, so another click shows something else.
    public Show(Plaything toy, Follower f, V4 area, P2 at, P2 speed, double high, double size, double loose, int turnNo)
    {
        this.toy = toy; this.f = f; k = f.size; this.loose = loose; this.size = size; p = at; v = speed; z = high; vz = high > 0 ? 260 : 0; stage = new Stage { skin = toy };
        // Everything happens where the whole character fits on the screen.
        double w = area.z - area.x, h = area.w - area.y, side = Math.Min(62 * k, w * 0.3), low = Math.Min(24 * k, h * 0.2), top = Math.Min(128 * k, h * 0.5); l = area.x + side; r = area.z - side; b = area.y + low; t = area.w - top;
        aim = Paws; goal = Spot(); way = (float)random(-3, 3); script = Flat(Program(turnNo)).GetEnumerator();
    }
    static IEnumerable<bool> Flat(IEnumerable<IEnumerable<bool>> scenes) { foreach (var s in scenes) foreach (var x in s) yield return x; }

    public void Step(double dt, P2 home)
    {
        this.dt = dt; this.home = home; k = f.size; age += dt; clock += (float)dt; var was = p;
        if (!script.MoveNext() || age > 90) { over = true; stage.trick = null; stage.inside = false; }
        Far += hypot(p.x - was.x, p.y - was.y);
    }

    // ---- places
    P2 Paws { get { var g = Rig.ProjectGround(cos(f.anim.heading) * 33, sin(f.anim.heading) * 33); return new P2(f.pos.x + g.x * f.size, f.pos.y + g.y * f.size); } }
    static double Between(P2 a, P2 b) => hypot(a.x - b.x, a.y - b.y);
    P2 Within(P2 q) => new P2(Math.Max(l, Math.Min(r, q.x)), Math.Max(b, Math.Min(t, q.y)));
    /// Another corner of the screen: the one of a few that is furthest from here.
    P2 Spot() => Enumerable.Range(0, 4).Select(_ => new P2(random(l, r), random(b, t))).OrderByDescending(q => Between(q, p)).First();
    /// Speeds go with the screen, so crossing a big one doesn't take longer.
    double Pace => Math.Max(330, Math.Min(900, (r - l) * 0.42));
    static float Front(float h) => cos(h) <= 0 ? -2.35f : -0.8f;
    /// Where something in the character's own space is on the screen.
    void Place(V3 q, out P2 at, out double high) { float c = cos(f.anim.heading), s = sin(f.anim.heading); at = new P2(f.pos.x + (q.x * c - q.y * s) * k, f.pos.y + (q.x * s + q.y * c) * 0.42 * k); high = q.z; }

    // ---- moving
    void Go(P2 to, double speed) { double d = Between(aim, to), step = speed * dt; aim = d <= step ? to : new P2(aim.x + (to.x - aim.x) / d * step, aim.y + (to.y - aim.y) / d * step); }
    /// Runs in curves from one place to the next.
    void Wander(ref P2 q, double speed)
    {
        if (Between(q, goal) < 70) goal = Spot(); float turn = wrapAngle((float)Math.Atan2(goal.y - q.y, goal.x - q.x) - way), most = (float)dt * (float)Math.Max(3.2, speed / 110); way = wrapAngle(way + clamp(turn, -most, most));
        q = Within(new P2(q.x + Math.Cos(way) * speed * dt, q.y + Math.Sin(way) * speed * dt));
    }
    /// The toy rolls, flies, bounces off the edges of the screen, and comes to rest.
    void Roll(double gravity = 900, double slow = 1.5)
    {
        var was = p; p = new P2(p.x + v.x * dt, p.y + v.y * dt); double f0 = Math.Exp(-slow * dt), rest = toy.Rest() * size; v = new P2(v.x * f0, v.y * f0); z += vz * dt;
        if (p.x < l) { p.x = Math.Min(l, was.x + 900 * dt); v.x = Math.Abs(v.x) * 0.8; } if (p.x > r) { p.x = Math.Max(r, was.x - 900 * dt); v.x = -Math.Abs(v.x) * 0.8; }
        if (p.y < b) { p.y = Math.Min(b, was.y + 900 * dt); v.y = Math.Abs(v.y) * 0.8; } if (p.y > t) { p.y = Math.Max(t, was.y - 900 * dt); v.y = -Math.Abs(v.y) * 0.8; }
        if (z > rest) vz -= gravity * dt; else if (vz <= 0) { z += (rest - z) * Math.Min(1, 25 * dt); vz = vz < -90 ? -vz * 0.55 : 0; }
        if (toy.Rolls()) turn -= (p.x - was.x) / (8.5 * size * k); else { turn *= Math.Exp(-9 * dt); turn += Math.Max(-1, Math.Min(1, v.x / 500)) * -1.2 * dt; if (toy == Plaything.sword) turn += (1.57 - turn) * Math.Min(1, 8 * dt); }
        if (Math.Abs(v.x) > 60) back = v.x < 0; flat *= Math.Exp(-7 * dt); size += (loose - size) * Math.Min(1, 9 * dt);
    }
    bool Got(double near = 16) => Between(Paws, p) < near * k + 2;
    void Tap(bool both = false) => stage.act = both ? Act.bothPaws : taps++ % 2 == 0 ? Act.leftPaw : Act.rightPaw;

    // ---- scenes. Every `yield return` is one frame.
    IEnumerable<bool> Wait(double secs, Action each = null) { for (double s = 0; s < secs; s += dt) { each?.Invoke(); yield return true; } }
    /// It comes flying out of the pocket, and the character is off already.
    IEnumerable<bool> Fetch() { for (double s = 0; s < 6 && (!Got() || hypot(v.x, v.y) > 260 || s < 0.15); s += dt) { Roll(); Go(p, Pace * 1.35); yield return true; } v = new P2(); }
    /// Pushes it all over the screen: a tap, it flies off, and the character runs after it.
    IEnumerable<bool> Push(int times, double up)
    {
        for (int i = 0; i < times; i++)
        {
            foreach (var x in Fetch()) yield return x; Tap(up > 250); foreach (var x in Wait(0.07, () => Roll())) yield return x;
            var to = Spot(); double d = Math.Max(1, Between(to, p)), fast = Math.Min(1900, d * 1.6); v = new P2((to.x - p.x) / d * fast, (to.y - p.y) / d * fast); vz = up; flat = 0.5; foreach (var x in Wait(0.2, () => Roll())) yield return x;
        }
        foreach (var x in Fetch()) yield return x;
    }
    /// The toy goes to where the game needs it, while the character sits down or jumps onto it.
    IEnumerable<bool> Take(Plaything game, float from = 0, bool jump = false, double secs = 0.36)
    {
        stage.face = Front(f.anim.heading); stage.trail = Ride.none; foreach (var x in Wait(0.16, () => Roll())) yield return x;
        stage.trick = game; stage.t = from; stage.inside = false; v = new P2(); var p0 = p; double z0 = z, s0 = size, turn0 = turn = wrapAngle((float)turn); float h0 = heading, flat0 = (float)flat, turn1 = toy == Plaything.sword ? wrapAngle(Toys.Swing(from)) : 0; back = false;
        for (double s = 0; s < secs; s += dt)
        {
            float q = clamp01((float)(s / secs)), e = smooth(q), arc = 4 * q * (1 - q); Place(game.At(from).p, out var to, out double high); p = new P2(p0.x + (to.x - p0.x) * e, p0.y + (to.y - p0.y) * e); z = z0 + (high - z0) * e + (jump ? 0 : 22 * arc); size = s0 + (toy.Grip() - s0) * e; turn = turn0 + (turn1 - turn0) * e; flat = flat0 * (1 - e);
            heading = h0 + wrapAngle(f.anim.heading - h0) * e; stage.leap = jump ? 34 * arc : 0; yield return true;
        }
        stage.leap = 0; stage.inside = true;
    }
    /// Plays the game for a while. `time` replaces its clock, `move` takes the whole scene somewhere else.
    IEnumerable<bool> Play(double secs, Action move = null, Func<double, float> time = null)
    {
        for (double s = 0; s < secs; s += dt) { stage.t = time != null ? time(s) : stage.t + (float)dt; move?.Invoke(); Follow(); yield return true; }
        if (move != null) { stage.face = Front(f.anim.heading); foreach (var x in Wait(0.25, () => { if (time == null) stage.t += (float)dt; Follow(); })) yield return x; }
    }
    /// While the character has the toy, its window stays at the same place, so it can still be clicked.
    void Follow()
    {
        V3 q = stage.carry == Carry.head ? new V3(12, 0, 92 + stage.bounce) : new V3(38, 0, 42);
        if (toy == Plaything.slime) { Toys.Hop(stage.t, out var ground, out _, out float on); q = V3.Mix(ground, new V3(12, 0, 84), on); }      // on the ground, or on the head
        else if (toy == Plaything.star) q = toy.At(stage.t).p; else if (stage.trick is Plaything game) q = game.At(stage.t).p;
        Place(q, out p, out z);
        size = toy.Grip(); turn = 0; flat = 0; back = false; heading = f.anim.heading; v = new P2(); vz = 0;
    }
    /// Lets go of it. It drops to the ground, and gets as big as before.
    IEnumerable<bool> Drop(double up = 120)
    {
        Follow(); stage.trick = null; stage.inside = false; stage.carry = Carry.none; stage.bounce = 0; stage.trail = Ride.none; stage.face = null; vz = up; aim = Paws;
        // Out of the box, or off the trampoline, with a jump.
        if (toy == Plaything.box || toy == Plaything.trampoline || toy == Plaything.hoverboard) { double way = aim.x < (l + r) / 2 ? 1 : -1; var to = new P2(aim.x + way * 88 * k, aim.y - 12 * k); for (double s = 0; s < 0.4; s += dt) { float q = clamp01((float)(s / 0.4)); stage.leap = 30 * 4 * q * (1 - q); Go(to, 260 * k); Roll(); yield return true; } stage.leap = 0; }
        foreach (var x in Wait(0.45, () => Roll())) yield return x;
    }
    /// Runs around with it, in the mouth or on the head. `toss` makes it bounce there.
    IEnumerable<bool> Lug(Carry how, double secs, double speed, double toss = 0, Ride trail = Ride.none)
    {
        var p0 = p; double z0 = z, s0 = size, turn0 = turn = wrapAngle((float)turn); stage.face = null; for (double s = 0; s < 0.3; s += dt) { float q = smooth((float)(s / 0.3)); Place(how == Carry.head ? new V3(12, 0, 92) : new V3(38, 0, 42), out var to, out double high); p = new P2(p0.x + (to.x - p0.x) * q, p0.y + (to.y - p0.y) * q); z = z0 + (high - z0) * q + 18 * 4 * q * (1 - q); size = s0 + (toy.Grip() - s0) * q; turn = turn0 * (1 - q); yield return true; }
        stage.carry = how; stage.skin = toy; stage.trick = null; stage.inside = true; stage.trail = trail; goal = Spot(); way = f.anim.heading;
        for (double s = 0; s < secs; s += dt) { float q = frac((float)(s / 0.62)); stage.bounce = (float)(toss * 4 * q * (1 - q)); stage.t += (float)dt; Ramble(speed); Follow(); yield return true; }
        stage.bounce = 0; stage.trail = Ride.none; stage.face = Front(f.anim.heading);
    }
    /// The toy runs or flies away by itself. The character is always a moment too late, until the last leap.
    IEnumerable<bool> Hunt(int leaps, double high, double speed, bool rests = false, Ride trail = Ride.none)
    {
        way = (float)random(-3, 3); goal = Spot(); stage.trail = trail; double up = z, bob = random(0, 6);
        for (int i = 0; i < leaps; i++)
        {
            double run = random(0.9, 1.5); foreach (var x in Wait(run, () => Flee(1))) yield return x;
            // It waits, wiggles, and is off again just before the paws arrive.
            if (rests) for (double s = 0; s < 1.2 && !(Got(26) && s > 0.35); s += dt) { Flee(0.04); yield return true; }
            Tap(true); double top = Math.Min(38, Math.Max(12, high * 0.55)); for (double s = 0; s < 0.42; s += dt) { stage.leap = (float)(top * Math.Sin(s / 0.42 * Math.PI)); Flee(1.5); yield return true; }
            stage.leap = 0;
        }
        stage.trail = Ride.none; for (double s = 0; s < 2.5 && !Got(20); s += dt) { Flee(0.05); yield return true; }

        void Flee(double q)
        {
            var was = p; Wander(ref p, speed * q); bob += dt; up += (Math.Max(toy.Rest() * loose, high) - up) * Math.Min(1, 4 * dt); z = up + (high > 0 ? 7 * Math.Sin(bob * 3.1) : 0); size += (loose - size) * Math.Min(1, 9 * dt);
            v = new P2(); vz = 0; double dx = (p.x - was.x) / dt; if (Math.Abs(dx) > 40) back = dx < 0; turn = high > 0 ? 0.18 * Math.Sin(bob * 4) : 0.05 * Math.Sin(bob * 40); if (toy.Solid()) turn = 0; Go(p, Pace * 1.25);
        }
    }
    /// Here, and gone: the dot of light jumps across the screen, bubbles burst and come up somewhere else.
    IEnumerable<bool> Dart(int times)
    {
        bool bubble = toy == Plaything.bubbles;
        for (int i = 0; i < times; i++)
        {
            for (double s = 0; s < 1.6 && !(Got(20) && s > 0.2); s += dt) { size += (loose - size) * Math.Min(1, 9 * dt); if (bubble) z = 20 + 8 * Math.Sin(clock * 3); Go(p, Pace * 1.7); yield return true; }
            if (bubble) { stage.leap = 0; Tap(true); foreach (var x in Wait(0.12, () => stage.leap += 160 * (float)dt)) yield return x; } else { Tap(); foreach (var x in Wait(0.1)) yield return x; }
            var from = p; var to = Spot(); double take = 0.2; for (double s = 0; s < take; s += dt) { if (bubble) { size = Math.Max(0, size - dt * loose / take * 1.2); stage.leap *= 0.9f; } else { float q = smooth((float)(s / take)); p = new P2(from.x + (to.x - from.x) * q, from.y + (to.y - from.y) * q); } yield return true; }
            p = to; stage.leap = 0;
        }
    }
    /// Round and round, faster and faster. That ends as it has to.
    IEnumerable<bool> Dizzy()
    {
        foreach (var x in Fetch()) yield return x; var mid = f.pos; float a = f.anim.heading; double wide = 40 * k; for (double s = 0; s < 2.4; s += dt) { a += (float)((5 + 4.5 * s) * dt); var q = Within(new P2(mid.x + Math.Cos(a) * wide, mid.y + Math.Sin(a) * wide * 0.6)); if (toy != Plaything.laser) q = Within(new P2(mid.x + Math.Cos(a) * wide * 1.5, mid.y + Math.Sin(a) * wide * 0.9)); p = Drift(p, q); Go(p, Pace * 1.6); yield return true; }
        stage.act = Act.fall; aim = Paws; foreach (var x in Wait(2.5, () => Roll())) yield return x;
    }
    P2 Drift(P2 a, P2 to) { double d = Between(a, to), most = 1100 * dt; return d <= most ? to : new P2(a.x + (to.x - a.x) / d * most, a.y + (to.y - a.y) / d * most); }
    /// Slime hops across the screen, and the character hops after it.
    IEnumerable<bool> Hops(int times)
    {
        for (int i = 0; i < times; i++)
        {
            var from = p; var to = Spot(); double d = Between(from, to), most = Math.Min(d, 330); to = new P2(from.x + (to.x - from.x) / d * most, from.y + (to.y - from.y) / d * most);
            for (double s = 0; s < 0.55; s += dt) { float q = clamp01((float)(s / 0.55)); p = new P2(from.x + (to.x - from.x) * q, from.y + (to.y - from.y) * q); z = 1 + 44 * 4 * q * (1 - q); flat = -0.6 * 4 * q * (1 - q); if (q > 0.35f) { Go(from, Pace); stage.leap = 0; } yield return true; }
            z = 1; for (double s = 0; s < 0.5; s += dt) { float q = clamp01((float)(s / 0.42)); flat = Math.Exp(-s * 6) * Math.Cos(s * 19) * 1.1; stage.leap = 26 * 4 * q * (1 - q); Go(p, Pace); yield return true; }
            stage.leap = 0;
        }
        foreach (var x in Fetch()) yield return x;
    }
    /// Balloons come down slowly, and must not touch the ground.
    IEnumerable<bool> Keep(int times)
    {
        for (int i = 0; i < times; i++)
        {
            var to = Spot(); double d = Math.Max(1, Between(to, p)), fast = Math.Min(620, d * 0.75); v = new P2((to.x - p.x) / d * fast, (to.y - p.y) / d * fast); vz = 165; flat = 0.35; bool over = false;
            for (double s = 0; s < 3.4 && !over; s += dt) { Roll(125, 0.8); Go(p, Pace * 1.25); double due = (z - 96) / Math.Max(1, -vz); if (vz < 0 && due < 0.2) stage.leap = (float)Math.Min(26, stage.leap + 170 * dt); over = vz < 0 && z < 96 && s > 0.6; yield return true; }
            Tap(); foreach (var x in Wait(0.05, () => Roll(0))) yield return x; for (double s = 0; s < 0.16; s += dt) { stage.leap = (float)Math.Max(0, stage.leap - 200 * dt); if (i < times - 1) { vz = 165; Roll(0); } else Roll(125); yield return true; }
            stage.leap = 0;
        }
        foreach (var x in Fetch()) yield return x;
    }
    /// One dash after the other, with a cut at the end of each.
    IEnumerable<bool> Cuts(int times)
    {
        for (int i = 0; i < times; i++)
        {
            // To the right, back to the left, and once all the way round.
            float from = new[] { 0, 0.9f, 1.55f }[i % 3], to = new[] { 0.9f, 1.55f, 2.55f }[i % 3];
            goal = Spot(); stage.trail = Ride.ghosts; stage.face = null; foreach (var x in Play(0.42, () => { if (Between(goal, aim) > 30) Look((float)Math.Atan2(goal.y - aim.y, goal.x - aim.x)); Go(goal, Math.Max(900, Pace * 2.2)); }, s => from)) yield return x;
            foreach (var x in Play(to - from, null, s => Math.Min(to, from + (float)s))) yield return x;
        }
        stage.trail = Ride.none;
    }
    /// Up, right, down, left, like a figure on the screen of an old game.
    void Grid(ref int side, ref double left)
    {
        left -= dt; if (left <= 0) { left = random(0.5, 0.9); side = side % 2 == 0 ? (aim.y < (b + t) / 2 ? 1 : 3) : (aim.x < (l + r) / 2 ? 0 : 2); } var d = new[] { new P2(1, 0), new P2(0, 1), new P2(-1, 0), new P2(0, -1) }[side]; aim = Within(new P2(aim.x + d.x * 300 * dt, aim.y + d.y * 300 * dt)); Look((float)Math.Atan2(d.y, d.x), true);
    }
    /// Sneaks along under the box, and stands dead still whenever it could have been seen.
    IEnumerable<bool> Sneak(double secs)
    {
        goal = Spot(); way = f.anim.heading; stage.face = null; for (double s = 0; s < secs; s += dt) { bool go = frac((float)(s / 1.7)) < 0.66f; if (go) { Ramble(210); stage.t += (float)dt; } else stage.face = Front(f.anim.heading); Follow(); yield return true; }
        stage.face = Front(f.anim.heading);
    }
    /// Dances backwards, as if it was walking forwards.
    IEnumerable<bool> Moonwalk(double secs)
    {
        double dir = aim.x < (l + r) / 2 ? 1 : -1; for (double s = 0; s < secs; s += dt) { if (aim.x > r - 5) dir = -1; else if (aim.x < l + 5) dir = 1; stage.face = dir > 0 ? -2.7f : -0.44f; aim = Within(new P2(aim.x + dir * 170 * dt, aim.y)); stage.t += (float)dt; Follow(); yield return true; }
        stage.face = Front(f.anim.heading);
    }
    IEnumerable<bool> Do(Act a, double secs) { stage.act = a; foreach (var x in Wait(secs, () => { if (!stage.inside) Roll(); })) yield return x; }
    IEnumerable<bool> Home() { stage.face = null; stage.trail = Ride.none; for (double s = 0; s < 3 && Between(aim, home) > 40; s += dt) { Roll(); Go(home, Pace * 1.8); yield return true; } }

    // ---- what is done with which toy
    static float Held(double s, double mid, double swing) => (float)(mid + swing * Math.Sin(s * 1.7));      // stays in the middle of a game while the scene moves on
    void Ramble(double speed) { Wander(ref aim, speed); Look(way); }
    int side;
    /// Whoever runs up the screen is seen from the side and not from behind. Whoever is carried looks at you.
    void Look(float to, bool carried = false) { if (side == 0 || abs(cos(to)) > 0.3f) side = cos(to) < 0 ? -1 : 1; stage.face = carried ? (side < 0 ? -2.35f : -0.8f) : sin(to) < -0.15f ? to : side < 0 ? -2.95f : -0.2f; }
    void Carried(double speed) { Wander(ref aim, speed); Look(way, true); }

    IEnumerable<IEnumerable<bool>> Program(int n)
    {
        bool odd = n % 2 == 1; yield return Fetch();
        switch (toy)
        {
            case Plaything.yarn:
                if (n % 3 == 0) { yield return Push(6, 60); yield return Take(Plaything.ball); yield return Play(5.3); yield return Drop(); }
                else if (n % 3 == 1) { yield return Lug(Carry.head, 7.5, 250, 26); yield return Drop(170); yield return Fetch(); yield return Take(Plaything.fish, 2.6f); yield return Play(2.6); yield return Drop(); }
                else { yield return Take(Plaything.yarn); yield return Play(4.4); yield return Drop(40); yield return Push(4, 40); yield return Dizzy(); }
                break;
            case Plaything.ball:
                if (odd) { yield return Lug(Carry.head, 8, 270, 34); yield return Drop(200); yield return Push(4, 330); }
                else { yield return Push(6, 240); yield return Take(Plaything.ball); yield return Play(7.2); yield return Drop(); }
                break;
            case Plaything.mouse:
                if (odd) { yield return Dizzy(); yield return Hunt(2, 0, 420, true); } else yield return Hunt(5, 0, 460, true);
                yield return Take(Plaything.mouse, 3.15f); yield return Play(1.4); yield return Drop(40); yield return Fetch(); yield return Lug(Carry.mouth, 4.5, 430); yield return Drop(60);
                break;
            case Plaything.feather:
                if (odd) { yield return Take(Plaything.feather); yield return Play(5.4); yield return Drop(); yield return Fetch(); yield return Lug(Carry.mouth, 5, 330); yield return Drop(160); }
                else { yield return Hunt(5, 58, 380); yield return Take(Plaything.feather); yield return Play(5.6); yield return Drop(); }
                break;
            case Plaything.fish:
                if (odd) { yield return Lug(Carry.mouth, 6, 450); yield return Drop(200); yield return Push(2, 340); yield return Take(Plaything.fish); yield return Play(5.4); yield return Drop(); }
                else { yield return Push(4, 330); yield return Take(Plaything.fish); yield return Play(5.4); yield return Drop(40); yield return Fetch(); yield return Lug(Carry.mouth, 4.5, 450); yield return Drop(); }
                break;
            case Plaything.laser:
                if (odd) { yield return Take(Plaything.laser); yield return Play(5.1); yield return Drop(0); yield return Dart(8); } else { yield return Dart(9); yield return Dizzy(); }
                break;
            case Plaything.butterfly:
                if (odd) { yield return Hunt(3, 56, 340, false, Ride.petals); yield return Lug(Carry.head, 7, 180, 0, Ride.petals); yield return Drop(200); }
                else { yield return Hunt(5, 60, 390, false, Ride.petals); yield return Take(Plaything.butterfly, 4.8f); yield return Play(3); yield return Drop(160); }
                break;
            case Plaything.bubbles:
                if (odd) { yield return Take(Plaything.bubbles); yield return Play(7.5); yield return Drop(); yield return Dart(4); } else { yield return Dart(8); yield return Take(Plaything.bubbles); yield return Play(5); yield return Drop(); }
                break;
            case Plaything.bone:
                if (odd) { yield return Push(4, 330); yield return Lug(Carry.mouth, 5, 480); yield return Drop(); }
                else { yield return Lug(Carry.mouth, 5.5, 480); yield return Drop(150); yield return Push(2, 330); yield return Take(Plaything.bone); yield return Play(5.1); yield return Drop(); }
                break;
            case Plaything.drone:
                yield return Hunt(odd ? 2 : 4, 64, 430); yield return Take(Plaything.drone, 3.85f); yield return Play(1); yield return Play(odd ? 8 : 4.5, () => { stage.leap = 11; Ramble(430); }, s => Held(s, 5.1, 0.55)); stage.leap = 0; yield return Drop(240);      // caught, but it is stronger
                break;
            case Plaything.slime:
                if (odd) { yield return Take(Plaything.slime); yield return Play(3.5); }
                else { yield return Hops(6); yield return Take(Plaything.slime, 3.5f); }
                yield return Play(1); yield return Ride1(7, 330); yield return Play(1.2, null, s => 6.25f + (float)s); yield return Drop(30);
                break;
            case Plaything.gamepad:
                {
                    int side = 0; double left = 0; yield return Take(Plaything.gamepad); if (odd) { yield return Play(3); }
                    yield return Play(odd ? 5 : 8, () => Grid(ref side, ref left), s => (float)(s % 4.3)); yield return Play(1.6, null, s => 4.45f + (float)s); yield return Drop(); break;
                }
            case Plaything.hoverboard:
                yield return Take(Plaything.hoverboard, 0, true); stage.trail = odd ? Ride.rainbow : Ride.none; yield return Play(odd ? 11 : 9, () => { stage.trail = odd ? Ride.rainbow : Ride.none; Ramble(odd ? 560 : 430); }); yield return Drop(60);
                break;
            case Plaything.ufo:
                if (odd) yield return Hunt(3, 74, 400); yield return Take(Plaything.ufo, odd ? 1.6f : 0); yield return Play(odd ? 2.4 : 4); yield return Play(8.5, () => Carried(260), s => Held(s, 4.75, 0.75)); yield return Play(2.4, null, s => 4.75f + (float)s); yield return Drop(0);
                break;
            case Plaything.star:
                if (odd) { yield return Hunt(4, 60, 420, false, Ride.rainbow); yield return Take(Plaything.star); } else { yield return Take(Plaything.star); yield return Orbit(7, 470); }
                yield return Play(6.5 - stage.t % 6.5f + (stage.t % 6.5f > 4.4f ? 6.5 : 0) + 0.05); yield return Drop();      // until it bursts and is born again
                break;
            case Plaything.sword:
                yield return Take(Plaything.sword); if (odd) yield return Play(3.9); yield return Cuts(odd ? 3 : 6); yield return Play(1.5, null, s => 2.55f + (float)s); yield return Drop();
                break;
            case Plaything.box:
                if (odd) { stage.skin = toy; yield return Take(Plaything.stealth); yield return Sneak(9); yield return Drop(330); yield return Do(Act.meow, 1.1); }
                else { yield return Take(Plaything.box, 0, true); yield return Play(4.2); yield return Play(6, () => Carried(400), s => (float)(s * 0.33)); yield return Play(3.8, null, s => 2 + (float)s); yield return Drop(0); }
                break;
            case Plaything.balloon:
                if (!odd) yield return Keep(7); yield return Take(Plaything.balloon); yield return Play(odd ? 10 : 6, () => Carried(190)); yield return Drop(60); if (odd) yield return Keep(3);
                break;
            case Plaything.trampoline:
                if (odd) yield return Push(2, 0); yield return Take(Plaything.trampoline, 0, true); yield return Play((odd ? 9 : 6) * 1.05 - 0.02); yield return Drop(0);
                if (!odd) { yield return Push(2, 0); yield return Take(Plaything.trampoline, 0, true); yield return Play(6 * 1.05 - 0.02); yield return Drop(0); }
                break;
            case Plaything.boombox:
                yield return Take(Plaything.boombox); yield return Play(odd ? 3.8 : 7.6); yield return Moonwalk(odd ? 6.5 : 4); yield return Play(2); yield return Drop(0);
                break;
        }
        stage.leap = 0; stage.face = Front(f.anim.heading); yield return Do(Act.meow, 0.8); yield return Home();
    }
    /// The slime sits on the head and wobbles while the character runs.
    IEnumerable<bool> Ride1(double secs, double speed)
    {
        stage.trick = null; stage.face = null; goal = Spot(); way = f.anim.heading; for (double s = 0; s < secs; s += dt) { stage.t = 5.3f + 0.9f * (float)Math.Sin(s * 1.9); Ramble(speed); Follow(); yield return true; }
        stage.trick = Plaything.slime; stage.face = Front(f.anim.heading);
    }
    /// The star circles the character while it runs, and leaves a rainbow behind.
    IEnumerable<bool> Orbit(double secs, double speed)
    {
        stage.trick = null; stage.face = null; stage.trail = Ride.rainbow; goal = Spot(); way = f.anim.heading; for (double s = 0; s < secs; s += dt) { stage.t += (float)dt; Ramble(speed); Follow(); yield return true; }
        stage.trail = Ride.none; stage.trick = Plaything.star; stage.face = Front(f.anim.heading);
    }
}

/// A toy on the screen, in a window of its own. Drag it, throw it, or click it. Screen pixels, y down.
sealed class ScreenToy : IDisposable
{
    sealed class Pane : Layer
    {
        public Action grab, away; public Pane() : base(true) { }
        protected override void WndProc(ref Message m) { if (m.Msg == 0x201) grab(); else if (m.Msg == 0x204) { away(); return; } base.WndProc(ref m); }
    }
    public readonly Plaything kind; public double x, y, vx, vy, z, S; public int shows; public bool gone, clicked, grabbed;
    /// Where the pointer is right now. The tests have one of their own.
    public static Func<Native.POINT> Where = () => { Native.GetCursorPos(out var p); return p; };
    readonly Pane win; double pressed; double turn, flat, lx, ly, ox, oy, fromX, fromY, k = 1; bool back, hidden, dragged; float t, heading = -2.2f; string drawn; double size;

    public ScreenToy(Plaything kind, double k)
    {
        this.kind = kind; this.k = k; var p = Where(); S = Native.Scale(p); x = lx = p.x; y = ly = p.y; size = Size;
        win = new Pane { grab = () => { var q = Where(); grabbed = true; dragged = false; pressed = vx = vy = 0; fromX = q.x; fromY = q.y; ox = x - q.x; oy = y - q.y; }, away = () => gone = true }; Keep(0); z = kind.Rest() * size;
    }
    /// Small characters still get toys that can be clicked.
    public double Size => kind.Loose() * Math.Max(1, 0.62 / k);
    public bool Dragged => grabbed && dragged;
    public double Now => size;
    public bool Moving => grabbed || M.hypot(vx, vy) > 3;
    public void Dispose() => win.Dispose();
    public void Hide(bool on) { if (hidden == on) return; hidden = on; win.Show(!on); }
    public Native.RECT Work { get { var i = new Native.MONITORINFO { size = 40 }; Native.GetMonitorInfo(Native.MonitorFromPoint(new Native.POINT { x = (int)x, y = (int)y }, 2), ref i); return i.work; } }
    void Keep(double bounce) { var b = Work; double r = 17 * S; if (x < b.l + r) { x = b.l + r; vx = Math.Abs(vx) * bounce; } if (x > b.r - r) { x = b.r - r; vx = -Math.Abs(vx) * bounce; } if (y < b.t + r) { y = b.t + r; vy = Math.Abs(vy) * bounce; } if (y > b.b - r) { y = b.b - r; vy = -Math.Abs(vy) * bounce; } }

    /// `show` is what the character does with it right now, or null while it lies around.
    public void Step(double dt, Native.POINT p, bool held, double k, Show show, Style s)
    {
        this.k = k; double px = (p.x - lx) / dt, py = (p.y - ly) / dt, bx = x, by = y; lx = p.x; ly = p.y;
        if (grabbed)
        {
            double moved = M.hypot(p.x - fromX, p.y - fromY); pressed += dt; dragged |= moved > 6 * S;
            if (held) { if (dragged) { vx += (px - vx) * 0.35; vy += (py - vy) * 0.35; x = p.x + ox; y = p.y + oy; } }
            else { grabbed = false; clicked = !dragged || pressed < 0.25 && moved < 18 * S; if (clicked) vx = vy = 0; double v = M.hypot(vx, vy), top = 1600 * S; if (v > top) { vx *= top / v; vy *= top / v; } double s2 = Native.Scale(p); if (!clicked && s2 != S) S = s2; }
        }
        if (show != null) { x = show.p.x * S; y = -show.p.y * S; z = show.z; turn = show.turn; flat = show.flat; back = show.back; size = show.size; heading = show.heading; t = show.clock; vx = show.v.x * S; vy = -show.v.y * S; }
        else if (!grabbed)
        {
            // A pointer that rushes past knocks it away. Somebody who wants to click it comes slowly.
            double dx = x - p.x, dy = y - z * k * S * 0.9 - p.y, d = M.hypot(dx, dy), sp = M.hypot(px, py); if (!held && d < 17 * S && sp > 1100 * S) { double n = Math.Max(d, 1), push = Math.Min(700 * S, sp * 0.45); vx = dx / n * push * 0.4 + px / sp * push; vy = dy / n * push * 0.4 + py / sp * push; }
            x += vx * dt; y += vy * dt; double f = Math.Exp(-1.5 * dt); vx *= f; vy *= f; if (M.hypot(vx, vy) < 3) vx = vy = 0; Keep(0.7);
        }
        if (show == null)
        {
            size = Size; double rest = kind.Rest() * size; z += (rest - z) * Math.Min(1, 12 * dt); if (Math.Abs(z - rest) < 0.1) z = rest; if (Math.Abs(flat) < 0.01) flat = 0; else flat *= Math.Exp(-8 * dt);
            if (kind.Rolls()) turn -= (x - bx) / (8.5 * size * k * S); else { double flatOut = kind == Plaything.sword ? Math.PI / 2 : 0; turn += (flatOut - turn) * Math.Min(1, 8 * dt); if (Math.Abs(turn - flatOut) < 0.005) turn = flatOut; } if (Math.Abs(x - bx) > 60 * dt) back = x < bx;
        }
        Paint(show, s);
    }
    /// Every picture that is shown has to be sent when the screen is far away, so nothing is shown twice. `Shown` counts them for the tests.
    public int Shown; (int x, int y, double alpha, string look) shown; (double, double, double, double, double, double, (double, bool, string, Style)) last;
    void Put(int left, int top, double alpha) { var now = (left, top, alpha, drawn); if (now.Equals(shown)) return; shown = now; Shown++; win.Present(left, top, alpha); }
    void Paint(Show show, Style s)
    {
        var now = (x, y, z, turn, flat, size, (k * S, back, Model.Accent, s)); if (show == null && now.Equals(last)) return; last = show == null ? now : default;
        double unit = S * k * size; int side = 2 * (int)Math.Ceiling(kind.Half() * S * k * Size) + 2; int left = (int)Math.Round(x) - side / 2;
        if (show != null && (show.stage.inside || size < 0.05))
        {
            // Now it is part of the character's picture. A glass pane that nobody can see stays at its place and feels the clicks.
            string glass = "glass" + side; if (drawn != glass) { drawn = glass; var c = win.Canvas(side, side); c.Clear(); using (var g = Graphics.FromImage(c.bmp)) { float r = (float)Math.Min(side / 2.0, 20 * S); g.FillEllipse(Brushes.Black, side / 2f - r, side / 2f - r, 2 * r, 2 * r); } }
            Put(left, (int)Math.Round(y - Math.Min(z, 60) * 0.9075 * k * S) - side / 2, size < 0.05 ? 0 : 1 / 255.0); return;
        }
        double mid = z / size; int top = (int)Math.Round(y - kind.Above((float)mid) * unit) - side / 2; string look = $"{t:0.000} {turn:0.000} {flat:0.000} {back} {heading:0.00} {mid:0.00} {unit:0.000} {side} {Model.Accent} {s.outline} {s.accent}";
        if (drawn != look) { drawn = look; Toys.Alone(win.Canvas(side, side), kind, t, heading, (float)mid, (float)turn, (float)flat, back, (float)unit, s); }
        Put(left, top, 1);
    }
    /// For the tests: which window it is.
    public IntPtr Handle => win.Handle;
    /// In front of the character, or behind it.
    public void Order(bool front, IntPtr cat) { if (front) win.Raise(); else win.Below(cat); }
    public void Open() { win.Show(true); win.Raise(); }
}

/// All the toys that are out, and the show that is on. Lives on the cat's thread.
sealed class Toybox
{
    readonly List<ScreenToy> all = new List<ScreenToy>(); readonly Follower f; ScreenToy with; Show show; bool front;
    /// For the menu, which is on another thread: replaced, never changed.
    public volatile Plaything[] Out = new Plaything[0];
    readonly bool seen;
    /// `seen` is false in the tests: then the windows are there, but nobody sees them.
    public Toybox(Follower f, bool seen = true) { this.f = f; this.seen = seen; }
    public Show Now => show;
    public ScreenToy Find(Plaything kind) => all.Find(x => x.kind == kind);
    public bool Busy => show != null || all.Exists(x => x.Moving);
    /// The zoom of the screen the show is on.
    public double? Scale => with?.S;
    void List() => Out = all.Select(x => x.kind).ToArray();

    /// Throws one onto the screen, or puts it away.
    public void Toggle(Plaything kind, double k)
    {
        var old = all.Find(x => x.kind == kind); if (old != null) { Away(old); return; }
        var n = new ScreenToy(kind, k); all.Add(n); List(); if (seen) n.Open(); Begin(n, true);
    }
    public void Clear() { End(); foreach (var x in all) x.Dispose(); all.Clear(); List(); }
    void Away(ScreenToy x) { if (x == with) End(); x.Dispose(); all.Remove(x); List(); }
    public void End() { show = null; with = null; f.stage = null; }

    void Begin(ScreenToy x, bool thrown)
    {
        End(); double S = x.S; f.Zoom(S); with = x; var w = x.Work; var area = new V4((float)(w.l / S), (float)(-w.b / S), (float)(w.r / S), (float)(-w.t / S)); var v = new P2();
        // Towards the middle of the screen, because the menu is in a corner.
        if (thrown) { double dx = (w.l + w.r) / 2.0 - x.x, dy = (w.t + w.b) / 2.0 - x.y, d = Math.Max(1, M.hypot(dx, dy)), fast = Math.Max(420, Math.Min(1500, d / S * 1.1)) * M.random(0.8, 1.15), a = M.random(-0.3, 0.3); dx /= d; dy /= d; v = new P2((dx * Math.Cos(a) - dy * Math.Sin(a)) * fast, -(dx * Math.Sin(a) + dy * Math.Cos(a)) * fast); }
        show = new Show(x.kind, f, area, new P2(x.x / S, -x.y / S), v, thrown ? 20 : x.z, x.Now, x.Size, x.shows++); f.stage = show.stage;
    }
    /// Before the follower moves: what it should run after. Null leaves it with the mouse.
    public MouseSample? Direct(double dt, P2 mouse, bool away)
    {
        foreach (var x in all.ToArray())
        {
            if (x.gone) { Away(x); continue; }
            if (x.clicked) { x.clicked = false; if (!away) Begin(x, false); }
        }
        if (show != null && (away || with.Dragged)) End();
        if (show == null) return null;
        show.Step(dt, mouse); if (show.over) { End(); return null; }
        return new MouseSample { p = show.aim };
    }
    /// After the character was drawn. `raised`: it has just been put on top of everything.
    public void Step(double dt, Native.POINT at, bool held, double k, Style s, IntPtr cat, bool hide, bool raised)
    {
        foreach (var x in all) { x.Hide(hide); x.Step(dt, at, held, k, x == with ? show : null, s); }
        // What stands nearer to you is in front. Toys that lie around stay behind, so that nothing covers the character.
        bool near = show != null && !show.stage.inside && show.p.y < f.pos.y; if (raised || near != front) { front = near; foreach (var x in all) x.Order(x == with && near, cat); }
    }
}
