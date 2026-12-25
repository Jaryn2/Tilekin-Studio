using System;
using System.Collections.Generic;
using System.Linq;

namespace Tilekin
{
    public enum RuleLayout { EightNeighbors, FourSides, CustomOnly }
    public enum RuleInterior { FollowDesign, FixedFill, RandomFills }
    public enum RuleCollision { FollowPiece, None, Grid }

    // Bit order matches Connections. Neither bit set means "don't care".
    [Serializable]
    public sealed class TileCondition
    {
        public int required, excluded, piece;
        public bool muted, still;
        public RuleCollision collision;
        public bool Matches(int neighbors) => !muted &&
            (neighbors & required)==required && (neighbors & excluded)==0;
        public TileCondition Copy() => (TileCondition)MemberwiseClone();
    }

    [Serializable]
    public sealed class RuleSettings
    {
        // Zero defaults retain the full 47-rule Studio export for older designs.
        public bool omit, freeze;
        public RuleLayout layout;
        public RuleInterior interior;
        public int fill, fallback;
        public int noise=44;
        public List<TileCondition> custom=new List<TileCondition>();
        public const int Limit=64;

        public RuleSettings Copy()
        {
            var result=(RuleSettings)MemberwiseClone();
            result.custom=custom.Select(c=>c.Copy()).ToList();
            return result;
        }

        public void Validate()
        {
            if((uint)layout>2 || (uint)interior>2 || (uint)fill>=10 || (uint)fallback>=56 ||
                (uint)noise>100 || custom==null || custom.Count>Limit ||
                custom.Any(c=>c==null || (uint)c.piece>=56 || (uint)c.collision>2 ||
                    (uint)(c.required|c.excluded)>255 || (c.required&c.excluded)!=0))
                throw new ArgumentException("Invalid Rule Tile settings. Check the neighbor grid and output pieces.");
        }

        public bool Randomize(bool vary,int frames) =>
            interior==RuleInterior.RandomFills ||
            (interior==RuleInterior.FollowDesign && vary && (frames==1 || freeze));

        // Keep editable exceptions first. The preview and both exporters use
        // these same masks, including conditional diagonal tests at corners.
        public IEnumerable<TileCondition> Automatic()
        {
            if(layout==RuleLayout.CustomOnly)yield break;
            const int sides=Connections.N|Connections.E|Connections.S|Connections.W;
            for(int k=0;k<=Connections.Filled;k++)
            {
                int mask=Connections.Mask(k);
                int test=sides;
                for(int j=1;j<8;j+=2)
                {
                    int pair=(1<<(j-1))|(1<<((j+1)%8));
                    if((mask&pair)==pair)test|=1<<j;
                }
                // A side-only rule assumes every supported corner is filled.
                if(layout==RuleLayout.FourSides)
                {
                    if((mask&170)!=(test&170))continue;
                    test=sides;
                }
                yield return new TileCondition{
                    required=mask&test, excluded=(~mask)&test,
                    piece=k==Connections.Filled && interior==RuleInterior.FixedFill?k+fill:k
                };
            }
        }

        public int Resolve(int neighbors,out int customIndex)
        {
            customIndex=custom.FindIndex(c=>c.Matches(neighbors));
            if(customIndex>=0)return custom[customIndex].piece;
            if(layout==RuleLayout.CustomOnly)return fallback;
            int mask=layout==RuleLayout.FourSides?neighbors|170:neighbors;
            int canonical=Connections.Canonical(mask);
            if(canonical==255)return Connections.Filled+(interior==RuleInterior.FixedFill?fill:0);
            return Connections.Index(canonical,0,0,0);
        }
    }
}
