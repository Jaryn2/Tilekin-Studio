using System;

namespace Tilekin
{
    /// <summary>Clockwise adjacency bits, starting at north. Sheet indices count from the top left.</summary>
    public static class Connections
    {
        public const int N = 1, NE = 2, E = 4, SE = 8, S = 16, SW = 32, W = 64, NW = 128;
        public const int Filled = 46, Background = 56, Cells = 64;
        public static readonly int[] Dx = { 0, 1, 1, 1, 0, -1, -1, -1 };
        public static readonly int[] Dy = { 1, 1, 0, -1, -1, -1, 0, 1 };
        static readonly int[] masks = new int[Cells];
        static readonly int[] lookup = new int[256];

        static Connections()
        {
            int k = 0;
            for (int i = 0; i < 256; ++i)
                if (Canonical(i) == i) { lookup[i] = k; masks[k++] = i; }
            for (int i = 0; i < 256; ++i) lookup[i] = lookup[Canonical(i)];
            while (k < Cells) masks[k++] = 255;
        }

        // A diagonal matters only where two side neighbours already meet.
        public static int Canonical(int mask)
        {
            mask &= 255;
            for (int i = 0; i < 8; i += 2)
            {
                int sides = (1 << i) | (1 << ((i + 2) & 7));
                if ((mask & sides) != sides) mask &= ~(2 << i);
            }
            return mask;
        }

        public static int Mask(int index) => masks[index];
        public static int Index(int mask, int x, int y, int seed, bool background = false)
        {
            int k = background ? Background : lookup[mask & 255];
            if (k < Filled) return k;
            return k + Hash(x, y, seed) % ((background ? Cells : Background) - k);
        }

        public static int Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)x * 0x9e3779b1u ^ (uint)y * 0x85ebca77u ^ (uint)seed * 0xc2b2ae3du;
                h ^= h >> 16; h *= 0x7feb352du; h ^= h >> 15; h *= 0x846ca68bu;
                return (int)((h ^ (h >> 16)) & 0x7fffffffu);
            }
        }
    }
}
