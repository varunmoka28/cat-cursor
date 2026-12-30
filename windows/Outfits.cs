using System;
using System.Collections.Generic;

/// Where hats and clothes are found in the settings.
enum Genre { everyday, future, anime, fun }

/// What the app knows about a hat. ears: 1 they stand up as always, 0.6 only their tips come through, 0.4 the same but short, 0 it hides them.
/// covers: it sits on top of the head, where others have horns or a crest. tall: small pictures have to leave more room around the head.
sealed class Fit { public string tint; public float ears = 1; public bool covers, tall; }

sealed partial class Style
{
    /// The colour people expect of a hat is used until somebody picks another one.
    public static readonly Dictionary<Hat, Fit> Fits = new Dictionary<Hat, Fit>
    {
        [Hat.none] = new Fit { tint = "D8392F" }, [Hat.santa] = new Fit { tint = "D8392F", covers = true }, [Hat.crown] = new Fit { tint = "F6C443", covers = true, tall = true }, [Hat.leaf] = new Fit { tint = "EBDCA8", ears = 0.4f, covers = true, tall = true },
        [Hat.beanie] = new Fit { tint = "3E8EDE", ears = 0.6f, covers = true }, [Hat.cap] = new Fit { tint = "E2483D", ears = 0.6f, covers = true }, [Hat.wizard] = new Fit { tint = "5B3FA8", ears = 0.6f, covers = true, tall = true },
        [Hat.flowers] = new Fit { tint = "F27FA5" }, [Hat.headphones] = new Fit { tint = "F25C7A" }, [Hat.shades] = new Fit { tint = "20232B" },
        // Tech.cs
        [Hat.visor] = new Fit { tint = "22E6FF" },
        [Hat.astronaut] = new Fit { tint = "F4F6FA", covers = true, tall = true },
        [Hat.catset] = new Fit { tint = "FF4FA3", ears = 0.4f, tall = true },
        [Hat.mecha] = new Fit { tint = "E9EDF3", ears = 0, covers = true, tall = true },
        [Hat.knight] = new Fit { tint = "DDE4EE", ears = 0, covers = true, tall = true },
        [Hat.goggles] = new Fit { tint = "8A5A34" },
        // Tales.cs
        [Hat.ribbon] = new Fit { tint = "F0445E", tall = true },
        [Hat.halo] = new Fit { tint = "FFD65A", tall = true },
        [Hat.horns] = new Fit { tint = "C2283A", covers = true, tall = true },
        [Hat.samurai] = new Fit { tint = "A3202B", ears = 0, covers = true, tall = true },
        [Hat.ninja] = new Fit { tint = "2B3560" },
        [Hat.tiara] = new Fit { tint = "FFD65A", covers = true },
        // Fun.cs
        [Hat.shark] = new Fit { tint = "6C93B5", ears = 0, covers = true, tall = true },
        [Hat.frog] = new Fit { tint = "6CC04A", ears = 0, covers = true, tall = true },
        [Hat.pirate] = new Fit { tint = "2A2430", ears = 0.6f, covers = true, tall = true },
        [Hat.chef] = new Fit { tint = "FFFFFF", ears = 0, covers = true, tall = true },
        [Hat.viking] = new Fit { tint = "9AA3AF", ears = 0, covers = true, tall = true },
        [Hat.mushroom] = new Fit { tint = "7E4FC4", ears = 0, covers = true, tall = true },
        [Hat.detective] = new Fit { tint = "A98253", ears = 0, covers = true },
    };
    /// The same for what is worn on the body.
    public static readonly Dictionary<Accessory, string> Tints = new Dictionary<Accessory, string>
    {
        [Accessory.neon] = "FF2FA0", [Accessory.space] = "F4F6FA", [Accessory.armour] = "DDE4EE", [Accessory.jetpack] = "E0453A",
        [Accessory.sailor] = "2F4FA8", [Accessory.kimono] = "C8324A", [Accessory.ninja] = "262B45", [Accessory.angel] = "FFFFFF", [Accessory.bat] = "4A2A6A", [Accessory.fairy] = "8FE3FF",
        [Accessory.shark] = "6C93B5", [Accessory.pirate] = "8E2433", [Accessory.dino] = "57B65A", [Accessory.duck] = "FFD23F", [Accessory.chef] = "FFFFFF", [Accessory.detective] = "A98253",
    };
    /// The colours a special coat looks best in: main, second, inside of the ears, power.
    public static readonly Dictionary<Pattern, string[]> Coats = new Dictionary<Pattern, string[]>
    {
        [Pattern.galaxy] = new[] { "1B1340", "7A3FD0", "FF7AC8", "7FD8FF" },
        [Pattern.circuit] = new[] { "12152A", "1E2547", "2A3260", "22E6FF" },
        [Pattern.hologram] = new[] { "BFE9FF", "F7B8F0", "FFE9FB", "9CF5E4" },
        [Pattern.lava] = new[] { "2A1A1C", "FF6A1F", "FFB347", "FF5A1A" },
        [Pattern.crystal] = new[] { "7FD3F7", "D9F4FF", "A9E4FF", "59C2FF" },
        [Pattern.pixel] = new[] { "5BB85A", "2F7D46", "BDE58B", "FFE15A" },
        [Pattern.candy] = new[] { "FFF1F6", "FF7FB0", "FFC2D9", "7FE0D0" },
        [Pattern.skeleton] = new[] { "1C1D2B", "F2F4EE", "3A3C55", "9CFF6A" },
        [Pattern.robot] = new[] { "C9D2DE", "5C6B80", "8C9AAF", "3CE0FF" },
        [Pattern.sakura] = new[] { "FFE4EC", "FF9CBC", "FFB9CE", "FF7FA9" },
        [Pattern.gold] = new[] { "F2B632", "FFE9A0", "C98518", "FFE07A" },
        [Pattern.bee] = new[] { "FFC72E", "2A2018", "FFE9A8", "FFB300" },
    };
}
