using System;
using System.Linq;
using static Tilekin.Connections;

namespace Tilekin
{
    public enum BorderStyle { Soft, CutStone, Tufted, Foam, Ink, Unshaded }

    /// <summary>Recipe for one full, unbordered material tile. The bitmap lives on its Surface layer.</summary>
    [Serializable]
    public sealed class SingleTile
    {
        public bool enabled, exactColors, customColors;
        public BorderStyle style;
        public int outer = 4, inner = 2, inset = 1, thickness = 2, relief = 70, fringe = 22, angle = 225;
        public int dark = 0x172333, bright = 0xffefbc, variation;

        public static Blueprint Create(Bitmap source, int size, int layout, BorderStyle edge)
        {
            if (source == null || !source.Valid || !Library.Sizes.Contains(size)) throw new ArgumentException("Select a valid source tile and size.");
            var d = ArtDirection.Blank(size);
            d.title = string.IsNullOrWhiteSpace(source.name) ? "My tiles" : source.name;
            d.view = layout == 2 ? View.Platformer : layout == 3 ? View.Isometric : View.TopDown;
            d.road = layout == 1; d.roadWidth = 62; d.seamless = false;
            var p = d.Find(PartType.Surface);
            p.flat = false; p.art = Resize(source, size);
            var s = d.single;
            s.enabled = true; s.style = edge; s.outer = size / 4;
            s.inner = Math.Max(1, size / 8); s.inset = d.road ? 0 : Math.Max(1, size / 16);
            s.thickness = Math.Max(1, size / 8); s.fringe = edge == BorderStyle.Tufted ? 62 : edge == BorderStyle.CutStone ? 0 : 18;
            s.Suggest(p.art);
            p.colors = PaletteOf(p.art);
            return d;
        }
        public static Bitmap Resize(Bitmap source, int size)
        {
            var output = PixelTools.Blank(size); output.name = source.name;
            for (int i = 0; i < size * size; i++) output.pixels[i] = source.Sample(i%size,i/size,size);
            return output;
        }
        public static int[] PaletteOf(Bitmap b) => b.pixels.Any(c => c >= 0) ?
            Pigment.Spread(Pigment.Extract(b.pixels, 32), 6) : Pigment.Ramp(0x82b84d);

        public void Suggest(Bitmap b)
        {
            var ramp = PaletteOf(b);
            dark = Palette.Mix(ramp[0], 0x101126, .52f);
            bright = Palette.Mix(ramp[5], 0xfff8d4, .5f);
        }
        public void Validate()
        {
            if (!Enum.IsDefined(typeof(BorderStyle), style) || outer < 0 || outer > 32 || inner < 0 || inner > 32 ||
                inset < 0 || inset > 32 || thickness < 0 || thickness > 32 || relief < 0 || relief > 100 ||
                variation < 0 || variation > 100 || fringe < 0 || fringe > 100 || dark < 0 || dark > 0xffffff || bright < 0 || bright > 0xffffff)
                throw new ArgumentException("Check the single tile border settings.");
        }
    }

    public sealed partial class Loom
    {
        readonly SingleTile auto;
        readonly Part master;
        readonly int[] sourceInks;
        readonly float[] faceLight = new float[65];
        readonly int[][] variants = new int[10][];

        // Work in four independent quadrants. Missing diagonals only cut a notch when both
        // cardinal neighbours exist. At a straight join the adjacent quadrants share a profile.
        float SingleDistance(int mask, int x, int y, out int side, out bool south)
        {
            int dx = Math.Min(x, n-1-x), dy = Math.Min(y, n-1-y);
            int h = x < n/2 ? W : E, v = y < n/2 ? N : S;
            int diag = x < n/2 ? (y < n/2 ? NW : SW) : (y < n/2 ? NE : SE);
            bool openX = (mask & h) == 0, openY = (mask & v) == 0;
            side = openX && (!openY || dx < dy) ? h : v;
            float dist;
            if (d.road)
            {
                float ax = n*.5f - dx - .5f, ay = n*.5f - dy - .5f;
                float radius = n*d.roadWidth/200f;
                if (openX && openY)
                {
                    float r = Math.Min(Math.Max(0,radius-.5f), auto.outer);
                    float u = Math.Max(0, ax-radius+r), w = Math.Max(0, ay-radius+r);
                    dist = u+w > 0 ? r-(float)Math.Sqrt(u*u+w*w) : radius-Math.Max(ax,ay);
                }
                else if (!openX && !openY)
                {
                    side = ax < ay ? h : v;
                    dist = (mask & diag) != 0 ? 1000 : radius-Math.Min(ax,ay);
                }
                else dist = radius-(openX ? ax : ay);
            }
            else if (openX && openY)
            {
                float r = Math.Min(n*.5f, auto.outer);
                float u = Math.Max(0,r-dx-.5f), w = Math.Max(0,r-dy-.5f);
                dist = u+w > 0 ? r-(float)Math.Sqrt(u*u+w*w) : Math.Min(dx,dy)+.5f;
            }
            else if (openX || openY) dist = (openX ? dx : dy)+.5f;
            else if ((mask & diag) != 0) dist = 1000;
            else
            {
                side = dx > dy ? h : v;
                float r = Math.Min(auto.inner,n/2-1);
                dist = (float)Math.Sqrt((dx+.5f)*(dx+.5f)+(dy+.5f)*(dy+.5f));
                // Taper the concave cut to the adjoining edge. Do not nick adjacent full tiles.
                dist -= (.5f + r) * Math.Min(1, Math.Min(dx,dy)*2f / Math.Max(1,r));
                dist = Math.Max(dist, Math.Max(dx,dy)-r+.5f);
            }
            south = side == S;
            if (dist > n) return dist;
            int along = side == N || side == S ? x : y;
            int step = Math.Max(1,n/16);
            int trim = auto.inset;
            if (along >= step && along < n-step && Hash(along/step,side,d.seed)%100 < auto.fringe)
                trim += step;
            int maximum = d.road ? Math.Max(0,(int)(n*d.roadWidth/200f-.5f)) : n/2-1;
            return dist - Math.Min(maximum,trim);
        }

