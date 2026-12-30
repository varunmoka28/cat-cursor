using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;

static class Store
{
    /// Tests set CATCURSOR_DIR and get their own settings, so they never touch the real ones.
    public static readonly string Folder = Environment.GetEnvironmentVariable("CATCURSOR_DIR") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Cat Cursor");
    static Store() { Directory.CreateDirectory(Folder); }
    public static void Write(string name, object o)
    {
        string p = Path.Combine(Folder, name), t = p + ".new";
        File.WriteAllText(t, new JavaScriptSerializer().Serialize(o));
        if (File.Exists(p)) File.Replace(t, p, null); else File.Move(t, p);
    }
}

/// How much of a hero's power is shown. Automatic is light over Remote Desktop, where every changed pixel has to be sent, and full everywhere else.
enum PowerLevel { auto, off, light, full }

sealed class Settings
{
<<<<<<< HEAD
    public string selected = "midnight", language = "", look = "yarn", toy = "yarn";       // no language follows the computer
    public bool enabled = true, hidePointer = true, showDot = true, hideTyping = true, naps = true, quietFullscreen = true, quietSystem = true, pauseBattery = true, pauseIdle = true, sounds = true;
    public double size = 72, opacity = 1, soundVolume = 0.5;
=======
    public string selected = "midnight", language = "", toy = "yarn";       // no language follows the computer
    public bool enabled = true, hidePointer = true, showDot = true, hideTyping = true, naps = true, sounds = true, hideFull = true;
    public string ride = "none";
    public double size = 72, distance = 0, opacity = 1, soundVolume = 0.5;
    public PowerLevel powers = PowerLevel.auto;
    // The little ones that walk behind it, see Flock.cs. Sizes and shapes are compared with the big one.
    /// Names over their heads. The character has its own, the little ones get theirs from this list, with commas between them.
    /// Which shows it puts on by itself when nobody touches anything, see Theatre.Mixes.
    public string stunts = "none";
    public bool names = false; public string flockNames = "";
    public string BabyName(int n) { var l = (flockNames ?? "").Split(',', ';', '，', '、'); return n < l.Length ? l[n].Trim() : ""; }
    public bool flock = false; public int flockCount = 4; public double flockSize = 0.45, flockGap = 1.25, flockRound = 1.1, flockHead = 1.15, flockEars = 1;
    public string flockKind = "same", flockColour = "same", flockTint = "FFD23F", flockForm = "line";
    public string card = "";        // what the cat is drawn with, see Renderer.Choose

    // The pointer. hidePointer = false leaves Windows' own arrow, showDot = false shows none at all, otherwise it is the design in `pointer`.
    public string pointer = "dot";
    public double pointerSize = 1, pointerOpacity = 1;
    public bool pointerMatch;
    /// The states that keep the pointer of Windows, see Pointers.Groups.
    public List<string> pointerPlain = new List<string>();
    /// What was changed about each design. The cat's thread reads this, so it is replaced, never changed in place.
    public Dictionary<string, PointerLook> pointers = new Dictionary<string, PointerLook>();
    public PointerLook LookOf(string id) { PointerLook l = null; pointers?.TryGetValue(id ?? "", out l); return l ?? new PointerLook(); }
    public void Look(string id, Action<PointerLook> change) { var l = LookOf(id).Copy(); change(l); pointers = new Dictionary<string, PointerLook>(pointers) { [id] = l }; }
    public void Forget(string id) { var d = new Dictionary<string, PointerLook>(pointers); d.Remove(id); pointers = d; }
    public void Check()
    {
        double In(double v, double lo, double hi, double own) => double.IsNaN(v) ? own : Math.Max(lo, Math.Min(hi, v)); pointer = Pointers.Find(pointer).id; pointerSize = In(pointerSize, 0.6, 2.5, 1); pointerOpacity = In(pointerOpacity, 0.3, 1, 1);
        if (Array.IndexOf(Theatre.Mixes, stunts) < 0) stunts = "none"; flockNames = flockNames ?? ""; if (flockNames.Length > 300) flockNames = flockNames.Substring(0, 300);
        flockCount = Math.Max(1, Math.Min(Flock.Most, flockCount)); flockSize = In(flockSize, 0.25, 0.7, 0.45); flockGap = In(flockGap, 0.6, 2.5, 1); flockRound = In(flockRound, 0.8, 1.35, 1.1); flockHead = In(flockHead, 0.85, 1.3, 1.15); flockEars = In(flockEars, 0.5, 1.5, 1);
        if (!Flock.Kinds.Contains(flockKind)) flockKind = "same"; flockColour = Flock.Read<FlockColour>(flockColour).ToString(); flockForm = Flock.Read<FlockForm>(flockForm).ToString(); if (flockTint == null || flockTint.Length != 6 || !flockTint.All(Uri.IsHexDigit)) flockTint = "FFD23F";
        pointerPlain = (pointerPlain ?? new List<string>()).Where(x => Pointers.Groups.Any(g => g.id == x)).Distinct().ToList();
        pointers = (pointers ?? new Dictionary<string, PointerLook>()).Where(x => x.Value != null && Pointers.Find(x.Key).id == x.Key).ToDictionary(x => x.Key, x => x.Value.Checked());
    }
>>>>>>> adi/main
}

