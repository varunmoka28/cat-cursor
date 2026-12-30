using System;
using static M;

/// The future and games: Hat 10 to 15, Accessory 11 to 14. tech.hlsl paints what lies flat on the body and the face.
sealed partial class Rig
{
    // Shared by a hat and the clothes that go with it, so that both look like one outfit
    const string TechOrange = "FF7A2F", TechRed = "E0453A", TechPlume = "C4283C", TechBrass = "E9B44C", TechDark = "2B3040", TechNight = "191C2E", TechIce = "8FD8FF";
    /// A wave that gets quicker when it runs. Both waves keep their own speed, or it would jump.
    float TechWave(float slow, float fast, float shift, float wind) => sin(time * slow + shift) * (1 - wind) + sin(time * fast + shift) * wind;
    /// A helmet that leaves the face free: a ball a bit behind the head. tech.hlsl paints a rim where the two meet.
    void TechShell(Part part, float ink) => Add(H(-4, 0, 3.5f), 20.5f * hs, H(-4, 0, 3.6f), 20.5f * hs, part, 0, side: ink);

    /// A plate over each cheek, below the eyes.
    void TechCheek(float y, float ink) => Add(H(1, y * 14, -4), 6.8f * hs, H(6.5f, y * 12, -12.5f), 5 * hs, Part.shine, 0, side: ink);

