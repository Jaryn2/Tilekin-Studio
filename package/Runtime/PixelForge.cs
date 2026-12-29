using System;
using static Tilekin.Connections;

namespace Tilekin
{
    /// <summary>CPU pixel generator. All arrays use top-left origin, RGB24 integers and -1 for transparent.</summary>
    public sealed class PixelForge
    {
        readonly Recipe r;
        readonly int[] land, edge, detail, back;
        public PixelForge(Recipe recipe)
        {
            r = recipe;
            land = Palette.Ramp(r, 0); edge = Palette.Ramp(r, 1); detail = Palette.Ramp(r, 2); back = Palette.Ramp(r, 3);
        }

        internal PixelForge(Recipe recipe, int[] surface, int[] border, int[] accent, int[] background)
        {
            r = recipe; land = surface; edge = border; detail = accent; back = background;
        }

        internal int[] BackgroundTile(int cell, int frame) =>
            r.backdrop ? Texture(r.ground, back, Hash(cell, 91, r.seed), frame) : null;

        // Pattern primitives share a periodic 16x16 domain. Small marks stay inside the cell.
        static void Dot(int[] a, int x, int y, int c)
        {
            if ((uint)x < 16 && (uint)y < 16) a[x + y * 16] = c;
        }
        static void Line(int[] a, int x, int y, int length, int c)
        {
            for (int i = 0; i < length; i++) Dot(a, x + i, y, c);
        }
        static int Stone(int x, int y, int w, int h, int tone, int chip)
        {
            if (x == 0 || y == 0 || (x == 1 && y == 1 && chip % 3 == 0)) return 0;
            if (y == h - 1 || x == w - 1) return 1;
            if (y == 1 || x == 1) return tone + 1;
            return tone;
        }

        static readonly int[] Vents = { 2, 1, 11, 3, 5, 6, 14, 9, 2, 12, 8, 13 };
        // Vent positions never change. Only their color and animation depend on the frame.
        static readonly byte[] ventGaps = BuildVentGaps();
        static byte[] BuildVentGaps()
        {
            var gaps = new byte[256];
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    int nearest = 999, second = 999;
                    for (int j = 0; j < 6; j++)
                    {
                        int dx = Math.Abs(x - Vents[j * 2]), dy = Math.Abs(y - Vents[j * 2 + 1]);
                        dx = Math.Min(dx, 16 - dx); dy = Math.Min(dy, 16 - dy);
                        int dist = dx * dx + dy * dy;
                        if (dist < nearest) { second = nearest; nearest = dist; }
                        else if (dist < second) second = dist;
                    }
                    gaps[y * 16 + x] = (byte)(second - nearest);
                }
            return gaps;
        }

