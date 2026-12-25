using System;

namespace Tilekin
{
    [Serializable]
    public sealed class Ink
    {
        public int hue, saturation, darkness;
        public int dye = -1;
        public int[] custom = { -1, -1, -1, -1, -1, -1 };
        public void Reset() { hue = saturation = darkness = 0; dye = -1; for (int i = 0; i < 6; i++) custom[i] = -1; }
    }

    [Serializable]
    public sealed class Recipe
    {
        public int surface, border = 1, detail = 1, ground = 18;
        public int seed = 72, density = 32, depth = 3, roughness = 45, scale = 1, speed = 5;
        public int darkness, saturation, hue;
        public bool trim = true, decorate = true, backdrop = true, animate = true, solid;
        public Ink[] ink = { new Ink(), new Ink(), new Ink(), new Ink() };
        public bool syncStart;
        public int speedVariation;
        public RuleSettings rules = new RuleSettings();
        public int Frames => animate && ((surface >= 18) || (backdrop && ground >= 18) ||
            (decorate && detail == 7) || (trim && border == 2)) ? 4 : 1;
        public int Size => 16 * scale;

        public static readonly string[] Presets = { "Clover Cay", "Frostfall", "Ember Rift", "Tea Garden",
            "Sunken Court", "Dune Trail", "Moon Marsh", "Orchard", "Saltwater Pier", "Old Mine", "Rift Garden", "Wild Honey" };
        public static readonly string[] Surfaces = { "Meadow","Fern","Prairie","Blossom","Moss","Snow",
            "Sand","Earth","Gravel","Red clay","Ash","Ice","Cobble","Flagstone","Brick","Basalt","Oak","Parquet",
            "Lagoon","River","Lava","Venom","Aether","Marsh" };
        public static readonly string[] Borders = { "Cut", "Sod cliff", "Sea foam", "Stone kerb", "Ember", "Frost", "Ink", "Sandbank" };
        public static readonly string[] Details = { "Tufts", "Daisies", "Poppies", "Toadstools", "Stones", "Leaves", "Crystals", "Glimmer", "Shells", "Sprouts", "Lilies", "Bones" };
        public static Recipe Preset(int i)
        {
            // surface, edge, accent, underlay, frequency, thickness
            int[,] p = {
                {0,1,1,18,37,3}, {5,5,6,19,24,3}, {15,4,6,20,15,3}, {3,1,2,23,30,3},
                {12,3,0,4,28,2}, {7,7,4,6,16,2}, {23,2,10,1,29,2}, {1,1,3,7,38,4},
                {16,6,4,19,0,1}, {10,3,11,15,23,2}, {22,4,7,13,33,3}, {2,1,2,6,48,3}
            };
            var r = new Recipe
            {
                surface = p[i, 0],
                border = p[i, 1],
                detail = p[i, 2],
                ground = p[i, 3],
                density = p[i, 4],
                depth = p[i, 5],
                decorate = p[i, 4] > 0,
                seed = 72 + i * 37
            };
            if (i == 2) r.ink[2].dye = 0xff6635;
            if (i == 10) r.ink[1].dye = 0xd368ff;
            if (i == 6) { r.darkness = 13; r.hue = 22; }
            return r;
        }
    }