    void TechHat(Style s, float wind)
    {
        float light = Ink(s.hatColor), dark = Ink(TechDark), flat = 1 - 0.45f * OnBack;
        switch (s.hat)
        {
            case Hat.visor:     // the glass and the eyes behind it are painted
                foreach (float y in Sides)
                {
                    Disc(H(0.5f, y * 16, 1), 7 * hs, H(0.5f, y * 20, 1), 6.2f * hs, Part.shine, 0.9f, ink: dark); Disc(H(0.5f, y * 20, 1), 4 * hs, H(0.5f, y * 21.4f, 1), 3.4f * hs, Part.neon, 0.6f, ink: light);
                    Add(H(-2, y * 19.4f, 4), 2.6f * hs, H(-12, y * 20.5f, 13), 1.1f * hs, Part.shine, 0, side: dark);
                }
                break;
            case Hat.astronaut: TechBowl(s, wind); break;
            case Hat.catset:
            {
                V3 last = H(3, 20.5f, 3);
                for (int i = 1; i <= 8; i++) { float a = i / 8f * PI; V3 q = H(3, 20.5f * cos(a), 3 + 19.5f * sin(a)); Add(last, 2.6f * hs, q, 2.6f * hs, Part.paint, 0, side: dark); last = q; }
                foreach (float y in Sides)
                {
                    Disc(H(2, y * 16, 0.5f), 9.4f * hs, H(2, y * 19, 0.5f), 9.2f * hs, Part.paint, 0.9f, ink: dark); Disc(H(2, y * 19, 0.5f), 8 * hs, H(2, y * 20.8f, 0.5f), 7.8f * hs, Part.neon, 0.6f, ink: light); Disc(H(2, y * 20.6f, 0.5f), 5.8f * hs, H(2, y * 23, 0.5f), 4.8f * hs, Part.paint, 0.9f, ink: dark);
                    // A cat's ear: dark inside, with a tube of light around it
                    V3 tip = H(1.5f, y * 15.5f, 37 * flat), a = H(3.5f, y * 5.5f, 23), b = H(3.5f, y * 18.5f, 15), low = H(1.5f, y * 12, 19.5f);
                    Add(low, 5.6f * hs, V3.Mix(low, tip, 0.75f), 1.6f * hs, Part.paint, 0, side: dark); Add(a, 1.9f * hs, tip, 1.7f * hs, Part.neon, 0, side: light); Add(b, 1.9f * hs, tip, 1.7f * hs, Part.neon, 0, side: light);
                }
                V3 bend = H(15, 16.5f, -11);
                Add(H(5, 20.5f, -4), 1.4f * hs, bend, 1.3f * hs, Part.paint, 0, side: dark); Add(bend, 1.3f * hs, H(20, 9.5f, -13.5f), 1.3f * hs, Part.paint, 0, side: dark); Ball(H(20.5f, 8.5f, -13.6f), 3.1f * hs, Part.paint, dark);
                break;
            }
            case Hat.mecha:
            {
                // A blade along the middle, guards on the cheeks, and an aerial on each ear
                float red = Ink(TechRed); V3 top = H(8.5f, 0, 25.5f), crown = H(-6, 0, 30 * flat); TechShell(Part.shine, light);
                Add(H(14, 0, 15), 2.6f * hs, top, 3.6f * hs, Part.shine, 0, side: red); Add(top, 3.6f * hs, crown, 3.4f * hs, Part.shine, 0, side: red); Add(crown, 3.4f * hs, H(-20, 0, 23 * flat), 2 * hs, Part.shine, 0, side: red); Add(H(4, 0, 21), 4 * hs, H(-14, 0, 18.5f), 3.6f * hs, Part.shine, 0, side: red);
                foreach (float y in Sides)
                {
                    Add(H(14, y * 3, 10.6f), 2.8f * hs, H(6.5f, y * 16, 14.5f), 3.8f * hs, Part.shine, 0, side: light); TechCheek(y, red);
                    Disc(H(-1, y * 16, 3), 7.4f * hs, H(-1, y * 21.5f, 3), 6 * hs, Part.shine, 1, ink: light); Disc(H(-1, y * 21.5f, 3), 3.8f * hs, H(-1, y * 22.6f, 3), 3.4f * hs, Part.shine, 0.6f, ink: dark);
                    Add(H(-3, y * 21, 7), 3 * hs, H(-15, y * 25.5f, 7 + 16 * flat), 1.2f * hs, Part.shine, 0, side: red);
                }
                Ball(H(16.2f, 0, 13), 3.3f * hs, Part.neon, Ink("35E0FF"));
                break;
            }
            case Hat.knight:
            {
                // The visor is pushed up, with a slit to look through, a gold ridge and a rivet on each side
                V3 last = H(-3, 0, 23); TechShell(Part.shine, light); Add(H(1.5f, 0, 11.5f), 17.4f * hs, H(15.5f, 0, 18.5f), 6.4f * hs, Part.shine, 0, side: Ink(s.hatColor, 0.9f)); Add(H(15.8f, 0, 25.6f), 1.6f * hs, H(2, 0, 28.8f), 2 * hs, Part.gold, 0);
                foreach (float y in Sides)
                {
                    TechCheek(y, light); Disc(H(1, y * 17, 7), 4.6f * hs, H(1, y * 20.5f, 7), 3.8f * hs, Part.gold, 0.8f);
                    Add(H(19.2f, 0, 23.2f), 1.5f * hs, H(14.2f, y * 7.6f, 21.8f), 1.5f * hs, Part.paint, 0, side: dark); Add(H(14.2f, y * 7.6f, 21.8f), 1.5f * hs, H(9.6f, y * 11.2f, 20.6f), 1.4f * hs, Part.paint, 0, side: dark);
                }
                for (int i = 1; i <= 5; i++)
                {
                    float t = i / 5f, w = TechWave(2.3f, 8.5f, -t * 2.6f, wind) * t; V3 q = H(-3 - 29 * t * t - 9 * wind * t, w * 3.4f, 23 - 2 * OnBack + ((17 - 8 * OnBack) * sin(t * 2.7f) - 4 * wind * t + w * 1.2f) * flat);
                    Add(last, (i == 1 ? 3.4f : 5 + 3 * sin((t - 0.2f) * 3)) * hs, q, (i == 5 ? 2.8f : 5 + 3 * sin(t * 3)) * hs, Part.paint, 1, side: Ink(TechPlume)); last = q;
                }
                break;
            }
            case Hat.goggles:
            {
                V3 Strap(float a) => H(-1 + 17.5f * cos(a), 18 * sin(a), 9 + 3.5f * cos(a));       // lower at the back
                for (int i = 0; i < 10; i++) Add(Strap(i * PI / 5), 2.7f * hs, Strap((i + 1) * PI / 5), 2.7f * hs, Part.hat, 0);
                Add(H(15.5f, 2, 13.5f), 1.8f * hs, H(15.5f, -2, 13.5f), 1.8f * hs, Part.shine, 0, side: Ink(TechBrass));
                foreach (float y in Sides)
                {
                    V3 c = H(10, y * 7.6f, 14.5f), n = (F * 0.8f + U * 0.55f + L * (y * 0.22f)) * hs;
                    Disc(c, 8 * hs, c + n * 4.6f, 7.2f * hs, Part.shine, 0.9f, ink: Ink(TechBrass)); Disc(c + n * 4.6f, 5.2f * hs, c + n * 5.6f, 4.8f * hs, Part.shine, 0.5f, ink: Ink("58C4E0"));
                    Ball(c + n * 6 + (U * 1.8f + L * 1.6f) * hs, 1.2f * hs, Part.white);
                }
                break;
            }
        }
    }