sealed class Model
{
    public Settings set = new Settings();
    /// The colour of the yarn: it goes with whoever plays with it. For drawings that don't know the model.
    public static volatile string Accent = "E5B437";
    static string Yarn(Style s) { if (s.animal == Animal.picture) return s.accent; var c = Mood.Of(s)[Mood.Part.accent]; return Style.Hex(c.R, c.G, c.B); }
    public readonly List<Style> custom = new List<Style>();
    volatile Style now = Style.Builtins[0];
    public Style Current => now;                    // the cat's thread reads this, so a style is replaced, never changed in place
    public event Action Changed;                    // the style, or the list of styles
    public event Action Toggled, Spoke;             // Spoke: another language was chosen
    Timer saving;
    /// The other half of the app while the settings window is open, see Link. `guest`: this is the window's half, which never touches the files.
    public Link link; readonly bool guest;

    public Model(bool guest = false)
    {
        this.guest = guest; if (guest) return;      // it is told everything
        var js = new JavaScriptSerializer(); string s = Path.Combine(Store.Folder, "settings.json"), l = Path.Combine(Store.Folder, "styles.json");
        try { if (File.Exists(s)) set = js.Deserialize<Settings>(File.ReadAllText(s)) ?? set; } catch (Exception e) when (e is ArgumentException || e is InvalidOperationException || e is IOException) { }
        set.size = Math.Max(36, Math.Min(150, set.size)); set.distance = Math.Max(0, Math.Min(200, set.distance)); set.opacity = Math.Max(0.3, Math.Min(1, set.opacity)); set.soundVolume = Math.Max(0.05, Math.Min(1, set.soundVolume));
        if (!Enum.IsDefined(typeof(PowerLevel), set.powers)) set.powers = PowerLevel.auto;
        set.Check(); Renderer.Choose(set.card);
        Lang.Use(set.language);
        try { if (File.Exists(l)) custom.AddRange(js.Deserialize<List<Dictionary<string, object>>>(File.ReadAllText(l)).Select(Style.FromJson)); }
        catch (Exception e) when (!(e is OutOfMemoryException)) { custom.Clear(); try { File.Copy(l, Path.Combine(Store.Folder, "styles-unreadable-" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".json")); } catch (IOException) { } }
        now = Find(); Accent = Yarn(now);
    }
    Style Find() => custom.Concat(Style.Builtins).FirstOrDefault(x => x.id == set.selected) ?? Style.Builtins[0];
    public IEnumerable<Style> All => Style.Builtins.Concat(custom);
    public PowerLevel Level => LevelFor(set.powers, Native.Remote);
    /// How much light the way of getting around may use. Somebody who picked a rainbow wants to see it, also with the powers turned off.
    public PowerLevel RideLevel => LevelFor(set.powers == PowerLevel.off ? PowerLevel.auto : set.powers, Native.Remote);
    public static PowerLevel LevelFor(PowerLevel chosen, bool remote) => chosen != PowerLevel.auto ? chosen : remote ? PowerLevel.light : PowerLevel.full;
    void Touch() { now = Find(); Accent = Yarn(now); SaveSoon(); Changed?.Invoke(); }
    public void Select(string id) { set.selected = id; Touch(); }

