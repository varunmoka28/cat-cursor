using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Threading;

/// The Mac app's checks, plus a few that only make sense on Windows. A scripted mouse is used, so the real pointer never moves.
static class SelfTest
{
    static readonly StringBuilder log = new StringBuilder(); static bool ok = true;
    static void Check(string n, bool b, object note = null) { log.AppendLine((b ? "PASS " : "FAIL ") + n + "  " + note); ok &= b; }
    static MouseSample At(double x, double y) => new MouseSample { p = new P2(x, y) };
    static HashSet<Act> Go(double secs, Follower f, Func<double, int, MouseSample> g) { var s = new HashSet<Act>(); for (int i = 0; i < (int)(secs * 60); i++) { f.step(1 / 60.0, g(i / 60.0, i)); s.Add(f.anim.act); } return s; }
    static Follower Fresh() { var f = new Follower { size = 0.72 }; f.jump(new P2(500, 500)); Go(1.5, f, (t, i) => At(500, 500)); return f; }
    static List<Act> Cues(double secs, Func<double, int, MouseSample> g) { var f = Fresh(); var l = new List<Act>(); for (int i = 0; i < (int)(secs * 60); i++) { f.step(1 / 60.0, g(i / 60.0, i)); if (f.cue is Act a) l.Add(a); } return l; }

    public static bool Logic(string path)
    {
        var mon = new Native.RECT { l = 0, t = 0, r = 1920, b = 1080 };
        Check("a full-screen window covers the display", Fullscreen.Covers(new Native.RECT { l = 0, t = 0, r = 1920, b = 1080 }, mon));
        Check("a maximized window above the taskbar is not full screen", !Fullscreen.Covers(new Native.RECT { l = 0, t = 0, r = 1920, b = 1040 }, mon));
        Check("auto-pause reacts to battery and long idle", SystemState.ShouldPause(true, 0, true, true) && !SystemState.ShouldPause(false, 60, true, true) && SystemState.ShouldPause(false, SystemState.IdleSeconds + 1, true, true) && !SystemState.ShouldPause(true, 999, false, false) && !SystemState.ShouldPause(false, 999, true, false));
        bool stateReadable = true; try { SystemState.OnBattery(); SystemState.SystemQuietActive(); } catch { stateReadable = false; }
        Check("system status is readable", stateReadable);
        var bubble = new Animator { heading = -2.3f }; bubble.play(Act.meow); bubble.seek(0.15f);
        byte[] Pixels(Surface x) { var p = new byte[x.w * x.h * 4]; Marshal.Copy(x.bits, p, 0, p.Length); return p; }
        using (var full = new Surface(240, 220)) using (var bare = new Surface(240, 220))
        {
            Still.Live(full, bubble, Style.Builtins[0], 1f); Still.Live(bare, bubble, Style.Builtins[0], 1f, fx: false);
            var a = Pixels(full); var b = Pixels(bare); int diff = 0, solid = 0;
            for (int i = 0; i < a.Length; i += 4) { if (a[i] != b[i] || a[i + 1] != b[i + 1] || a[i + 2] != b[i + 2] || a[i + 3] != b[i + 3]) diff++; if (b[i + 3] > 0) solid++; }
            Check("quiet hides effects and keeps the character", diff > 0 && solid > 1000, $"diff {diff}, cat {solid}");
        }
        var f = Fresh(); Check("settles to idle", f.anim.act == Act.idle, f.anim.act);
        var paw = Rig.ProjectGround(M.cos(f.anim.heading) * 33, M.sin(f.anim.heading) * 33);
        Check("paws rest on the pointer", M.hypot(f.pos.x + paw.x * 0.72 - 500, f.pos.y + paw.y * 0.72 - 501) < 2);
        foreach (var (n, x, y) in new[] { ("right", 900.0, 500.0), ("left", 100, 500), ("up", 500, 900), ("down", 500, 100) }) { f = Fresh(); var r = Go(0.6, f, (t, i) => At(x, y)); Check("runs " + n, r.Contains(Act.run)); Check("catches up " + n, M.hypot(f.pos.x - x, f.pos.y - y) < 45, f.gap); }
        foreach (var (n, a) in new[] { ("right", 0f), ("left", M.PI), ("up", M.PI / 2), ("down", -M.PI / 2) }) foreach (var v in new[] { 60.0, 150, 400 })
            { f = Fresh(); Go(1, f, (t, i) => At(500 + Math.Cos(a) * v * t, 500 + Math.Sin(a) * v * t)); Check($"faces {n} when going {n} at {v}", M.abs(M.wrapAngle(f.anim.heading - a)) < 0.3f, f.anim.heading); }
        f = Fresh(); float worst = 0; Go(20, f, (t, i) =>
        {
            var m = At(500 + 380 * Math.Sin(t * 3.1) * Math.Cos(t * 1.7), 500 + 300 * Math.Sin(t * 2.3)); m.leftClicks = i % 47 == 0 ? 1 : 0; m.scroll = i % 200 < 30 ? 6 : 0;
            var p = f.anim.pose; worst = new[] { worst, p.head.Length, p.hip.Length, p.chest.Length, p.fl.Length }.Max(); if (float.IsNaN(worst)) worst = 999; return m;
        }); Check("body holds together", worst < 95, worst);
        f = Fresh(); for (int i = 0; i < 40; i++) { var m = At(900, 500); m.leftClicks = 1; f.step(0.5, m); } Check("survives a slow computer", f.anim.pose.head.Length < 95);
        foreach (var away in new[] { 40.0, 200 })
        {
            var spot = new P2(); double Apart() { var g = Rig.ProjectGround(M.cos(f.anim.heading) * 33, M.sin(f.anim.heading) * 33); return M.hypot(f.pos.x + g.x * 0.72 - spot.x, f.pos.y + g.y * 0.72 - 1 - spot.y); }
            foreach (var (n, dx, dy) in new[] { ("right", 1, 0), ("left", -1, 0), ("up", 0, 1), ("down", 0, -1) })
            {
                f = Fresh(); f.distance = away; spot = new P2(500 + 400 * dx, 500 + 400 * dy); Go(1, f, (t, i) => At(500 + 400 * dx * t, 500 + 400 * dy * t)); Check($"looks at the pointer going {n}, {away} away", M.abs(M.wrapAngle(f.anim.heading - (float)Math.Atan2(dy, dx))) < 0.3f, f.anim.heading);
                Go(2, f, (t, i) => At(spot.x, spot.y)); Check($"rests {away} away after going {n}", Math.Abs(Apart() - away) < 2 && f.anim.act == Act.idle && f.pos.y - spot.y < 20, $"{Apart():0.0} {f.anim.act}");
            }
            var from = f.pos; double most = 0; Go(0.3, f, (t, i) => { most = Math.Max(most, M.hypot(f.pos.x - from.x, f.pos.y - from.y)); return At(spot.x + 8 * Math.Sin(t * 20), spot.y); }); Check($"small moves don't swing it around, {away} away", most < 20, most);
            Go(60, f, (t, i) => At(spot.x, spot.y)); Check($"sleeps {away} away", f.anim.act == Act.sleep, f.anim.act); Check($"wakes {away} away", Go(0.3, f, (t, i) => At(spot.x + 30, spot.y)).Contains(Act.wake));
        }
        f = Fresh(); Check("slow move walks", Go(1, f, (t, i) => At(500 + 90 * t, 500)).Contains(Act.walk));
        bool Does(double secs, Act a, Action<int, Box> c) { f = Fresh(); return Go(secs, f, (t, i) => Still500(c, i)).Contains(a); }
        Check("left click", Does(0.1, Act.leftPaw, (i, b) => b.m.leftClicks = i == 2 ? 1 : 0)); Check("right click", Does(0.1, Act.rightPaw, (i, b) => b.m.rightClicks = i == 2 ? 1 : 0)); Check("middle click", Does(0.1, Act.bothPaws, (i, b) => b.m.otherClicks = i == 2 ? 1 : 0));
        f = Fresh(); Check("drag", Go(0.5, f, (t, i) => { var m = At(500 + 100 * t, 500); m.left = true; m.leftClicks = i == 0 ? 1 : 0; return m; }).Contains(Act.drag));
        Go(1, f, (t, i) => At(550, 500)); Check("drag ends", f.anim.act == Act.idle, f.anim.act);
        Check("scroll rolls", Does(0.4, Act.roll, (i, b) => b.m.scroll = 4)); Go(1, f, (t, i) => At(500, 500)); Check("roll ends", f.anim.act == Act.idle, f.anim.act);
        Check("volume talks", Does(0.1, Act.meow, (i, b) => b.m.volume = i == 1 ? 0.5f : (float?)null)); Check("busy waits", Does(0.2, Act.loading, (i, b) => b.m.busy = true));
        f = Fresh(); var s = Go(1.6, f, (t, i) => At(500 + 35 * Math.Sin(t * 2 * Math.PI * 3), 500)); Check("gentle shake purrs", s.Contains(Act.purr) && !s.Contains(Act.fall));
        f = Fresh(); s = Go(1.6, f, (t, i) => At(500 + 150 * Math.Sin(t * 2 * Math.PI * 4), 500)); Check("hard shake falls", s.Contains(Act.fall) && !s.Contains(Act.purr));
        foreach (var (n, wide, fast, a) in new[] { ("spinning", 150.0, 4.0, Act.fall), ("purring", 35.0, 3.0, Act.purr) })
        {
            f = Fresh(); for (int i = 0; i < 200 && f.anim.act != a; i++) f.step(1 / 60.0, At(500 + wide * Math.Sin(i / 60.0 * 2 * Math.PI * fast), 500));
            int stalls = 0, busy = 0; double far = 0; for (int i = 0; i < 100; i++) { double q = i / 60.0 * 2.2; var p = f.pos; f.step(1 / 60.0, At(500 + 400 * Math.Sin(q), 900 - 400 * Math.Cos(q))); if (f.anim.act == a) busy++; if (i > 30) { far = Math.Max(far, f.gap); if (M.hypot(f.pos.x - p.x, f.pos.y - p.y) < 2) stalls++; } }
            Check("glides along while " + n, stalls == 0 && busy == 100 && far < 260, $"{stalls} stalls, {busy} frames, {far:0} away");
        }
        f = Fresh(); s = Go(60, f, (t, i) => At(500, 500)); Check("sits, then sleeps", s.Contains(Act.sit) && f.anim.act == Act.sleep); Check("wakes", Go(0.3, f, (t, i) => At(530, 500)).Contains(Act.wake));
        f = Fresh(); f.allowSleep = false; Check("no nap when off", !Go(60, f, (t, i) => At(500, 500)).Contains(Act.sleep));
        Follower Left(Plaything toy) { var q = Fresh(); q.toy = toy; return q; }
        f = Left(Plaything.yarn); Check("does not play too soon", !Go(8, f, (t, i) => At(500, 500)).Contains(Act.play)); s = Go(40, f, (t, i) => At(500, 500));
        Check("plays when left alone, with breaks", s.Contains(Act.play) && s.Contains(Act.sit) && !s.Contains(Act.sleep)); Go(40, f, (t, i) => At(500, 500)); Check("sleeps after playing", f.anim.act == Act.sleep);
        f = Left(Plaything.fish); Check("plays nothing while you type", !Go(60, f, (t, i) => { var m = At(500, 500); m.typed = i % 60 == 0; return m; }).Contains(Act.play));
        foreach (var toy in Toys.Real)
        {
            f = Left(toy); Go(18, f, (t, i) => At(500, 500)); Check("plays with " + toy, f.anim.act == Act.play && f.anim.toy == toy && f.anim.toyShow > 0.95f);
            float jump = 0, body = 0; var old = toy.At(0).p; for (int i = 1; i < 3000; i++) { var here = toy.At(i / 120f).p; jump = Math.Max(jump, (here - old).Length); old = here; }
            var a = new Animator { toys = toy }; a.play(Act.play); for (int i = 0; i < 1500; i++) { a.step(1 / 60f); body = new[] { body, a.pose.head.Length, a.pose.fl.Length, a.pose.hl.Length }.Max(); }
            Check(toy + " moves smoothly", jump < 5 && body < 95, jump + " " + body);
            Go(0.1, f, (t, i) => At(560, 500)); Check("drops the " + toy + " when the mouse moves", f.anim.act != Act.play); Go(0.4, f, (t, i) => At(560, 500)); Check("and it is gone", f.anim.toyShow < 0.02f);
        }
        // On the screen: every program of every toy, with a middle, a big and a small character.
        var shows = Toys.Thrown.SelectMany(x => Enumerable.Range(0, Rehearsal.Programs(x)).Select(n => (toy: x, n))).ToArray(); var said = new string[shows.Length];
        System.Threading.Tasks.Parallel.For(0, shows.Length, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 4 }, i => { var (x, n) = shows[i]; said[i] = Rehearsal.Run(x, n, 0.72) + Rehearsal.Run(x, n, 1.5) + Rehearsal.Run(x, n, 0.36, null, 1 / 30.0); });
        for (int i = 0; i < shows.Length; i++) Check($"plays on the screen with {shows[i].toy}, program {shows[i].n + 1}", said[i] == "", said[i]);
        Check("the settings only offer the toys for quiet moments", Toys.Read("box") == Plaything.yarn && Toys.Read("sword") == Plaything.sword && Toys.Read("any") == Plaything.any && Toys.Read("none") == Plaything.none);
        Hands();
        // Getting around. The same trip with every ride: 700 points away, and the mouse stands still there.
        foreach (Ride ride in Enum.GetValues(typeof(Ride)))
        {
            f = Fresh(); f.ride = ride; f.jump(new P2(500, 500)); Go(0.5, f, (t, i) => At(520, 520)); double there = 9, most = 0; int ends = 0; bool carried = false, bent = false, bad = false; P2 here = f.pos, gate = f.pos;
            for (int i = 0; i < 360; i++)
            {
                f.step(1 / 120.0, At(1200, 700)); double t = i / 120.0, step = M.hypot(f.pos.x - here.x, f.pos.y - here.y); if (f.left is P2 l) { ends++; gate = l; } if (f.came is P2) ends++; else most = Math.Max(most, step); if (f.hop.Busy && f.hop.t < Hop.Out(f.hop.ride)) bad |= M.hypot(f.pos.x - gate.x, f.pos.y - gate.y) > 0.01;
                here = f.pos; carried |= f.anim.rideShow > 0.9f; bent |= f.anim.warp.x < -0.5f; if (there == 9 && f.gap < 60) there = t; var w = f.anim.warp; bad |= float.IsNaN(w.x + w.y + w.z + w.w) || f.anim.pose.head.Length > 95 || w.x < -1 || w.w > 1;
            }
            bool jumps = f.anim.ride.Jumps(); Check(ride + " gets there", there < 1 && !bad && f.anim.rideShow == 0 && !f.hop.Busy && f.anim.warp.x == 0, $"after {there:0.00} s"); if (ride != Ride.any) Check(ride + (jumps ? " leaves here and comes out there" : ride.Vehicle() ? " carries it and is put away" : " runs on its own paws"), carried == ride.Vehicle() && bent == jumps && ends == (jumps ? 2 : 0), $"{ends} ends");
            Go(0.3, f, (t, i) => At(1206, 702)); Check(ride + " stays away for a small step", f.anim.rideShow == 0 && !f.hop.Busy);
        }
        f = Fresh(); f.ride = Ride.any; var ridden = new HashSet<Ride>(); for (int n = 0; n < 40; n++) { Go(0.8, f, (t, i) => At(n % 2 == 0 ? 1300 : 300, 500)); ridden.Add(f.anim.ride); Go(2, f, (t, i) => At(n % 2 == 0 ? 1300 : 300, 500)); } Check("a surprise is something else every time", ridden.Count > 5 && !ridden.Contains(Ride.any) && !ridden.Contains(Ride.none), ridden.Count);
        f = Fresh(); f.ride = Ride.rocket; Go(0.5, f, (t, i) => At(500 + 1400 * t, 500)); f.ride = Ride.none; Go(1, f, (t, i) => At(1200, 500)); Check("turned off, the ride goes away", f.anim.rideShow == 0 && f.anim.ride == Ride.none);
        f = Left(Plaything.none); Check("no toy, no play", !Go(39, f, (t, i) => At(500, 500)).Contains(Act.play)); f = Left(Plaything.any); Go(18, f, (t, i) => At(500, 500)); Check("surprise picks a real toy", Toys.Real.Contains(f.anim.toy) && f.anim.act == Act.play);
        Check("one sound per click", Cues(1, (t, i) => Still500((n, b) => b.m.leftClicks = n == 2 ? 1 : 0, i)).SequenceEqual(new[] { Act.leftPaw })); Check("one sound per scroll", Cues(1, (t, i) => Still500((n, b) => b.m.scroll = 4, i)).SequenceEqual(new[] { Act.roll }));
        Check("one sound per volume change", Cues(1, (t, i) => Still500((n, b) => b.m.volume = n == 1 ? 0.5f : (float?)null, i)).SequenceEqual(new[] { Act.meow }));
        Check("hard shake sounds once", Cues(1.6, (t, i) => At(500 + 150 * Math.Sin(t * 2 * Math.PI * 4), 500)).SequenceEqual(new[] { Act.fall })); Check("moving and resting are silent", Cues(60, (t, i) => At(500 + Math.Min(400, 300 * t), 500)).Count == 0);
        var broken = Sounds.Broken(); Check("every sound is there", broken.Length == 0, string.Join(" ", broken));
        var fams = new[] { "tap", "tap2", "roll", "purr", "fall" }.Concat(Enum.GetNames(typeof(Animal)).Select(a => "voice-" + a)).ToArray();
        bool noRepeat = true, allVariants = true;
        foreach (var fam in fams) { string prev = null; var all = new HashSet<string>(); for (int i = 0; i < 40; i++) { var n = Sounds.Pick(fam); if (n == prev) noRepeat = false; prev = n; all.Add(n); } if (all.Count != Sounds.Families[fam].Length) allVariants = false; }
        Check("sound variants never repeat twice in a row", noRepeat && allVariants, string.Join(" ", fams.Select(f => f + ":" + Sounds.Families[f].Length)));
        bool onlyEnabled = true; for (int i = 0; i < 30; i++) { var n = Sounds.Pick("tap", new[] { "tap", "tap-3" }); if (n == "tap-2") onlyEnabled = false; }
        Check("disabled variants are left out", onlyEnabled);
        f = Fresh(); Go(0.6, f, (t, i) => At(900, 500)); Go(1.5, f, (t, i) => At(900, 500)); Check("turns back to face you", M.abs(M.wrapAngle(f.anim.heading + 0.8f)) < 0.1f, f.anim.heading);
        var js = new System.Web.Script.Serialization.JavaScriptSerializer(); int lost = 0;
        for (int i = 0; i < 200; i++) { var r = Style.Surprise(); if (Style.FromJson(js.Deserialize<Dictionary<string, object>>(js.Serialize(r.ToJson()))).Key != r.Key) lost++; } Check("styles survive saving", lost == 0, lost);
        var mac = Style.FromJson(js.Deserialize<Dictionary<string, object>>("{\"id\":\"X\",\"name\":\"From a Mac\",\"animal\":\"fox\",\"pattern\":2,\"accessory\":\"bow\",\"fluff\":2.4000000953674316,\"nose\":true,\"emoji\":\"\U0001F438\"}")); Check("opens a style made on a Mac", mac.animal == Animal.fox && mac.pattern == Pattern.tuxedo && mac.accessory == Accessory.bow && mac.nose);
<<<<<<< HEAD
        var a1 = new Model(); a1.set.sounds = false; a1.set.soundVolume = 0.3; a1.set.quietFullscreen = false; a1.set.quietSystem = false; a1.set.pauseBattery = false; a1.set.pauseIdle = false; a1.Select("marmalade"); a1.Edit(x => x.fur = "3366FF"); a1.Edit(x => x.name = "Blue"); Check("editing a built-in makes one copy", a1.custom.Count == 1 && a1.Current.name == "Blue" && Style.Builtins[1].fur == "F08C2E");
        a1.Save(); var b1 = new Model(); Check("settings and styles survive a restart", b1.custom.Count == 1 && b1.Current.Key == a1.Current.Key && !b1.set.sounds && b1.set.soundVolume == 0.3 && !b1.set.quietFullscreen && !b1.set.quietSystem && !b1.set.pauseBattery && !b1.set.pauseIdle); b1.Remove(b1.Current); Check("delete falls back to Midnight", b1.custom.Count == 0 && b1.Current.id == "midnight"); b1.Save();
        byte[] MakeWav()
        {
            using (var ms = new MemoryStream())
            {
                using (var w = new BinaryWriter(ms, Encoding.ASCII, true))
                {
                    int n = 4800, data = n * 2;
                    w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + data); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(48000); w.Write(96000); w.Write((short)2); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(data);
                    for (int i = 0; i < n; i++) w.Write((short)(Math.Sin(i * 0.2) * 4000));
                }
                return ms.ToArray();
            }
        }
        string goodWav = Path.Combine(Store.Folder, "my-sound.wav"), badWav = Path.Combine(Store.Folder, "not-a-sound.wav"); File.WriteAllBytes(goodWav, MakeWav()); File.WriteAllBytes(badWav, Encoding.ASCII.GetBytes("not a wav"));
        var sm = new Model(); sm.set.sounds = false; sm.SetSoundEnabled("roll", false); sm.SetVariantEnabled("voice-cat-3", false); sm.UseSound("voice-cat-2", goodWav);
        bool refused = false; try { sm.UseSound("tap-2", badWav); } catch (InvalidDataException) { refused = true; }
        Check("refuses a file that is not a 16-bit WAV", refused);
        sm.Save(); var sm2 = new Model();
        Check("own sound and disabled sounds survive a restart", !sm2.SoundEnabled("roll") && sm2.SoundEnabled("tap") && !sm2.VariantEnabled("voice-cat-3") && sm2.VariantEnabled("voice-cat-2") && sm2.CustomSoundPath("voice-cat-2") != null && File.Exists(sm2.CustomSoundPath("voice-cat-2")));
        Check("my own sound can be loaded", Sounds.ValidFile(sm2.CustomSoundPath("voice-cat-2")));
        sm2.ClearSound("voice-cat-2"); sm2.SetSoundEnabled("roll", true); sm2.SetVariantEnabled("voice-cat-3", true); sm2.Save(); var sm3 = new Model();
        Check("default sounds can be restored", sm3.SoundEnabled("roll") && sm3.VariantEnabled("voice-cat-3") && sm3.CustomSoundPath("voice-cat-2") == null);
        var en = Lang.English.texts; var ids = Lang.All.Where(l => l.file == null).Select(l => l.id).ToArray(); Check("ships five languages", new[] { "en", "zh-Hans", "fr", "ja", "es" }.All(ids.Contains), string.Join(" ", ids));
