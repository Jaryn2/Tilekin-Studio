using System;
using System.Collections.Generic;
using static Tilekin.Connections;

namespace Tilekin
{
    public sealed partial class Loom
    {
        readonly ArtDirection art;
        readonly List<(PatternLayer layer, int[] image)> patterns = new List<(PatternLayer, int[])>();
        readonly float[] contourDepth;
        readonly float[] sideLight = new float[65];
        static readonly int[] Bayer = { 0,8,2,10,12,4,14,6,3,11,1,9,15,7,13,5 };

        float[] PrepareStyle()
        {
            if (art == null) return null;
            art.Validate();
            for (int k = 0; k < 4; k++) sideLight[1 << (2 * k)] = (float)Math.Cos((k * 90 - 90 - art.angle) * Math.PI / 180);
            foreach (var l in art.layers)
            {
                if (!l.visible || l.opacity == 0) continue;
                var image = new int[n * n];
                for (int i = 0; i < image.Length; i++) image[i] = PatternPixel(l, i % n, i / n);
                patterns.Add((l, image));
            }
            var inset = new float[n];
            for (int j = 0; j < n; j++)
            {
                double t = (j + .5) * art.repeats / n; t -= Math.Floor(t);
                double value = 0;
                switch (art.contour)
                {
                    case Contour.Scalloped: value = .5 + .5 * Math.Cos(t * Math.PI * 2); break;
                    case Contour.Sawtooth: value = Math.Abs(2 * t - 1); break;
                    case Contour.Chipped: value = Hash((j * 8 * art.repeats) / n, 91, d.seed) % 100 * .01; break;
                    case Contour.Drawn: value = art.profile[(int)(t * 16)] / 8.0; break;
                }
                inset[j] = (float)Math.Min(n / 2 - 1, art.inset + Math.Round(value * art.depth));
            }
            return inset;
        }

        static double Frac(double v) => v - Math.Floor(v);
        static double Ease(double v) => v * v * (3 - 2 * v);
        static double Noise(PatternLayer p, double x, double y)
        {
            int a = (int)Math.Floor(x), b = (int)Math.Floor(y);
            double Site(int i, int j) => Hash((i % p.across + p.across) % p.across, (j % p.down + p.down) % p.down, p.seed) % 1024 / 1023.0;
            double u = Ease(Frac(x)), v = Ease(Frac(y));
            return (Site(a,b) * (1-u) + Site(a+1,b) * u) * (1-v) + (Site(a,b+1) * (1-u) + Site(a+1,b+1) * u) * v;
        }
        int PatternPixel(PatternLayer p, int x, int y)
        {
            for (int k = 0; k < p.rotation; k++) (x, y) = (y, n - 1 - x);
            double u = (x + .5) * p.across / n, v = (y + .5) * p.down / n;
            if (p.warp > 0)
            {
                u += p.warp * .005 * Math.Sin(v * 2 * Math.PI);
                v += p.warp * .005 * Math.Sin(u * 2 * Math.PI);
            }
            int row = (int)Math.Floor(v);
            if (p.stagger && (row & 1) != 0) u += .5;
            int col = (int)Math.Floor(u);
            int h = Hash((col + p.across) % p.across, (row + p.down) % p.down, p.seed);
            if (p.mark == Mark.Solid) return p.inks[3];
            if (p.coverage == 0 || (h % 100 >= p.coverage && p.mark != Mark.Patches)) return -1;
            double a = Frac(u), b = Frac(v);
            if (p.mirror && (col & 1) != 0) a = Math.Min(.999999, 1 - a);
            double dx = Math.Abs(2 * a - 1), dy = Math.Abs(2 * b - 1), w = p.width * .01;
            int stop = 3;
            switch (p.mark)
            {
                case Mark.Painted:
                    stop = p.pixels[(int)(a * p.grid) % p.grid + p.grid * ((int)(b * p.grid) % p.grid)] - 1; break;
                case Mark.Flecks:
                    double fx = a - .25 - (h >> 8) % 50 * .01, fy = b - .25 - (h >> 16) % 50 * .01;
                    stop = fx * fx + fy * fy < w * w * .25 ? 2 + h % 4 : -1; break;
                case Mark.Pebbles: stop = dx * dx + dy * dy < w * w ? (b < .4 ? 4 : b > .65 ? 1 : 3) : -1; break;
                case Mark.Waves: stop = Math.Abs(b - .5 - .26 * Math.Sin(a * Math.PI * 2)) <= w * .5 ? 3 : -1; break;
                case Mark.Scales: stop = Math.Abs(Math.Sqrt(dx * dx + b * b) - .85) < w * .65 ? 3 : -1; break;
                case Mark.Weave:
                    bool over = ((col + row) & 1) == 0;
                    stop = (over ? dx : dy) < w ? (over ? 4 : 3) : (over ? dy : dx) < w ? 2 : 0; break;
                case Mark.Diamonds: stop = Math.Abs(dx + dy - 1) < w ? 3 : -1; break;
                case Mark.Stripes: stop = a < w ? 3 : -1; break;
                case Mark.Patches:
                    double f = Noise(p, u, v);
                    stop = f < 1 - p.coverage * .01 ? -1 : Math.Min(5, (int)(f * (3 + 5 * w))); break;
                case Mark.Bricks:
                    stop = a < w || b < w ? 0 : b < w + .2 ? 4 : b > .8 ? 1 : 2 + h % 2; break;
                case Mark.Hatching: stop = Frac(a + b) <= w || Frac(a - b) <= w * .5 ? 3 : -1; break;
            }
            return stop < 0 ? -1 : p.inks[stop];
        }

