using System;
using System.Linq;
using System.Collections.Generic;

namespace Tilekin
{
    public enum Mark { Painted, Solid, Flecks, Pebbles, Waves, Scales, Weave, Diamonds, Stripes, Patches, Bricks, Hatching }
    public enum Zone { Surface, Interior, Border, North, East, South, West, Background, Everywhere }
    public enum MixMode { Normal, Multiply, Screen, Overlay, Darken, Lighten, Cutout }
    public enum Contour { Straight, Scalloped, Sawtooth, Chipped, Drawn }
    public enum ScreenTone { None, Bayer, Dots, Diagonal, Noise }

    [Serializable]
    public sealed class PatternLayer
    {
        public string name = "";
        public bool visible = true, mirror, stagger, followEdge;
        public Mark mark;
        public Zone zone;
        public MixMode blend;
        public int opacity = 100, band = 3, inset, across = 2, down = 2, rotation, shiftX, shiftY;
        public int seed = 17, width = 28, coverage = 100, warp, driftX, driftY;
        public int[] inks = { 0x223445, 0x35605a, 0x668d57, 0x99c868, 0xc4e484, 0xfff6bf };
        // Zero lets the lower layers show through. Indices 1..6 reference the editable inks.
        public int grid = 8;
        public int[] pixels = new int[64];

        public void Resize(int size)
        {
            if (size != 4 && size != 8 && size != 16 && size != 32) throw new ArgumentException("Unsupported pattern size.");
            var old = new Bitmap(grid, pixels);
            pixels = new int[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = old.Sample(i % size, i / size, size);
            grid = size;
        }

        public void Trace(Bitmap source)
        {
            if (source == null || !source.Valid) throw new ArgumentException("Select a square image.");
            int[] tones = Pigment.Extract(source.pixels, 6);
            var next = new int[grid * grid];
            for (int i = 0; i < next.Length; i++)
            {
                int c = source.Sample(i % grid, i / grid, grid);
                if (c >= 0) next[i] = 1 + Array.IndexOf(tones, Pigment.Nearest(c, tones));
            }
            Array.Copy(tones, inks, tones.Length);
            pixels = next;
        }
        public void Validate()
        {
            if (!Enum.IsDefined(typeof(Mark), mark) || !Enum.IsDefined(typeof(Zone), zone) ||
                !Enum.IsDefined(typeof(MixMode), blend) || across < 1 || across > 16 || down < 1 || down > 16 ||
                rotation < 0 || rotation > 3 || opacity < 0 || opacity > 100 || width < 1 || width > 100 ||
                coverage < 0 || coverage > 100 || warp < 0 || warp > 100 || inset < 0 || inset > 64 ||
                band < 1 || band > 64 || inks == null || inks.Length != 6 || inks.Any(i => i < 0 || i > 0xffffff) ||
                (grid != 4 && grid != 8 && grid != 16 && grid != 32) || pixels == null || pixels.Length != grid * grid || pixels.Any(i => i < 0 || i > 6))
                throw new ArgumentException("Invalid pattern settings or ink indices.");
        }
    }

    [Serializable]
    public sealed class ArtDirection
    {
        public bool enabled = true;
        public Contour contour;
        public int depth, repeats = 2, inset, bevel, angle = 225, relief = 55, line, ink = 0x202039;
        public int light = 0xffefac, shade = 0x342442, block = 1, remap, dither = 50;
        public ScreenTone screen;
        public int[] profile = new int[16];
        public int[] palette = { 0x191d32, 0x374067, 0x466d70, 0x86ad70, 0xe2d187, 0xfff2cd };
        public List<PatternLayer> layers = new List<PatternLayer>();
        public void Validate()
        {
            if (layers == null || layers.Count > 32 || profile == null || profile.Length != 16 || profile.Any(i => i < 0 || i > 8) ||
                palette == null || palette.Length != 6 || palette.Any(i => i < 0 || i > 0xffffff) ||
                !Enum.IsDefined(typeof(Contour), contour) || !Enum.IsDefined(typeof(ScreenTone), screen) ||
                repeats < 1 || repeats > 8 || depth < 0 || depth > 32 || inset < 0 || inset > 32 ||
                block < 1 || block > 8 || bevel < 0 || bevel > 32 || line < 0 || line > 32 ||
                relief < 0 || relief > 100 || dither < 0 || dither > 100 || remap < 0 || remap > 100)
                throw new ArgumentException("Invalid style or contour settings.");
            foreach (var l in layers) (l ?? throw new ArgumentException("Missing pattern layer.")).Validate();
        }

