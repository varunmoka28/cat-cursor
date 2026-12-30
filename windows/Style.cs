using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;

// Member names match the Mac app's styles.json, so styles can be shared between the two.
enum Animal { cat, fox, bunny, bear, dog, panda, penguin, phoenix, dragon, loong, tiger, leopard, lion, wolf, husky, redpanda, duck, pig, mouse, goat, centaur, food, picture }     // cat.hlsl knows them by number
enum Pattern { solid, tabby, tuxedo, patches, points, spots, suit, hood, galaxy, circuit, hologram, lava, crystal, pixel, candy, skeleton, robot, sakura, gold, bee }     // from galaxy on: coats.hlsl. Styles are saved with the number
enum Accessory { none, collar, bow, santa, cape, scarf, sweater, hoodie, star, overalls, skirt,     // and these. The Santa hat is a hat now: here it is only for styles from the Mac
    neon, space, armour, jetpack,  sailor, kimono, ninja, angel, bat, fairy,  shark, pirate, dino, duck, chef, detective }     // Tech.cs, Tales.cs and Fun.cs
enum Hat { none, santa, crown, leaf, beanie, cap, wizard, flowers, headphones, shades,
    visor, astronaut, catset, mecha, knight, goggles,  ribbon, halo, horns, samurai, ninja, tiara,  shark, frog, pirate, chef, viking, mushroom, detective }
/// What a character of the kind `food` is made of. food.hlsl knows them by number, and styles are saved with the name.
enum Dish { burger, donut, sushi, boba, avocado, strawberry }
enum Power { none, lightning, fire, ice, quake, shadow, stars }

/// Everything that makes one character look different from another. Colours are "RRGGBB".
sealed partial class Style
{
    public string id = Guid.NewGuid().ToString().ToUpperInvariant(), name = "Midnight";
    public Animal animal = Animal.cat;
    public Pattern pattern = Pattern.solid;
    public string fur = "050505", fur2 = "2A2A2A", eye = "E5B437", pupil = "050505";
    public float pupilSize = 0.68f, eyeSize = 1;
    public string outline = "FAFAF7";
    public float outlineWidth = 1;
    public string inner = "161616";
    public bool nose = false;
    public string accent = "E5B437";
    public Accessory accessory = Accessory.none;
    public string accessoryColor = "D8392F";
    public float chub = 1, head = 1, ears = 1, tail = 1, fluff = 1;
    public string word = "MEOW!", emoji = "\U0001F438", imageFile = null;
    public Power hero = Power.none;
    public Dish dish = Dish.burger;
    public Hat hat = Hat.none;
    public string hatColor = "D8392F";

