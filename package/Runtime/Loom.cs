using System;
using System.Collections.Generic;
using System.Linq;
using static Tilekin.Connections;
using static Tilekin.PartType;

namespace Tilekin
{
    /// <summary>Native resolution rasterizer. Pixels are RGB integers with -1 denoting a cutout.</summary>
    public sealed partial class Loom
    {
        readonly Blueprint d;
        readonly int n;
        readonly Part texture, corner, wall;
        readonly bool wet;
        readonly PixelForge classicForge;
        readonly bool hideClassicSurface;
        readonly Dictionary<Part, int[]> ramps = new Dictionary<Part, int[]>();
        readonly Dictionary<int, int> cache = new Dictionary<int, int>();
        readonly int[] limit;
        readonly int phaseHue, phaseLight, phaseWarm;
        public Loom(Blueprint design, Season season = Season.Summer, LightPhase phase = LightPhase.Day)
        {
            d = design; n = d.size;
            settings=d.tools??new Workshop();
            foreach(var b in settings.links) if((uint)b.cell<12) links[b.cell]=b;
            if(settings.mix>0)
            {
                secondary=Library.New(Surface,settings.second);
                ramps[secondary]=secondary.colors;
            }
            master = Enabled(Surface);
            if (d.single != null && d.single.enabled && master != null && master.art.Valid && !master.flat)
            {
                auto = d.single; auto.Validate();
                sourceInks = master.art.pixels.Where(c => c >= 0).Distinct().Take(256).ToArray();
                for (int k = 0; k < 4; k++) faceLight[1 << (2*k)] = (float)Math.Cos((k*90-90-auto.angle)*Math.PI/180);
            }
            art = d.look != null && d.look.enabled ? d.look : null;
            contourDepth = PrepareStyle();
            texture = Enabled(Texture) ?? new Part { grain = 0, cracks = 0, wear = 0, visible = false };
            corner = Enabled(Corners); wall = Enabled(Wall); wet = Enabled(Surface)?.choice / 6 == 13;
            phaseHue = new[] { 12, 0, -28, 18 }[(int)season] + new[] { 0, -10, 19, 6 }[(int)phase];
            phaseWarm = new[] { 4, 0, 32, -45 }[(int)season] + new[] { 0, 32, -38, 10 }[(int)phase];
            phaseLight = new[] { 6, 0, -4, 18 }[(int)season] + new[] { 0, -20, -52, -9 }[(int)phase];
            foreach (var p in d.parts) ramps[p] = p.colors.Select(c => Local(p, c)).ToArray();
            if (d.parts.Count >= 4 && d.parts[0].classic)
            {
                var bg = d.parts[0]; var top = d.parts[1]; var rim = d.parts[2]; var stamp = d.parts[3];
                var recipe = new Recipe {
                    seed=d.seed, ground=bg.choice, backdrop=bg.visible, surface=top.choice,
                    border=rim.choice, trim=rim.visible, depth=rim.width, roughness=rim.roughness,
                    detail=stamp.choice, decorate=stamp.visible, density=stamp.density
                };
                classicForge = new PixelForge(recipe, ramps[top], ramps[rim], ramps[stamp], ramps[bg]);
                hideClassicSurface = !top.visible;
            }
            if (d.limit > 0)
            {
                var source = d.customPalette.Length > 0 ? d.customPalette :
                    d.parts.Where(p => p.visible).SelectMany(p => ramps[p]).OrderBy(x => (x >> 16) + ((x >> 8) & 255) + (x & 255)).ToArray();
                if (source.Length > 0) limit = Pigment.Spread(source, Math.Min(64, d.limit)).Select(Global).ToArray();
            }
        }
        Part Enabled(PartType t) => d.parts.Find(p => p.type == t && p.visible);
        static int Local(Part p, int c) => Pigment.Grade(c, p.hue, p.saturation, p.brightness, p.contrast, p.temperature);
        int Global(int c) => Pigment.Grade(c, d.hue + phaseHue, d.saturation, d.brightness - d.darkness + phaseLight, d.contrast, d.temperature + phaseWarm);
        int Finish(int c)
        {
            if (c < 0) return -1;
            if (!cache.TryGetValue(c, out int value))
            { value = Global(c); if (limit != null) value = Pigment.Nearest(value, limit); cache[c] = value; }
            return value;
        }
        static void Blend(int[] data, int i, int c, int opacity)
        {
            if (c < 0 || opacity <= 0) return;
            if (data[i] < 0) { if (Hash(i, 73, 8) % 100 < opacity) data[i] = c; }
            else data[i] = opacity >= 100 ? c : Palette.Mix(data[i], c, opacity * .01f);
        }
        double Phase(int frame) => Math.PI * 2 * frame / d.Phases;
        int Wrap(int x) => ((x % n) + n) % n;
        static int Clamp(int i, int lo, int hi) => Math.Max(lo, Math.Min(hi, i));
        int Period(int target)
        {
            if (!d.seamless) return Math.Max(1, target);
            int result = 1;
            for (int k = 2; k <= n; k++) if (n % k == 0 && Math.Abs(k - target) <= Math.Abs(result - target)) result = k;
            return result;
        }
        // A periodic Voronoi field keeps the mineral seams continuous across cell boundaries.
        static readonly int[] Sites = { 2, 1, 11, 3, 5, 6, 14, 9, 2, 12, 8, 13 };
        int Mineral(int x, int y, int pitch)
        {
            int period = Math.Min(n, Math.Max(8, 2 * pitch)), near = 999999, next = 999999;
            if (d.seamless) period = Period(period);
            x %= period; y %= period;
            for (int j = 0; j < Sites.Length; j += 2)
            {
                int ax = Math.Abs(x - Sites[j] * period / 16), ay = Math.Abs(y - Sites[j + 1] * period / 16);
                ax = Math.Min(ax, period - ax); ay = Math.Min(ay, period - ay);
                int distance = ax * ax + ay * ay;
                if (distance < near) { next = near; near = distance; }
                else if (distance < next) next = distance;
            }
            return (next - near) * 16 / period;
        }
        int ArtworkPixel(Part p, int x, int y)
        {
            int c = p.art.Sample(p.flip ? n - 1 - x : x, y, n); if (c < 0) return -1;
            int stop = (((c >> 16) * 3 + ((c >> 8) & 255) * 5 + (c & 255) * 2) * 6) / 2560;
            return Local(p, Palette.Mix(c, p.colors[stop], p.tint * .01f));
        }
        int Material(Part p, int x, int y, int seed, int frame)
        {
            var r = ramps[p]; int family = p.choice / 6, variant = p.choice % 6;
            var t = texture;
            if (p.flat) return r[3];
            if (p.art.Valid) return ArtworkPixel(p, x, y);
            if (d.animate && (family == 13 || family == 2 || family == 6))
            {
                double angle = d.direction * Math.PI / 180;
                int shift = frame * n / d.Phases;
                x = Wrap(x - (int)Math.Round(Math.Cos(angle) * shift));
                y = Wrap(y - (int)Math.Round(Math.Sin(angle) * shift));
            }
            int h = Hash(x, y, seed + p.seed), grain = Hash(x / t.cluster, y / t.cluster, seed + variant);
            int w = Period(t.brickW), height = Period(t.brickH), u = (x + y / height * (w / 2)) % w, v = y % height;
            int stone = Period(t.stone), a = (x + y / stone * (stone / 2)) % stone, b = y % stone;

            int val = 3;
            switch (family)
            {
                case 0:
                case 11:
                case 12:
                case 3:
                    int span = Math.Max(3, t.grass + 2);
                    int xx = Wrap(x + Hash(y / span, p.seed, seed) % span), yy = Wrap(y + Hash(xx / span, 3, seed) % span);
                    int tx = xx % span, ty = yy % span;
                    int tuft = Hash(xx / span, yy / span, seed);
                    if (tuft % 4 != 0 && ty >= tuft % Math.Max(1, t.grass) && ty <= t.grass)
                    {
                        if (tx == span / 2) val = ty == t.grass ? 1 : 2;
                        if (tx == span / 2 - 1 && ty >= t.grass - 1 || tx == span / 2 + 1 && ty == t.grass - 1) val = 4;
                        if (family == 3 && ty == t.grass - 1) val = 5;
                    }
                    if (family == 12 && grain % 5 == 0) val = 2;
                    if (family == 11 && (x + y * 2) % 7 == 0) val = 4;
                    break;
                case 1: case 15: val = grain % 9 == 0 ? 4 : h % 33 == 0 ? 5 : 3; break;
                case 2:
                case 10:
                case 14:
                    int vein = Mineral(x, y, stone);
                    val = family == 14 ? (vein <= 6 ? 0 : vein < 14 ? 2 : grain % 5 == 1 ? 4 : 3) :
                        vein <= 5 ? (family == 10 ? 4 : 5) : vein <= 14 ? 3 : grain % 4 == 0 ? 2 : 1; break;
                case 4:
                case 9:
                case 24:
                    if (family == 9) { b = y % height; a = u; stone = w; }
                    int end = family == 9 ? height : stone;
                    val = a < t.gap || b < t.gap || (family == 4 && a + b < t.gap + t.shape / 26) ? 0 : b == end - 1 || a == stone - 1 ? 1 :
                        b == t.gap || a == t.gap ? 4 : 2 + Hash(x / stone, y / end, p.seed) % 2; break;
                case 5:
                case 7:
                case 19:
                    val = grain % 9 == 0 ? 2 : grain % 13 == 0 ? 4 : 3;
                    if (family == 5 && (y + x / 5) % 8 == 1) val = 4; if (family == 19 && h % 8 == 0) val = 1; break;
                case 6:
                case 13:
                    int s = Hash(x / Math.Max(3, w), y / 3, seed); if (s % 3 == 0) break;
                    val = y % 3 == 0 && u < s % Math.Max(3, w) ? 2 : y % 3 == 1 && u + 1 < s % Math.Max(3, w) ? (s % 4 == 0 ? 5 : 4) : 3; break;
                case 8:
                case 18:
                    val = u < t.gap || v < t.gap ? 0 : v == t.gap ? 4 : v == height - 1 ? 2 : 3;
                    if (family == 8 && v > t.gap && u > 1 && Hash(u / 4, y, seed) % 3 == 0) val = 2; break;
                case 16: val = x % w == 0 || v == 0 ? 0 : v == 1 ? 4 : v == height - 1 ? 2 : u == 2 && v == 2 ? 5 : 3; break;
                case 17: val = h % 7 == 0 ? 2 : h % 17 == 0 ? 4 : 3; break;
                case 20: val = x % w == 0 ? 1 : x % w == 1 ? 2 : x % w == w - 1 ? 4 : 3; break;
                case 21: val = (x % w == 1 && v <= height / 2) || (v == height / 2 && x % w >= 1) ? 4 : (x % w == 1 && v == 1) ? 5 : 1; break;
                case 22: val = (Math.Abs(u - w / 2) + Math.Abs(v - height / 2)) % Math.Max(2, height) == 2 ? 4 : u == 0 ? 2 : 3; break;
                case 23: val = (x + y / 2 + (int)(Math.Sin(y * 6.28 / n) * 2)) % w == 0 ? 2 : grain % 6 == 0 ? 4 : 3; break;
                case 25: val = (x + y) % 16 < 2 ? 4 : (x + y) % 16 == 3 ? 5 : 3; break;
            }
            if (family == 14 && val == 0) val = 1;
            if (variant > 0 && h % 41 < variant) val += variant % 2 == 1 ? -1 : 1;
            if (t.visible && h % 100 < t.smooth / 10) val = 3;
            return r[Clamp(val, 0, 5)];
        }

