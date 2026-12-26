using System;
using System.Collections.Generic;
using System.Linq;

namespace Tilekin
{
    public enum View { TopDown, Platformer, Isometric }
    public enum Style { Countryside, Platformer, Dungeon, Isometric, Farming, SciFi, Urban, Interior }
    public enum PartType { Base, Surface, Texture, Corners, Edge, Wall, Highlight, Shadow, Outline, Decoration, Overlay, Artwork }
    public enum Placement { Anywhere, Center, Rim, Top, Bottom, Interior }
    public enum Collision { None, Grid, Polygon }
    public enum Season { Spring, Summer, Autumn, Winter }
    public enum LightPhase { Day, Dusk, Night, Dawn }

    [Serializable]
    public class Bitmap
    {
        public string name = "Sketch";
        public int size = 16, cell = -1, frame = -1;
        public int[] pixels = new int[0];
        public Bitmap() { }
        public Bitmap(int n, int[] data) { size = n; pixels = data; }
        public bool Valid => size > 0 && size <= 256 && pixels != null && pixels.Length == size * size;
        public int Sample(int x, int y, int n) => Valid ? pixels[x * size / n + (y * size / n) * size] : -1;
        public Bitmap Copy() => new Bitmap(size, (int[])pixels.Clone()) { name = name, cell = cell, frame = frame };
    }

    [Serializable]
    public class Part
    {
        public PartType type;
        public LayerBlend blend;
        public bool classic;
        public bool visible = true, locked, lockColor, flip, internalLines;
        public int tint;
        public int protectedSettings;
        public bool flat;
        public int choice, seed, opacity = 100, hue, saturation, brightness, contrast, temperature;
        public int density = 35, width = 2, roughness = 30, radius = 4, sharpness = 50, erosion = 10;
        public int grain = 20, noise = 4, cluster = 2, grass = 3, stone = 7, shape = 50, brickW = 8, brickH = 5, gap = 1, cracks = 5, wear = 8, smooth = 20;
        public int angle, softness = 25, strength = 65, spacing = 2, scale = 52, rotation, variation = 15, count = 1;
        public Placement placement;
        public int[] colors = { 0x142036, 0x214655, 0x387c5c, 0x65b852, 0x9ada56, 0xe0f89a };
        public Bitmap art = new Bitmap();
        public Bitmap mask = new Bitmap();
        public int cycles=1, travelX, travelY;
        public Part() { }
        public Part(PartType kind, int option, int color)
        {
            type = kind; choice = option; seed = 37 + option * 11 + (int)kind * 19; colors = Pigment.Ramp(color);
        }
        public void Shuffle(Random random)
        {
            if (locked) return;
            seed = random.Next(100000);
            if (!lockColor)
            {
                colors = Library.Scheme(random.Next(Library.Schemes.Length));
                if (type == PartType.Artwork || type == PartType.Corners || art.Valid) tint = random.Next(15, 70);
            }
            if (type == PartType.Artwork) flip = !flip;
            int options = ClassicTransfer.Options(this).Length;
            if (options > 0) choice = random.Next(options);
            density = random.Next(20, 81); roughness = random.Next(5, 76); width = random.Next(1, 5);
            angle = random.Next(8) * 45; scale = random.Next(30, 85); radius = random.Next(1, 7);
            noise = random.Next(2, 10); grass = random.Next(1, 6); cluster = random.Next(1, 5);
            strength = random.Next(30, 90); wear = random.Next(0, 25);
        }
    }