    /// An astronaut's helmet. Ears like a cat's get pockets of glass, long ones come out through a seal.
    void TechBowl(Style s, float wind)
    {
        float ice = Ink(TechIce), orange = Ink(TechOrange), white = Ink(s.hatColor), e = s.ears, back = pose.earBack; var kind = s.animal; bool bunny = kind == Animal.bunny;
        Add(H(0, 0, 2), 27 * hs, H(0, 0, 3), 27 * hs, Part.glass, 0, side: ice);
        Disc(H(-1, 0, -21.8f), 19 * hs, H(-1, 0, -18.3f), 21 * hs, Part.shine, 1, ink: orange); Disc(H(-1, 0, -18.3f), 22 * hs, H(-1, 0, -14.6f), 22.5f * hs, Part.shine, 1.2f, ink: white);
        bool pointed = !bunny && !Style.Bird(kind) && !Style.Drake(kind) && !Style.Bear(kind) && !Style.BigCat(kind) && kind != Animal.dog && !Style.Farm(kind) && kind != Animal.centaur;
        foreach (float y in Sides)
        {
            Disc(H(-1, y * 23, 1), 8 * hs, H(-1, y * 28.5f, 1), 6.8f * hs, Part.shine, 1.2f, ink: white); Disc(H(-1, y * 28.5f, 1), 4 * hs, H(-1, y * 29.6f, 1), 3.5f * hs, Part.shine, 0.6f, ink: orange);
            if (pointed)
            {
                float tall = ((kind == Animal.redpanda ? 19 : 24) - 6 * back) * e * (1 - pose.tuck * 0.55f);
                Add(H(-2.5f - 4 * back, y * (11 + 2 * back), 9 + tall * 0.5f), 10 * hs, H(-4 - 11 * back, y * (13 + 6 * back), 10 + tall), 3.6f * hs, Part.glass, 0, side: ice);
            }
            else if (bunny)
            {
                float flop = 0.12f + back * 0.7f; V3 a = H(-1, y * 7, 11), n = (H(-3 - 18 * flop, y * 9, 12 + 22 * e) - a).Unit, c = H(0, 0, 2.5f), off = a - c; float along = off.x * n.x + off.y * n.y + off.z * n.z, far = off.Length;
                V3 at = a + n * ((float)Math.Sqrt(max(27 * 27 * hs * hs - far * far + along * along, 0)) - along);      // where the ear meets the glass
                Disc(at - n * 1.5f, 8, at + n * 2, 7.4f, Part.shine, 1, ink: orange);
            }
        }
        // A lamp on one side, an aerial with a light on the other
        Add(H(2, 25.5f, 9), 3.8f * hs, H(7, 25.5f, 10), 4 * hs, Part.shine, 0, side: white); Ball(H(9.6f, 25.5f, 10.4f), 2.7f * hs, Part.neon, Ink("FFE27A"));
        float w = TechWave(2.1f, 9, 0, wind) * 1.6f; V3 tip = H(-6 - 6 * wind, -29 + w, 6 + 24 * (1 - 0.6f * OnBack));
        Add(H(-2, -26.5f, 6), 1.5f * hs, tip, 1.1f * hs, Part.shine, 0, side: white); Ball(tip, 2.6f * hs, Part.neon, orange);
    }