        // Positive distances are inside the foreground. Cardinal neighbours extend a road arm.
        float Distance(int mask, int x, int y, out int side, out bool south)
        {
            int dx = Math.Min(x, n - 1 - x), dy = Math.Min(y, n - 1 - y), h = x < n / 2 ? W : E, v = y < n / 2 ? N : S;
            int diagonal = x < n / 2 ? (y < n / 2 ? NW : SW) : (y < n / 2 ? NE : SE);
            bool ex = (mask & h) == 0, ey = (mask & v) == 0;
            side = ex && (!ey || dx < dy) ? h : v; south = side == S;
            if (d.road)
            {
                float xx = Math.Abs(x + .5f - n * .5f), yy = Math.Abs(y + .5f - n * .5f);
                float dist = Math.Max(ex ? xx : 0, ey ? yy : 0);
                if (!ex && !ey) dist = (mask & diagonal) != 0 ? 0 : Math.Min(xx, yy);
                if (!ex && ey) dist = yy; if (!ey && ex) dist = xx;
                if (dist == 0 && !ex && !ey && (mask & diagonal) != 0) { south = false; return 1000; }
                side = (ex && ey ? xx > yy : !ex && !ey ? xx < yy : ex) ? h : v; south = side == S;
                return n * d.roadWidth / 200f - dist;
            }
            if (d.view == View.Platformer && ey && v == S && dy <= n / 2 && (!ex || dx > 0)) { side = S; south = true; }
            float r = corner == null ? 0 : Math.Min(n * .45f, corner.radius);
            if (ex && ey && dx < r && dy < r)
            {
                float px = r - dx, py = r - dy;
                return r - (float)Math.Sqrt(px * px + py * py) * (1.15f - corner.sharpness * .003f);
            }
            if (ex && ey) return Math.Min(dx, dy);
            if (ex) return dx; if (ey) return dy;
            if ((mask & diagonal) != 0) { south = false; return 1000; }
            side = dx > dy ? h : v; south = side == S;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
        int TextureTone(Part p, int x, int y, int h, int grain)
        {
            int k = -1;
            if (h % 100 < p.grain) k = h % 2 == 0 ? 2 : 4;
            if (grain % 100 < p.wear) k = 2;
            int crack = (x + y / 3 + Hash(y / p.noise, 1, p.seed) % 3) % Math.Max(3, p.noise * 3);
            if (crack == 0 && grain % 100 < p.cracks) k = 0;
            switch (p.choice)
            {
                case 1: if (h % 100 < p.density) k = h % 5; break;
                case 2: if (crack == 0) k = 1; break;
                case 3: if ((x / p.cluster + y / p.cluster) % 2 == 0) k = 4; break;
                case 4: if (y % p.noise == 0) k = 1; break;
                case 5: if ((x + y / p.noise) % p.noise == Math.Abs(y % p.noise - p.noise / 2)) k = 4; break;
                case 6: if ((x + y) % p.noise == 0 || Wrap(x - y) % p.noise == 0) k = 2; break;
            }
            return k;
        }
        int Motion(int x, int y, int time, int c, int mask, float dist, bool onLand)
        {
            if (!d.animate || c < 0 || (classicForge != null && d.originalMotion)) return c;
            int effect = d.effect / 3, strength = d.effect % 3 + 1;
            double angle = d.direction * Math.PI / 180, phase = Phase(time) * strength;
            int travel = time * n * strength / d.Phases;
            int u = Wrap(x - (int)Math.Round(Math.Cos(angle) * travel)), v = Wrap(y - (int)Math.Round(Math.Sin(angle) * travel));
            int h = Hash(u, v, d.seed), q = Hash(x, Wrap(y - travel), d.seed);
            float alpha = 0; int tint = 0xffffff;
            switch (effect)
            {
                case 0: if ((!onLand || wet) && Hash(u / 4, y, d.seed) % 13 < strength && u % 4 != 3) alpha = .33f; break;
                case 1: if ((u + v / 2) % 9 == 0) alpha = .26f; break;
                case 2: if (Hash(x, Wrap(y - travel) / 5, d.seed) % 6 < strength) alpha = .46f; break;
                case 3: alpha = (float)(.25 + .2 * Math.Sin(phase + x * .4 + y * .6)); tint = 0xff9833; break;
                case 4: if (onLand && Hash((x + (int)(Math.Sin(phase + y) * d.amplitude)) / 2, y, d.seed) % 17 < strength) { alpha = .22f; tint = 0xeaff74; } break;
                case 5: if (h % 65 < strength) { alpha = .94f; tint = 0xf7ff88; } break;
                case 6: alpha = (float)(.24 + .22 * Math.Sin(phase + x * .55)); tint = 0x89f5ff; break;
                case 7: if (dist >= 0 && dist < 1.4 + Math.Sin(phase + x * .4) * d.amplitude) alpha = .8f; break;
                case 8: if (Hash(x, Wrap(y - travel) / 3, d.seed) % 23 < strength) alpha = .54f; break;
                case 9: if (q % 45 < strength) alpha = .86f; break;
                case 10: if (Hash(x, Wrap(y + travel), d.seed) % 43 < strength) { alpha = .92f; tint = 0xffb638; } break;
                case 11: if (Hash(x / 3, Wrap(y + travel) / 3, d.seed) % 13 < strength && x % 3 + Wrap(y + travel) % 3 == 2) alpha = .61f; break;
                case 12: if (u < strength) { alpha = .8f; tint = 0x83ffdc; } break;
                case 13: alpha = (float)(.2 + .19 * Math.Cos(phase)); tint = 0xffcab9; break;
            }
            return alpha > 0 ? Palette.Mix(c, tint, Math.Min(1, alpha * (.6f + d.amplitude * .2f))) : c;
        }
        public int[] Tile(int cell, int frame)
        {
            int outputFrame=frame;
            if(d.frozen!=null&&d.frozen.Count!=0)
            {
                var locked=d.frozen.Find(b=>b.cell==cell&&b.frame==outputFrame)??d.frozen.Find(b=>b.cell==cell);
                if(locked!=null)return SingleTile.Resize(locked,n).pixels;
            }
            frame=d.SourceFrame(outputFrame);
            int mask = Mask(cell); bool baseOnly = cell >= Background;
            int[] dest = Enumerable.Repeat(-1, n * n).ToArray();
            // Render the same cell and animation phase as Classic. Scale its logical
            // 16 px grid before compositing new layers, motion and pixel overrides.
            int[] original = classicForge?.Tile(cell,frame % 4);
            int[] background = classicForge != null && !baseOnly && (hideClassicSurface || d.road || art != null || corner != null)
                ? classicForge.BackgroundTile(cell,frame % 4) : null;
            int key = Hash(cell, 77, d.seed);
            var animatedSource=settings.sequence.Count>0 ? settings.sequence[frame%settings.sequence.Count] : null;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int i = x + y * n;
                    int side; bool south;
                    float distance = auto == null ? Distance(mask, x, y, out side, out south) : SingleDistance(mask,x,y,out side,out south);
                    if (corner != null && distance < Math.Min(n / 2, corner.radius + 2))
                    {
                        int grain = Hash(x / 2, y / 2, corner.seed);
                        if (grain % 100 < corner.erosion) distance -= 1;
                        switch (corner.choice)
                        {
                            case 1: distance -= (x + y) % 2 * corner.width; break;
                            case 2: distance -= (float)(1 + Math.Sin((x + y) * Math.PI * 4 / n)) * corner.width / 2; break;
                            case 3: distance -= (grain % 100) * corner.width / 100f; break;
                            case 4: distance -= (x / 3 + y / 3) % 3 * corner.width / 2; break;
                            case 5: int m = corner.art.Sample(x, y, n); if (m >= 0) distance -= (m & 255) * corner.width / 255f; break;
                        }
                    }
                    if (art != null) distance -= contourDepth[side == N || side == S ? x : y];
                    bool land = !baseOnly && distance >= 0;
                    if (original != null)
                    {
                        var pixels = baseOnly || (land && !hideClassicSurface) ? original : background;
                        if (pixels != null) dest[i] = pixels[x * 16 / n + y * 16 / n * 16];
                    }
                    if(original!=null && secondary!=null && land && dest[i]>=0)
                        dest[i]=Palette.Mix(dest[i],Material(secondary,x,y,d.seed,frame),settings.mix*.01f);
                    foreach (var p in d.parts)
                    {
                        if (p.classic || !p.visible || p.type == Decoration || p.type == Artwork || p.type == Corners) continue;
                        if (!Allowed(p,x,y,n)) continue;
                        if (p.type != Base && !land) continue;
                        if (p.type == Base && land) continue;
                        if (p.type == Wall && distance < 1) continue;
                        var r = ramps[p];
                        int seed = p.seed + ((d.seamless && (x == 0 || y == 0 || x == n - 1 || y == n - 1)) ? d.seed : key);
                        int h = Hash(x, y, seed), grain = Hash(x / p.cluster, y / p.cluster, seed);
                        int c = -1, tone = -1, alpha = p.opacity;
                        int localFrame=WrapFrame(p,frame);
                        int band = (int)distance;
                        switch (p.type)
                        {
                            case Base: case Surface:
                                if (auto != null && p == master)
                                {
                                    int sx = d.seamless && x == n-1 ? 0 : x, sy = d.seamless && y == n-1 ? 0 : y;
                                    if (cell > Filled && cell < Background && auto.variation > 0 && !p.flip && p.tint == 0)
                                        c = Local(p,Variant(cell-Filled)[sx+sy*n]);
                                    else c = Material(p,sx,sy,seed,localFrame);
                                    c = ShadeEdge(c,sx,sy,distance,side,localFrame);
                                }
                                else c = Material(p,x,y,seed,localFrame);
                                if(animatedSource!=null && p==master && auto!=null)
                                    c=ShadeEdge(animatedSource.Sample(x,y,n),x,y,distance,side,localFrame);
                                if(secondary!=null && p.type==Surface && c>=0)
                                    c=Palette.Mix(c,Material(secondary,x,y,seed,localFrame),settings.mix*.01f);
                                break;
                            case Texture:
                                if (p.choice == 7) c = ArtworkPixel(p, x, y);
                                else tone = TextureTone(p, x, y, h, grain);
                                alpha = alpha * (100 - p.smooth) / 150; break;
                            case Edge:
                                int variant = p.choice % 6, kind = p.choice / 6;
                                int rim = p.width + (grain % 100 < p.roughness ? 1 : 0);
                                if (variant == 1) rim = Math.Max(1, rim - 1);
                                if (variant == 2) rim++;
                                if (variant == 3 && h % 4 == 0) rim = 0;
                                if (variant == 4) rim += h % 3;
                                if (variant == 5 && grain % 3 == 0) rim += 2;
                                if (band >= rim) break;
                                int along = side == N || side == S ? x : y;
                                switch (kind)
                                {
                                    case 0: tone = band == 0 ? 1 : 3; break;
                                    case 1: tone = band == 0 ? 1 : grain % 3 + 2; break;
                                    case 2: tone = (grain + localFrame) % 3 == 0 ? 5 : 4; break;
                                    case 3: tone = along % 5 == 0 ? 0 : band == 0 ? 2 : 4; break;
                                    case 4: tone = band == 0 ? 5 : h % 3; break;
                                    case 5: tone = band == 0 ? 2 : 5; break;
                                    case 6: tone = 0; break;
                                    case 7: tone = grain % 2 + 3; break;
                                    case 8: tone = (along + band / 2) % 4 == 0 ? 4 : 1; break;
                                    case 9: tone = along % 5 == 1 && band == 1 ? 5 : 2; break;
                                }
                                break;
                            case Wall:
                                int depth = Math.Min(n / 2, p.width + d.elevation - 1);
                                if (d.view == View.Platformer && ((mask & N) != 0 || y > p.width / 2))
                                {
                                    band = n - 1 - y; depth = n;
                                }
                                else if (!south || band >= depth) break;
                                switch (p.choice)
                                {
                                    case 0: tone = grain % 3 + 1; break;
                                    case 1: tone = band % 4 == 0 || (x + band / 4 * 3) % 7 == 0 ? 0 : band % 4 == 3 ? 4 : 2; break;
                                    case 2: tone = (x + y / 3) % 5 == 0 ? 1 : grain % 3 + 2; break;
                                    case 3: tone = (x + y / 3) % 4 == 0 ? 4 : 1; break;
                                    case 4: if (x % 4 == 1) { c = 0x428144; break; } tone = grain % 2 + 1; break;
                                    case 5: tone = band == 1 && x % 4 == 0 ? 5 : 2; break;
                                    case 6: tone = x % 4; break;
                                }
                                if (band == depth - 1) tone = 1; break;
                            case Highlight:
                            case Shadow:
                                if (distance >= p.width) break;
                                int normal = side == E ? 0 : side == S ? 90 : side == W ? 180 : 270;
                                double weight = Math.Max(0, Math.Cos((normal - p.angle) * Math.PI / 180));
                                alpha = (int)(alpha * p.strength * .01 * weight * (1 - p.softness * .01 * distance / p.width));
                                tone = p.type == Shadow ? 1 : 4; break;
                            case Outline:
                                if (distance < p.width || (p.internalLines && south && wall != null && band == wall.width + d.elevation - 1)) tone = 2;
                                break;
                            case Overlay:
                                if ((grain % 100 * 2 + h % 100) / 3 >= p.density) break;
                                tone = p.choice == 2 && y % 4 == 0 ? 5 : 2 + h % 3; break;
                        }
                        if (tone >= 0) c = r[tone];
                        if(p.type==Texture || p.type==Overlay) alpha=alpha*settings.detail/100;
                        Blend(dest, i, StudioEditing.Composite(dest[i],c,p.blend), alpha);
                    }
                    if (land && corner != null && corner.tint > 0 && distance < corner.width && dest[i] >= 0)
                        Blend(dest, i, ramps[corner][3], corner.tint);
                    dest[i] = Motion(x, y, frame, dest[i], mask, distance, land);
                    if (art != null) PaintStyle(dest, i, x, y, land, side, (int)distance, frame);
                }
            if (!baseOnly) foreach (var p in d.parts)
                {
                    if (!p.visible || p.classic) continue;
                    int f=WrapFrame(p,frame);
                    if(p.type==Decoration)
                    {
                        var before=p.blend!=LayerBlend.Normal || p.mask?.Valid==true || settings.detail!=100 || p.travelX!=0 || p.travelY!=0 || settings.gust ? dest : null;
                        if(before!=null)dest=Enumerable.Repeat(-1,n*n).ToArray();
                        Scatter(dest,p,ramps[p],key,mask,f);
                        if(before!=null)
                        {
                            var painted=dest; dest=before;
                            int wave=settings.gust?(int)Math.Round(2*Math.Sin(Phase(f))):0;
                            for(int i=0;i<dest.Length;i++) if(painted[i]>=0 && Hash(i,cell,p.seed)%100<settings.detail)
                            {
                                int x=Wrap(i%n+wave+p.travelX*f/d.Phases), y=Wrap(i/n+p.travelY*f/d.Phases);
                                if(Allowed(p,x,y,n))dest[y*n+x]=StudioEditing.Composite(dest[y*n+x],painted[i],p.blend);
                            }
                        }
                    }
                    if (p.type == Artwork && p.art.Valid)
                        for (int i = 0; i < dest.Length; i++) if(Allowed(p,i%n,i/n,n))
                            Blend(dest,i,StudioEditing.Composite(dest[i],ArtworkPixel(p,Wrap(i%n-p.travelX*f/d.Phases),Wrap(i/n-p.travelY*f/d.Phases)),p.blend),p.opacity);
                }
            if (art != null) PrintStyle(dest);
            // The interior and base libraries can be tiled with one another. Keep the border strip deterministic.
            if (d.seamless && mask == 255 && !d.road && d.parts.Any(p => p.visible && (p.type == Surface || p.type == Base)))
            {
                for (int i = 0; i < n; i++) dest[n * i + n - 1] = dest[n * i];
                for (int i = 0; i < n; i++) dest[n * (n - 1) + i] = dest[i];
            }
            if(!baseOnly)
            {
                if(master!=null) Platform(dest,mask);
                TerrainPass(dest,mask);
                for(int slot=0;slot<links.Length;slot++) if(links[slot]!=null && Workshop.Matches(slot,mask))
                    for(int i=0;i<dest.Length;i++)
                    {
                        int c=links[slot].Sample(i%n,i/n,n);
                        if(c!=-1) dest[i]=c==-2?-1:c;
                    }
            }
            if (d.view == View.Isometric) dest = Project(dest, baseOnly ? 0 : Math.Min(n / 4, d.elevation));
            foreach (var edit in d.edits)
                if ((edit.cell < 0 || edit.cell == cell) && (edit.frame < 0 || edit.frame == outputFrame))
                    for (int i = 0; i < dest.Length; i++) dest[i] = edit.Sample(i % n, i / n, n);
            for (int i = 0; i < dest.Length; i++) dest[i] = Finish(dest[i]);
            if(settings.replace || settings.repair || settings.block>1 || settings.levels>=2 || settings.outline>0 ||
                settings.adjustments.Count>0 || settings.motionMask?.Valid==true || settings.locks.Count>0) FinishWorkshop(dest,cell,outputFrame);
            return dest;
        }