        int ShadeEdge(int c, int x, int y, float distance, int side, int frame)
        {
            if (c < 0 || auto.thickness == 0 || auto.relief == 0 || auto.style == BorderStyle.Unshaded) return c;
            int band = (int)distance, width = auto.thickness;
            int along = side == N || side == S ? x : y;
            int hash = Hash(along,side,d.seed);
            if (auto.style == BorderStyle.Tufted) width += (hash % 3) * Math.Max(1, n/16);
            if (d.view == View.Platformer && side == S) width += n/6;
            if (band >= width) return c;
            float light = faceLight[side];
            int target = light > 0 ? auto.bright : auto.dark;
            float amount = (.4f + .6f * Math.Abs(light)) * (1f - .55f * band/width);
            switch (auto.style)
            {
                case BorderStyle.CutStone:
                    if (band == 0 || along % Math.Max(4,n/2) == 0) { target = auto.dark; amount = 1; }
                    break;
                case BorderStyle.Ink: target = auto.dark; amount = 1; break;
                case BorderStyle.Tufted:
                    target = band == 0 || hash%4 == 0 ? auto.dark : auto.bright; amount *= hash%3 == 0 ? .65f : 1; break;
                case BorderStyle.Foam:
                    target = auto.bright; amount = band == 0 ? 1 : (hash+frame)%3 == 0 ? .8f : .24f; break;
            }
            int result = Palette.Mix(c,target,amount * auto.relief * .01f);
            if (!auto.exactColors || sourceInks.Length == 0) return result;
            return Pigment.Nearest(result,sourceInks);
        }

        // Replace small patches using the best matching perimeter from the same material.
        // Leave a border of original pixels and the first fill entirely unchanged.
        int[] Variant(int index)
        {
            if (variants[index] != null) return variants[index];
            var original = master.art;
            var pixels = SingleTile.Resize(original,n).pixels;
            int radius = Math.Max(1,n/10);
            int span = n - radius*2 - 2;
            int attempts = Math.Max(1,auto.variation*n/150);
            int[] baseline = (int[])pixels.Clone();
            int Error(int a, int b)
            {
                if (a < 0 || b < 0) return a == b ? 0 : 1024;
                return Math.Abs((a>>16)-(b>>16))+Math.Abs(((a>>8)&255)-((b>>8)&255))+Math.Abs((a&255)-(b&255));
            }
            for (int j=0;j<attempts;j++)
            {
                int Center(int k) => 1+radius+Hash(index,k,d.seed+j)%span + n*(1+radius+Hash(index,k+23,d.seed+j)%span);
                int to = Center(0), best = to, error = int.MaxValue;
                for (int t=1;t<=12;t++)
                {
                    int from = Center(t), score = 0;
                    if (baseline[from] == pixels[to]) continue;
                    for (int q=-radius;q<=radius;q++)
                        for (int s=-radius;s<=radius;s+=2*radius)
                            score += Error(pixels[to+q+n*s],baseline[from+q+n*s]) + Error(pixels[to+s+n*q],baseline[from+s+n*q]);
                    if (score < error) { error = score; best = from; }
                }
                if (best == to) continue;
                for (int y=-radius;y<=radius;y++)
                    for (int x=-radius;x<=radius;x++)
                    {
                        int offset = x+n*y;
                        if (x*x+y*y <= radius*radius && pixels[to+offset]>=0 && baseline[best+offset]>=0)
                            pixels[to+offset] = baseline[best+offset];
                    }
            }
            return variants[index] = pixels;
        }
    }
}