=======
        var a1 = new Model(); a1.set.sounds = false; a1.set.soundVolume = 0.3; a1.set.distance = 80; a1.set.powers = PowerLevel.light; a1.set.hideFull = false; a1.Select("marmalade"); a1.Edit(x => x.fur = "3366FF"); a1.Edit(x => x.name = "Blue"); Check("editing a built-in makes one copy", a1.custom.Count == 1 && a1.Current.name == "Blue" && Style.Builtins[1].fur == "F08C2E");
        a1.Save(); var b1 = new Model(); Check("settings and styles survive a restart", b1.custom.Count == 1 && b1.Current.Key == a1.Current.Key && !b1.set.sounds && b1.set.soundVolume == 0.3 && b1.set.distance == 80 && b1.set.powers == PowerLevel.light && !b1.set.hideFull); b1.Remove(b1.Current); Check("delete falls back to Midnight", b1.custom.Count == 0 && b1.Current.id == "midnight"); b1.Save();
        var en = Lang.English.texts; var ids = Lang.All.Where(l => l.file == null).Select(l => l.id).ToArray(); Check("ships six languages", new[] { "en", "zh-Hans", "fr", "ja", "es", "vi" }.All(ids.Contains), string.Join(" ", ids));
>>>>>>> adi/main
        foreach (var l in Lang.All.Where(l => l.file == null && l.id != "en")) { var gone = en.Keys.Where(k => Language.Base(k) == k && !l.texts.ContainsKey(k)).ToArray(); Check(l.code + " is complete", gone.Length == 0, string.Join(" ", gone)); }
        var need = Enum.GetNames(typeof(Act)).Select(x => "move." + x).Concat(new[] { Plaything.none, Plaything.any }.Concat(Toys.Thrown).Select(x => "toy." + x)).Concat(Enum.GetNames(typeof(Animal)).Select(x => "animal." + x)).Concat(Theatre.All.Select(x => "stunt." + x)).Concat(Theatre.Mixes.Select(x => "stunt.mix." + x)).Concat(Enum.GetNames(typeof(Dish)).Select(x => "dish." + x)).Concat(Enum.GetNames(typeof(Pattern)).Select(x => "pattern." + x)).Concat(Enum.GetNames(typeof(Accessory)).Select(x => "wear." + x)).Concat(Enum.GetNames(typeof(Hat)).Select(x => "hat." + x)).Concat(Enum.GetNames(typeof(Power)).Select(x => "power." + x)).Concat(Enum.GetNames(typeof(PowerLevel)).Select(x => "level." + x)).Concat(Style.Builtins.Select(x => "style." + x.id)).Concat(Costume.All.Select(x => "set." + x.id)).Concat(Enum.GetNames(typeof(Genre)).Select(x => "genre." + x)).Concat(Enum.GetNames(typeof(Ride)).Select(x => "ride." + x)).Concat(Enum.GetNames(typeof(FlockForm)).Select(x => "flock.form." + x)).Concat(Enum.GetNames(typeof(FlockColour)).Select(x => "flock.colour." + x)).Where(k => !en.ContainsKey(k)).ToArray(); Check("every move and style has a text", need.Length == 0, string.Join(" ", need));
        Lang.Use("en"); Check("English stays as it was", Style.Builtins.All(x => x.Title == x.name && x.Says == x.word) && Lang.L("menu.off") == "Turn off" && Lang.L("cursor.login") == "Open when I sign in");
        string Finds(params string[] w) => Lang.Match(w)?.id;
        Check("follows the computer", Finds("fr-CA") == "fr" && Finds("zh-CN") == "zh-Hans" && Finds("es-MX") == "es" && Finds("ja") == "ja" && Finds("vi-VN") == "vi" && Finds("xx", "ja-JP") == "ja" && Finds("en-GB", "fr") == "en" && Finds("") == null); Check("Traditional Chinese readers don't get Simplified", Finds("zh-Hant-TW") == null && Finds("zh-HK") == null);
        Lang.Use("fr"); var own = Style.Builtins[8].Copy(); string was = own.Title; own.id = "X"; own.word = "Hello"; Check("built-in styles are translated, own names and words are not", was == "Ours" && own.Title == "Bear" && own.Says == "Hello" && Style.Builtins[8].Says == "GROAR !");
        Check("a copy of a copy keeps its name", Model.CopyName("Ours") == "Ours à moi" && Model.CopyName("Ours à moi") == "Ours à moi"); Check("fills in words", Lang.L("delete.ask", "name", "{name} $1") == "Supprimer « {name} $1 » ?");
        Language Read(string t) { try { return new Language(t, "t", null, en); } catch (Language.Problem) { return null; } }
        var bits = Read("{\"language\":\"Test\",\"code\":\"xx\",\"texts\":{\"tab.style\":\"Look\",\"delete.ask\":\"Gone?\",\"nonsense\":\"x\",\"tab.cursor\":5,\"edit.nose\":\" \"}}"); Check("keeps only the good lines of a file", bits != null && bits.texts.Count == 1 && bits.texts["tab.style"] == "Look");
        Check("refuses broken files", Read("{") == null && Read("[]") == null && Read("{\"texts\":{\"tab.style\":\"x\"}}") == null && Read("{\"language\":\"A\",\"texts\":{}}") == null); Check("the file to translate opens again", Read(Lang.Template())?.texts.Count == en.Count && Lang.Template().Contains("My language"));
        string mineFile = Path.Combine(Store.Folder, "in.txt"); File.WriteAllText(mineFile, "{\"language\":\"Nederlands\",\"code\":\"nl\",\"author\":\"../../An na\",\"texts\":{\"tab.style\":\"Stijl\"}}"); var nl = Lang.Add(mineFile); int had = Lang.All.Count; Lang.Add(mineFile);
        b1.Speak(nl.id); Check("somebody's own language works", Lang.L("tab.style") == "Stijl" && Lang.L("tab.cursor") == "Cursor" && Finds("nl-BE") == nl.id, nl.id); Check("its file stays in its folder", Path.GetFullPath(Path.GetDirectoryName(nl.file)) == Path.GetFullPath(Lang.Folder)); Check("adding it again replaces it", Lang.All.Count == had);
        b1.Save(); Lang.Use("en"); var again = new Model(); Check("the language is remembered", again.set.language == nl.id && Lang.Now.id == nl.id); Lang.Remove(nl); again.Speak(""); Check("a language can be removed", Lang.All.Count == had - 1 && Lang.Now.file == null); again.Speak("en"); again.Save();
        const string run = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run"; var mine = Microsoft.Win32.Registry.GetValue(run, "Cat Cursor", null);       // the user's own choice is put back
        b1.AtLogin = true; bool on = b1.AtLogin; b1.AtLogin = false; Check("opens at sign-in, and can be turned off", on && !b1.AtLogin); if (mine != null) Microsoft.Win32.Registry.SetValue(run, "Cat Cursor", mine);
        var aged = js.Deserialize<Settings>("{\"selected\":\"fox\",\"size\":90}"); Check("settings from an older version still open", aged.selected == "fox" && aged.powers == PowerLevel.auto && aged.distance == 0 && aged.hideFull && aged.language == "" && Toys.Read(aged.toy) == Plaything.yarn && Rides.Read(aged.ride) == Ride.none); var dim = new Model(); dim.set.powers = PowerLevel.off; Check("a ride is seen with the powers off", dim.Level == PowerLevel.off && dim.RideLevel != PowerLevel.off); dim.set.powers = PowerLevel.light; Check("and lighter with light powers", dim.RideLevel == PowerLevel.light); Check("an unknown ride is none", Rides.Read("submarine") == Ride.none && Rides.Read(null) == Ride.none);
        Check("automatic powers", Model.LevelFor(PowerLevel.auto, true) == PowerLevel.light && Model.LevelFor(PowerLevel.auto, false) == PowerLevel.full && Model.LevelFor(PowerLevel.full, true) == PowerLevel.full && Model.LevelFor(PowerLevel.off, false) == PowerLevel.off);
        Colours(); Heroes(js); Outfits(js); Names(); Shows(); Creatures(); Levels(); PointerTests(); FullScreen();
        Flocks(); Halves(); Cards(); File.WriteAllText(path, log.ToString()); return ok;
    }

    /// Every graphics card of this computer, the processor, and one that isn't there. All of them draw the same cat, and a picture larger than one piece is whole.
    static void Cards()
    {
        var cards = Renderer.Cards(); Check("every card is listed once", cards.Distinct().Count() == cards.Count && cards.All(x => x != "" && !x.Contains("Basic Render")), string.Join(", ", cards)); int[] first = null;
        foreach (var card in new[] { "", Renderer.Processor, "a card that was taken out", "" }.Concat(cards).Concat(new[] { "" }))
        {
            Renderer.Choose(card); int[] now; using (var b = Still.Thumb(Style.Builtins[0], 96)) now = Enumerable.Range(0, b.Width * b.Height).Select(i => (int)b.GetPixel(i % b.Width, i / b.Width).A).ToArray(); first = first ?? now;
            double off = now.Zip(first, (x, y) => Math.Abs(x - y)).Average(); Check($"draws with '{card}'", now.Max() > 200 && off < 1 && (card != Renderer.Processor || Renderer.Shared.Software), $"{off:0.000}, software drawing: {Renderer.Shared.Software}");
        }
        using (var to = new Surface(2300, 1100))
        {
            Spark Dot(float x, float y) => new Spark { ab = new V4(x, y, x, y), color = new V4(1, 1, 1, 1), shape = new V4(6, 6, 1, 0) }; var spots = new[] { (10, 10), (1023, 500), (1024, 1023), (1025, 1025), (2047, 1030), (2290, 1090), (1500, 40) };
            to.Clear(); Renderer.Shared.Draw(spots.Select(p => Dot(p.Item1 + 0.5f, 1100 - p.Item2 - 0.5f)).ToList(), to, 2300, 1100, new V4(0, 0, 2300, 1100)); Native.GdiFlush();
            Check("sparks land where they belong on a large picture", spots.All(p => to.bmp.GetPixel(p.Item1, p.Item2).A > 100) && to.bmp.GetPixel(600, 600).A == 0 && to.bmp.GetPixel(1024, 300).A == 0, string.Join(" ", spots.Select(p => to.bmp.GetPixel(p.Item1, p.Item2).A)));
        }
    }

    /// The cat and its window, tied together as they are when they are two processes.
    static void Halves()
    {
        var todo = new System.Collections.Concurrent.ConcurrentQueue<Action>(); bool Until(Func<bool> f) => SpinWait.SpinUntil(() => { while (todo.TryDequeue(out var a)) a(); return f(); }, 5000);
        var cat = new Model(); cat.set.sounds = false; foreach (var x in cat.custom.ToList()) cat.Remove(x); cat.Select("fox"); cat.Edit(x => x.name = "F\u00FCchslein \u732B\n2"); cat.set.Look("katana", l => l.tilt = 30); cat.set.powers = PowerLevel.light; cat.Save();
        var window = new Model(true); string file = Path.Combine(Store.Folder, "settings.json");
        using (var a1 = new System.IO.Pipes.AnonymousPipeServerStream()) using (var a2 = new System.IO.Pipes.AnonymousPipeClientStream(System.IO.Pipes.PipeDirection.In, a1.ClientSafePipeHandle))
        using (var b1 = new System.IO.Pipes.AnonymousPipeServerStream()) using (var b2 = new System.IO.Pipes.AnonymousPipeClientStream(System.IO.Pipes.PipeDirection.In, b1.ClientSafePipeHandle))
        {
            var plain = new UTF8Encoding(false); bool Same() { var p = cat.State(); var q = window.State(); return p.All(x => q[x.Key] == x.Value); }
            var here = cat.link = new Link(cat, new StreamReader(b2, plain), new StreamWriter(a1, plain), todo.Enqueue); var there = new Link(window, new StreamReader(a2, plain), new StreamWriter(b1, plain), todo.Enqueue);
            here.Send(); Check("the window is told everything", there.First() && Same() && window.Current.Key == cat.Current.Key && window.set.powers == PowerLevel.light && window.set.LookOf("katana").tilt == 30); window.link = there; here.Start(); there.Start();
            var held = cat.set; int changed = 0, toggled = 0, spoke = 0; cat.Changed += () => changed++; cat.Toggled += () => toggled++; cat.Spoke += () => spoke++; string said = null; bool ended = false; here.Said += w => said = w; here.Ended += () => ended = true;
            for (int i = 40; i <= 120; i++) { window.set.size = i; window.SaveSoon(); } Check("a slider moves the cat", Until(() => cat.set.size == 120) && cat.set == held && changed == 0);
            window.set.opacity = 0.5; window.SaveSoon(); cat.Toggle(!cat.set.enabled); cat.Select("bear"); Check("two changes at once both stay", Until(() => cat.set.opacity == 0.5 && window.set.selected == "bear" && window.set.enabled == cat.set.enabled && Same()), window.set.selected);
            toggled = changed = 0; window.Toggle(!window.set.enabled); Check("the switch works from the window", Until(() => toggled == 1) && cat.set.enabled == window.set.enabled); window.Edit(x => x.fur = "3366FF"); Check("so does painting", Until(() => changed > 0 && cat.Current.fur == "3366FF") && cat.custom.Count == 2);
            window.set.card = "a card that was taken out"; window.SaveSoon(); Check("and the graphics card", Until(() => cat.set.card == window.set.card)); window.set.card = ""; window.SaveSoon();
            window.Speak("de"); window.Speak("de"); Check("and the language", Until(() => spoke > 0 && cat.set.language == "de")); window.Speak("en"); Until(() => cat.set.language == "en");
            here.Send("show"); there.Said += w => there.Send("here"); Check("a word gets an answer", Until(() => said == "here")); Until(Same); Thread.Sleep(60); Until(() => true); Check("then it is quiet", Same());
            cat.Save(); var before = File.ReadAllText(file); window.set.size = 77; window.Save(); there.Finish(); Check("only the cat's side writes the files", File.ReadAllText(file) == before); b1.Dispose(); Check("the last change arrives, then the end", Until(() => ended) && cat.set.size == 77);
        }
        cat.link = null; cat.Save(); Thread.Sleep(500); var again = new Model(); Check("and all of it is kept", again.set.size == 77 && again.custom.Count == 2 && again.Current.fur == "3366FF");
    }

    public static bool Flocking(string path) { Flocks(); File.WriteAllText(path, log.ToString()); return ok; }
    /// The little ones: do they stay together, out of the way and in one piece, whatever the big one does?
    static void Flocks()
    {
        var screen = new V4(0, 0, 1600, 900); var fox = Style.Builtins.First(x => x.id == "fox"); const double dt = 1 / 120.0;
        Settings Of(string form, int n, double size = 0.45) { var s = new Settings { flock = true, flockForm = form, flockCount = n, flockSize = size }; s.Check(); return s; }
        foreach (var form in Enum.GetNames(typeof(FlockForm))) foreach (int n in new[] { 1, 5, 10 }) foreach (double size in new[] { 0.25, 0.45, 0.7 })
        {
            var f = Fresh(); var set = Of(form, n, size); double k = f.size * size, jump = 0, late = 0; string why = ""; int turn = 0; float spin = 0;
            using (var flock = new Flock(false))
            {
                P2[] was = null; float[] faced = null; void Go(double secs, Func<double, P2> to)
                {
                    for (int i = 0; i < secs / dt; i++)
                    {
                        var p = to(i * dt); f.step(dt, new MouseSample { p = p }); var here = f.pos; flock.Tune(set, fox); flock.Step(dt, f, p, 1, screen); var now = flock.all.Select(b => b.pos).ToArray(); var face = flock.all.Select(b => b.anim.heading).ToArray();
                        if (was != null && was.Length == now.Length) for (int j = 0; j < now.Length; j++) { jump = Math.Max(jump, M.hypot(now[j].x - was[j].x, now[j].y - was[j].y)); spin = Math.Max(spin, M.abs(M.wrapAngle(face[j] - faced[j]))); }
                        if (now.Any(q => double.IsNaN(q.x + q.y))) why = " lost"; was = now; faced = face; late = Math.Max(late, flock.all.Count == 0 ? 0 : flock.all.Max(b => M.hypot(b.pos.x - here.x, b.pos.y - here.y)));
                    }
                }
                foreach (var end in new[] { new P2(800, 450), new P2(1560, 300), new P2(30, 300), new P2(800, 880), new P2(700, 12), new P2(1590, 890) })
                {
                    var a = f.pos; Go(0.5, t => new P2(a.x + (end.x - a.x) * t * 2, a.y + (end.y - a.y) * t * 2)); if (flock.all.Count != n) why += " count"; Go(3.5, t => end); turn++;
                    if (flock.Walking || flock.all.Any(b => !b.there)) why += $" not settled at {end.x},{end.y}"; foreach (var b in flock.all) { if (b.pos.x < 0 || b.pos.x > 1600 || b.pos.y < 0 || b.pos.y > 900) why += $" {b.pos.x:0},{b.pos.y:0} off the screen"; if (Math.Abs(b.pos.x - end.x) < 14 * k && end.y > b.pos.y - 4 * k && end.y < b.pos.y + 60 * k) why += $" on the pointer at {end.x},{end.y}"; }
                    for (int i = 0; i < n; i++) for (int j = 0; j < i; j++) { var x = flock.all[i].pos; var y = flock.all[j].pos; if (M.hypot(x.x - y.x, (x.y - y.y) * 1.5) < 17 * k) why += $" {i} on {j} at {end.x},{end.y}"; }
                }
            }
            Check($"{n} little ones, {form}, size {size}", why == "" && jump < 45 && spin < 0.25f, $"{jump:0.0} points in one step, turns {spin:0.00}, at most {late:0} behind{why}");
        }
        using (var flock = new Flock(false))
        {
            var f = Fresh(); var set = Of("line", 6); void Go(double secs, P2 p, double S = 1, bool small = false, int click = -1, float? volume = null) { for (int i = 0; i < secs / dt; i++) { f.step(dt, new MouseSample { p = p, small = small, leftClicks = i == click ? 1 : 0, volume = i == 0 ? volume : null }); flock.Tune(set, fox); flock.Step(dt, f, p, S, screen); } }
            // In single file they keep their order, and walk where the parent walked.
            Go(3, new P2(200, 200)); var trail = new List<P2>(); double off = 0; bool order = true; for (int i = 0; i < 300; i++) { double t = i * dt; var p = new P2(200 + 400 * t, 200 + 130 * Math.Sin(t * 3)); f.step(dt, new MouseSample { p = p }); trail.Add(f.pos); flock.Tune(set, fox); flock.Step(dt, f, p, 1, screen); if (i > 150) { off = Math.Max(off, flock.all.Max(b => trail.Min(q => M.hypot(q.x - b.pos.x, q.y - b.pos.y)))); for (int j = 1; j < 6; j++) order &= flock.all[j].pos.x < flock.all[j - 1].pos.x + 2; } } Check("they walk in its footsteps, in order", off < 9 && order, $"{off:0.0} points beside them");
            Go(3, new P2(1000, 300)); var there = flock.all.Select(b => b.pos).ToArray(); Go(1, new P2(1008, 303)); Check("a small step of the mouse leaves them in peace", flock.all.Zip(there, (b, q) => M.hypot(b.pos.x - q.x, b.pos.y - q.y)).Max() < 0.01);
            f.ride = Ride.portal; Go(0.4, new P2(200, 700)); Check("a portal: they are on their way too", flock.all.Any(b => b.Popping) || flock.all.All(b => M.hypot(b.pos.x - f.pos.x, b.pos.y - f.pos.y) < 420)); double wide = 0; for (int i = 0; i < 180; i++) { Go(dt, new P2(200, 700)); foreach (var b in flock.all) if (!b.Popping) wide = Math.Max(wide, M.hypot(b.pos.x - 200, b.pos.y - 700)); } Check("and nobody runs across the screen", flock.all.All(b => !b.Popping && b.there && b.anim.warp.x == 0) && wide < 460, wide); f.ride = Ride.none;
            foreach (int n in new[] { 10, 2, 7 }) { set.flockCount = n; Go(1.2, new P2(200, 700)); Check($"{n} at once", flock.Count == n && flock.all.All(b => b.grown == 1) && flock.all.Select(b => b.spot).Distinct().Count() == n, flock.Count); }
            set.flockKind = "penguin"; Go(dt, new P2(200, 700)); Check("another animal at once", flock.all.All(b => b.style.animal == Animal.penguin)); set.flockKind = "same";
            var before = flock.all.Select(b => b.pos).ToArray(); f.Zoom(2); Go(dt, new P2(100, 350), 2); Check("another zoom level leaves them where they are", flock.all.Zip(before, (b, q) => M.hypot(b.pos.x * 2 - q.x, b.pos.y * 2 - q.y)).Max() < 8, flock.all.Zip(before, (b, q) => M.hypot(b.pos.x * 2 - q.x, b.pos.y * 2 - q.y)).Max()); f.Zoom(1); Go(3, new P2(400, 400));
            int joins = 0; for (int i = 0; i < 8; i++) { Go(0.01, new P2(400, 400), volume: 0.5f); for (int j = 0; j < 90; j++) { Go(dt, new P2(400, 400)); if (flock.all.Any(b => b.anim.act == Act.meow)) { joins++; break; } } Go(1.5, new P2(400, 400)); } Check("some answer when it calls", joins >= 4, joins);
            Go(16, new P2(400, 400)); int quiet = 0, did = 0; for (int i = 0; i < 1200; i++) { Go(dt, new P2(400, 400)); if (!flock.Busy) quiet++; if (flock.all.Any(b => b.anim.act.Duration() != null || b.anim.act == Act.roll)) did++; } Check("they rest, and play a little by themselves", quiet > 200 && did > 60, $"{quiet} quiet frames of 1200, {did} with something going on");
            Go(40, new P2(400, 400)); Check("they fall asleep with it", f.anim.act == Act.sleep && flock.all.All(b => b.anim.act == Act.sleep) && !flock.Busy); Go(2.5, new P2(430, 400)); Check("and wake up with it", flock.all.All(b => b.anim.act != Act.sleep));
            set.flock = false; Go(1.5, new P2(430, 400)); Check("turned off, they are gone", flock.Count == 0 && !flock.Busy); set.flock = true; Go(1.5, new P2(430, 400)); Check("and come back", flock.Count == 7);
        }
        // What they look like: nothing may be cut off, whatever is chosen.
        float room = 999; string where = ""; bool bare = true; var gate = new object(); var heads = Style.Builtins.Where(x => x.animal != Animal.picture).ToArray();
        foreach (var p in heads) foreach (var kind in Flock.Kinds) foreach (var colour in Enum.GetNames(typeof(FlockColour))) for (int i = 0; i < 10; i += 3) { var x = Flock.Look(new Settings { flockKind = kind, flockColour = colour }, p, i); bare &= x.hat == Hat.none && x.accessory == Accessory.none && x.hero == Power.none && !Style.Suit(x.pattern) && (kind == "same" ? x.animal == p.animal : kind == "mix" || x.animal.ToString() == kind); }
        Check("no hats, clothes or powers for the little ones", bare); var set2 = new Settings { flockRound = 1.35, flockHead = 1.3, flockEars = 1.5 };
        System.Threading.Tasks.Parallel.ForEach(heads.Where(x => x.costume == null), new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 4 }, p => { float r = Lookbook.Room(Flock.Look(set2, p, 0), out var w, out _); lock (gate) if (r < room) { room = r; where = p.id + ": " + w; } }); Check("the roundest ones fit their pictures", room > -Flock.Edge, $"{room:0.0} to spare, {where}");
        Check("a mix is a mix, and a litter of kittens too", Enumerable.Range(0, 10).Select(i => Flock.Look(new Settings { flockKind = "mix", flockColour = "natural" }, fox, i).animal).Distinct().Count() >= 6 && Enumerable.Range(0, 5).Select(i => Flock.Look(new Settings { flockKind = "cat", flockColour = "natural" }, fox, i).fur).Distinct().Count() == 5);
        var js = new System.Web.Script.Serialization.JavaScriptSerializer(); var bad = js.Deserialize<Settings>("{\"flock\":true,\"flockCount\":900,\"flockSize\":-3,\"flockGap\":1e9,\"flockKind\":\"unicorn\",\"flockColour\":\"7\",\"flockForm\":null,\"flockTint\":\"zz\"}"); bad.Check(); Check("nonsense in its settings does no harm", bad.flock && bad.flockCount == 10 && bad.flockSize == 0.25 && bad.flockGap == 2.5 && bad.flockKind == "same" && bad.flockColour == "same" && bad.flockForm == "line" && bad.flockTint == "FFD23F"); var none = js.Deserialize<Settings>("{\"selected\":\"fox\"}"); none.Check(); Check("nobody has them without asking", !none.flock);
        // What they cost, with windows that nobody sees: at 240 frames a second, while they run and while they sit.
        foreach (var (n, who) in new[] { (5, "fox"), (10, "fox"), (10, "frog") }) using (var flock = new Flock(false))
            {
                var f = Fresh(); var set = Of("line", n); var s = Style.Builtins.First(x => x.id == who); var w = new System.Diagnostics.Stopwatch(); double[] Cost(double secs, Func<double, P2> to) { var l = new List<double>(); for (int i = 0; i < secs * 240; i++) { var p = to(i / 240.0); f.step(1 / 240.0, new MouseSample { p = p }); w.Restart(); flock.Tune(set, s); flock.Step(1 / 240.0, f, p, 1.5, screen); flock.Show(1 / 240.0, 1.5, 1, IntPtr.Zero, i % 48 == 0, false); l.Add(w.Elapsed.TotalMilliseconds); } l.Sort(); return new[] { l.Average(), l[l.Count * 95 / 100] }; }
                Cost(1, t => new P2(500, 500)); var run = Cost(4, t => new P2(500 + 350 * Math.Sin(t * 3), 500 + 200 * Math.Cos(t * 2))); Cost(6, t => new P2(500, 500)); var sit = Cost(4, t => new P2(500, 500)); Check($"{n} of them behind {who} are quick", run[0] < (Renderer.Shared.Software || Renderer.Cards().Count == 0 ? 8 : 3), $"running {run[0]:0.00} ms a frame (95 of 100 below {run[1]:0.00}), sitting {sit[0]:0.00} ({sit[1]:0.00}), software drawing: {Renderer.Shared.Software}");
            }
    }

    /// Taking something off has to bring back exactly what was there before.
    static void Outfits(System.Web.Script.Serialization.JavaScriptSerializer js)
    {
        Style Again(Style s) => Style.FromJson(js.Deserialize<Dictionary<string, object>>(js.Serialize(s.ToJson()))); var own = Style.Builtins.First(x => x.id == "dragon").Copy(); own.name = "Mine"; own.accessoryColor = "12AB34"; own.hat = Hat.cap; own.hatColor = "445566"; own.accessory = Accessory.scarf; own.wings = "00FF88"; own.word = "a;b;c";
        var all = Style.Builtins.Where(x => x.costume == null && x.animal != Animal.picture).Concat(new[] { own }).ToArray(); string lost = "", file = "", next = "", worn = ""; int wrong = 0;
        foreach (var s in all) foreach (var c in Costume.All)
        {
            var x = s.Copy(); x.PutSet(c); if (x.Wears != c || x.hat != c.hat || x.accessory != c.wear || c.coat != null && x.pattern != c.coat) { wrong++; worn = s.id + " " + c.id; } if (Again(x).Key != x.Key) file = s.id + " " + c.id;
            var y = Again(x); y.PutSet(null); if (y.Key != s.Key) lost = s.id + " " + c.id; var z = x.Copy(); z.PutSet(Costume.All[(Array.IndexOf(Costume.All, c) + 5) % Costume.All.Length]); z.fur = "ABCDEF"; z.PutSet(Costume.All[0]); z.PutSet(null); if (z.hat != s.hat || z.accessory != s.accessory || z.pattern != s.pattern || z.word != s.word || z.hero != s.hero || z.WingColour != s.WingColour) next = s.id + " " + c.id;
        }
        Check("everybody can wear every outfit", wrong == 0, worn); Check("outfits survive saving", file == "", file); Check("taking it off brings the old look back", lost == "", lost); Check("also after another one", next == "", next);
        string coat = ""; foreach (var s in all) foreach (var p in Style.Coats.Keys) { var x = s.Copy(); x.PutCoat(p); if (x.fur != Style.Coats[p][0]) coat = s.id + " " + p; x.PutCoat(Pattern.galaxy); x = Again(x); x.PutCoat(s.pattern); if (x.Key != s.Key) coat = s.id + " " + p; } Check("a special coat gives the old colours back", coat == "", coat);
        var t = all[1].Copy(); t.PutSet(Costume.Find("pirate")); t.PutHat(Hat.chef); Check("changing one thing leaves the outfit", t.Wears == null && t.costume == "pirate"); t.PutSet(null); Check("and it can still be taken off", t.Key == all[1].Key); t.costume = "gone"; t.before = "x"; t = Again(t); t.PutSet(null); Check("an unknown outfit does no harm", t.costume == null && t.before == null);
        t = all[1].Copy(); t.costume = "royal"; t.before = "broken"; t.hat = Hat.crown; t.PutSet(null); Check("nor does a damaged one", t.hat == Hat.none && t.accessory == Accessory.none); var d = Style.Builtins.First(x => x.id == "dragon").Copy(); d.PutWear(Accessory.space); Check("clothes leave a dragon's wings alone", d.WingColour == "FF6B2C" && d.accessoryColor == Style.Tints[Accessory.space]); d.PutWear(Accessory.none); Check("and come off", d.Key == Style.Builtins.First(x => x.id == "dragon").Key);
        Check("eighteen in costume, each with an outfit", Style.Builtins.Count(x => x.costume != null) == 18 && Style.Builtins.All(x => x.costume == null || x.Wears != null)); Check("every special coat has colours", ((Pattern[])Enum.GetValues(typeof(Pattern))).All(p => Style.Special(p) == Style.Coats.ContainsKey(p)));
        Check("every hat and piece of clothing has its place", ((Hat[])Enum.GetValues(typeof(Hat))).All(Style.Fits.ContainsKey) && Style.Clothes.All(a => Style.Of(a) == Genre.everyday || Style.Tints.ContainsKey(a)));
    }

    /// Every show with somebody tall, somebody small and a bird: it ends, stays in the picture, comes back to its place, never jumps, and says only what there is a sound for.
    static void Shows()
    {
        foreach (var show in Theatre.All) foreach (var id in new[] { "midnight", "centaur", "duck", "loong", "burger", "bunny", "frog" }) foreach (var step in new[] { 1 / 240.0, 1 / 20.0 })
        {
            var s = Style.Builtins.First(x => x.id == id); var a = new Animator { heading = -2.35f }; string bad = ""; int sounds = 0, most = 0; float room = 999; double jump = 0;
            using (var x = Theatre.New(show))
            {
                a.scene = x; x.area = new V4(0, 0, 1920, 1080); x.feet = new P2(900, 400); x.k = 0.72; x.s = s; x.light = step > 0.01; x.sound = n => { sounds++; if (!Sounds.Names.Contains("stunt-" + n)) bad += " no sound " + n; }; x.grab = (to, l, t) => to.Clear(); var was = x.shift;
                while (x.t < x.Length)
                {
                    x.dt = step; x.t += step; x.back.Clear(); x.front.Clear(); x.heading = a.heading; x.Step(); a.step((float)step); jump = Math.Max(jump, M.hypot(x.shift.x - was.x, x.shift.y - was.y) / step); was = x.shift;
                    foreach (var q in x.back.Concat(x.front)) if (float.IsNaN(q.ab.x + q.ab.y + q.ab.z + q.ab.w + q.shape.x + q.shape.y + q.color.w) || q.shape.x < 0 || q.shape.y < 0) bad += " broken light"; if (x.back.Count + x.front.Count > 900) bad += " too much light"; if (bad.Length > 200) break;
                    if (id == "frog") continue; var f = Rig.Build(a.pose, s, a.heading, a.eyes, -1, a.time, 1, a.wind, a.kit); most = Math.Max(most, f.prims.Count); foreach (var p in f.prims) foreach (var e in new[] { p.a, p.b }) room = Math.Min(room, new[] { e.x - e.w, Rig.CanvasW - e.x - e.w, e.y - e.w, Rig.CanvasH - e.y - e.w }.Min() - 3.4f);
                }
                Check($"{show} by {s.name}, {1 / step:0} frames a second", bad == "" && room >= -0.05f && most <= Rig.Most && sounds > 0 && x.Length < 7 && jump < 9000, $"{bad} {room:0.0} to spare, {most} bones, {sounds} sounds, at most {jump:0} points a second");
            }
        }
    }

    /// Names are over the head, inside the picture, and every little one gets its own.
    static void Names()
    {
        var js = new System.Web.Script.Serialization.JavaScriptSerializer(); var set = new Settings { names = true, flock = true, flockCount = 3, flockNames = "B\u00F4ng, M\u00EDt ,\u1ED4i" }; var back = js.Deserialize<Settings>(js.Serialize(set)); back.Check(); Check("names are kept", back.names && back.BabyName(0) == "B\u00F4ng" && back.BabyName(1) == "M\u00EDt" && back.BabyName(2) == "\u1ED4i" && back.BabyName(3) == "");
        back = js.Deserialize<Settings>("{\"flockNames\":null}"); back.Check(); Check("no names in the settings", !back.names && back.BabyName(0) == "");
        using (var f = new Flock(false)) { f.Tune(set, Style.Builtins[0]); bool on = f.all.Select(b => b.name).SequenceEqual(new[] { "B\u00F4ng", "M\u00EDt", "\u1ED4i" }); set.names = false; f.Tune(set, Style.Builtins[0]); Check("every little one has its own, until they are turned off", on && f.all.All(b => b.name == "")); }
        foreach (var s in new[] { "midnight", "bunny", "centaur", "boba", "frog" }.Select(id => Style.Builtins.First(x => x.id == id))) foreach (var name in new[] { "Mi", "Nguy\u1EC5n Th\u1ECB B\u00F4ng G\u00F2n R\u1EA5t D\u00E0i", "\u30BF\u30DE" })
            using (Surface with = new Surface(240, 220), without = new Surface(240, 220))
            {
                var a = new Animator(); a.seek(0.6f); Still.Live(without, a, s, 1); Still.Live(with, a, s, 1, 0, 0, false, name, 14); Native.GdiFlush(); int l = 999, r = -1, t = 999, n = 0;
                for (int y = 0; y < 220; y++) for (int x = 0; x < 240; x++) if (with.bmp.GetPixel(x, y) != without.bmp.GetPixel(x, y)) { n++; l = Math.Min(l, x); r = Math.Max(r, x); t = Math.Min(t, y); }
                Check($"the name {name} of {s.name} fits", n > 40 && l > 0 && r < 239 && t > 0, $"{l} to {r}, {t} from the top");
            }
    }

    static void Heroes(System.Web.Script.Serialization.JavaScriptSerializer js)
    {
        Check("six heroes", Style.Builtins.Count(x => x.costume == null && x.hero != Power.none && !Style.Marked(x.animal)) == 6);
        Style Open(string json) => Style.FromJson(js.Deserialize<Dictionary<string, object>>(json));
        Check("styles saved before heroes still open", Open("{\"id\":\"OLD\",\"name\":\"Old\",\"animal\":\"cat\",\"pattern\":1,\"accessory\":\"collar\"}").hero == Power.none);
        var mac = Open("{\"id\":\"H\",\"name\":\"Mac hero\",\"animal\":\"cat\",\"pattern\":7,\"accessory\":\"cape\",\"hero\":\"lightning\"}"); Check("opens a hero made on a Mac", mac.pattern == Pattern.hood && mac.accessory == Accessory.cape && mac.hero == Power.lightning);
        var noel = Open("{\"id\":\"N\",\"name\":\"Mac Santa\",\"animal\":\"bunny\",\"accessory\":\"santa\",\"accessoryColor\":\"118844\"}"); Check("a Santa hat from the Mac is a hat here", noel.hat == Hat.santa && noel.hatColor == "118844" && noel.accessory == Accessory.none);
        Check("and goes back as one", (string)noel.ToJson()["accessory"] == "santa" && Open(js.Serialize(noel.ToJson())).Key == noel.Key); noel.accessory = Accessory.sweater; Check("a hat and a sweater together survive saving", Open(js.Serialize(noel.ToJson())).Key == noel.Key);
        Check("heroes survive saving", Style.Builtins.All(x => Open(js.Serialize(x.ToJson())).Key == x.Key)); Check("no power is left out of the file", !Style.Builtins[0].ToJson().ContainsKey("hero"));
        foreach (var s in Style.Builtins)
        {
            var p = new Powers(); var f = Fresh(); bool hero = s.hero != Power.none; int most = 0; double slow = 0; var w = new System.Diagnostics.Stopwatch();
            void Run(double secs, Func<double, int, MouseSample> g) { for (int i = 0; i < (int)(secs * 60); i++) { f.step(1 / 60.0, g(i / 60.0, i)); w.Restart(); p.Step(1 / 60.0, s.hero, s, f.pos, 0.72, f.anim.act, f.cue, f.pos); most = Math.Max(most, p.Sparks(s, 0.72).Count); slow = Math.Max(slow, w.Elapsed.TotalMilliseconds); } }
            Run(3, (t, i) => At(500 + 700 * Math.Sin(t * 4), 500 + 300 * Math.Cos(t * 5))); int trail = most;
            Run(3, (t, i) => At(500, 500)); most = 0; Run(0.4, (t, i) => Still500((n, b) => b.m.leftClicks = n == 2 ? 1 : 0, i));
            Check(s.name + ": trail and tap", hero ? trail > 15 && most > 3 : trail == 0 && most == 0, $"trail {trail}, tap {most}, slowest {slow:0.00} ms");
            Run(45, (t, i) => At(500, 500)); Check(s.name + ": nothing left while asleep", p.Empty);
        }
        // Drawing: the right place, the right way up, nothing cut off, and more sparks than fit in one go.
        using (var to = new Surface(256, 256))
        {
            int Alpha(int x, int y) => to.bmp.GetPixel(x, y).A; var red = new V4(1, 0, 0, 1);
            Spark Dot(float x, float y, float r, Glow g) => new Spark { ab = new V4(x, y, x, y), color = red, shape = new V4(r, r, (float)g, 0) };
            to.Clear(); Renderer.Shared.Draw(new List<Spark> { Dot(130, 260, 10, Glow.rock) }, to, 200, 100, new V4(100, 200, 200, 100));
            Check("sparks land where they should", Alpha(30, 40) > 250 && Alpha(30, 60) == 0 && Alpha(170, 40) == 0 && to.bmp.GetPixel(30, 40).R > 200, $"{Alpha(30, 40)} {Alpha(30, 60)}"); Check("sparks stay in their part of the picture", Alpha(30, 140) == 0 && Alpha(230, 40) == 0);
            var many = Enumerable.Repeat(Dot(20, 20, 5, Glow.rock), 1500).ToList(); many.Add(Dot(100, 100, 5, Glow.rock)); Renderer.Shared.Draw(many, to, 256, 256, new V4(0, 0, 256, 256)); Check("draws any number of sparks", Alpha(20, 235) > 250 && Alpha(100, 155) > 250);
            bool inside = true; foreach (Glow g in Enum.GetValues(typeof(Glow))) for (int turn = 0; turn < 8; turn++)
            {
                var one = new List<Spark> { new Spark { ab = g == Glow.bolt || g == Glow.core ? new V4(128, 128, 128 + 40 * M.cos(turn), 128 + 40 * M.sin(turn)) : new V4(128, 128, 128, 128), color = red, shape = new V4(12, 5, (float)g, turn) } }; var b = Powers.Bounds(one); Renderer.Shared.Draw(one, to, 256, 256, new V4(0, 0, 256, 256));
                for (int y = 0; y < 256; y += 3) for (int x = 0; x < 256; x += 3) if (Alpha(x, y) > 0 && (x < b.l - 1 || x > b.r + 1 || 255 - y < b.b - 1 || 255 - y > b.t + 1)) inside = false;
            }
            Check("sparks are never cut off", inside);
        }
    }
    /// The panda, birds, dragons and wild ones are built differently from the cat, and some of them fly. Hats and clothes have to fit all of them.
    static void Creatures()
    {
        int animals = Enum.GetNames(typeof(Animal)).Length; bool words = true; foreach (Animal a in Enum.GetValues(typeof(Animal))) words &= !string.IsNullOrEmpty(Style.Word(a));
        Check("every animal has a name and a word", Style.AnimalLabels.Length == animals && words); Check("six creatures, four from the farm, one of every dish and six wild ones", Style.Builtins.Count(x => x.costume == null && Style.Marked(x.animal) && !Style.Wild(x.animal) && !Style.Farm(x.animal) && x.animal != Animal.food) == 6 && Style.Builtins.Count(x => x.costume == null && Style.Farm(x.animal)) == 4 && ((Dish[])Enum.GetValues(typeof(Dish))).All(d => Style.Builtins.Count(x => x.animal == Animal.food && x.dish == d) == 1) && Style.Builtins.Count(x => x.costume == null && Style.Wild(x.animal)) == 6);
        Check("every hat has a colour", ((Hat[])Enum.GetValues(typeof(Hat))).All(x => Style.HatTint(x).Length == 6)); Check("only real clothes can be picked", !Style.Clothes.Contains(Accessory.santa) && Style.Clothes.Length == Style.AccessoryLabels.Length && Style.HatLabels.Length == Enum.GetNames(typeof(Hat)).Length);
        int most = 0; string which = ""; var acts = (Act[])Enum.GetValues(typeof(Act));
        foreach (Animal a in Enum.GetValues(typeof(Animal))) foreach (Accessory x in Enum.GetValues(typeof(Accessory))) foreach (var act in acts)
        {
            if (a == Animal.picture) continue;
            var n = new Animator(); n.play(act); n.seek(0.2f);
            foreach (Hat y in act == Act.idle || act == Act.run ? Enum.GetValues(typeof(Hat)) : new[] { Hat.none }) { int c = Rig.Build(n.pose, new Style { animal = a, accessory = x, hat = y }, n.heading, n.eyes, -1, 0.2f, 1, n.wind).prims.Count; if (c > most) { most = c; which = $"{a} with {x} and {y}"; } }
        }
        Check("everything fits in one drawing", most <= Rig.Most, $"{most} bones: {which}");
        // The same busy mouse for all of them: nothing may stick out of the picture, or jump from one frame to the next.
        double cat = 0; float least = 0;
        Style In(string id, Hat hat, Accessory wear) { var s = Style.Builtins.First(x => x.id == id).Copy(); s.name += $" in {hat} and {wear}"; s.id += "+"; s.hat = hat; s.accessory = wear; return s; }
        var dressed = new[] { In("midnight", Hat.leaf, Accessory.scarf), In("bear", Hat.wizard, Accessory.skirt), In("penguin", Hat.crown, Accessory.skirt), In("husky", Hat.beanie, Accessory.hoodie), In("tiger", Hat.cap, Accessory.star), In("dragon", Hat.leaf, Accessory.sweater), In("loong", Hat.headphones, Accessory.scarf), In("phoenix", Hat.flowers, Accessory.overalls),
            In("loong", Hat.ninja, Accessory.ninja), In("phoenix", Hat.halo, Accessory.angel), In("lion", Hat.samurai, Accessory.kimono), In("penguin", Hat.shark, Accessory.shark), In("midnight", Hat.tiara, Accessory.fairy), In("bear", Hat.astronaut, Accessory.jetpack), In("dragon", Hat.knight, Accessory.bat) };
        foreach (var s in Style.Builtins.Where(x => x.costume == null && (x.id == "midnight" || Style.Marked(x.animal))).Concat(dressed))
        {
            float room = 999, jump = 0; string where = "", when = ""; V4[] last = null;
            void See(RigFrame f, string what) { foreach (var p in f.prims) foreach (var e in new[] { p.a, p.b }) { float m = new[] { e.x - e.w, Rig.CanvasW - e.x - e.w, e.y - e.w, Rig.CanvasH - e.y - e.w }.Min() - 3.4f * s.outlineWidth; if (!(m >= room)) { room = m; where = what + ", " + (Part)(int)p.info.x; } } }
            foreach (var act in acts) for (int h = 0; h < 8; h++) for (int i = 0; i < 12; i++) { var n = new Animator { heading = h * M.PI / 4 }; n.play(act); n.seek(i * 0.23f); See(Rig.Build(n.pose, s, n.heading + n.spin, n.eyes, -1, n.time, 1, n.wind), act + " " + h * 45); }
            var g = Fresh(); g.anim.time = 5000;       // as if it had been running for hours: nothing may depend on how long
            for (int i = 0; i < 240 * 40; i++)         // small steps: a quick move gets smaller with them, a jump doesn't
            {
                double t = i / 240.0; var m = t < 12 ? At(500 + 500 * Math.Sin(t * 2.2), 500 + 260 * Math.Cos(t * 1.7)) : t < 16 ? At(500, 500) : t < 20 ? At(500 + 80 * (t - 16), 500) : t < 23 ? At(820 + 150 * Math.Sin(t * 25), 500) : At(820, 500);
                m.leftClicks = i % 680 == 0 && t < 21 ? 1 : 0; m.scroll = t > 14 && t < 15 ? 5 : 0; if (i == 240 * 27) m.volume = 0.8f;
                g.step(1 / 240.0, m); var f = Rig.Build(g.anim.pose, s, g.anim.heading + g.anim.spin, g.anim.eyes, -1, g.anim.time, 1, g.anim.wind); See(f, "live " + g.anim.act);
                f = Rig.Build(g.anim.pose, s, 0, g.anim.eyes, -1, g.anim.time, 1, g.anim.wind); var now = f.prims.Select(p => p.b).ToArray(); if (last != null && g.anim.act != Act.roll) for (int k = 0; k < now.Length; k++) { float d = M.hypot(now[k].x - last[k].x, now[k].y - last[k].y); if (!(d <= jump)) { jump = d; when = $"{g.anim.act} at {t:0.0}, bone {k}"; } } last = now;
            }
            if (s.id == "midnight") cat = jump;
            // "Surprise me" makes longer tails and bigger heads. They may not come closer to the edge than the cat's.
            float normal = room; string at = where; room = 999; var big = s.Copy(); big.tail = 1.2f; big.ears = 1.25f; big.head = 1.15f; big.chub = 1.22f; big.fluff = 1.9f;
            foreach (var act in acts) for (int h = 0; h < 16; h++) for (int i = 0; i < 12; i++) { var n = new Animator { heading = h * M.PI / 8 }; n.play(act); n.seek(i * 0.23f); See(Rig.Build(n.pose, big, n.heading + n.spin, n.eyes, -1, n.time, 1, n.wind), act + " " + h * 22.5); }
            if (s.id == "midnight") least = Math.Min(0, room); Check(s.name + ": so does a big one", s.id == "midnight" || room >= least, $"{room:0.0} to spare, {where}"); room = normal; where = at;
            Check(s.name + ": stays in the picture", room >= 0, $"{room:0.0} to spare, {where}"); Check(s.name + ": moves smoothly", jump < 22, $"{jump:0.0} in one frame, the cat {cat:0.0}, {when}");
        }
    }
    /// The window takes its colours from the character, so its words have to be readable for every one of them.
    static void Colours()
    {
        double text = 99, button = 99; string worst = ""; var all = Style.Builtins.Concat(Enumerable.Range(0, 400).Select(i => Style.Surprise())).Concat(new[] { "000000", "FFFFFF", "808080", "FF0000", "00FF00", "0000FF", "FFFF00" }.Select(c => new Style { name = c, fur = c, fur2 = c, eye = c, accent = c }));
        foreach (var s in all)
        {
            var m = Mood.Of(s); double a = Math.Min(Mood.Contrast(m[Mood.Part.soft], m[Mood.Part.panel]), Mood.Contrast(m[Mood.Part.ink], m[Mood.Part.raised])), b = Mood.Contrast(m[Mood.Part.onaccent], m[Mood.Part.accent]);
            if (Math.Min(a, b) < Math.Min(text, button)) worst = s.name; text = Math.Min(text, a); button = Math.Min(button, b);
        }
        Check("the window's words are readable for every character", text >= 4.5 && button >= 4.5, $"text {text:0.0}, buttons {button:0.0}, worst for {worst}");
        Check("the light follows the character", Mood.Of(Style.Builtins.First(x => x.id == "frostbun"))[Mood.Part.glow].B > 100 && Mood.Of(Style.Builtins.First(x => x.id == "emberfox"))[Mood.Part.glow].R > 90);
    }

    /// Light has to make the picture smaller, not just emptier: over a network every pixel of it is sent.
    static void Levels()
    {
        foreach (var s in Style.Builtins.Where(x => x.hero != Power.none && x.costume == null))
        {
            (double area, double count, bool any) Run(PowerLevel level)
            {
                var p = new Powers(); var f = Fresh(); double area = 0, count = 0; int n = 0; bool any = false;
                for (int i = 0; i < 1800; i++)
                {
                    double t = i / 120.0; var m = At(500 + 700 * Math.Sin(t * 4), 500 + 300 * Math.Cos(t * 5)); m.leftClicks = i % 300 == 0 ? 1 : 0;
                    f.step(1 / 120.0, m); p.Step(1 / 120.0, s.hero, s, f.pos, 0.72, f.anim.act, f.cue, f.pos, level: level); any |= !p.Empty; var all = p.Sparks(s, 0.72); n++; count += all.Count;
                    if (all.Count > 0) { var b = Powers.Bounds(all); area += (b.r - b.l) * (b.t - b.b); }
                }
                return (area / n, count / n, any);
            }
            var full = Run(PowerLevel.full); var light = Run(PowerLevel.light);
            Check(s.name + ": light is much smaller", light.any && light.area < full.area * 0.6 && light.count < full.count, $"area {light.area:0} of {full.area:0}, sparks {light.count:0} of {full.count:0}"); Check(s.name + ": off shows nothing", !Run(PowerLevel.off).any);
        }
        var q = new Powers(); var g = Fresh(); var h = Style.Builtins.First(x => x.hero == Power.fire); for (int i = 0; i < 60; i++) { g.step(1 / 60.0, At(500 + 20 * i, 500)); q.Step(1 / 60.0, h.hero, h, g.pos, 0.72, g.anim.act, g.cue, g.pos); }
        bool before = !q.Empty; q.Step(1 / 60.0, h.hero, h, g.pos, 0.72, g.anim.act, null, g.pos, level: PowerLevel.off); Check("turning powers off clears the trail at once", before && q.Empty);
    }

    /// The windows made here are never shown.
    static void FullScreen()
    {
        var s = new Native.RECT { l = 1920, t = 0, r = 3840, b = 1080 }; const int popup = unchecked((int)0x90000000), normal = 0x10CF0000, edges = unchecked((int)0x90040000);
        bool F(int l, int t, int r, int b, int style, bool told = false) => Native.Fills(new Native.RECT { l = l, t = t, r = r, b = b }, s, style, told);
        Check("a borderless window that fills the screen", F(1920, 0, 3840, 1080, popup)); Check("one that is a little too big", F(1912, -8, 3848, 1088, popup)); Check("a slightly smaller one is not full screen", !F(1920, 0, 3840, 1040, popup) && !F(1920, 0, 3839, 1080, popup));
        Check("nor is one on another screen", !F(0, 0, 1920, 1080, popup)); Check("nor a maximized window without a taskbar", !F(1912, -8, 3848, 1088, normal) && !F(1912, -8, 3848, 1088, edges)); Check("unless Windows says so", F(1920, 0, 3840, 1080, normal, true) && !F(1920, 0, 3840, 1040, normal, true));
        var on = Native.MonitorFromPoint(new Native.POINT(), 1); var i = new Native.MONITORINFO { size = 40 }; Native.GetMonitorInfo(on, ref i); Check("the desktop is not a full-screen app", !Native.FullScreen(Native.GetShellWindow(), on, true)); Check("no window at all", !Native.FullScreen(IntPtr.Zero, on, true));
        bool Real(int style, int grow)
        {
            var w = new System.Windows.Forms.NativeWindow(); w.CreateHandle(new System.Windows.Forms.CreateParams { Style = style, ExStyle = 0x08000080, X = i.all.l - grow, Y = i.all.t - grow, Width = i.all.r - i.all.l + 2 * grow, Height = i.all.b - i.all.t + 2 * grow });
            try { return Native.FullScreen(w.Handle, on, false); } finally { w.DestroyHandle(); }
        }
        Check("a real borderless window", Real(unchecked((int)0x80000000), 0)); Check("a real window with a title bar", !Real(0x00CF0000, 8));
    }
    static MouseSample Still500(Action<int, Box> c, int i) { var b = new Box { m = At(500, 500) }; c(i, b); return b.m; }

    /// Every hero on the real screen, in front of a plain card. The pointer is scripted, so the real mouse is left alone.
    public static bool HeroScreen(string dir)
    {
        Directory.CreateDirectory(dir); var area = System.Windows.Forms.Screen.PrimaryScreen.Bounds; double S = Native.Scale(new Native.POINT { x = area.Width / 2, y = area.Height / 2 }), cx = area.Width / 2.0 / S, cy = -area.Height / 2.0 / S;
        var model = new Model(); model.set.sounds = false; model.set.hideTyping = false; model.set.powers = PowerLevel.full; var list = new[] { Style.Builtins[1] }.Concat(Style.Builtins.Where(x => x.hero != Power.none && x.costume == null)).ToArray();
        using (var card = new System.Windows.Forms.Form { FormBorderStyle = System.Windows.Forms.FormBorderStyle.None, StartPosition = System.Windows.Forms.FormStartPosition.Manual, ShowInTaskbar = false, TopMost = true, BackColor = Style.Rgb("F4F4F2"), Bounds = new Rectangle((int)((cx - 380) * S), (int)((-cy - 210) * S), (int)(760 * S), (int)(420 * S)) })
        {
            card.Show(); bool slow = Renderer.Shared.Software;       // the first use compiles the shaders, which takes longer than the first picture can wait
            void Snap(string name) { using (var i = new Bitmap(card.Width, card.Height)) { using (var g = Graphics.FromImage(i)) g.CopyFromScreen(card.Left, card.Top, 0, 0, i.Size); i.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png); } }
            void Play(Style s, bool wide, PowerLevel level = PowerLevel.full)
            {
                model.Select(s.id); model.set.powers = level; var end = new ManualResetEvent(false); var o = new Overlay(model) { done = () => end.Set() }; int frames = 0, shown = 0; var big = new Size(); double worst = 0, before = 0, total = 0, clicked = 0, pixels = 0; var w = System.Diagnostics.Stopwatch.StartNew();
                o.script = t => t > 3.2 ? (MouseSample?)null : wide ? At(cx + area.Width / S * 0.45 * Math.Sin(t * 7), cy + area.Height / S * 0.4 * Math.Cos(t * 5)) : t < 1.9 ? At(cx + 260 * Math.Sin(t * 4), cy + 90 * Math.Cos(t * 4)) : new MouseSample { p = new P2(cx, cy), leftClicks = t > 2.7 && clicked++ == 0 ? 1 : 0 };
                o.watch = (t, c, f) => { double now = w.Elapsed.TotalMilliseconds; if (frames++ > 5) { total += now - before; worst = Math.Max(worst, now - before); } before = now; var z = o.power.Area; if (o.power.Showing) shown++; pixels += z.Width * (double)z.Height; if (z.Width * z.Height > big.Width * big.Height) big = z; };
                o.Start(); bool run = false, tap = false;
                while (!end.WaitOne(10)) { System.Windows.Forms.Application.DoEvents(); double t = w.Elapsed.TotalSeconds; if (!wide && !run && t > 1.6) { run = true; Snap(s.id + "-run"); } if (!wide && !tap && clicked > 0) { tap = true; Thread.Sleep(90); Snap(s.id + "-tap"); } if (t > 20) break; }
                o.Stop(); Check(s.name + (wide ? ": all over the screen" : ": on screen") + (level == PowerLevel.full ? "" : ", " + level), o.failed == null && frames > 60 && (s.hero == Power.none || level == PowerLevel.off ? shown == 0 || model.set.ride != "none" : shown > 40), $"{model.set.ride}, {frames} frames, software drawing: {slow}, {total / Math.Max(1, frames - 6):0.0} ms each (8 of them waiting), longest {worst:0} ms, power shown in {shown}, biggest window {big.Width} x {big.Height}, {pixels / Math.Max(1, frames):0} pixels on average {o.failed}");
            }
            foreach (var s in list) Play(s, false); card.Hide(); foreach (var s in list.Take(3)) Play(s, true); foreach (var r in new[] { Ride.rocket, Ride.portal, Ride.blink, Ride.ghosts, Ride.rainbow }) { model.set.ride = r.ToString(); Play(list[0], true); } model.set.ride = "none"; Play(list[2], true, PowerLevel.light); Play(list[2], true, PowerLevel.off);
        }
        File.WriteAllText(Path.Combine(dir, "heroes.txt"), log.ToString()); return ok;
    }
    sealed class Box { public MouseSample m; }

    static void Shot(string path) { var b = System.Windows.Forms.Screen.PrimaryScreen.Bounds; using (var i = new Bitmap(b.Width, b.Height)) { using (var g = Graphics.FromImage(i)) g.CopyFromScreen(b.X, b.Y, 0, 0, b.Size); i.Save(path, ImageFormat.Png); } }

    /// Puts the real overlay on the real screen, first with a scripted pointer, then with simulated mouse input.
    public static bool Screen(string dir)
    {
        var area = System.Windows.Forms.Screen.PrimaryScreen.Bounds; double cx = area.Width / 2.0, cy = -area.Height / 2.0; var seen = new HashSet<Act>(); int n = 0, frames = 0; double next = 0; var end = new ManualResetEvent(false);
        var model = new Model(); model.set.sounds = false; model.Select("marmalade");
        var o = new Overlay(model) { done = () => end.Set() };
        o.script = t =>
        {
            var m = At(cx, cy);
            if (t < 1.5) m.p = new P2(cx + 300 * Math.Cos(t * 3), cy + 160 * Math.Sin(t * 3));
            else if (t < 3) m.leftClicks = t > 2.2 && !seen.Contains(Act.leftPaw) ? 1 : 0;
            else if (t < 4) m.scroll = 5;
            else if (t < 5.5) m.volume = t > 4.4 && !seen.Contains(Act.meow) ? 0.8f : (float?)null;
            else if (t < 7) m.p = new P2(cx + 160 * Math.Sin(t * 25), cy);
            else if (t > 10) return null;
            return m;
        };
        o.watch = (t, s, f) => { frames++; seen.Add(f.anim.act); if (t > next) { next = t + 0.5; s.bmp.Save(Path.Combine(dir, $"frame{++n:00}.png"), ImageFormat.Png); } };
        var w = System.Diagnostics.Stopwatch.StartNew(); o.Start(); Thread.Sleep(4800); Shot(Path.Combine(dir, "screen.png")); end.WaitOne(20000); double secs = w.Elapsed.TotalSeconds; o.Stop();
        Check("the cat runs on screen", o.failed == null && frames > 50, $"{frames} frames in {secs:0.0} s, software drawing: {Renderer.Shared.Software} {o.failed}");
        foreach (var a in new[] { Act.run, Act.leftPaw, Act.roll, Act.meow, Act.fall }) Check("shows " + a, seen.Contains(a));

        // Real input, sent through Windows itself
        long[] plain = Pointers.Groups.SelectMany(g => g.states).Where(x => x != PointerState.drag).Select(x => SystemPointer.Fingerprint((int)x)).ToArray(); long arrow = SystemPointer.Fingerprint(); seen.Clear(); o = new Overlay(model); o.watch = (t, s, f) => { lock (seen) seen.Add(f.anim.act); };
        o.Start(); Thread.Sleep(1500); long dot = SystemPointer.Fingerprint(); Check("the arrow turns into a dot", dot != arrow);
        void Send(int x, int y, int data, int flags) => Native.SendInput(1, new[] { new Native.MOUSEINPUT { dx = x, dy = y, data = data, flags = flags } }, System.Runtime.InteropServices.Marshal.SizeOf(typeof(Native.MOUSEINPUT)));
        void Move(double x, double y) => Send((int)(x * 65535), (int)(y * 65535), 0, 0x8001);
        bool Saw(Act a) { lock (seen) return seen.Contains(a); }
        for (int i = 0; i < 40; i++) { Move(0.3 + i * 0.01, 0.5); Thread.Sleep(15); } Thread.Sleep(900); Native.GetCursorPos(out var at); Check("simulated mouse moves the pointer", Math.Abs(at.x - 0.69 * area.Width) < 5, at.x); Check("follows the real pointer", Saw(Act.run) || Saw(Act.walk)); double S = Native.Scale(at);
        Check("stands at the real pointer", M.hypot(o.follower.pos.x - at.x / S, o.follower.pos.y + at.y / S) < 45, $"{o.follower.pos.x:0},{o.follower.pos.y:0} pointer {at.x},{at.y}"); Shot(Path.Combine(dir, "live.png"));
        Send(0, 0, 0, 0x8); Send(0, 0, 0, 0x10); Thread.Sleep(600); Check("hears a right click", Saw(Act.rightPaw));
        for (int i = 0; i < 6; i++) { Send(0, 0, -120, 0x800); Thread.Sleep(60); } Thread.Sleep(300); Check("hears scrolling", Saw(Act.roll));
        o.Toss(Plaything.yarn); Thread.Sleep(1500); Check("throws the yarn, and plays with it", o.Out.Contains(Plaything.yarn) && o.Playing && o.failed == null); Shot(Path.Combine(dir, "yarn.png")); o.Toss(Plaything.yarn); Thread.Sleep(900); Check("puts the yarn away", o.Out.Length == 0 && !o.Playing);
        model.set.hidePointer = false; Thread.Sleep(500); Check("shows the arrow when asked", SystemPointer.Fingerprint() == arrow); model.set.hidePointer = true; Thread.Sleep(500);
        // Typing hides everything, but clicks in an administrator program must not be mistaken for typing.
        void Key() { foreach (int up in new[] { 0, 2 }) Native.SendInput(1, new[] { new Native.MOUSEINPUT { type = (IntPtr)1, dx = 0x10, dy = up } }, System.Runtime.InteropServices.Marshal.SizeOf(typeof(Native.MOUSEINPUT))); }
        bool Soon(Func<bool> f) => SpinWait.SpinUntil(() => { Thread.Sleep(30); return f(); }, 3000);
        Check("asks Windows what it may hear", Reach.Now() == Hearing.all, Reach.Now());
        Key(); Check("typing hides the dot", Soon(() => SystemPointer.Fingerprint() != dot && SystemPointer.Fingerprint() != arrow));
        o.hearing = () => Hearing.administrator; Check("the dot is back in an administrator program", Soon(() => SystemPointer.Fingerprint() == dot));
        Key(); Thread.Sleep(700); Check("and stays there", SystemPointer.Fingerprint() == dot);
        o.hearing = () => Hearing.elsewhere; Check("the permission screen gets the normal arrow", Soon(() => SystemPointer.Fingerprint() == arrow));
        o.hearing = () => Hearing.all; Check("and the dot returns after it", Soon(() => SystemPointer.Fingerprint() == dot));
        // Some pointers in every state, as Windows has them afterwards. Without a graphics card making one can take a few seconds.
        PointerArt Meant() { var a = new PointerArt(new PointerSpec(model.set, model.Current) { scale = S, still = Native.Remote }); a.Finish(); return a; } double Off(PointerArt a, PointerState x, PointerState on) => a[x].Off(Native.LoadCursor(IntPtr.Zero, (IntPtr)(int)on));
        string Wrong(PointerArt a) => string.Join(" ", new[] { PointerState.arrow }.Concat(a.spec.states).Where(x => x != PointerState.drag && Off(a, x, x) > 3)); bool Later(Func<bool> f) => SpinWait.SpinUntil(() => { Thread.Sleep(50); return f(); }, 15000);
        long[] Others() => Pointers.Groups.SelectMany(g => g.states).Where(x => x != PointerState.drag).Select(x => SystemPointer.Fingerprint((int)x)).ToArray(); PointerArt art;
        foreach (var d in Pointers.All.Where((x, i) => i % 3 == 2)) { model.set.pointer = d.id; art = Meant(); Check("Windows takes the pointer " + d.id, Later(() => Wrong(art) == ""), Wrong(art)); }
        model.set.pointerSize = 2.5; art = Meant(); Check("also a big one", Later(() => Wrong(art) == ""), art[PointerState.arrow].n + " " + Wrong(art)); model.set.pointerSize = 1; art = Meant(); Later(() => Wrong(art) == "");
        Send(0, 0, 0, 2); for (int i = 0; i < 12; i++) { Send(6, 3, 0, 1); Thread.Sleep(15); } Check("dragging looks different", Soon(() => Off(art, PointerState.drag, PointerState.arrow) < 3)); Send(0, 0, 0, 4); Check("and stops with it", Soon(() => Off(art, PointerState.arrow, PointerState.arrow) < 3));
        model.set.pointerPlain = Pointers.Groups.Select(g => g.id).ToList(); Check("the other states go back to Windows", Later(() => Others().SequenceEqual(plain) && Off(art, PointerState.arrow, PointerState.arrow) < 3)); model.set.pointerPlain = new List<string>(); Check("and come again", Later(() => Wrong(art) == ""));
        o.Stop(); Check("gives the arrow back", SystemPointer.Fingerprint() == arrow); Check("and all the others", Others().SequenceEqual(plain)); Check("no errors", o.failed == null, o.failed);
        File.WriteAllText(Path.Combine(dir, "screen.txt"), log.ToString()); return ok;
    }

    /// Clicking, dragging and throwing toys, with real windows that nobody sees and a pointer of its own.
    static void Hands()
    {
        var old = ScreenToy.Where; var area = System.Windows.Forms.Screen.PrimaryScreen.WorkingArea; var at = new Native.POINT { x = area.Left + area.Width / 2, y = area.Top + area.Height / 2 }; ScreenToy.Where = () => at; var f = Fresh(); var box = new Toybox(f, false); var look = Style.Builtins[0];
        try
        {
            f.Zoom(Native.Scale(at)); f.jump(new P2(at.x / f.zoom, -at.y / f.zoom)); bool held = false, away = false;
            void Run(double secs, int dx = 0, int dy = 0) { for (double t = 0; t < secs; t += 1 / 60.0) { at.x += dx; at.y += dy; var here = new P2(at.x / f.zoom, -at.y / f.zoom); f.step(1 / 60.0, box.Direct(1 / 60.0, here, away) ?? new MouseSample { p = here }); box.Step(1 / 60.0, at, held, 0.72, look, IntPtr.Zero, away, false); } }
            void Send(Plaything k, int what) => Native.SendMessage(box.Find(k).Handle, what, IntPtr.Zero, IntPtr.Zero);
            const double one = 0.03; box.Toggle(Plaything.yarn, 0.72); Run(0.5); Check("a toy is thrown, and somebody runs after it", box.Now?.toy == Plaything.yarn && box.Out.Length == 1 && f.stage != null);
            var was = box.Now; Run(1, 6, 2); Check("moving the mouse does not stop the game", box.Now == was);
            Send(Plaything.yarn, 0x201); held = true; Run(0.1); held = false; Run(one); Check("a click starts the next one", box.Now != null && box.Now != was);
            was = box.Now; Run(0.1, 45, 0); Send(Plaything.yarn, 0x201); held = true; Run(0.01, 14, 0); held = false; Run(one); Check("also when the hand is still moving", box.Now != null && box.Now != was); Run(1);
            var y = box.Find(Plaything.yarn); at.x = area.Left + 200; at.y = area.Top + 300; double x0 = y.x; int side = x0 < area.Left + area.Width / 2 ? 1 : -1; if (side < 0) at.x = area.Right - 200; Send(Plaything.yarn, 0x201); held = true; Run(0.5, 9 * side, 0); bool ends = box.Now == null; double x1 = y.x; held = false; Run(one); Check("dragging it ends the game", ends && f.stage == null && Math.Abs((x1 - x0) * side - 270) < 20, $"{(x1 - x0) * side:0} pixels"); Run(0.4); Check("and it can be thrown", (y.x - x1) * side > 60 && box.Now == null, $"{(y.x - x1) * side:0} pixels");
            Check("who comes back to the mouse", M.hypot(f.pos.x - at.x / f.zoom, f.pos.y + at.y / f.zoom) < 60);
            box.Toggle(Plaything.ufo, 0.72); Run(3); Check("two toys at once", box.Out.Length == 2 && box.Now?.toy == Plaything.ufo); Send(Plaything.yarn, 0x201); Run(one); Check("a click on the other one changes the game", box.Now?.toy == Plaything.yarn);
            away = true; Run(one); Check("a full screen ends it", box.Now == null && f.stage == null); Send(Plaything.yarn, 0x201); Run(one); Check("and nothing starts there", box.Now == null); away = false; Send(Plaything.ufo, 0x201); Run(3);
            Send(Plaything.yarn, 0x204); Run(one); Check("a right click puts one away", box.Out.SequenceEqual(new[] { Plaything.ufo }) && box.Now?.toy == Plaything.ufo); box.Toggle(Plaything.ufo, 0.72); Run(one); Check("choosing it again as well", box.Out.Length == 0 && box.Now == null && f.stage == null);
            foreach (var k in Toys.Thrown) box.Toggle(k, 0.72); Run(0.5); Check("all of them at once", box.Out.Length == Toys.Thrown.Length); box.End(); Run(4); int before = Toys.Thrown.Sum(k => box.Find(k).Shown); Run(2); int after = Toys.Thrown.Sum(k => box.Find(k).Shown); Check("toys that lie still cost nothing", after == before && !box.Busy, $"{after - before} pictures"); box.Clear(); Run(one); Check("and tidied up", box.Out.Length == 0 && !box.Busy);
        }
        finally { box.Clear(); ScreenToy.Where = old; }
    }

    /// Toys on the real screen, about 20 seconds. The mouse is scripted, and clicks go straight to the windows of the toys, so nobody's pointer moves.
    public static bool PlayScreen(string dir)
    {
        Directory.CreateDirectory(dir); var area = System.Windows.Forms.Screen.PrimaryScreen.WorkingArea; Native.GetCursorPos(out var at); double S = Native.Scale(at), cx = (area.Left + area.Width * 0.5) / S, cy = -(area.Top + area.Height * 0.5) / S; var model = new Model(); model.set.sounds = false; model.set.hidePointer = false; model.Select("marmalade");
        var o = new Overlay(model); int frames = 0; double worst = 0, before = 0, total = 0; var w = System.Diagnostics.Stopwatch.StartNew(); o.script = t => At(cx, cy); var slowest = new List<double>();
        o.watch = (t, c, f) => { double now = w.Elapsed.TotalMilliseconds; if (frames++ > 5) { total += now - before; lock (slowest) slowest.Add(now - before); worst = Math.Max(worst, now - before); } before = now; };
        bool Soon(Func<bool> f, double secs) => SpinWait.SpinUntil(() => { Thread.Sleep(10); return o.failed != null || f(); }, (int)(secs * 1000)) && o.failed == null;
        void Click(Plaything k, int button = 0x201) { var x = o.box.Find(k); if (x != null) Native.SendMessage(x.Handle, button, IntPtr.Zero, IntPtr.Zero); }
        void Near(string name) { var f = o.follower; int x = (int)(f.pos.x * S) - 220, y = (int)(-f.pos.y * S) - 260; using (var i = new Bitmap(440, 360)) { using (var g = Graphics.FromImage(i)) g.CopyFromScreen(x, y, 0, 0, i.Size); i.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png); } }
        o.Start(); Soon(() => frames > 30, 5); o.Toss(Plaything.yarn); Check("a toy comes out, and somebody plays with it", Soon(() => o.Out.Contains(Plaything.yarn) && o.Playing, 6)); double far = 0; Soon(() => { far = Math.Max(far, M.hypot(o.follower.pos.x - cx, o.follower.pos.y - cy)); return far > 250; }, 20); Check("it leaves the mouse for that", far > 250, far); Near("yarn");
        o.Toss(Plaything.ufo); Check("another toy is more interesting", Soon(() => o.box.Now?.toy == Plaything.ufo, 6) && o.Out.Length == 2); Check("it has the toy", Soon(() => o.box.Now?.stage.inside == true, 20)); Thread.Sleep(700); Near("ufo");
        var u = o.box.Find(Plaything.ufo); double k = model.set.size / 100; var over = new Native.POINT { x = (int)u.x, y = (int)(u.y - Math.Min(u.z, 60) * 0.9075 * k * u.S) }; Check("a toy that is played with can still be clicked", Native.WindowFromPoint(over) == u.Handle);
        var one = o.box.Now; Click(Plaything.ufo); Check("a click starts the next game", Soon(() => o.box.Now != null && o.box.Now != one, 6)); Click(Plaything.yarn); Check("a click on another toy as well", Soon(() => o.box.Now?.toy == Plaything.yarn, 6)); Thread.Sleep(1200);
        Click(Plaything.yarn, 0x204); Check("a right click puts it away", Soon(() => !o.Out.Contains(Plaything.yarn) && !o.Playing, 6)); o.Toss(Plaything.box); Check("into the box", Soon(() => o.box.Now?.stage.inside == true, 20)); Thread.Sleep(900); Near("box"); o.TidyUp(); Check("all toys are put away", Soon(() => o.Out.Length == 0 && !o.Playing, 6));
        Check("it comes back to the mouse", Soon(() => M.hypot(o.follower.pos.x - cx, o.follower.pos.y - cy) < 60, 10)); o.Stop(); double middle = 0; lock (slowest) { slowest.Sort(); if (slowest.Count > 0) middle = slowest[slowest.Count * 95 / 100]; }
        Check("nothing went wrong", o.failed == null && frames > 60, $"{frames} frames, {total / Math.Max(1, frames - 6):0.0} ms each (8 of them waiting), 95 of 100 below {middle:0.0} ms, longest {worst:0} ms, software drawing: {Renderer.Shared.Software} {o.failed}"); File.WriteAllText(Path.Combine(dir, "play.txt"), log.ToString()); return ok;
    }

    /// If a test gets stuck, writes down what every step was doing instead of just timing out.
    static string step = "start";
    static void Watch(string file, int seconds)
    {
        var main = Thread.CurrentThread;
        new Thread(() =>
        {
            Thread.Sleep(seconds * 1000);
#pragma warning disable 618
            string where; try { main.Suspend(); where = new System.Diagnostics.StackTrace(main, false).ToString(); } catch (Exception e) { where = e.Message; } finally { try { main.Resume(); } catch (ThreadStateException) { } }
#pragma warning restore 618
            File.WriteAllText(file, log + "FAIL stuck at " + step + "\n" + where); Environment.Exit(4);
        }) { IsBackground = true }.Start();
    }

    /// Every pointer: is the place that is clicked where it seems to be, does it move without a jump, and does Windows show what was drawn?
    static void PointerTests()
    {
        PointerSpec Of(PointerDesign d, double scale = 1) => new PointerSpec(d, null) { scale = scale }; Check("at least 20 pointers", Pointers.All.Length >= 20 && Pointers.All.Select(x => x.id).Distinct().Count() == Pointers.All.Length);
        var states = new[] { PointerState.arrow }.Concat(Pointers.Groups.SelectMany(g => g.states)).ToArray(); Check("every state once", states.Length == 14 && states.Distinct().Count() == 14 && ((PointerState[])Enum.GetValues(typeof(PointerState))).All(states.Contains));
        var results = new System.Collections.Concurrent.ConcurrentDictionary<string, string>(); System.Threading.Tasks.Parallel.ForEach(Pointers.All, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 4 }, d =>
        {
            string why = ""; PointerFilm normal = null;
            foreach (var x in states)
            {
                var a = PointerFilm.Make(Of(d), x); int f = a.frames.Length; if (x == PointerState.arrow) normal = a; bool still = x == PointerState.text || x == PointerState.precise, always = x == PointerState.busy || x == PointerState.starting || x == PointerState.drag || x == PointerState.help;
                if (f > 1 != (d.moves && !still || always)) why += $" {x}: {f} steps"; if (a.n > 96 || a.x < 0 || a.y < 0 || a.x >= a.n || a.y >= a.n) why += $" {x}: size {a.n}, click {a.x},{a.y}";
                if (!(x == PointerState.busy)) for (int i = 0; i < f; i++) if (a.Solid(i, x == PointerState.precise ? 5 : 3).there < 150) { why += $" {x}: nothing where it clicks in step {i}"; break; }
                if (f > 1) { var steps = Enumerable.Range(0, f - 1).Select(i => a.Between(i, i + 1)).ToArray(); if (a.Between(f - 1, 0) > 1.6 * steps.Max() + 3) why += $" {x}: jumps at the end, {a.Between(f - 1, 0):0} after {steps.Max():0}"; if (always && steps.Max() < 1) why += $" {x}: does not move"; }
                if (x != PointerState.arrow && a.n == normal.n && a.x == normal.x && Enumerable.Range(0, a.frames[0].Length).All(i => a.frames[0][i] == normal.frames[0][i])) why += $" {x}: looks like the arrow";
                var big = PointerFilm.Make(new PointerSpec(d, new PointerLook { tilt = 77, glow = 1, line = 4, shadow = 1 }) { scale = 2.5, size = 2.5, still = true }, x); if (big.n > 256 || big.x < 0 || big.x >= big.n || big.y < 0 || big.y >= big.n) why += $" {x}: big one {big.n}";
                double Turned(double t) => PointerFilm.Make(new PointerSpec(d, new PointerLook { tilt = t, shadow = 0 }) { scale = 2, still = true }, x).Solid(0).all; if (Math.Abs(Turned(130) / Turned(0) - 1) > 0.08) why += $" {x}: loses a part when turned, {Turned(0)} {Turned(130)}";
                var c = a.Cursor(); foreach (int i in f > 1 ? new[] { 0, 9 } : new[] { 0 }) { double off = c == IntPtr.Zero ? 999 : a.Off(c, i); if (off > 3) why += $" {x}: Windows shows something else in step {i}, {off:0.0}"; } Native.DestroyIcon(c);
            }
            results[d.id] = why;
        }); foreach (var d in Pointers.All) Check("pointer " + d.id, results[d.id] == "", results[d.id]);
        var dot = PointerFilm.Make(Of(Pointers.Find("dot"))); Check("the dot is as big as it always was", Math.Abs(dot.Solid(0).all - 64) < 8, dot.Solid(0).all);
        var s = new Settings { pointer = "katana" }; s.Look("katana", l => { l.main = "00FF88"; l.tilt = 30; }); s.Look("katana", l => l.glow = 0.7); var js = new System.Web.Script.Serialization.JavaScriptSerializer(); var t2 = js.Deserialize<Settings>(js.Serialize(s)); t2.Check(); var p = new PointerSpec(t2, Style.Builtins[0]);
        Check("a changed pointer is kept", p.design.id == "katana" && p.main == "00FF88" && p.second == p.design.second && p.tilt == 30 && p.glow == 0.7 && p.line == p.design.line, p.Key); t2.Forget("katana"); Check("and can be put back", new PointerSpec(t2, Style.Builtins[0]).main == p.design.main);
        var bad = js.Deserialize<Settings>("{\"pointer\":\"nope\",\"pointerPlain\":[\"text\",\"what\",\"text\",null],\"pointerSize\":900,\"pointerOpacity\":-4,\"pointers\":{\"neon\":{\"main\":\"zz\",\"line\":1e9,\"tilt\":-5000},\"what\":{},\"dot\":null}}"); bad.Check(); var q = new PointerSpec(bad.pointers["neon"] == null ? null : Pointers.Find("neon"), bad.LookOf("neon")); Check("nonsense in the settings does no harm", bad.pointer == "dot" && bad.pointerSize == 2.5 && bad.pointerOpacity == 0.3 && bad.pointers.Count == 1 && bad.pointerPlain.Count == 1 && q.main == q.design.main && q.line == 4 && q.tilt == 0, q.Key);
        bad = js.Deserialize<Settings>("{\"pointers\":null,\"pointerPlain\":null}"); bad.Check(); Check("no pointers in the settings", bad.pointers.Count == 0 && bad.pointerPlain.Count == 0); var old = js.Deserialize<Settings>("{\"selected\":\"fox\",\"hidePointer\":true,\"showDot\":true}"); old.Check(); Check("older settings keep the dot", old.pointer == "dot" && old.hidePointer && old.showDot && new PointerSpec(old, Style.Builtins[0]).states.Count == 13);
        s.pointerMatch = true; var fox = Style.Builtins.First(x => x.id == "fox"); Check("takes the character's colours", new PointerSpec(s, fox).second == fox.fur && new PointerSpec(s, fox).main != "00FF88");
        var maker = new PointerMaker(); maker.Want(Of(Pointers.Find("fish"))); Check("made beside everything else", SpinWait.SpinUntil(() => maker.Ready != null, 5000) && maker.Ready.key == Of(Pointers.Find("fish")).Key); var all = new PointerSpec(new Settings { pointer = "paw" }, fox); SpinWait.SpinUntil(() => { maker.Want(all); Thread.Sleep(5); return maker.Ready.key == all.Key && maker.Ready.whole; }, 10000); Check("with all its states", maker.Ready.whole && all.states.All(x => maker.Ready[x] != null));
    }

    public static bool StudioTest(string dir)
    {
        Directory.CreateDirectory(dir); Watch(Path.Combine(dir, "studio.txt"), 240);
        var app = new System.Windows.Application { ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown }; var model = new Model(); model.set.sounds = false; model.set.powers = PowerLevel.full; model.Select("tuxedo");
        var s = new Studio(model); s.Show(); Exception bad = null; app.DispatcherUnhandledException += (o, e) => { bad = e.Exception; e.Handled = true; };
        void Wait(double secs) { var f = new DispatcherFrame(); var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(secs) }; t.Tick += (o, e) => { t.Stop(); f.Continue = false; }; t.Start(); Dispatcher.PushFrame(f); }
        Wait(1.5); s.Snap(Path.Combine(dir, "studio-style.png")); Shot(Path.Combine(dir, "studio-screen.png")); int steps = 0;