    /// Changing a built-in style makes a copy first, so the originals always stay.
    public void Edit(Action<Style> change)
    {
        var old = now; var s = old.Copy(); change(s);
        if (s.Key == old.Key) return;
        if (s.IsBuiltin) { s.id = NewId(); if (s.name == old.name) s.name = Lang.L("edit.copyName", "name", old.Title); custom.Add(s); set.selected = s.id; }
        else { int i = custom.FindIndex(x => x.id == s.id); if (i < 0) return; custom[i] = s; }
        Touch();
    }
    static string NewId() => Guid.NewGuid().ToString().ToUpperInvariant();
    public void Add(Style s) { custom.Add(s); Select(s.id); }
    public void Duplicate() { var s = now.Copy(); s.id = NewId(); s.name = CopyName(now.Title); Add(s); }
    /// "My Fox", and not "My My Fox" for a copy of a copy.
    public static string CopyName(string n)
    {
        var around = Lang.L("edit.copyName").Split(new[] { "{name}" }, StringSplitOptions.None); string a = around[0], b = around[around.Length - 1];
        return (a + b) != "" && n.StartsWith(a, StringComparison.Ordinal) && n.EndsWith(b, StringComparison.Ordinal) && n.Length > a.Length + b.Length ? n : Lang.L("edit.copyName", "name", n);
    }
    public void Speak(string id) { set.language = id; Lang.Use(id); link?.Again(nameof(Settings.language)); SaveSoon(); Spoke?.Invoke(); }
    public void Remove(Style s) { custom.RemoveAll(x => x.id == s.id); if (set.selected == s.id) set.selected = "midnight"; Touch(); }
    public void UsePicture(string file) { string n = NewId() + Path.GetExtension(file); File.Copy(file, Path.Combine(Store.Folder, n)); Edit(s => { s.animal = Animal.picture; s.imageFile = n; }); }

    public void Toggle(bool on) { if (set.enabled == on) return; set.enabled = on; SaveSoon(); Toggled?.Invoke(); }
    public void Sound(Act a) { if (set.sounds) Sounds.Play(a, now.animal, set.soundVolume); }

    static readonly FieldInfo[] Parts = typeof(Settings).GetFields(BindingFlags.Public | BindingFlags.Instance); const string Own = "styles";
    /// Every setting, and the list of own styles, each as a text of its own.
    public Dictionary<string, string> State()
    {
        var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }; var d = Parts.ToDictionary(p => p.Name, p => js.Serialize(p.GetValue(set)));
        d[Own] = js.Serialize(custom.Select(s => s.ToJson()).ToArray()); return d;
    }
    /// Something was changed in the other half. `set` stays the same object, because the window holds on to it.
    public void Take(Dictionary<string, string> d)
    {
        var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }; bool was = set.enabled;
        foreach (var p in Parts) if (d.TryGetValue(p.Name, out var v)) p.SetValue(set, js.Deserialize(v, p.FieldType));
        if (d.TryGetValue(Own, out var l)) { var own = js.Deserialize<List<Dictionary<string, object>>>(l).Select(Style.FromJson).ToList(); lock (custom) { custom.Clear(); custom.AddRange(own); } }
        bool look = d.ContainsKey(Own) || d.ContainsKey(nameof(Settings.selected)), spoke = d.ContainsKey(nameof(Settings.language));
        if (d.ContainsKey(nameof(Settings.card))) Renderer.Choose(set.card);
        if (look) { now = Find(); Accent = Yarn(now); }
        if (spoke) { if (set.language.StartsWith("added/")) Lang.Reload(); Lang.Use(set.language); }
        SaveSoon(); if (look) Changed?.Invoke(); if (spoke) Spoke?.Invoke(); if (set.enabled != was) Toggled?.Invoke();
    }

    public void SaveSoon() { link?.Soon(); if (guest) return; if (saving == null) saving = new Timer(_ => Save()); saving.Change(400, Timeout.Infinite); }
    public void Save()
    {
        if (guest) { link?.Send(); return; }
        lock (custom) try { Store.Write("settings.json", set); Store.Write("styles.json", custom.ToArray().Select(s => s.ToJson()).ToArray()); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }        // disk full or locked: try again at the next change
    }

    const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public bool AtLogin
    {
        get { using (var k = Registry.CurrentUser.OpenSubKey(Run)) return k?.GetValue("Cat Cursor") is string s && s.IndexOf(Program.Exe, StringComparison.OrdinalIgnoreCase) >= 0; }
        set { using (var k = Registry.CurrentUser.CreateSubKey(Run)) if (value) k.SetValue("Cat Cursor", "\"" + Program.Exe + "\" --background"); else k.DeleteValue("Cat Cursor", false); }
    }
}
