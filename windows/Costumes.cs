using System;
using System.Collections.Generic;
using System.Linq;

/// A whole outfit: something on the head, something on the body, sometimes a coat, a power and a word. One click puts it on anybody.
sealed class Costume
{
    public string id, hatColor, wearColor, accent, word; public Genre genre; public Hat hat; public Accessory wear; public Pattern? coat; public Power hero;

    public static readonly Costume[] All =
    {
        new Costume { id = "neon", genre = Genre.future, hat = Hat.visor, wear = Accessory.neon, coat = Pattern.circuit, hero = Power.lightning, word = "BZZT!" },
        new Costume { id = "astro", genre = Genre.future, hat = Hat.astronaut, wear = Accessory.space, hero = Power.stars, accent = "7FD8FF", word = "WOW!" },
        new Costume { id = "mecha", genre = Genre.future, hat = Hat.mecha, wear = Accessory.jetpack, coat = Pattern.robot, word = "BEEP!" },
        new Costume { id = "gamer", genre = Genre.future, hat = Hat.catset, wear = Accessory.hoodie, wearColor = "5B4BE0", word = "GG!" },
        new Costume { id = "knight", genre = Genre.future, hat = Hat.knight, wear = Accessory.armour, word = "HUZZAH!" },
        new Costume { id = "pilot", genre = Genre.future, hat = Hat.goggles, wear = Accessory.scarf, wearColor = "E0453A", word = "WHEEE!" },
        new Costume { id = "school", genre = Genre.anime, hat = Hat.ribbon, wear = Accessory.sailor, word = "HI!" },
        new Costume { id = "magic", genre = Genre.anime, hat = Hat.tiara, wear = Accessory.fairy, hero = Power.stars, accent = "FF8AD0", word = "TA-DA!" },
        new Costume { id = "samurai", genre = Genre.anime, hat = Hat.samurai, wear = Accessory.kimono, word = "HAH!" },
        new Costume { id = "ninja", genre = Genre.anime, hat = Hat.ninja, wear = Accessory.ninja, hero = Power.shadow, accent = "7A4FE0", word = "POOF!" },
        new Costume { id = "angel", genre = Genre.anime, hat = Hat.halo, wear = Accessory.angel, word = "HI!" },
        new Costume { id = "devil", genre = Genre.anime, hat = Hat.horns, wear = Accessory.bat, hero = Power.fire, accent = "FF5A2A", word = "HEHE!" },
        new Costume { id = "shark", genre = Genre.fun, hat = Hat.shark, wear = Accessory.shark, word = "CHOMP!" },
        new Costume { id = "frog", genre = Genre.fun, hat = Hat.frog, wear = Accessory.duck, word = "RIBBIT!" },
        new Costume { id = "pirate", genre = Genre.fun, hat = Hat.pirate, wear = Accessory.pirate, word = "ARRR!" },
        new Costume { id = "chef", genre = Genre.fun, hat = Hat.chef, wear = Accessory.chef, word = "YUM!" },
        new Costume { id = "viking", genre = Genre.fun, hat = Hat.viking, wear = Accessory.cape, wearColor = "8E3B2E", word = "ROAR!" },
        new Costume { id = "mushroom", genre = Genre.fun, hat = Hat.mushroom, wear = Accessory.overalls, wearColor = "3E8EDE", word = "BOING!" },
        new Costume { id = "detective", genre = Genre.fun, hat = Hat.detective, wear = Accessory.detective, word = "AHA!" },
        new Costume { id = "dino", genre = Genre.fun, wear = Accessory.dino, word = "RAWR!" },
        new Costume { id = "bee", genre = Genre.fun, wear = Accessory.fairy, coat = Pattern.bee, wearColor = "D8F1FF", word = "BZZZ!" },
        new Costume { id = "royal", genre = Genre.fun, hat = Hat.crown, wear = Accessory.cape, coat = Pattern.gold, wearColor = "B3202F", word = "AHEM!" },
    };
    public static Costume Find(string id) => All.FirstOrDefault(x => x.id == id);
    public string Title => Lang.L("set." + id);

    /// The ready-made ones on the shelf: who wears what.
    public static IEnumerable<Style> Characters(Style[] basics)
    {
        foreach (var (id, name, from, set) in new[] {
            ("neo", "Neo Neon", "midnight", "neon"), ("comet", "Comet", "redpanda", "astro"), ("sprocket", "Sprocket", "husky", "mecha"), ("combo", "Combo", "bunny", "gamer"), ("whiskers", "Sir Whiskers", "lion", "knight"),
            ("mimi", "Mimi", "calico", "school"), ("luna", "Luna", "bunny", "magic"), ("ronin", "Ronin", "tiger", "samurai"), ("kage", "Kage", "wolf", "ninja"), ("cloud", "Cloud", "puppy", "angel"), ("imp", "Imp", "midnight", "devil"),
            ("chompy", "Chompy", "penguin", "shark"), ("puddle", "Puddle", "marmalade", "frog"), ("captain", "Captain Paws", "fox", "pirate"), ("dumpling", "Dumpling", "panda", "chef"), ("bjorn", "Bjorn", "bear", "viking"), ("rex", "Rex", "puppy", "dino"), ("midas", "Midas", "leopard", "royal") })
        { var s = basics.First(x => x.id == from).Copy(); s.id = id; s.name = name; s.PutSet(Find(set)); yield return s; }
    }
}

