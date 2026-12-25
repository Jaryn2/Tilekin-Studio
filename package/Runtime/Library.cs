using System;
using System.Linq;
using static Tilekin.PartType;

namespace Tilekin
{
    public static class Library
    {
        public static readonly int[] Sizes = { 8, 16, 24, 32, 48, 64 };
        public static readonly string[] Biomes = Words("Clover Coast|Frost Fjord|Cinder Keep|Cherry Vale|Moss Court|Ochre Dunes|Moonfen|Apple Wood|Salt Pier|Deep Mine|Amethyst Reach|Amber Downs|Pine Hollow|Coral Shelf|Blackwater|Cloud Garden|Copper Foundry|Rain District|Sun Temple|Orchid Bog|Rice Terrace|Neon Port|Old Library|Marble Hall|Tidal Ruins|Ash Cavern");
        public static readonly string[] Families = Words("Grass|Snow|Lava|Petals|Cobble|Sand|Marsh|Soil|Planks|Shale|Crystal|Hay|Moss|Water|Basalt|Cloud|Steel|Asphalt|Brick|Peat|Furrows|Circuit|Wallpaper|Marble|Flagstone|Ice");
        public static readonly int[] Mid = { 0x76bd4b, 0xbdddea, 0xf25d22, 0xe885ab, 0x83928c, 0xe8ad56, 0x297e6e, 0xb97747, 0xb96c35, 0x605376, 0x924bd5, 0xd2a143, 0x397849, 0x219fca, 0x463958, 0x91b6e6, 0x828ca1, 0x655e70, 0xbf5641, 0x725049, 0x98613c, 0x2c8299, 0xad6583, 0xccc6ba, 0x928777, 0x63cce9 };
        public static readonly string[] EdgeTypes = Words("Cut|Tufted|Foam|Kerb|Fissure|Frost|Ink|Bank|Roots|Rivets");
        public static readonly string[] Motifs = Words("Daisy|Poppy|Tulip|Iris|Buttercup|Orchid|Rose|Lily|Fern|Reed|Clover|Thistle|Tuft|Leaf|Sprout|Cactus|Mushroom|Morel|Bracket|Coral|Pebble|Boulder|Slate|Ore|Shard|Geode|Stalagmite|Quartz|Bones|Skull|Shell|Starfish|Pine|Oak|Willow|Palm|Birch|Cypress|Maple|Bare tree|Bush|Berries|Thorn|Pumpkin|Wheat|Carrot|Cabbage|Corn|Lantern|Crate|Barrel|Grate");
        public static readonly string[] Actions = Words("Ripples|Current|Waterfall|Magma|Wind|Fireflies|Crystal glow|Surf|Rain|Snowfall|Sparks|Bubbles|Scanner|Pulse");
        static readonly string[] Tones = Words("Spring|Honey|Blue hour|Coral|Pale|Midnight");
        static readonly string[] Shapes = Words("Classic|Fine|Broad|Broken|Rugged|Ancient");
        public static readonly string[] Materials = Expand(Families, Tones), Edges = Expand(EdgeTypes, Shapes),
            Decorations = Expand(Motifs, Words("Single|Pair|Cluster|Tall|Wide|Wild")),
            Schemes = Expand(Biomes, Words("Day|Dusk|Winter")), Effects = Expand(Actions, Words("Calm|Brisk|Storm")),
            Presets = Expand(Biomes, Words("Heartland|Crossing|Cliffs|Sanctum"));
        public static readonly string[] Overlays = Words("Moss|Frost|Puddles|Corruption|Blood|Lichen|Dust|Scorch");
        public static readonly string[] Walls = Words("Dirt|Bricks|Stone|Roots|Vines|Steel|Pillars");
        public static readonly string[] Patterns = Words("Natural|Speckle|Fracture|Checks|Strata|Scales|Diamond|Custom");
        public static readonly string[] Transitions = Words("Solid|Dither|Waves|Dissolve|Stairs|Custom");
        static string[] Words(string s) => s.Split('|');
        static string[] Expand(string[] names, string[] suffix) => names.SelectMany(n => suffix.Select(t => n + " · " + t)).ToArray();
        public static string[] Options(PartType t)
        {
            switch (t)
            {
                case Base: case Surface: return Materials;
                case Edge: return Edges;
                case Texture: return Patterns;
                case Wall: return Walls;
                case Decoration: return Decorations;
                case Overlay: return Overlays;
                case Corners: return Transitions;
                default: return Array.Empty<string>();
            }
        }
        public static int[] Scheme(int i)
        {
            int[] a = Pigment.Ramp(Mid[i / 3]);
            for (int j = 0; j < 6; j++) a[j] = Pigment.Grade(a[j], i % 3 == 1 ? -19 : i % 3 == 2 ? 14 : 0, i % 3 == 2 ? -35 : 0, i % 3 == 1 ? -18 : i % 3 == 2 ? 15 : 0, 8, i % 3 == 1 ? 32 : i % 3 == 2 ? -48 : 0);
            return a;
        }
        public static int MaterialColor(int id)
        {
            int i = id % 6;
            return Pigment.Grade(Mid[id / 6], new[] { 0, -22, 32, -43, 8, 61 }[i], i == 4 ? -30 : 0, i == 4 ? 20 : i == 5 ? -29 : 0, 0, i == 1 ? 24 : i == 2 ? -22 : 0);
        }
        public static int MotifColor(int id) => new[] { 0xffc44b, 0xe45751, 0xcd6de9, 0xf5954a, 0x79ac40, 0xa3d056, 0x459353, 0x67ac76, 0xe64c43, 0xbd8c56, 0x8294a2, 0xb1806e, 0x39cced, 0xac68ed, 0xe4d3a7, 0xffb78b, 0x357c45, 0x61a845, 0x378b59, 0xd68945, 0x5aa352, 0xb66938, 0xdfb33c, 0x91ad41, 0xf7ad47, 0xb57242 }[id / 12];
        public static Part New(PartType t, int option = 0)
        {
            int c = t == Surface || t == Base ? MaterialColor(option) : t == Decoration ? MotifColor(option) :
                t == Highlight ? 0xfff8be : t == Shadow || t == Outline ? 0x21192e : t == Overlay ? new[] { 0x73a43b, 0xc0faff, 0x4183bc, 0x9d44bd, 0xad2531, 0xbec34a, 0xd7b47a, 0x4e3944 }[option] :
                t == Wall ? 0xa05e3c : 0x668344;
            var p = new Part(t, option, c);
            if (t == Highlight || t == Shadow) { p.width = 1; p.angle = t == Highlight ? 225 : 45; p.opacity = 70; }
            if (t == Outline) { p.opacity = 72; p.width = 1; }
            if (t == Texture) { p.grain = 10; p.wear = 4; p.smooth = 35; }
            if (t == Decoration) { p.density = 47; p.scale = option / 6 >= 32 && option / 6 <= 42 ? 92 : 45; }
            return p;
        }
        public static Blueprint Preset(int index)
        {
            int b = index / 4, v = index % 4;
            int[] land = { 0, 1, 14, 3, 4, 5, 6, 12, 8, 9, 10, 11, 12, 13, 6, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25 };
            int[] under = { 13, 25, 2, 12, 12, 7, 19, 7, 13, 14, 9, 0, 0, 5, 14, 13, 14, 4, 5, 6, 13, 16, 8, 4, 13, 9 };
            int[] accents = { 0, 25, 26, 2, 8, 30, 9, 16, 48, 23, 24, 44, 40, 19, 10, 6, 51, 21, 28, 17, 47, 48, 49, 7, 12, 27 };
            int a = land[b], z = under[b];
            var d = new Blueprint
            {
                title = Presets[index],
                biome = b,
                seed = 121 + index * 349,
                road = v == 1,
                style = v == 2 ? Style.Platformer : v == 3 ? Style.Isometric : b == 20 ? Style.Farming : b == 21 ? Style.SciFi : b == 17 ? Style.Urban : b == 22 ? Style.Interior : b == 9 ? Style.Dungeon : Style.Countryside,
                view = v == 2 ? View.Platformer : v == 3 ? View.Isometric : View.TopDown,
                elevation = v == 2 ? 3 : 1,
                footstep = Families[a],
                movement = a == 1 ? .75f : 1,
                effect = z == 2 ? 9 : a == 10 ? 18 : a == 13 ? 3 : z == 13 ? 0 : 12,
                animate = a == 13 || z == 13 || z == 2 || a == 10,
                collision = v == 2 ? Collision.Grid : Collision.None
            };
            var ground = New(Base, (v == 1 ? a : z) * 6); ground.visible = v != 2;
            var surface = New(Surface, (v == 1 ? 7 : a) * 6 + (v == 3 ? 1 : 0));
            var edge = New(Edge, (a == 13 ? 2 : a == 1 ? 5 : a == 14 ? 4 : a == 0 || a == 12 ? 1 : v == 1 ? 7 : 3) * 6 + v);
            edge.colors = Pigment.Ramp(a == 13 ? 0x82efed : a == 14 ? 0xff8136 : Palette.Mix(surface.colors[3], 0x271933, .28f));
            var wall = New(Wall, (b == 16 || b == 21) ? 5 : (b % 5)); wall.visible = v != 1; wall.width = v == 2 ? 6 : 3;
            var texture = New(Texture); texture.colors = (int[])surface.colors.Clone();
            var decor = New(Decoration, accents[b] * 6 + v); decor.density = v == 1 ? 12 : 38;
            var overlay = New(Overlay, b % 8); overlay.visible = false;
            d.parts.AddRange(new[] { ground, surface, texture, New(Corners), edge, wall, New(Highlight), New(Shadow), New(Outline), decor, overlay });
            return d;
        }
        public static Blueprint StyleSet(Style style)
        {
            int[] map = { 0, 29, 36, 15, 80, 84, 68, 88 };
            var d = Preset(map[(int)style]); d.style = style; d.title = style.ToString();
            if (style == Style.Urban) { d.road = true; d.Find(Edge).choice = 18; }
            if (style == Style.Interior) { d.Find(Base).choice = 8 * 6; d.Find(Base).colors = Pigment.Ramp(Mid[8]); }
            if (style == Style.Dungeon) { d.Find(Surface).choice = 24 * 6; d.Find(Wall).choice = 1; d.Find(Wall).width = 6; }
            if (style == Style.Farming) d.Find(Decoration).density = 89;
            return d;
        }
        // The biome kit uses one palette family across independently paintable sets.
        public static Blueprint Kit(int biome, int i)
        {
            var d = Preset(biome * 4 + (i == 27 ? 1 : i == 28 ? 2 : 0));
            d.seed += i * 997; d.animate = i == 26; d.effect = 0;
            var fg = d.Find(Surface); int kind = i < 12 ? 0 : i < 20 ? 7 : i < 26 ? 4 : i == 26 ? 13 : i == 27 ? 7 : i == 28 ? 12 : 0;
            fg.choice = kind * 6 + i % 6; fg.colors = Pigment.Ramp(Palette.Mix(MaterialColor(fg.choice), Mid[biome], .27f));
            d.Find(Texture).colors = fg.colors.ToArray(); d.Find(Texture).choice = i % 4;
            var dec = d.Find(Decoration);
            dec.choice = (i >= 29 ? new[] { 32, 33, 34, 40, 41, 0, 16, 8 }[i - 29] : i % 16) * 6 + i % 6;
            dec.colors = Pigment.Ramp(MotifColor(dec.choice)); dec.density = i >= 29 ? 100 : 19 + i % 5 * 8;
            d.Find(Edge).colors = Pigment.Ramp(Palette.Mix(fg.colors[3], 0x383040, .36f));
            if (i == 26) { d.Find(Edge).choice = 12; d.Find(Base).choice = 30; d.Find(Base).colors = Pigment.Ramp(Mid[5]); dec.visible = false; }
            if (i == 28) { d.view = View.TopDown; d.Find(Wall).choice = 2; d.Find(Wall).width = 4; d.Find(Decoration).visible = false; var moss = d.Find(Overlay); moss.visible = true; moss.density = 26; moss.opacity = 70; moss.choice = 0; moss.colors = Pigment.Ramp(0x73a43b); }
            if (i == 27) { d.Find(Base).visible = false; dec.visible = false; }
            if (i == 26) { fg.choice = 78; fg.colors = Pigment.Ramp(Palette.Mix(Mid[13], Mid[biome], .13f)); d.Find(Wall).visible = false; d.Find(Edge).colors = Pigment.Ramp(0x4dd6dc); d.Find(Texture).visible = false; }
            if (i == 0) { dec.choice = 0; dec.density = 14; dec.colors = Pigment.Ramp(0xffc643); }
            if (i >= 29) { foreach (var p in d.parts) p.visible = p.type == Decoration; dec.choice -= dec.choice % 6; dec.scale = 96; dec.placement = Placement.Center; dec.colors = Pigment.Ramp(Palette.Mix(MotifColor(dec.choice), Mid[biome], .17f)); }
            if (i >= 29) dec.scale = i >= 34 ? 62 : 96;
            d.title = Biomes[biome] + " " + i.ToString("00") + " " + (i >= 29 ? Motifs[dec.choice / 6] : i == 27 ? "Path" : i == 28 ? "Moss cliffs" : Families[kind]);
            d.footstep = Families[kind]; return d;
        }
    }
}