        static int[] Texture(int id, int[] p, int seed, int time, int[] buffer = null)
        {
            var a = buffer ?? new int[256];
            for (int y = 0; y < 16; ++y)
                for (int x = 0; x < 16; ++x)
                {
                    int n = Hash(x, y, seed), v = 3;
                    int row = y / 4, offset = (x + 4 * (row % 2)) % 8;
                    if (id <= 10)
                    {
                        int patch = Hash((x + y % 2) / 4, y / 3, seed) % 9;
                        if (patch == 0 && n % 4 != 0) v = 2;
                        if (id == 5 && v == 2) v = 4;
                        if (id == 8 && n % 4 == 0) v = n % 3 + 1;
                        if (id == 9 && (y == 4 || y == 12) && n % 3 != 0) v = 2;
                    }
                    else if (id == 11)
                    {
                        int diagonal = (x + y) % 16;
                        if (diagonal == 0 || diagonal == 3 || diagonal == 4) v = 4;
                        if ((x + y * 2) % 16 == 11 && x < 9) v = 2;
                    }
                    else if (id == 12 || id == 15)
                    {
                        int h = (y + 1) % 16;
                        int yy = h < 6 ? 0 : h < 11 ? 6 : 11;
                        int xx = (x + (yy == 6 ? 4 : 0)) % 16;
                        int w = yy == 11 ? 8 : yy == 6 ? 10 : 6;
                        int z = Hash(xx < w ? 0 : 1, yy, seed);
                        v = Stone(xx < w ? xx : xx - w, h - yy, xx < w ? w : 16 - w, yy == 0 ? 6 : 5, z % 2 + 2, z);
                        if (v == 0 && id == 15 && n % 4 == 0) v = 1;
                    }
                    else if (id == 13)
                    {
                        v = Stone(x % 8, y % 8, 8, 8, 3, 1);
                        if (v == 3 && (x + y) % 13 == 0 && n % 2 == 0) v = 2;
                    }
                    else if (id == 14)
                    {
                        v = offset == 0 || y % 4 == 0 ? 0 : y % 4 == 1 ? 4 : y % 4 == 3 ? 2 : 3;
                        if (v == 3 && n % 7 == 0) v = 2;
                    }
                    else if (id == 16 || id == 17)
                    {
                        int u = x, t = y;
                        if (id == 17 && (x / 8 + y / 8) % 2 == 1) { u = y; t = x; }
                        int w = id == 16 ? 16 : 8;
                        int k = (u + (id == 16 ? row * 5 : 0)) % w;
                        v = k == 0 || t % 4 == 0 ? 0 : t % 4 == 1 ? 4 : 3;
                        if (v == 3 && (Hash(u / 3, t, seed) % 3 == 0 || k == 1)) v = 2;
                        if (k == 2 && t % 4 == 2) v = 1;
                    }
                    else if (id == 20 || id == 22)
                    {
                        // Periodic veins with a four-step pulse.
                        int d = ventGaps[y * 16 + x];
                        int k = (x / 4 + y / 4 + time) % 4;
                        v = d <= 5 ? (k == 1 ? 5 : 4) : d <= 13 ? 3 : d <= 21 ? 2 : 1;
                        if (v == 1 && n % 5 == 0) v = 2;
                    }
                    a[y * 16 + x] = p[v];
                }

            if (id <= 11)
            {
                for (int j = 0; j < (id == 8 ? 15 : 7); ++j)
                {
                    int n = Hash(j, 63, seed), x = 1 + n % 13, y = 2 + (n / 13) % 13;
                    int hi = j % 3 == 0 ? 5 : 4;
                    if (id < 5)
                    {
                        Line(a, x - 1, y, 3, p[2]); Dot(a, x, y - 1, p[2]);
                        Dot(a, x - 1, y - 1, p[4]); Dot(a, x + 1, y - 2, p[hi]);
                        if (n % 3 == 0) Dot(a, x + 1, y - 1, p[4]);
                    }
                    else
                    {
                        Line(a, x, y, 1 + n % 3, p[2]); Line(a, x, y + 1, 1 + n % 2, p[4]);
                        if (id == 8 || id == 10) Dot(a, x, y, p[1]);
                    }
                }
            }
            else if (id >= 18)
            {
                for (int j = 0; j < 2 + seed % 5; ++j)
                {
                    int n = Hash(j, 41, seed), phase = (time + j) % 4;
                    int x = 1 + n % 10, y = 1 + (n / 17) % 13;
                    if (id == 20 || id == 22)
                    {
                        if (phase < 2) { Dot(a, x, y - phase, p[5]); Dot(a, x + 1, y, p[4]); }
                        continue;
                    }
                    int w = phase == 0 ? 2 : phase == 2 ? 5 : 3;
                    int m = x + (phase == 1 ? 1 : 0);
                    if (j % 2 == 0) { Line(a, m, y, w + 1, p[2]); continue; }
                    Line(a, m - 1, y + 1, w + 1, p[2]);
                    Line(a, m, y, w, p[j % 3 == 0 && phase == 2 ? 5 : 4]);
                    Dot(a, m + w, y - 1, p[4]);
                }
            }
            return a;
        }