<<<<<<< HEAD
        foreach (var now in s.ClickEverything()) { step = now; Wait(0.06); steps++; if (now == "cursor tab") { Wait(0.4); s.Snap(Path.Combine(dir, "studio-cursor.png")); s.ScrollCursor(10000); Wait(0.25); s.Snap(Path.Combine(dir, "studio-cursor-sounds.png")); s.ExpandSound("voice-picture"); Wait(0.25); s.ScrollCursor(10000); Wait(0.2); s.Snap(Path.Combine(dir, "studio-cursor-variants.png")); s.ScrollCursor(0); Wait(0.15); } if (now == "style Emoji") { Wait(0.4); s.Snap(Path.Combine(dir, "studio-emoji.png")); } if (bad != null) { Check(now, false, bad); break; } }
=======
        foreach (var now in s.ClickEverything()) { step = now; Wait(0.06); steps++; if (now == "cursor tab") { Wait(0.4); s.Snap(Path.Combine(dir, "studio-cursor.png")); } if (now == "style Emoji") { Wait(0.4); s.Snap(Path.Combine(dir, "studio-emoji.png")); } if (now == "style Voltpaw") { s.Do(Act.run, true); Wait(0.8); s.Snap(Path.Combine(dir, "studio-hero.png")); } if (bad != null) { Check(now, false, bad); break; } }