    public static class Palette
    {
        // Six hand-tuned stops per ramp. Index 3 is the local midtone.
        static readonly string[] ramps = {
            "183d46 236048 409448 71bf4e 9cd855 d4f578",
            "102d40 13474a 1a7250 32975a 63b853 9ad954",
            "603635 95512d bf7c34 e8ae3c f6d45c fff19a",
            "652d55 983d64 c7597b ec8096 ffa6ae ffd3c1",
            "233333 384733 57683b 809744 adc34a d9e869",
            "394775 597bb3 8bafda bbdff1 e0f5fc ffffff",
            "794242 a86438 d2954e eeba69 ffd686 ffecac",
            "502f3a 79402f 9d593a bd7950 d9925b f7bc7b",
            "353446 534959 756473 958388 b5a398 d6c4ab",
            "492137 7b3032 a4442e ca5d36 ec8340 ffb05d",
            "19192e 2b2438 3e3449 59485b 756070 a18785",
            "193b69 23669c 398dbc 68bdd9 9debeb e2ffff",
            "27283e 42465b 646a7b 8b929e afb8b4 d7d9bf",
            "343148 564f66 766e87 9793a3 bdb8bd e5d6c7",
            "441f36 6a3039 9b4743 c76049 e28657 fdbb7a",
            "100f20 211c32 332b48 4a3f5b 635470 93819a",
            "432035 74332c 985032 be733c df9652 f7be76",
            "291931 4d2835 723e34 9d5740 c7874f edb06a",
            "112e62 135792 137fae 1ca5c4 48d9d0 b1f8de",
            "15235c 1c3f83 285da5 337ac9 56b6e3 a0f1ff",
            "671638 a52131 d83922 f7651c ffa92c fff670",
            "203345 255037 488532 74b825 a9eb40 f1ff8a",
            "251454 432086 652bbc 8e46e4 c47fff f9d9ff",
            "102f40 154747 196459 218372 51af82 9feaa5",
            "522b34 76372c 934831 b8673b dc9153 f2ba72",
            "14507b 1487ad 24bac7 60e3dd b6fcf2 ffffff",
            "6b4232 995634 e49827 ffc044 fff1b5 fffff5",
            "661836 962139 cc3045 f44c42 ff9360 ffee8a",
            "3e1731 792035 af253a e3393d ff7851 ffdb94",
            "1e1a55 303593 2266ba 2eb9de 83fbfb edffff",
            "5c323a 8f5147 c87867 eb9b81 ffc39e fff3cc"
        };
        static readonly int[] edges = { 7, 24, 25, 12, 20, 5, 15, 6 };
        static readonly int[] accents = { 0, 26, 27, 28, 12, 2, 29, 26, 30, 1, 3, 5 };
        public static int[] Ramp(Recipe r, int layer)
        {
            int id = layer == 0 ? r.surface : layer == 1 ? edges[r.border] : layer == 2 ? accents[r.detail] : r.ground;
            var ink = r.ink[layer];
            var values = ramps[id].Split(' ');
            var result = new int[6];
            for (int i = 0; i < 6; ++i)
            {
                int c = Convert.ToInt32(values[i], 16);
                if (ink.dye >= 0)
                {
                    float t = (i - 3) / 3f;
                    c = Mix(ink.dye, t < 0 ? 0x100f26 : 0xfffdda, Math.Abs(t) * 0.88f);
                }
                if (ink.custom[i] >= 0) c = ink.custom[i];
                result[i] = Adjust(c, r.hue + ink.hue, r.saturation + ink.saturation, r.darkness + ink.darkness);
            }
            return result;
        }
        public static int Mix(int a, int b, float t)
        {
            int v = 0;
            for (int k = 0; k < 24; k += 8)
                v |= (int)(((a >> k) & 255) * (1 - t) + ((b >> k) & 255) * t + 0.5f) << k;
            return v;
        }
        static int Byte(double c) => (int)Math.Min(255, Math.Max(0, c + 0.5));
        public static int Adjust(int c, int degrees, int saturation, int dark)
        {
            double r = c >> 16, g = (c >> 8) & 255, b = c & 255;
            double v = Math.Max(r, Math.Max(g, b)), d = v - Math.Min(r, Math.Min(g, b));
            double h = d == 0 ? 0 : v == r ? (g - b) / d : v == g ? (b - r) / d + 2 : (r - g) / d + 4;
            h = (h + degrees / 60.0 + 18) % 6;
            double s = v == 0 ? 0 : Math.Min(1, d / v * Math.Max(0, 1 + saturation * 0.01));
            v = dark >= 0 ? v * Math.Max(0, 1 - dark * 0.01) : v + (255 - v) * Math.Min(1, -dark * 0.01);
            double x = v * (1 - s), y = v * (1 - s * (h % 1)), z = v * (1 - s * (1 - h % 1));
            switch ((int)h)
            {
                case 0: r = v; g = z; b = x; break;
                case 1: r = y; g = v; b = x; break;
                case 2: r = x; g = v; b = z; break;
                case 3: r = x; g = y; b = v; break;
                case 4: r = z; g = x; b = v; break;
                default: r = v; g = x; b = y; break;
            }
            return Byte(r) << 16 | Byte(g) << 8 | Byte(b);
        }
    }
}
