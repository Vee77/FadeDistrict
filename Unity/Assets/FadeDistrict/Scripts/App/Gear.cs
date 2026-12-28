using UnityEngine;

namespace FadeDistrict
{
    /// <summary>
    /// What the store sells. Every brand is made up. Each piece does something: a wider blade covers more per
    /// stroke, nicer gear earns a bigger tip, and all of it shows in the chair.
    /// </summary>
    public class Gear
    {
        public enum Kind { Clipper, Trimmer, Cape, Station }

        public Kind kind;
        public int slot, price, tip;
        public int chapter = 1;                 // the chapter whose money is meant to buy it
        public float width = 1f;
        public string name, perk;
        public Color body, accent;

        public static readonly Gear[] All =
        {
            new() { kind = Kind.Clipper, slot = 0, name = "Starter", price = 0, width = 1.00f, tip = 0, perk = "Taped up, still buzzing", body = C(0x151312), accent = C(0x6E6A66) },
            new() { kind = Kind.Clipper, slot = 1, name = "Shop", price = 120, width = 1.08f, tip = 2, perk = "8% wider  ·  +$2 tip", body = C(0x3A0E11), accent = C(0xA9A7A3) },
            new() { kind = Kind.Clipper, slot = 2, name = "Pro Fade", price = 300, width = 1.15f, tip = 4, perk = "15% wider  ·  +$4 tip", body = C(0x0B0B0C), accent = C(0x2A2A2C) },
            new() { kind = Kind.Clipper, slot = 3, name = "Elite", price = 600, width = 1.22f, tip = 6, perk = "22% wider  ·  +$6 tip", body = C(0x8A6A1F), accent = C(0xE0B44A) },
            new() { kind = Kind.Clipper, slot = 4, name = "Signature", price = 1800, chapter = 2, width = 1.30f, tip = 9, perk = "30% wider  ·  +$9 tip", body = C(0x101216), accent = C(0xD9A93F) },
            new() { kind = Kind.Clipper, slot = 5, name = "Legendary", price = 6000, chapter = 4, width = 1.38f, tip = 14, perk = "38% wider  ·  +$14 tip", body = C(0x2A2114), accent = C(0xD6AE57) },
            new() { kind = Kind.Trimmer, slot = 0, name = "School Issue", perk = "Gets the job done", body = C(0x0D0C0B), accent = C(0x9E5730) },
            new() { kind = Kind.Trimmer, slot = 1, name = "Razorline", price = 90, tip = 2, perk = "+$2 tip on every cut", body = C(0x25272A), accent = C(0xC9CBD1) },
            new() { kind = Kind.Trimmer, slot = 2, name = "Gold Edge", price = 220, tip = 4, perk = "+$4 tip on every cut", body = C(0x14110C), accent = C(0xD9A93F) },
            new() { kind = Kind.Cape, slot = 0, name = "Classic Crown", price = 0, tip = 0, perk = "Lou's old spare" },
            new() { kind = Kind.Cape, slot = 1, name = "Pinstripe Pro", price = 40, tip = 1, perk = "+$1 tip" },
            new() { kind = Kind.Cape, slot = 2, name = "Barber Red", price = 60, tip = 1, perk = "+$1 tip" },
            new() { kind = Kind.Cape, slot = 3, name = "Camo Cuts", price = 80, tip = 2, perk = "+$2 tip" },
            new() { kind = Kind.Cape, slot = 4, name = "Bandana", price = 100, tip = 2, perk = "+$2 tip" },
            new() { kind = Kind.Cape, slot = 5, name = "Checkered", price = 120, tip = 3, perk = "+$3 tip" },
            new() { kind = Kind.Cape, slot = 6, name = "Elephant Print", price = 150, tip = 3, perk = "+$3 tip" },
            new() { kind = Kind.Cape, slot = 7, name = "Serape", price = 220, chapter = 2, tip = 4, perk = "+$4 tip" },
            new() { kind = Kind.Cape, slot = 8, name = "Lowrider", price = 260, chapter = 2, tip = 4, perk = "+$4 tip" },
            new() { kind = Kind.Cape, slot = 9, name = "Roses & Skulls", price = 320, chapter = 2, tip = 5, perk = "+$5 tip" },
            new() { kind = Kind.Cape, slot = 10, name = "Graffiti", price = 380, chapter = 2, tip = 5, perk = "+$5 tip" },
            new() { kind = Kind.Cape, slot = 11, name = "Aztec", price = 700, chapter = 3, tip = 7, perk = "+$7 tip" },
            new() { kind = Kind.Cape, slot = 12, name = "Royal Gold", price = 900, chapter = 4, tip = 8, perk = "+$8 tip" },
            new() { kind = Kind.Cape, slot = 13, name = "Diamond Luxe", price = 1800, chapter = 5, tip = 12, perk = "+$12 tip" },
            new() { kind = Kind.Station, slot = 1, name = "Shop Essential", price = 250, tip = 2, perk = "+$2 tip" },
            new() { kind = Kind.Station, slot = 2, name = "Classic Barber", price = 600, tip = 4, perk = "+$4 tip" },
            new() { kind = Kind.Station, slot = 3, name = "Modern Line", price = 1200, chapter = 2, tip = 6, perk = "+$6 tip" },
            new() { kind = Kind.Station, slot = 4, name = "Industrial Pro", price = 2000, chapter = 2, tip = 8, perk = "+$8 tip" },
            new() { kind = Kind.Station, slot = 5, name = "Lux Studio", price = 3000, chapter = 3, tip = 11, perk = "+$11 tip" },
            new() { kind = Kind.Station, slot = 6, name = "Lowrider Custom", price = 3500, chapter = 3, tip = 12, perk = "+$12 tip" },
            new() { kind = Kind.Station, slot = 7, name = "Street Art", price = 4000, chapter = 3, tip = 13, perk = "+$13 tip" },
            new() { kind = Kind.Station, slot = 8, name = "Aztec Heritage", price = 5000, chapter = 4, tip = 15, perk = "+$15 tip" },
            new() { kind = Kind.Station, slot = 9, name = "Royal Suite", price = 6500, chapter = 4, tip = 18, perk = "+$18 tip" },
            new() { kind = Kind.Station, slot = 10, name = "Blackout Elite", price = 8500, chapter = 5, tip = 24, perk = "+$24 tip" },
            new() { kind = Kind.Station, slot = 11, name = "Emperor Custom", price = 12000, chapter = 6, tip = 30, perk = "+$30 tip" },
            new() { kind = Kind.Station, slot = 0, name = "Lou's Spare", perk = "A mirror and a shelf" }      // what he starts at
        };

        static Color C(int v) => new(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f);

        public bool Owned => price == 0 || Profile.Get("own." + kind + slot, 0) == 1;
        public bool Sold => chapter <= Career.Chapter;      // on sale yet
        public bool InUse => Profile.Get("use." + kind, 0) == slot;

        public static Gear Using(Kind kind)
        {
            int slot = Profile.Get("use." + kind, 0);
            foreach (var g in All)
                if (g.kind == kind && g.slot == slot) return g;
            return null;
        }

        public static int TipBonus => Using(Kind.Clipper).tip + Using(Kind.Trimmer).tip + Using(Kind.Cape).tip + Using(Kind.Station).tip;

        /// <summary>Buys it if he can afford it, and puts it straight to work.</summary>
        public bool Take()
        {
            if (!Owned)
            {
                if (!Sold) return false;
                if (!Profile.Spend(price)) return false;
                Profile.Set("own." + kind + slot, 1);
            }
            Profile.Set("use." + kind, slot);
            Profile.Save();
            return true;
        }
    }
}