    public static string[] AnimalLabels => Enum.GetNames(typeof(Animal)).Select(n => Lang.L("animal." + n)).ToArray();
    public static string[] PatternLabels => Enum.GetNames(typeof(Pattern)).Select(n => Lang.L("pattern." + n)).ToArray();
    /// Everything that is worn around the neck or on the body.
    public static readonly Accessory[] Clothes = ((Accessory[])Enum.GetValues(typeof(Accessory))).Where(x => x != Accessory.santa).ToArray();
    public static string[] AccessoryLabels => Clothes.Select(n => Lang.L("wear." + n)).ToArray();
    public static string[] HatLabels => Enum.GetNames(typeof(Hat)).Select(n => Lang.L("hat." + n)).ToArray();
    public static string[] PowerLabels => Enum.GetNames(typeof(Power)).Select(n => Lang.L("power." + n)).ToArray();
    public static string Word(Animal a) => new[] { "MEOW!", "YIP!", "SQUEAK!", "ROAR!", "WOOF!", "NOM NOM!", "NOOT!", "SKREE!", "RAWR!", "GRRR!", "GROWL!", "HISS!", "ROAR!", "AWOO!", "AROO!", "EEP!", "QUACK!", "OINK!", "SQUEAK!", "BAA!", "NEIGH!", "YUM!", "HEY!" }[(int)a];
    /// These have markings of their own, which show when the pattern is "solid".
    public static bool Marked(Animal a) => a >= Animal.panda && a != Animal.picture;
    /// These are built like the cat, with a coat, ears, snout and tail of their own. The inner colour is their belly and cheeks too.
    public static bool Wild(Animal a) => a >= Animal.tiger && a <= Animal.redpanda;
    /// Duck, pig, mouse and goat, see Farm.cs.
    public static bool Farm(Animal a) => a >= Animal.duck && a <= Animal.goat;
    public static bool BigCat(Animal a) => a >= Animal.tiger && a <= Animal.lion;
    /// A long snout, always with a dark nose on its tip.
    public static bool Snout(Animal a) => a == Animal.fox || a == Animal.dog || a == Animal.wolf || a == Animal.husky;
    /// How bushy the tail is when somebody becomes this animal.
    public static float Fluff(Animal a) => a == Animal.fox ? 2.4f : a == Animal.wolf ? 2.1f : a == Animal.husky ? 2.3f : a == Animal.redpanda ? 2.5f : 1;
    /// The colour people expect of a hat. It is used until somebody picks another one.
    public static string HatTint(Hat h) => Fits[h].tint;
    /// These sit on top of the head, where others have horns or a crest.
    public static bool Covers(Hat h) => Fits[h].covers;
    /// A hero's suit, with boots and a belt in the colour of the cape.
    public static bool Suit(Pattern p) => p == Pattern.suit || p == Pattern.hood;
    public static bool Bird(Animal a) => a == Animal.penguin || a == Animal.phoenix || a == Animal.duck;
    public static bool Drake(Animal a) => a == Animal.dragon || a == Animal.loong;
    public static bool Bear(Animal a) => a == Animal.bear || a == Animal.panda;