        static int Combine(int under, int top, MixMode mode)
        {
            if (under < 0 || mode == MixMode.Normal) return top;
            int result = 0;
            for (int bit = 0; bit < 24; bit += 8)
            {
                int a = (under >> bit) & 255, b = (top >> bit) & 255, c = b;
                switch (mode)
                {
                    case MixMode.Multiply: c = a * b / 255; break;
                    case MixMode.Screen: c = 255 - (255 - a) * (255 - b) / 255; break;
                    case MixMode.Overlay: c = a < 128 ? 2 * a * b / 255 : 255 - 2 * (255 - a) * (255 - b) / 255; break;
                    case MixMode.Darken: c = Math.Min(a,b); break;
                    case MixMode.Lighten: c = Math.Max(a,b); break;
                }
                result |= c << bit;
            }
            return result;
        }
        void PaintStyle(int[] dest, int i, int x, int y, bool land, int side, int band, int frame)
        {
            foreach (var entry in patterns)
            {
                var p = entry.layer;
                if (p.zone == Zone.Background ? land : p.zone != Zone.Everywhere && !land) continue;
                bool rim = p.zone >= Zone.Border && p.zone <= Zone.West;
                if (rim && (band < p.inset || band >= p.inset + p.band)) continue;
                if (p.zone == Zone.Interior && band < p.band) continue;
                if (rim && p.zone != Zone.Border && side != (1 << (2 * (p.zone - Zone.North)))) continue;
                int u = x, v = y;
                if (rim && p.followEdge) { u = side == N || side == S ? x : y; v = band - p.inset; }
                u = Wrap(u - p.shiftX - p.driftX * frame / d.Frames);
                v = Wrap(v - p.shiftY - p.driftY * frame / d.Frames);
                int pixel = entry.image[u + n * v];
                if (pixel < 0) continue;
                if (p.blend == MixMode.Cutout)
                {
                    if (Hash(x, y, p.seed) % 100 < p.opacity) dest[i] = -1;
                }
                else Blend(dest, i, Combine(dest[i], pixel, p.blend), p.opacity);
            }
            if (!land || dest[i] < 0) return;
            if (band < art.line) dest[i] = art.ink;
            else if (band < art.line + art.bevel)
            {
                float light = sideLight[side] * art.relief * .01f * (1 - (band - art.line) / (float)art.bevel);
                dest[i] = Palette.Mix(dest[i], light < 0 ? art.shade : art.light, Math.Abs(light));
            }
        }
        void PrintStyle(int[] dest)
        {
            int block = art.block;
            if (block == 1 && art.remap == 0) return;
            for (int y = 0; y < n; y += block)
                for (int x = 0; x < n; x += block)
                {
                    int c = dest[Math.Min(n-1, x + block/2) + n * Math.Min(n-1, y + block/2)];
                    if (c >= 0 && art.remap > 0)
                    {
                        int u = x / block, v = y / block;
                        float offset = 0;
                        switch (art.screen)
                        {
                            case ScreenTone.Bayer: offset = (Bayer[u % 4 + 4 * (v % 4)] - 7.5f) / 16; break;
                            case ScreenTone.Dots: offset = ((u & 1) + (v & 1) - 1) * .5f; break;
                            case ScreenTone.Diagonal: offset = ((u + v) % 4 - 1.5f) / 4; break;
                            case ScreenTone.Noise: offset = Hash(u,v,d.seed) % 101 * .01f - .5f; break;
                        }
                        float lum = ((c >> 16) * 3 + ((c >> 8) & 255) * 6 + (c & 255)) / 510f;
                        int k = Clamp((int)(lum + .5f + offset * art.dither * .02f), 0, 5);
                        c = Palette.Mix(c, art.palette[k], art.remap * .01f);
                    }
                    for (int j = y; j < Math.Min(y + block,n); j++)
                        for (int i = x; i < Math.Min(x + block,n); i++) dest[i + n*j] = c;
                }
        }
    }
}