        static readonly string[][] stamps = {
            new[]{"..4...5",".34.4.4","4.3233.","1221211"},
            new[]{"..55..",".5355.","..55.4","4.2.3.",".323..","..1..."},
            new[]{".44.4.","43334.",".322..","..2.4.","4223..",".11..."},
            new[]{"..222..",".45334.","3523532","1111111","..454..","..343..",".11111."},
            new[]{"..444..",".43332.","4333221","1222110",".00000."},
            new[]{"....54.",".45443.","44332..",".321...","..11..."},
            new[]{"...5...","..542..","..532.4",".452232","4353221","2242110",".11110."},
            new[]{"..5..","..4..","54545","..4..","..5.."},
            new[]{"..444..",".54334.","5432223","3322211",".21111.","..111.."},
            new[]{"....44.","44.432.","23232..",".121...","..2....",".111..."},
            new[]{"...5...","..454..","4533354",".43224.","..111.."},
            new[]{"44...45","544.444",".24442.","452.245","44...44"}
        };
        void Stamp(int[] a, int seed, int time, int mask)
        {
            if (!r.decorate || seed % 100 >= r.density) return;
            int x = 0, y = 0;
            // Search inward before committing a stamp so petals and stems survive the rim.
            for (int attempt = 0; attempt < 20; attempt++)
            {
                int h = Hash(attempt, 77, seed);
                x = 4 + h % 8; y = 4 + (h / 9) % 8;
                int d = Distance(mask, x, y, out bool south, out _);
                int clearance = !r.trim ? 3 : south ? r.depth + 5 : 5 + (r.depth + 1) / 2;
                if (d >= clearance) break;
                if (attempt == 19) return;
            }
            string[] rows = stamps[r.detail];
            if (r.detail == 10)
            {
                for (int j = -2; j <= 2; ++j)
                {
                    int w = 4 - Math.Abs(j);
                    Line(a, x - w, y + j + 2, 2 * w + 1, land[1]);
                    Line(a, x - w, y + j + 1, 2 * w + 1, j < 1 ? land[4] : land[2]);
                }
                --y;
            }
            for (int j = 0; j < rows.Length; j++)
                for (int i = 0; i < rows[j].Length; i++)
                {
                    char c = rows[j][i];
                    if (c == '.') continue;
                    int v = c - '0';
                    bool stem = r.detail <= 2 && j >= 3;
                    if (r.detail == 7) v = Math.Max(1, v - Math.Abs(time - 2));
                    Dot(a, x + i - rows[j].Length / 2, y + j - rows.Length / 2, stem ? land[v] : detail[v]);
                }
        }

        // Distances run inward from exposed sides. Missing diagonals carve concave corners.
        static int Distance(int mask, int x, int y, out bool south, out bool north)
        {
            int dx = x < 8 ? x : 15 - x, dy = y < 8 ? y : 15 - y;
            int h = x < 8 ? W : E, v = y < 8 ? N : S;
            int corner = x < 8 ? (y < 8 ? NW : SW) : (y < 8 ? NE : SE);
            bool wall = (mask & h) == 0, cap = (mask & v) == 0;
            south = y >= 8 && cap && (!wall || dy <= dx + 2);
            north = y < 8 && cap && (!wall || dy <= dx);
            if (wall && cap) return Math.Min(Math.Min(dx, dy), dx + dy - 3);
            if (wall) return dx;
            if (cap) return dy;
            if ((mask & corner) != 0) return 32;
            south = y >= 8; north = y < 8;
            return Math.Max(dx, dy) + (Math.Min(dx, dy) + 1) / 2;
        }

        // Classic always uses the same 16 x 16 geometry for each connection mask.
        // Store only the 46 trimmed shapes. Seed, palette and border edits stay live.
        readonly struct EdgeSample
        {
            public readonly sbyte Depth;
            public readonly bool South, North;

            public EdgeSample(int mask, int x, int y)
            {
                Depth = (sbyte)Distance(mask, x, y, out South, out North);
            }
        }

        static readonly EdgeSample[] edges = BuildEdges();
        static EdgeSample[] BuildEdges()
        {
            var result = new EdgeSample[Filled * 256];
            for (int k = 0; k < Filled; k++)
                for (int i = 0; i < 256; i++)
                    result[k * 256 + i] = new EdgeSample(Mask(k), i % 16, i / 16);
            return result;
        }

        public int[] Tile(int k, int frame) => RenderTile(k, frame, null, null);