    /// The basic ones below, then those in costume.
    public static readonly Style[] Builtins; static Style() { Builtins = Basics.Concat(Costume.Characters(Basics)).ToArray(); }      // runs after everything else in this class is ready
    static readonly Style[] Basics = {
        new Style { id = "midnight" },
        new Style { id = "marmalade", name = "Marmalade", pattern = Pattern.tabby, fur = "F08C2E", fur2 = "B9531A", eye = "FFFFFF", pupil = "1A1210", pupilSize = 0.84f, inner = "F6B07A" },
        new Style { id = "tuxedo", name = "Tuxedo", pattern = Pattern.tuxedo, fur = "17181C", fur2 = "FBFAF6", eye = "8CCB5E", pupil = "0B0B0B", pupilSize = 0.7f, outline = "D9DCE3", inner = "E9A7A7", nose = true, accessory = Accessory.bow },
        new Style { id = "calico", name = "Calico", pattern = Pattern.patches, fur = "FBF5EA", fur2 = "E58A3A", eye = "5B9E6B", pupil = "171310", pupilSize = 0.74f, outline = "C9BBA6", inner = "F2B6AC", nose = true },
        new Style { id = "siamese", name = "Siamese", pattern = Pattern.points, fur = "EFE2CC", fur2 = "4A382F", eye = "6FB6E8", pupil = "14202B", pupilSize = 0.62f, inner = "6B5145" },
        new Style { id = "smoke", name = "Smoke", pattern = Pattern.tabby, fur = "8E97A3", fur2 = "59626F", eye = "F2D24B", pupil = "15181C", pupilSize = 0.66f, inner = "C8A3A6", nose = true, accessory = Accessory.collar, chub = 1.1f },
        new Style { id = "fox", name = "Fox", animal = Animal.fox, pattern = Pattern.tuxedo, fur = "E2642B", fur2 = "FFF6EA", eye = "2A1712", pupil = "1A0E0A", pupilSize = 0.9f, eyeSize = 0.85f, inner = "3A2019", nose = true, ears = 1.05f, tail = 1.05f, fluff = 2.6f, word = "YIP!" },
        new Style { id = "bunny", name = "Bunny", animal = Animal.bunny, fur = "FFF9F3", fur2 = "F3DCD3", eye = "3A2B2B", pupil = "241919", pupilSize = 0.9f, outline = "D9C6BF", inner = "F6B8BE", nose = true, accent = "F08CA0", word = "SQUEAK!" },
        new Style { id = "bear", name = "Bear", animal = Animal.bear, fur = "8A5A3A", fur2 = "D9B48C", eye = "20130C", pupil = "160C07", pupilSize = 0.9f, eyeSize = 0.8f, inner = "D9B48C", nose = true, chub = 1.18f, word = "ROAR!" },
        new Style { id = "puppy", name = "Puppy", animal = Animal.dog, pattern = Pattern.patches, fur = "FFF4E2", fur2 = "A86A3D", eye = "2A1B12", pupil = "1B110B", pupilSize = 0.9f, outline = "CDB79C", inner = "A86A3D", nose = true, accessory = Accessory.collar, accessoryColor = "3E8EDE", word = "WOOF!" },
        new Style { id = "santa", name = "Santa Paws", hat = Hat.santa },
        new Style { id = "frog", name = "Emoji", animal = Animal.picture, word = "RIBBIT!" },
        // Birds have their beak and feet in the inner colour, dragons their horns. The accessory colour is also a dragon's wings and spines, and the tips of a phoenix.
        new Style { id = "panda", name = "Panda", animal = Animal.panda, fur = "FFFDF8", fur2 = "23242B", eye = "FFFFFF", pupil = "14151A", pupilSize = 0.78f, eyeSize = 0.85f, outline = "C6C9D1", inner = "23242B", nose = true, accent = "6DBE5B", chub = 1.18f, word = "NOM NOM!" },
        new Style { id = "penguin", name = "Penguin", animal = Animal.penguin, fur = "2C3654", fur2 = "FFFFFF", eye = "1A1C26", pupil = "0C0D12", pupilSize = 0.9f, eyeSize = 0.85f, inner = "FF9D2B", accent = "5BB8F0", accessory = Accessory.bow, accessoryColor = "E23B3B", word = "NOOT!" },
        new Style { id = "phoenix", name = "Phoenix", animal = Animal.phoenix, fur = "E2381F", fur2 = "FFC233", eye = "FFFFFF", pupil = "2A0D08", pupilSize = 0.76f, eyeSize = 0.9f, inner = "F59A14", accent = "FF7A1A", accessoryColor = "FFE066", word = "SKREE!", hero = Power.fire },
        new Style { id = "dragon", name = "Dragon", animal = Animal.dragon, fur = "3FAE5C", fur2 = "FFEDB0", eye = "FFFFFF", pupil = "14251A", pupilSize = 0.74f, inner = "FFF3D2", accent = "FFB52E", accessoryColor = "FF6B2C", word = "RAWR!", hero = Power.fire },
        new Style { id = "loong", name = "Golden Loong", animal = Animal.loong, fur = "F3B52B", fur2 = "FFF1C4", eye = "FFFFFF", pupil = "3A1408", pupilSize = 0.74f, inner = "A65A2A", accent = "FFD84A", accessoryColor = "D9332A", word = "GRRR!", hero = Power.lightning },
        // The wild ones: fur2 is the stripes, rosettes, mane or mask.
        new Style { id = "tiger", name = "Tiger", animal = Animal.tiger, fur = "F3892B", fur2 = "2B1A14", eye = "FFFFFF", pupil = "1F140C", pupilSize = 0.72f, eyeSize = 0.9f, inner = "FFF5E6", nose = true, accent = "FFB43A", chub = 1.12f, word = "GROWL!" },
        new Style { id = "leopard", name = "Leopard", animal = Animal.leopard, fur = "F0B94F", fur2 = "3B2519", eye = "FFFFFF", pupil = "22160C", pupilSize = 0.7f, eyeSize = 0.9f, inner = "FFF4DD", nose = true, accent = "FFC94D", word = "HISS!" },
        new Style { id = "lion", name = "Lion", animal = Animal.lion, fur = "EDB05A", fur2 = "9A5226", eye = "FFFFFF", pupil = "26160C", pupilSize = 0.74f, eyeSize = 0.88f, inner = "FFEBC8", nose = true, accent = "FFB648", chub = 1.1f, word = "ROAR!" },
        new Style { id = "wolf", name = "Wolf", animal = Animal.wolf, fur = "8A94A2", fur2 = "454E5C", eye = "FFD25A", pupil = "14171C", pupilSize = 0.52f, eyeSize = 0.88f, inner = "F1F3F5", nose = true, accent = "7FB2E8", fluff = 2.1f, word = "AWOO!" },
        new Style { id = "husky", name = "Husky", animal = Animal.husky, fur = "4A5364", fur2 = "FFFFFF", eye = "58BDF2", pupil = "10151C", pupilSize = 0.5f, eyeSize = 0.92f, outline = "D5DAE2", inner = "F3BDB8", nose = true, accent = "58BDF2", fluff = 2.3f, word = "AROO!" },
        new Style { id = "redpanda", name = "Red Panda", animal = Animal.redpanda, fur = "CB5A2B", fur2 = "38201A", eye = "FFFFFF", pupil = "1C100C", pupilSize = 0.86f, eyeSize = 0.82f, inner = "FFF3E2", nose = true, accent = "FF9150", chub = 1.08f, tail = 1.05f, fluff = 2.5f, word = "EEP!" },
        // The farm: the inner colour is the duck's beak and feet, the pig's and mouse's ears, snout and paws, the goat's horns and hooves.
        new Style { id = "duck", name = "Duck", animal = Animal.duck, fur = "FFD84A", fur2 = "FFF1B8", eye = "20160C", pupil = "120B06", pupilSize = 0.9f, eyeSize = 0.85f, inner = "FF8F2B", accent = "5BB8F0", chub = 1.08f, head = 1.06f, word = "QUACK!" },
        new Style { id = "pig", name = "Pig", animal = Animal.pig, fur = "FFB9C6", fur2 = "FFDCE3", eye = "2A1418", pupil = "190A0D", pupilSize = 0.9f, eyeSize = 0.82f, inner = "F58BA2", accent = "FF7E9D", chub = 1.2f, word = "OINK!" },
        new Style { id = "mouse", name = "Mouse", animal = Animal.mouse, fur = "A9AFBC", fur2 = "F4F1EE", eye = "17181D", pupil = "0B0B0E", pupilSize = 0.9f, eyeSize = 0.9f, inner = "F7A9B8", accent = "FFD25A", chub = 0.98f, word = "SQUEAK!" },
        new Style { id = "goat", name = "Goat", animal = Animal.goat, fur = "FBF6EC", fur2 = "C9A27A", eye = "F2C14E", pupil = "1C140C", pupilSize = 0.6f, eyeSize = 1, outline = "DDD3C3", inner = "8A6B4F", accent = "8CCB5E", word = "BAA!" },
        // Half horse: fur is the horse, fur2 the hair and tail, inner the skin.
        new Style { id = "centaur", name = "Centaur", animal = Animal.centaur, fur = "A5673F", fur2 = "4A2A1C", eye = "3F7FBF", pupil = "14202B", pupilSize = 0.74f, eyeSize = 0.95f, inner = "FFD9BC", accent = "FFC94D", word = "NEIGH!" },
        // Good enough to eat: fur, fur2 and inner are three of its layers, see Food.cs.
        new Style { id = "burger", name = "Burger", animal = Animal.food, dish = Dish.burger, fur = "EDA95A", fur2 = "7A4527", eye = "2B1710", pupil = "1A0D08", pupilSize = 0.9f, eyeSize = 0.85f, inner = "7CC94B", accent = "FFC83D", word = "YUM!" },
        new Style { id = "donut", name = "Donut", animal = Animal.food, dish = Dish.donut, fur = "E3A866", fur2 = "FF8FBF", eye = "2B1710", pupil = "1A0D08", pupilSize = 0.9f, eyeSize = 0.78f, inner = "FFF1D6", accent = "7FD8FF", word = "SWEET!" },
        new Style { id = "sushi", name = "Sushi", animal = Animal.food, dish = Dish.sushi, fur = "FFFDF6", fur2 = "FF8A4C", eye = "20242B", pupil = "101318", pupilSize = 0.9f, eyeSize = 0.85f, outline = "E4E7EB", inner = "24382F", accent = "FF8A4C", word = "NOM NOM!" },
        new Style { id = "boba", name = "Boba", animal = Animal.food, dish = Dish.boba, fur = "D9A878", fur2 = "3A2018", eye = "2B1710", pupil = "1A0D08", pupilSize = 0.9f, eyeSize = 0.85f, inner = "FFF3E0", accent = "FF7FA8", word = "SLURP!" },
        new Style { id = "avocado", name = "Avocado", animal = Animal.food, dish = Dish.avocado, fur = "4F8A3C", fur2 = "E4EE9A", eye = "20301A", pupil = "10190C", pupilSize = 0.9f, eyeSize = 0.85f, inner = "8A5430", accent = "B7E06A", word = "YUM!" },
        new Style { id = "strawberry", name = "Strawberry", animal = Animal.food, dish = Dish.strawberry, fur = "F2445B", fur2 = "FFE59A", eye = "3F0B16", pupil = "1F050A", pupilSize = 0.9f, eyeSize = 0.88f, inner = "5DB84A", accent = "FF8FA8", word = "SWEET!" },
        // Heroes: fur2 is the suit, accessoryColor the cape and boots, accent the power.
        new Style { id = "voltpaw", name = "Voltpaw", pattern = Pattern.hood, fur = "FFD9A0", fur2 = "4B2A9B", eye = "FFFFFF", pupil = "1B1036", pupilSize = 0.72f, inner = "FFC83D", nose = true, accent = "27C4F5", accessory = Accessory.cape, accessoryColor = "FFC21F", word = "ZAP!", hero = Power.lightning },
        new Style { id = "emberfox", name = "Emberfox", animal = Animal.fox, pattern = Pattern.suit, fur = "E2642B", fur2 = "2C2A33", eye = "FFFFFF", pupil = "1A0E0A", pupilSize = 0.75f, eyeSize = 0.95f, inner = "3A2019", nose = true, accent = "FF7A1A", accessory = Accessory.cape, accessoryColor = "E8352B", ears = 1.05f, tail = 1.05f, fluff = 2.6f, word = "FWOOSH!", hero = Power.fire },
        new Style { id = "frostbun", name = "Frostbun", animal = Animal.bunny, pattern = Pattern.suit, fur = "FFFFFF", fur2 = "3D8FD1", eye = "FFFFFF", pupil = "123A5E", pupilSize = 0.78f, outline = "D3E6F2", inner = "A9DCF5", nose = true, accent = "5BC4F0", accessory = Accessory.cape, accessoryColor = "BFEAFB", word = "BRRR!", hero = Power.ice },
        new Style { id = "bouldor", name = "Bouldor", animal = Animal.bear, pattern = Pattern.suit, fur = "A8704A", fur2 = "1F8A63", eye = "FFFFFF", pupil = "160C07", pupilSize = 0.75f, eyeSize = 0.9f, inner = "D9B48C", nose = true, accent = "E0A03A", accessory = Accessory.cape, accessoryColor = "E8702A", chub = 1.24f, word = "BOOM!", hero = Power.quake },
        new Style { id = "duskclaw", name = "Duskclaw", pattern = Pattern.hood, fur = "8D8797", fur2 = "1E1B2B", eye = "7CF0B4", pupil = "10131A", pupilSize = 0.5f, inner = "4A3F6B", accent = "7A4FE0", accessory = Accessory.cape, accessoryColor = "5038B0", word = "POOF!", hero = Power.shadow },
        new Style { id = "novahound", name = "Novahound", animal = Animal.dog, pattern = Pattern.suit, fur = "FFF4E2", fur2 = "0F8B8D", eye = "FFFFFF", pupil = "1B110B", pupilSize = 0.78f, outline = "CDB79C", inner = "A86A3D", nose = true, accent = "FFC933", accessory = Accessory.cape, accessoryColor = "F0569A", word = "TA-DA!", hero = Power.stars },
    };
    /// What people read. A style is saved with its English words, and words somebody typed are never translated.
    public string Title { get { var b = Builtins.FirstOrDefault(x => x.id == id); return b != null && b.name == name ? Lang.L("style." + id) : name; } }
    public string Says => Words.TryGetValue(word ?? "", out var k) ? Lang.L("word." + k) : word;
    static readonly Dictionary<string, string> Words = new Dictionary<string, string> { ["MEOW!"] = "meow", ["YIP!"] = "yip", ["SQUEAK!"] = "squeak", ["ROAR!"] = "roar", ["WOOF!"] = "woof", ["HEY!"] = "hey", ["RIBBIT!"] = "ribbit", ["ZAP!"] = "zap", ["FWOOSH!"] = "fwoosh", ["BRRR!"] = "brrr", ["BOOM!"] = "boom", ["POOF!"] = "poof", ["TA-DA!"] = "tada", ["NOM NOM!"] = "nomnom", ["NOOT!"] = "noot", ["SKREE!"] = "skree", ["RAWR!"] = "rawr", ["GRRR!"] = "grrr", ["GROWL!"] = "growl", ["HISS!"] = "hiss", ["AWOO!"] = "awoo", ["AROO!"] = "aroo", ["EEP!"] = "eep", ["QUACK!"] = "quack", ["OINK!"] = "oink", ["BAA!"] = "baa", ["NEIGH!"] = "neigh", ["SWEET!"] = "sweet", ["SLURP!"] = "slurp",
        ["BZZT!"] = "bzzt", ["WOW!"] = "wow", ["BEEP!"] = "beep", ["GG!"] = "gg", ["HUZZAH!"] = "huzzah", ["WHEEE!"] = "wheee", ["HI!"] = "hi", ["HAH!"] = "hah", ["HEHE!"] = "hehe", ["CHOMP!"] = "chomp", ["ARRR!"] = "arrr", ["YUM!"] = "yum", ["BOING!"] = "boing", ["AHA!"] = "aha", ["BZZZ!"] = "bzzz", ["AHEM!"] = "ahem" };
    public bool IsBuiltin => Builtins.Any(b => b.id == id);
    public Style Copy() => (Style)MemberwiseClone();