    [Serializable]
    public class Blueprint
    {
        public string title = "New terrain", footstep = "Grass";
        public float movement = 1;
        public Collision collision;
        public float[] polygon = { 0, 0, 1, 0, 1, 1, 0, 1 };
        public Style style;
        public SingleTile single = new SingleTile();
        public ArtDirection look = new ArtDirection();
        public View view;
        public int size = 16, ppu, seed = 104, biome, elevation = 1;
        public int hue, saturation, brightness, darkness, temperature, contrast, limit;
        public bool seamless = true, road, randomFill = true, animate = true, pingPong;
        public Relief relief = new Relief();
        public Workshop tools = new Workshop();
        public bool originalMotion;
        public string classicOrigin = "";
        public int effect = 0, frames = 4, fps = 5, direction, amplitude = 2, roadWidth = 55;
        public int[] holds = Enumerable.Repeat(1, 16).ToArray();
        public int[] customPalette = new int[0];
        public List<Part> parts = new List<Part>();
        public List<Bitmap> edits = new List<Bitmap>(), library = new List<Bitmap>();
        public List<Bitmap> frozen=new List<Bitmap>();
        public int sourceFrames;
        public int[] order=Array.Empty<int>();
        public int Phases => sourceFrames>0&&order?.Length==frames?sourceFrames:Frames;
        public int SourceFrame(int slot)=>sourceFrames>0&&order?.Length==frames&&slot>=0&&slot<frames?order[slot]:slot;
        public bool syncStart;
        public int speedVariation;
        public RuleSettings rules = new RuleSettings();
        public int Frames => animate ? Math.Max(1, Math.Min(16, frames)) : 1;
        public bool HasBackground => parts.Any(p => p.visible && p.type == PartType.Base) ||
            (look != null && look.enabled && look.layers != null && look.layers.Any(p => p.visible && p.opacity > 0 &&
                (p.zone == Zone.Background || p.zone == Zone.Everywhere) && p.blend != MixMode.Cutout));
        public int Ppu => ppu > 0 ? ppu : size;
        public Part Find(PartType type) => parts.Find(p => p.type == type);
        public int[] Timeline()
        {
            var order = new List<int>();
            for (int i = 0; i < Frames; i++) for (int j = 0; j < Math.Max(1, Math.Min(8, holds[i])); j++) order.Add(i);
            if (pingPong) for (int i = Frames - 2; i > 0; i--) for (int j = 0; j < Math.Max(1, Math.Min(8, holds[i])); j++) order.Add(i);
            if(tools?.reverse==true)order.Reverse();
            if(Frames>1 && tools!=null) for(int i=0;i<Math.Min(64,tools.rest);i++) order.Add(0);
            return order.ToArray();
        }
        public void Shuffle(int key) { var rng = new Random(key); foreach (var part in parts) part.Shuffle(rng); }
        public void Accept()
        {
            frozen ??= new List<Bitmap>();
            if(sourceFrames<0||sourceFrames>16||frozen.Count>1024||frozen.Any(b=>b==null||!b.Valid||(uint)b.cell>=64||(uint)b.frame>=16)||
               sourceFrames>0&&(order==null||order.Length>16||order.Any(i=>i<0||i>=sourceFrames)))
                throw new ArgumentException("Invalid timeline or locked artwork.");
            relief ??= new Relief();
            (tools ??= new Workshop()).Check();
            (rules ??= new RuleSettings()).Validate();
            if (single != null && single.enabled) single.Validate();
            if (look != null && look.enabled) look.Validate();
            if (!Library.Sizes.Contains(size) || parts == null || parts.Count == 0 || parts.Count > 2000 || holds == null || holds.Length != 16 ||
                library == null || edits == null || polygon == null || polygon.Length < 6 || polygon.Length % 2 != 0 || customPalette == null ||
                !Enum.IsDefined(typeof(Collision), collision) || !Enum.IsDefined(typeof(View), view) || !Enum.IsDefined(typeof(Style), style) || effect < 0 || effect >= Library.Effects.Length ||
                biome < 0 || biome >= Library.Biomes.Length || fps < 1 || fps > 60 || ppu < 0 || ppu > 4096)
                throw new ArgumentException("Invalid Tilekin design settings.");
            foreach (var p in parts)
            {
                if (p == null || p.colors == null || p.colors.Length != 6 || p.art == null || !Enum.IsDefined(typeof(PartType), p.type) ||
                    p.choice < 0 || p.choice >= Math.Max(1, ClassicTransfer.Options(p).Length) || p.cluster < 1 || p.noise < 1 || p.stone < 1 ||
                    p.brickW < 1 || p.brickH < 1 || p.count < 0 || p.count > 32 || p.spacing < 0 || p.scale < 1 || p.scale > 150 || p.width < 1 || p.grass < 1)
                    throw new ArgumentException("Invalid layer in design.");
            }
            ClassicTransfer.Validate(this);
            if (collision == Collision.Polygon)
            {
                float area = 0;
                for (int j = 0; j < polygon.Length; j += 2)
                {
                    int k = (j + 2) % polygon.Length;
                    area += polygon[j] * polygon[k + 1] - polygon[k] * polygon[j + 1];
                    if (polygon[j] < 0 || polygon[j] > 1 || polygon[j + 1] < 0 || polygon[j + 1] > 1 ||
                       (polygon[j] == polygon[k] && polygon[j + 1] == polygon[k + 1]))
                        throw new ArgumentException("Polygon vertices must be distinct and inside the tile.");
                }
                if (Math.Abs(area) < .00001f) throw new ArgumentException("Collision outline has zero area.");
            }
            if (library.Concat(edits).Any(b => b == null || !b.Valid)) throw new ArgumentException("Invalid artwork.");
        }
    }

    public static class Pigment
    {
        public static int[] Ramp(int mid)
        {
            return new[]{Palette.Mix(mid,0x100c28,.81f),Palette.Mix(mid,0x1d1736,.54f),
                Palette.Mix(mid,0x172739,.26f),mid,Palette.Mix(mid,0xfff19c,.36f),Palette.Mix(mid,0xffffe5,.74f)};
        }
        static int Byte(int v) => Math.Max(0, Math.Min(255, v));
        public static int Grade(int c, int hue, int sat, int light, int contrast, int warmth)
        {
            if (c < 0) return -1;
            c = Palette.Adjust(c, hue % 360, sat, -light);
            int r = c >> 16, g = (c >> 8) & 255, b = c & 255;
            return Byte(r + (r - 128) * contrast / 100 + warmth / 2) << 16 |
                Byte(g + (g - 128) * contrast / 100 + warmth / 10) << 8 | Byte(b + (b - 128) * contrast / 100 - warmth / 2);
        }
        public static int[] Extract(IEnumerable<int> pixels, int n)
        {
            var colors = pixels.Where(v => v >= 0).GroupBy(c => c).OrderByDescending(g => g.Count()).Take(n).Select(g => g.Key)
                .OrderBy(v => (v >> 16) * 3 + ((v >> 8) & 255) * 6 + (v & 255)).ToArray();
            if (colors.Length == 0) throw new ArgumentException("No opaque colors found.");
            return colors;
        }
        public static int[] Spread(int[] c, int n) => Enumerable.Range(0, n).Select(i => c[i * (c.Length - 1) / Math.Max(1, n - 1)]).ToArray();
        public static int Nearest(int c, int[] options)
        {
            if (c < 0) return -1;
            int best = int.MaxValue, choice = c;
            foreach (int v in options)
            {
                int r = (c >> 16) - (v >> 16), g = ((c >> 8) & 255) - ((v >> 8) & 255), b = (c & 255) - (v & 255);
                int dist = 3 * r * r + 5 * g * g + 2 * b * b;
                if (dist < best) { best = dist; choice = v; }
            }
            return choice;
        }
    }
}