sealed partial class Style
{
    /// The outfit it wears, what it looked like before, the coat under a special one, and a dragon's or phoenix's own wing colour while it wears something else. All empty for most characters.
    public string costume, before, under, wings;

    public static bool Special(Pattern p) => p >= Pattern.galaxy;
    /// Wings, spines and plumes. A special coat covers them too.
    public string WingColour => !Special(pattern) ? wings ?? accessoryColor : pattern == Pattern.circuit ? accent : fur2;
    static string[] Parts(string s, int n) { var a = (s ?? "").Split(new[] { ';' }, n); return a.Length == n ? a : null; }
    static T Read<T>(string s) where T : struct => Enum.TryParse(s, out T v) && Enum.IsDefined(typeof(T), v) ? v : default(T);

    /// Another coat. A special one brings its own colours, and gives the old ones back when it is taken off.
    public void PutCoat(Pattern p)
    {
        if (Special(p) && p != pattern) { if (!Special(pattern) || under == null) under = string.Join(";", fur, fur2, inner, accent); var c = Coats[p]; fur = c[0]; fur2 = c[1]; inner = c[2]; accent = c[3]; }
        else if (!Special(p) && Special(pattern)) { var u = Parts(under, 4); if (u != null) { fur = u[0]; fur2 = u[1]; inner = u[2]; accent = u[3]; } under = null; }
        pattern = p;
    }
    /// Another dish comes in its own colours, because a donut in the colours of a burger looks like neither.
    public void PutDish(Dish d)
    {
        var b = Array.Find(Basics, x => x.animal == Animal.food && x.dish == d); dish = d; if (Special(pattern)) { under = string.Join(";", b.fur, b.fur2, b.inner, b.accent); return; }
        fur = b.fur; fur2 = b.fur2; inner = b.inner; accent = b.accent; eye = b.eye; pupil = b.pupil; pupilSize = b.pupilSize; eyeSize = b.eyeSize; outline = b.outline;
    }
    /// Another hat comes in its own colour, unless the colour was changed.
    public void PutHat(Hat h) { if (hat == Hat.none || hatColor == HatTint(hat)) hatColor = HatTint(h); hat = h; }
    /// So do clothes. Dragons and the phoenix keep the colour of their wings.
    public void PutWear(Accessory a)
    {
        bool winged = Drake(animal) || animal == Animal.phoenix; if (winged && accessory == Accessory.none && a != Accessory.none && wings == null) wings = accessoryColor;
        if (a == Accessory.none && wings != null) { accessoryColor = wings; wings = null; }
        else if (Tints.TryGetValue(a, out var c)) { if (accessory == Accessory.none || winged && accessoryColor == wings || accessoryColor == "D8392F" || Tints.TryGetValue(accessory, out var old) && old == accessoryColor) accessoryColor = c; }
        else if (Tints.TryGetValue(accessory, out var mine) && mine == accessoryColor) accessoryColor = "D8392F";
        accessory = a;
    }
    /// A whole outfit, or null to take it off. What was there before comes back then.
    public void PutSet(Costume c)
    {
        var worn = Costume.Find(costume);
        if (worn != null)
        {
            var b = Parts(before, 9); if (b == null) { hat = Hat.none; PutWear(Accessory.none); PutCoat(Pattern.solid); hero = Power.none; }
            else
            {
                if (worn.coat != null && pattern == worn.coat) PutCoat(Read<Pattern>(b[5])); accent = b[7]; hat = Read<Hat>(b[0]); hatColor = b[1]; PutWear(Read<Accessory>(b[2])); accessoryColor = b[3]; hero = Read<Power>(b[4]); word = b[8]; wings = b[6] == "" ? null : b[6];
            }
        }
        costume = before = null; if (c == null) return;
        before = string.Join(";", hat, hatColor, accessory, accessoryColor, hero, pattern, wings, accent, word); costume = c.id;
        hat = c.hat; hatColor = c.hatColor ?? HatTint(c.hat); accessory = accessory == Accessory.none ? accessory : Accessory.collar; PutWear(c.wear); accessoryColor = c.wearColor ?? (Tints.TryGetValue(c.wear, out var t) ? t : accessoryColor);
        if (c.coat != null) PutCoat(c.coat.Value); hero = c.hero; if (c.accent != null) accent = c.accent; if (c.word != null) word = c.word;
    }
    /// The outfit, as long as nothing of it was swapped for something else.
    public Costume Wears { get { var c = Costume.Find(costume); return c != null && hat == c.hat && accessory == c.wear && (c.coat == null || pattern == c.coat) ? c : null; } }
    public static Genre Of(Hat h) => h >= Hat.shark ? Genre.fun : h >= Hat.ribbon ? Genre.anime : h >= Hat.visor ? Genre.future : Genre.everyday;
    public static Genre Of(Accessory a) => a >= Accessory.shark ? Genre.fun : a >= Accessory.sailor ? Genre.anime : a >= Accessory.neon ? Genre.future : Genre.everyday;
}