    static readonly FieldInfo[] Fields = typeof(Style).GetFields(BindingFlags.Public | BindingFlags.Instance);
    /// Every setting in one string: used to compare styles and to name cached pictures.
    public string Key => string.Join("|", Fields.Select(f => Convert.ToString(f.GetValue(this), System.Globalization.CultureInfo.InvariantCulture)));

    public Dictionary<string, object> ToJson()
    {
        var d = new Dictionary<string, object>();
        foreach (var f in Fields)
        {
            var v = f.GetValue(this);
            if (v == null || v is Power.none || v is Hat.none || v is Dish.burger) continue;      // the Mac app leaves "no power" out too
            d[f.Name] = v is Pattern p ? (int)p : v is Enum ? v.ToString() : v;
        }
        if (hat == Hat.santa && accessory == Accessory.none) d["accessory"] = "santa";      // that is how the Mac app knows it
        return d;
    }
    public static Style FromJson(IDictionary<string, object> d)
    {
        var s = new Style();
        foreach (var f in Fields)
        {
            if (!d.TryGetValue(f.Name, out var v) || v == null) continue;
            if (f.FieldType.IsEnum) { var e = Enum.Parse(f.FieldType, Convert.ToString(v)); if (Enum.IsDefined(f.FieldType, e)) f.SetValue(s, e); }
            else if (f.FieldType == typeof(float)) { var x = Convert.ToSingle(v); if (!float.IsNaN(x) && !float.IsInfinity(x)) f.SetValue(s, x); }
            else f.SetValue(s, Convert.ChangeType(v, f.FieldType));
        }
        if (s.accessory == Accessory.santa) { if (s.hat == Hat.none) { s.hat = Hat.santa; s.hatColor = s.accessoryColor; } s.accessory = Accessory.none; }
        return s;
    }