        int WrapFrame(Part p,int frame) => frame*Math.Max(0,Math.Min(8,p.cycles))%d.Phases;

        int[] Project(int[] pixels, int height)
        {
            var a = Enumerable.Repeat(-1, n * n).ToArray();
            for (int x = 0; x < n; x++)
            {
                int bottom = -1;
                for (int y = 0; y < n; y++)
                {
                    double dx = x + .5 - n * .5, dy = (y + .5 - n * .5 + height) * 2;
                    int u = (int)Math.Floor(n * .5 + dx - dy), v = (int)Math.Floor(n * .5 + dx + dy);
                    if (u < 0 || v < 0 || u >= n || v >= n) continue;
                    a[x + n * y] = pixels[u + v * n]; bottom = y;
                }
                if (bottom < 0 || a[x + bottom * n] < 0) continue;
                for (int j = 1; j <= height && bottom + j < n; j++) a[x + (bottom + j) * n] = Palette.Mix(a[x + bottom * n], 0x17152d, x < n / 2 ? .35f : .55f);
            }
            return a;
        }
        public int[] Sheet(int frame)
        {
            var data = new int[64 * n * n];
            for (int k = 0; k < 64; k++)
            {
                var tile = Tile(k, frame);
                for (int y = 0; y < n; y++) Array.Copy(tile, y * n, data, ((k / 8 * n + y) * 8 + k % 8) * n, n);
            }
            return data;
        }
        public static int[] Preview(Blueprint d, Patch map, int[] sheet, out int width, Func<int,int,int[]> frameAt = null, int[] buffer = null)
        {
            int n = d.size; bool iso = d.view == View.Isometric;
            width = iso ? 11 * n : 12 * n;
            int length = width * (iso ? 6 : 9) * n;
            int[] data = buffer != null && buffer.Length == length ? buffer : new int[length];
            Array.Fill(data, -1);
            for (int row = 0; row < 108; row++)
            {
                int x = 11 - row % 12, y = row / 12, k = map.Index(x, y, d.seed);
                if (!d.randomFill && k >= 46) k = k < 56 ? 46 : 56;
                var distribution=d.tools?.variants;
                if(k>=46 && k<56 && distribution?.weighted==true) k=distribution.Fill(x,8-y,d.seed);
                var source = frameAt == null ? sheet : frameAt(x, Patch.Height - 1 - y);
                int ox = iso ? (x + y) * n / 2 : x * n, oy = iso ? (11 - x + y) * n / 4 : y * n;
                for (int j = 0; j < n; j++) for (int i = 0; i < n; i++)
                    {
                        int c = source[(k / 8 * n + j) * 8 * n + k % 8 * n + i]; if (c >= 0) data[(oy + j) * width + ox + i] = distribution==null?c:distribution.Tint(c,x,8-y,d.seed);
                    }
            }
            return data;
        }
    }
}
