using UnityEngine;

namespace FadeDistrict
{
    /// <summary>
    /// What the store sells. Every brand is made up. Each piece does something: a wider blade covers more per
    /// stroke, nicer gear earns a bigger tip, and all of it shows in the chair.
    /// </summary>
    public class Gear
    {
        public enum Kind { Clipper, Trimmer, Cape }

        public Kind kind;
        public int slot, price, tip;
        public float width = 1f;
        public string name, perk;
        public Color body, accent;

        public static readonly Gear[] All =
        {
            new() { kind = Kind.Clipper, slot = 0, name = "Starter", price = 0, width = 1.00f, tip = 0, perk = "Taped up, still buzzing", body = C(0x151312), accent = C(0x6E6A66) },
            new() { kind = Kind.Clipper, slot = 1, name = "Shop", price = 150, width = 1.08f, tip = 2, perk = "8% wider  ·  +$2 tip", body = C(0x3A0E11), accent = C(0xA9A7A3) },
            new() { kind = Kind.Clipper, slot = 2, name = "Pro Fade", price = 300, width = 1.15f, tip = 4, perk = "15% wider  ·  +$4 tip", body = C(0x0B0B0C), accent = C(0x2A2A2C) },
            new() { kind = Kind.Clipper, slot = 3, name = "Elite", price = 600, width = 1.22f, tip = 6, perk = "22% wider  ·  +$6 tip", body = C(0x8A6A1F), accent = C(0xE0B44A) },
            new() { kind = Kind.Clipper, slot = 4, name = "Signature", price = 1200, width = 1.30f, tip = 9, perk = "30% wider  ·  +$9 tip", body = C(0x101216), accent = C(0xD9A93F) },
            new() { kind = Kind.Clipper, slot = 5, name = "Legendary", price = 5000, width = 1.38f, tip = 14, perk = "38% wider  ·  +$14 tip", body = C(0x2A2114), accent = C(0xD6AE57) },
            new() { kind = Kind.Trimmer, slot = 0, name = "School Issue", perk = "Gets the job done", body = C(0x0D0C0B), accent = C(0x9E5730) },
            new() { kind = Kind.Trimmer, slot = 1, name = "Razorline", price = 150, tip = 2, perk = "+$2 tip on every cut", body = C(0x25272A), accent = C(0xC9CBD1) },
            new() { kind = Kind.Trimmer, slot = 2, name = "Gold Edge", price = 260, tip = 4, perk = "+$4 tip on every cut", body = C(0x14110C), accent = C(0xD9A93F) },
            new() { kind = Kind.Cape, slot = 0, name = "Shop Black", perk = "Lou's old spare", body = C(0x161413) },
            new() { kind = Kind.Cape, slot = 1, name = "Oxblood", price = 60, tip = 1, perk = "+$1 tip on every cut", body = C(0x4A0F12) },
            new() { kind = Kind.Cape, slot = 2, name = "District Cream", price = 120, tip = 2, perk = "+$2 tip on every cut", body = C(0xB9AE96) }
        };

        static Color C(int v) => new(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f);

        public bool Owned => price == 0 || Profile.Get("own." + kind + slot, 0) == 1;
        public bool InUse => Profile.Get("use." + kind, 0) == slot;

        public static Gear Using(Kind kind)
        {
            int slot = Profile.Get("use." + kind, 0);
            foreach (var g in All)
                if (g.kind == kind && g.slot == slot) return g;
            return null;
        }

        public static int TipBonus => Using(Kind.Clipper).tip + Using(Kind.Trimmer).tip + Using(Kind.Cape).tip;

        /// <summary>Buys it if he can afford it, and puts it straight to work.</summary>
        public bool Take()
        {
            if (!Owned)
            {
                if (!Profile.Spend(price)) return false;
                Profile.Set("own." + kind + slot, 1);
            }
            Profile.Set("use." + kind, slot);
            Profile.Save();
            return true;
        }
    }
}