    static readonly Random R = new Random();
    static double In(double a, double b) => a + (b - a) * R.NextDouble();
    static T Pick<T>(params T[] l) => l[R.Next(l.Length)];
    public static Style Surprise()
    {
        var s = new Style { name = Pick(Lang.L("surprise.names").Split(',', '，', '、').Select(x => x.Trim()).Where(x => x != "").DefaultIfEmpty("Biscuit").ToArray()), animal = Pick(Animal.cat, Animal.cat, Animal.cat, Animal.fox, Animal.bunny, Animal.bear, Animal.dog, Animal.panda, Animal.penguin, Animal.phoenix, Animal.dragon, Animal.loong, Animal.tiger, Animal.leopard, Animal.lion, Animal.wolf, Animal.husky, Animal.redpanda, Animal.duck, Animal.pig, Animal.mouse, Animal.goat, Animal.centaur, Animal.food) };
        s.word = Word(s.animal); s.pattern = Marked(s.animal) ? Pattern.solid : (Pattern)R.Next(6);       // hero suits are not picked by chance
        double h = In(0, 1); bool dark = R.Next(2) == 0;
        s.fur = Hsb(h, In(0.15, 0.7), dark ? In(0.1, 0.35) : In(0.75, 1));
        s.fur2 = Hsb(h + In(-0.08, 0.08), In(0.2, 0.7), dark ? In(0.6, 1) : In(0.3, 0.6));
        s.eye = Hsb(h + 0.5, 0.65, 0.95); s.pupil = "101010"; s.pupilSize = (float)In(0.6, 0.85);
        s.inner = Hsb(0.98, 0.3, 0.92); s.nose = R.Next(2) == 0; s.accent = s.eye;
        if (s.animal == Animal.food) { s.PutDish(Pick((Dish[])Enum.GetValues(typeof(Dish)))); s.word = Array.Find(Basics, x => x.animal == Animal.food && x.dish == s.dish).word; }       // random colours would no longer look like something to eat
        s.accessory = Pick(Clothes); s.accessoryColor = Hsb(h + 0.35, 0.75, 0.85); s.hat = R.Next(2) == 0 ? Hat.none : (Hat)R.Next(Enum.GetNames(typeof(Hat)).Length); s.hatColor = Hsb(h + 0.62, 0.65, 0.9);
        s.chub = (float)In(0.88, 1.22); s.head = (float)In(0.9, 1.15); s.ears = (float)In(0.8, 1.25); s.tail = (float)In(0.7, 1.2);
        s.fluff = Fluff(s.animal) != 1 ? Fluff(s.animal) : (float)In(0.9, 1.9);
        double luck = In(0, 1); if (luck < 0.35) { s.hat = Hat.none; s.accessory = Accessory.none; s.PutSet(Pick(Costume.All)); } else if (luck < 0.5) s.PutCoat((Pattern)R.Next((int)Pattern.galaxy, Enum.GetNames(typeof(Pattern)).Length));      // sometimes a whole costume, sometimes a special coat
        return s;
    }
    static string Hsb(double h, double s, double b)
    {
        h = (h - Math.Floor(h)) * 6;
        double F(double n) { double k = (n + h) % 6; return b - b * s * Math.Max(0, Math.Min(Math.Min(k, 4 - k), 1)); }
        return Hex((int)Math.Round(F(5) * 255), (int)Math.Round(F(3) * 255), (int)Math.Round(F(1) * 255));
    }
    public static string Hex(int r, int g, int b) => $"{r:X2}{g:X2}{b:X2}";
    public static Color Rgb(string hex, double alpha = 1)
    {
        int.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out var v);
        return Color.FromArgb((int)(Math.Max(0, Math.Min(1, alpha)) * 255), v >> 16 & 255, v >> 8 & 255, v & 255);
    }
    public static V4 Vec(string hex) { var c = Rgb(hex); return new V4(c.R / 255f, c.G / 255f, c.B / 255f, 1); }
}