    void TechClothes(Style s, Dress d)
    {
        // Where something on the back sits: behind the head of an animal on four legs, between the shoulders of one that stands up
        float up = smooth((d.axis.z - 0.3f) / 0.5f), at = 0.26f + 0.36f * up, thick = d.hip + (d.chest - d.hip) * at, flat = 1 - 0.55f * OnBack, light = Ink(s.accessoryColor), dark = Ink(TechDark), pale = Ink("F4F6FA"), orange = Ink(TechOrange), red = Ink(TechPlume); bool drake = Style.Drake(s.animal);
        V3 side = new V3(0, 1, 0), back = V3.Mix(pose.hip, pose.chest, at) + d.dorsal * (thick + (drake ? 3 : 0));
        switch (s.accessory)
        {
            case Accessory.neon:
                Disc(d.Neck(0.16f), d.collar + 0.5f, d.Neck(0.40f), d.collar + 3.4f, Part.paint, 0.8f, ink: Ink(TechNight, 1.08f)); Disc(d.Neck(0.40f), d.collar + 3.6f, d.Neck(0.45f), d.collar + 3.8f, Part.paint, 0.7f, ink: Ink(s.accessoryColor, 1.2f));
                // The seams and the hem are painted: a real tube of light so close to the head would colour the whole face
                break;
            case Accessory.space:
            {
                Disc(d.Neck(0.20f), d.collar + 1.5f, d.Neck(0.32f), d.collar + 1.8f, Part.shine, 1.2f, ink: orange); V3 c = back + d.dorsal * (2.5f * flat);
                foreach (float y in Sides) Add(c - d.axis * 6 + side * (y * 4.6f), 6, c + d.axis * 6 + side * (y * 4.6f), 6, Part.paint, 3, side: light);
                Add(c - d.axis * 1.5f + side * 5 + d.dorsal * 1.4f, 5.7f, c - d.axis * 1.5f - side * 5 + d.dorsal * 1.4f, 5.7f, Part.paint, 0, side: orange); Ball(c + d.dorsal * 5.5f + d.axis * 7 + side * 4.6f, 2.2f, Part.paint, Ink("4FE08A"));
                // A tube from the pack to the collar
                V3 a = c + d.axis * 8 + side * 8, e = d.Neck(0.26f) + side * (d.collar + 1), b = V3.Mix(a, e, 0.5f) + side * 4 + d.dorsal * 3; float hose = Ink("8C96A8");
                Add(a, 1.9f, b, 1.9f, Part.paint, 0, side: hose); Add(b, 1.9f, e, 1.9f, Part.paint, 0, side: hose);
                break;
            }
            case Accessory.armour:
                Disc(d.Neck(0.16f), d.collar + 1.2f, d.Neck(0.34f), d.collar + 2.2f, Part.shine, 1, ink: light);
                foreach (float y in Sides)
                {
                    // Two plates on each shoulder, with a gold edge
                    V3 c = pose.chest + side * (y * d.chest * 0.62f) + d.dorsal * 2, o1 = (side * y + d.dorsal * 0.45f).Unit;
                    Disc(c + o1 * 3 - d.dorsal * 3, 10, c + o1 * 7.5f - d.dorsal * 3.5f, 7.6f, Part.shine, 1.2f, ink: Ink(s.accessoryColor, 0.85f)); Disc(c + o1 * 4, 9.4f, c + o1 * 5.2f, 9.2f, Part.gold, 0.6f); Ball(c + o1 * 3, 8.4f, Part.shine, light);
                }
                // A short cloth behind
                foreach (float y in new[] { 0f, -1f, 1f })
                {
                    float flap = TechWave(2.4f, 11, y * 1.1f, d.wind) * (0.6f + 2.2f * d.wind); V3 a = V3.Mix(pose.chest, pose.hip, 0.8f) + d.dorsal * (d.hip - 3) + side * (y * 6), b = pose.hip + d.dorsal * (d.hip + 0.5f + 3 * d.wind) + side * (y * 8.5f) - d.axis * 4;
                    V3 e = b + V3.Mix(new V3(-4, y * 2, -13), new V3(-15, y * 2, 1 + flap), d.wind) + side * (flap * 0.4f); e.z = Above(e.z, 5); Add(a, 4.4f, b, 5.4f, Part.paint, 5, side: red); Add(b, 5.4f, e, 5, Part.paint, 5, side: red);
                }
                break;
            case Accessory.jetpack:
            {
                // On four legs they are tilted, so that their noses stand up behind the head. The flames are painted, not neon, or they would light up the face from behind.
                float wide = 10 + 1.5f * up; V3 way = (d.axis + d.dorsal * (0.6f * (1 - up) * flat)).Unit, c = back + d.dorsal * (5.5f * flat) - d.axis * (6 * (1 - up)); Add(c - side * 6, 3.6f, c + side * 6, 3.6f, Part.shine, 0, side: dark);
                float burn = (7 + 21 * d.wind) * (1 + 0.10f * sin(time * 17) + 0.07f * sin(time * 27)) * (1 - 0.8f * pose.tuck) * (1 - 0.7f * OnBack);
                foreach (float y in Sides)
                {
                    V3 m = c + side * (y * wide), nose = m + way * 9, tail = m - way * 7, jet = tail - way * 4.5f, tip = jet - way * burn; tail.z = Above(tail.z, 8); jet.z = Above(jet.z, 6.5f); tip.z = Above(tip.z, 4);
                    Add(tail, 6, nose, 6.4f, Part.shine, 0, side: light); Add(nose, 6, nose + way * 7, 2, Part.shine, 0, side: pale); Disc(m + way * 3.6f, 6.9f, m + way * 6.4f, 6.9f, Part.shine, 0.5f, ink: pale);
                    Disc(jet, 5.8f, tail, 4, Part.shine, 0.7f, ink: dark); Add(tail + side * (y * 3) + way * 3, 3.6f, tail - way * 3.5f + side * (y * 8), 2.2f, Part.shine, 0, side: Ink(s.accessoryColor, 0.8f));
                    Add(jet, 5.2f, tip, 1.6f, Part.paint, 0, side: Ink("FF8A1E")); Add(jet + d.dorsal * 2.2f, 3.6f, V3.Mix(jet, tip, 0.6f) + d.dorsal * 2, 1.4f, Part.paint, 0, side: Ink("FFE06A"));
                }
                break;
            }
        }
    }
}
