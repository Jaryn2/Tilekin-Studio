using System;

namespace Tilekin
{
    /// <summary>The editor sandbox and generated prefab share the same 12 by 9 map.</summary>
    [Serializable]
    public sealed class Patch
    {
        public const int Width = 12, Height = 9;
        public bool[] paint = new bool[Width * Height];
        public static readonly string[] Names = { "Islands", "Path", "Hollow", "Fill", "Clear" };
        static readonly string[][] Maps = {
            new[] {"............","..####......",".######..##.",".##########.","..###..####.",".......###..","..##..####..",".......##...","............"},
            new[] {"..##........","..##.....###","..#####..###","...#####.##.","......#####.","##....###...","#########...","...##..##...","...##..##..."},
            new[] {"............",".##########.",".##########.",".##......##.",".##..##..##.",".##......##.",".##########.",".##########.","............"}
        };
        public Patch() { Reset(0); }
        public void Reset(int mode)
        {
            for (int i = 0; i < paint.Length; i++) paint[i] = mode == 3 || (mode < 3 && Maps[mode][i / Width][i % Width] == '#');
        }
        // Patch coordinates run down from the top. Variant weights use Tilemap coordinates.
        public int Index(int x,int y,Blueprint design)
        {
            int k=Index(x,y,design.seed);
            if(!design.randomFill&&k>=46)k=k<56?46:56;
            var distribution=design.tools?.variants;
            return k>=46&&k<56&&distribution?.weighted==true?distribution.Fill(x,Height-1-y,design.seed):k;
        }
        public int Index(int x, int y, int seed)
        {
            int m = 0;
            for (int i = 0; i < 8; ++i)
            {
                int u = x + Connections.Dx[i], v = y - Connections.Dy[i];
                if ((uint)u < Width && (uint)v < Height && paint[v * Width + u]) m |= 1 << i;
            }
            return Connections.Index(m, x, Height - 1 - y, seed, !paint[x + y * Width]);
        }
        public int[] Render(int[] sheet, int seed, Func<int,int,int[]> frameAt = null, int[] buffer = null)
        {
            var pixels = buffer != null && buffer.Length == Width * Height * 256 ? buffer : new int[Width * Height * 256];
            for (int i = 0; i < paint.Length; ++i)
            {
                int x = i % Width, y = i / Width, k = Index(x, y, seed);
                var source = frameAt == null ? sheet : frameAt(x, Height - 1 - y);
                for (int j = 0; j < 16; j++)
                    Array.Copy(source, (k / 8 * 16 + j) * 128 + k % 8 * 16, pixels, ((y * 16 + j) * Width + x) * 16, 16);
            }
            return pixels;
        }
    }
}
