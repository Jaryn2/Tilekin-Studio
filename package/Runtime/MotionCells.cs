using System;
using System.Linq;

namespace Tilekin
{
    /// <summary>Find paintable motion in the rendered frames, before packing the sprite sheet.</summary>
    public static class MotionCells
    {
        // Use a separate seed from the fill picker. Negative coordinates and
        // multiple Z layers are valid. Never consume the game's random stream.
        public static int Offset(int x,int y,int z,int seed,int count) => count<=1 ? 0 :
            Connections.Hash(x,y,unchecked(seed ^ 0x5e632ac9 ^ z*73856093)) % count;

        public const int MaxVariation = 20;

        // Keep speed independent of starting frame and fill. Hash once per
        // position, so refreshing a neighbour never changes the playback rate.
        public static float Rate(float fps, int percent, int x, int y, int z, int seed)
        {
            if (percent <= 0 || fps <= 0) return fps;
            int hash = Connections.Hash(x, y, unchecked(seed ^ 0x27d4eb2d ^ z * 19349663));
            double amount = Math.Min(percent, MaxVariation) / 100.0;
            return (float)(fps * (1 + amount * (2.0 * hash / int.MaxValue - 1)));
        }

        public static void Compare(int[] first,int[] frame,int size,int[] changes)
        {
            if(size<=0 || first.Length!=64*size*size || first.Length!=frame.Length || changes.Length!=64)
                throw new ArgumentException("Expected two logical frames of 64 cells.");
            for(int y=0;y<size*8;y++)
            for(int x=0;x<size*8;x++)
            {
                int i=y*size*8+x;
                if(first[i]!=frame[i]) changes[(y/size)*8+x/size]++;
            }
        }

        // Offer useful repeatable fills first. Keep every moving shoreline,
        // bend and accent available, even if only a single pixel changes.
        public static int Group(int k) => k>=Connections.Background ? 1 : k>=Connections.Filled ? 0 : 2;
        public static int[] Moving(int[] changes) => Enumerable.Range(0,Connections.Cells)
            .Where(k=>changes[k]>0).OrderBy(Group).ThenByDescending(k=>changes[k]).ToArray();
    }
}