>>>>>>> adi/main
        Check("every button works", bad == null, steps + " presses");
        var picked = s.Paint(Mood.Part.accent); model.Select("frostbun"); Wait(0.8); Check("the window takes the character's colours", s.Paint(Mood.Part.accent) == Mood.Of(model.Current)[Mood.Part.accent] && s.Paint(Mood.Part.accent) != picked && bad == null, bad);
        foreach (var l in Lang.All)
        {
            step = "language " + l.id; model.Speak(l.id); var on = new[] { "bear", "tuxedo", "phoenix", "marmalade", "dragon", "kage", "penguin", "neo", "midnight" };
            bool all = l.id == "en" || l.id == "vi"; for (int i = 0; i < on.Length; i++) if (all || i == 0 || i == Studio.Tabs - 1) { model.Select(on[i]); s.OpenTab(i); Wait(0.15); s.Snap(Path.Combine(dir, l.id + "-" + i + ".png")); }
        }
        Check("switches languages while open", bad == null && model.custom.Count == 0, bad); step = "language list"; s.OpenLanguages(true); Wait(0.3); Check("the list of languages opens", s.LanguagesOpen); s.OpenLanguages(false); Wait(0.3); Check("and closes", !s.LanguagesOpen && bad == null, bad); model.Speak("en");
        step = "every setting"; int pressed = 0; for (int i = 0; i < Studio.Tabs; i++) { model.Select("tuxedo"); pressed += s.ClickForm(i); Wait(0.05); } Check("every setting moves", pressed > 60 && bad == null, pressed + " " + bad); foreach (var x in model.custom.ToList()) model.Remove(x); s.OpenTab(0);
        step = "colour picker"; var picker = s.OpenPicker(); Wait(0.3); Check("the colour picker opens", picker != null && picker.IsOpen && bad == null, bad); if (picker != null) picker.IsOpen = false;
        step = "own styles"; model.Select("fox"); model.Edit(x => x.fur = "3366FF"); model.Add(Style.Surprise()); Wait(0.6); s.Snap(Path.Combine(dir, "studio-own.png")); Check("own styles appear", model.custom.Count == 2 && bad == null, bad);
        step = "closing"; s.Close(); Wait(0.2); Check("closes", bad == null, bad); File.WriteAllText(Path.Combine(dir, "studio.txt"), log.ToString()); return ok;
    }
}