        public static Blueprint Blank(int size)
        {
            var d = new Blueprint { title = "Untitled", size = size, animate = false, footstep = "", randomFill = false };
            d.parts.Add(new Part(PartType.Base, 0, 0x344361) { flat = true, visible = false });
            d.parts.Add(new Part(PartType.Surface, 0, 0x8ebf73) { flat = true });
            return d;
        }

        public static readonly string[] Names = { "Woodcut", "Porcelain", "Quilt", "Night lights", "Sea glass", "Handheld" };
        public static ArtDirection Example(int index)
        {
            var a = new ArtDirection();
            void Add(Mark mark, Zone zone, int ink, int count, int opacity, int width)
            {
                a.layers.Add(new PatternLayer { mark = mark, zone = zone, inks = Pigment.Ramp(ink),
                    across = count, down = count, opacity = opacity, width = width });
            }
            switch (index)
            {
                case 0:
                    a.contour = Contour.Chipped; a.depth = 2; a.line = 1; a.ink = 0x372139;
                    Add(Mark.Hatching, Zone.Surface, 0x432b3c, 3, 78, 25);
                    a.palette = new[] { 0x23152e, 0x532a38, 0xa34737, 0xe88542, 0xffc764, 0xffefae };
                    a.remap = 94; a.screen = ScreenTone.Diagonal; break;
                case 1:
                    Add(Mark.Solid, Zone.Surface, 0xe9e1ca, 1, 98, 20);
                    Add(Mark.Diamonds, Zone.Surface, 0x28518f, 2, 98, 24);
                    Add(Mark.Pebbles, Zone.Interior, 0x41a6bc, 2, 92, 48);
                    a.line = 1; a.ink = 0x202f62; a.bevel = 1; break;
                case 2:
                    Add(Mark.Weave, Zone.Surface, 0xe46463, 2, 95, 54);
                    Add(Mark.Stripes, Zone.Border, 0xffdda0, 4, 100, 50);
                    a.layers[1].followEdge = true; a.layers[1].band = 1; a.layers[1].inset = 1;
                    a.contour = Contour.Scalloped; a.depth = 2; a.line = 1; break;
                case 3:
                    Add(Mark.Bricks, Zone.Surface, 0x593785, 2, 94, 14);
                    a.layers[0].down = 4; a.layers[0].stagger = true;
                    Add(Mark.Solid, Zone.Border, 0x61fff1, 1, 100, 20);
                    a.layers[1].band = 1; a.layers[1].inset = 1;
                    a.line = 1; a.ink = 0x20153f; a.bevel = 3; a.light = 0xf36dff; a.shade = 0x2442ef; break;
                case 4:
                    Add(Mark.Patches, Zone.Surface, 0x35ad9b, 3, 87, 35);
                    Add(Mark.Scales, Zone.Surface, 0xd2ffe5, 2, 70, 18);
                    a.layers[1].stagger = true; a.contour = Contour.Scalloped; a.depth = 2;
                    a.bevel = 3; a.relief = 83; a.line = 1; a.ink = 0x134a55; break;
                case 5:
                    a.block = 2; a.line = 2; a.remap = 100; a.screen = ScreenTone.Bayer;
                    a.palette = new[] { 0x142c34, 0x21433b, 0x486543, 0x85a44e, 0xbfd563, 0xe4ef9d }; break;
            }
            if (index >= 0 && index < 5)
            {
                int[] grounds = { 0x24132c, 0x173153, 0x572e54, 0x100e28, 0x0d4861 };
                int[] details = { 0x502445, 0x41a5b4, 0xb27b80, 0x574490, 0x68d6ce };
                var marks = new[] { Mark.Stripes, Mark.Waves, Mark.Hatching, Mark.Flecks, Mark.Waves };
                Add(Mark.Solid, Zone.Background, grounds[index], 1, 96, 20);
                Add(marks[index], Zone.Background, details[index], index == 3 ? 3 : 1, index == 3 ? 80 : 45, index == 3 ? 28 : 14);
                var accents = a.layers[a.layers.Count - 1];
                accents.down = index == 2 ? 1 : 2;
                accents.driftX = 16; accents.coverage = index == 3 ? 64 : 100;
                if (index == 0) { accents.rotation = 1; accents.across = 2; a.dither = 30; }
            }
            return a;
        }
    }
}
