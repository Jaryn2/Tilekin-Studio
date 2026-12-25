using System;
using static Tilekin.Connections;

namespace Tilekin
{
    /// <summary>Four coordinated Tilemaps, addressed from the bottom left in Unity world coordinates.</summary>
    public static class BiomeLayout
    {
        public const int Width = 32, Height = 18;
        public static readonly string[] Names = { "Meadow", "Water and paths", "Upper terrace", "Plants" };
        public static int At(int layer, int x, int y, int biome)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return -1;
            int h = Hash(x, y, biome + 47);
            int channel = 7 + (int)Math.Round(2.3 * Math.Sin(y * .39 + biome * .1));
            bool water = Math.Abs(x - channel) <= 2 || Math.Pow((x - 9) / 5f, 2) + Math.Pow((y - 4) / 3.7f, 2) < 1;
            bool trail = y == 9 || x == 19 && y < 10 || x == 16 && y >= 9;
            bool hill = x >= 21 && x <= 29 && y >= 12 && y <= 16 && (x - 21 + y - 12 >= 2) && (29 - x + 16 - y >= 2);
            if (layer == 0) return 0;
            if (layer == 1) return trail ? 27 : water ? 26 : -1;
            if (layer == 2) return hill ? 28 : -1;
            if (water || trail || hill) return -1;
            if ((x == 0 || x == 31 || y == 17 || x < 4 || x >= 26) && h % 4 != 0) return 29 + h % 3;
            if (h % 7 == 0) return 32 + h % 5;
            return h % 17 == 0 ? 29 + h % 3 : -1;
        }
    }
}