        int[] RenderTile(int k, int frame, int[] surface, int[] background)
        {
            int mask = Mask(k), seed = Hash(k, 36, r.seed);
            if (k >= Background)
            {
                if (r.backdrop) return Texture(r.ground, back, Hash(k, 91, r.seed), frame, surface);
                var empty = surface ?? new int[256];
                Array.Fill(empty, -1);
                return empty;
            }
            var a = Texture(r.surface, land, seed, frame, surface);
            if (mask == 255 || !r.trim) { Stamp(a, seed, frame, mask); return a; }
            var below = r.backdrop ? Texture(r.ground, back, Hash(k, 91, r.seed), frame, background) : null;
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    int i = y * 16 + x;
                    var sample = edges[k * 256 + i];
                    int d = sample.Depth;
                    bool south = sample.South, north = sample.North;
                    int rand = Hash(x, y, r.seed);
                    int grain = Hash((x + 1) % 16 / 2, (y + 1) % 16 / 2, r.seed);
                    int jitter = grain % 100 < r.roughness ? 1 : 0;
                    int width = south ? r.depth + 1 : Math.Max(1, (r.depth + 1) / 2);
                    if (d < 1)
                    {
                        a[i] = below == null ? -1 : below[i];
                        if (d == 0 && below != null && r.ground >= 18 && r.ground != 20 && r.ground != 22)
                            a[i] = back[(rand + frame) % 5 == 0 ? 5 : 4];
                        if (d == 0 && r.border == 2) a[i] = edge[(grain + frame) % 4 == 1 ? 5 : 4];
                        continue;
                    }
                    int band = d - jitter;
                    switch (r.border)
                    {
                        case 0:
                            if (d <= width) a[i] = edge[north ? 4 : south ? 1 : 2];
                            break;
                        case 1:
                            if (d == 1) a[i] = north ? land[1] : edge[0];
                            else if (south && band < width) a[i] = edge[grain % 4 == 0 ? 1 : rand % 3 + 2];
                            else if (band == width && south) a[i] = land[0];
                            else if (band <= width + 1) a[i] = land[north ? 5 : south ? 2 : 1];
                            else if (band == width + 2 && !north) a[i] = land[rand % 2 == 0 ? 2 : 4];
                            break;
                        case 2:
                            if (band <= width) a[i] = edge[d == 1 ? 1 : (grain + frame) % 4 == 0 ? 5 : 4];
                            else if (band == width + 1) a[i] = edge[3];
                            break;
                        case 3:
                            if (d == 1 || d == width + 2) a[i] = edge[0];
                            else if (d <= width + 1) a[i] = edge[(north || south ? x : y) % 5 == 0 ? 1 : d == 2 ? 4 : 3];
                            break;
                        case 4:
                            if (band <= width) a[i] = edge[d == 1 ? 5 : rand % 2 + 3];
                            else if (band <= width + 1) a[i] = edge[1];
                            break;
                        case 5:
                            if (band <= width + 1) a[i] = edge[d == 1 ? 1 : band < width ? 2 : 5];
                            break;
                        case 6:
                            if (d <= width) a[i] = edge[d == 1 ? 0 : 1];
                            else if (d == width + 1) a[i] = land[north ? 5 : 2];
                            break;
                        case 7:
                            if (band <= width) a[i] = edge[d == 1 ? 2 : rand % 2 + 3];
                            else if (band == width + 1) a[i] = edge[5];
                            break;
                    }
                }
            Stamp(a, seed, frame, mask);
            return a;
        }

        public int[] Sheet(int frame)
        {
            var a = new int[128 * 128];
            // Each tile is copied before the next draw. Keep scratch storage local
            // so separate renders never share pixels or overwrite a caller's tile.
            var surface = new int[256];
            var background = r.backdrop && r.trim ? new int[256] : null;
            for (int i = 0; i < Cells; ++i)
            {
                var tile = RenderTile(i, frame, surface, background);
                for (int y = 0; y < 16; y++) Array.Copy(tile, 16 * y, a, (i / 8 * 16 + y) * 128 + i % 8 * 16, 16);
            }
            return a;
        }
    }
}
