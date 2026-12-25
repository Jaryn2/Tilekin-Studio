using System;
using System.Collections.Generic;
using System.Linq;
using static Tilekin.Connections;

namespace Tilekin
{
    public enum BorderJoin { Scatter, Moss, Foam, Mud, WetRock, Fade, Hard }
    public enum LedgeEnd { Square, Round, Broken }
    public enum ShapeCollision { Inherit, None, Box, Silhouette }
    public enum Atmosphere { None, Petals, Leaves, Sparks, Bubbles, Embers, Pollen, Fireflies, Sand, Ash, Splashes }
    public enum TriggerMode { Loop, Contact }
    [Serializable] public class Adjustment
    {
        public bool visible=true;
        public int hue, light, saturation, contrast, warmth;
    }
    [Serializable] public class PairRule
    {
        public int a,b,width=3,amount=65;
        public BorderJoin edge;
    }
    [Serializable] public class PlatformOptions
    {
        public bool enabled, floating, oneWay, ladder, destructible;
        public int overhang, roots, vines, underside, thickness, left=0x5a4131, right=0x372b32, wallWidth;
        public LedgeEnd ends;
        public int cracks,slope,rungGap=4,rail=0xc38849;
        public ShapeCollision[] shapes=new ShapeCollision[64];
        public bool autoCollider;
    }
    [Serializable] public class Climate
    {
        public bool enabled,freeze,footprints,ripples,bend,spread;
        public int rain,wet,snow,growth,moss,corruption,wind,glow,glowInk=0xffcb54;
        public float seasonSeconds, buildup, windSpeed=1;
        public int damageStages=3, density=15, ambientColor=0xffedaf;
        public Atmosphere ambient;
    }
    [Serializable] public class Distribution
    {
        public bool weighted, separate, diagonal;
        public int offset;
        public int patch=1,hue,saturation,brightness;
        public int[] weights=Enumerable.Repeat(10,10).ToArray();
        public int spacing=2,chance=20,span=2;
        public Bitmap stamp=new Bitmap();

        // Even cells choose first. Odd cells exclude all four already-defined
        // neighbours, independent of paint order or streaming boundaries.
        int Pick(int x,int y,int seed,int excluded)
        {
            int total=0;
            for(int k=0;k<10;k++) if((excluded&(1<<k))==0) total+=Math.Max(0,Math.Min(100,weights[k]));
            if(total==0) return excluded!=0?Pick(x,y,seed,0):0;
            int s=Math.Max(1,patch);
            int key=Hash((int)Math.Floor((double)(diagonal?x+y:x)/s),(int)Math.Floor((double)y/s),seed^offset)%total;
            for(int k=0;k<10;k++) if((excluded&(1<<k))==0 && (key-=Math.Max(0,Math.Min(100,weights[k])))<0) return k;
            return 0;
        }
        public int Fill(int x,int y,int seed)
        {
            int skip=0;
            if(separate && ((x+y)&1)!=0)
                for(int i=0;i<8;i+=2) skip|=1<<Pick(x+Dx[i],y+Dy[i],seed,0);
            return Filled+Pick(x,y,seed,skip);
        }
        public int Tint(int c,int x,int y,int seed)
        {
            if(c<0 || (hue|saturation|brightness)==0) return c;
            int s=Math.Max(1,patch);
            int h=Hash((int)Math.Floor((double)x/s),(int)Math.Floor((double)y/s),seed^173);
            int Shift(int v,int bits)=>((h>>bits&255)-128)*v/128;
            return Pigment.Grade(c,Shift(hue,0),Shift(saturation,8),Shift(brightness,16),0,0);
        }
        public bool Anchor(int x,int y,int seed)
        {
            int step=Math.Max(span,1)+Math.Max(0,spacing);
            return x%step==0 && y%step==0 && Hash(x,y,seed^879)%100<chance;
        }
    }

    [Serializable] public class Workshop
    {
        // Sparse linked artwork. IDs 0..3 N,E,S,W, then outer and inner
        // corners clockwise from NE. Empty pixels preserve the layer below.
        public List<Bitmap> links=new List<Bitmap>(), locks=new List<Bitmap>(), sequence=new List<Bitmap>();
        public Bitmap motionMask=new Bitmap();
        public bool replace,repair,continuous,gust,lighting,split;
        public int from,to,tolerance,mix,second,block=1,outline,ink=0x1a1830,levels,detail=100;
        public int playChance=100;
        public int Pause(int x,int y,int seed,int count)
        {
            int extra=delay>0?Hash(x,y,seed^745)%(Math.Min(32,delay)+1):0;
            // A deterministic gap after this cycle, up to four skipped loops.
            if(playChance<100)
                for(int k=0;k<4 && Hash(x,y,seed+239*k+907)%100>=playChance;k++)
                    extra+=count;
            return Math.Min(extra,Math.Max(0,512-count));
        }
        public int Start(int x,int y,int z,int seed,int count,bool synchronized)
        {
            if(count<2)return 0;
            int k=continuous || gust ? x*flowX+y*flowY : synchronized?0:MotionCells.Offset(x,y,z,seed,count);
            return ((k%count+phase%count)+count*2)%count;
        }
        public int rest,chance=100,flowX=1,flowY,delay,phase;
        public bool reverse,diagonals=true;
        public int foamSpeed=5, threshold=205;
        public bool manifest;
        public TriggerMode trigger;
        public List<Adjustment> adjustments=new List<Adjustment>();
        public Distribution variants=new Distribution();
        public PlatformOptions platform=new PlatformOptions();
        public Climate weather=new Climate();
        public List<Bitmap> surfaces=new List<Bitmap>();
        public List<PairRule> joins=new List<PairRule>();
        public float friction=.4f, damage;
        public bool customFriction,propTop,propFlip;
        public void Check()
        {
            if(variants==null||variants.weights?.Length!=10 || platform==null || platform.shapes?.Length!=64 ||
                weather==null || links==null || locks==null || sequence==null || adjustments==null || surfaces==null || joins==null ||
                links.Count>12 || sequence.Count>16 || surfaces.Count>8 || joins.Count>28 || adjustments.Count>32 ||
                links.Concat(locks).Concat(sequence).Concat(surfaces).Any(b=>b==null||!b.Valid) ||
                second<0 || second>=Library.Materials.Length || block<1 || block>16 || levels<0 || levels>32 || rest<0 || rest>64 ||
                adjustments.Any(a=>a==null) || joins.Any(j=>j==null||j.a<0||j.b<0||j.a>=surfaces.Count||j.b>=surfaces.Count||j.a==j.b))
                throw new ArgumentException("Invalid workshop settings or artwork.");
        }
        public static bool Matches(int slot,int mask)
        {
            int i=(slot%4)*2;
            if(slot<4) return (mask&(1<<i))==0;
            int sides=(1<<i)|(1<<((i+2)%8));
            return slot<8 ? (mask&sides)==0 : (mask&sides)==sides && (mask&(2<<i))==0;
        }
        public static int Seams(int[] a,int n,bool fix)
        {
            int count=0;
            for(int i=0;i<n;i++)
            {
                if(a[i*n+n-1]!=a[i*n]) count++;
                if(a[(n-1)*n+i]!=a[i]) count++;
                if(fix) {a[i*n+n-1]=a[i*n];a[(n-1)*n+i]=a[i];}
            }
            return count;
        }
        public static int[] Join(Bitmap[] tiles,PairRule[] rules,int center,int[] around,int n,int frame)
        {
            var pixels=new int[n*n];
            for(int y=0;y<n;y++) for(int x=0;x<n;x++)
            {
                int color=tiles[center].Sample(x,y,n);
                for(int j=0;j<8;j++)
                {
                    int k=around[j];
                    if(k<0||k==center) continue;
                    PairRule rule=null;
                    foreach(var pair in rules) if((pair.a==center&&pair.b==k)||(pair.b==center&&pair.a==k)){rule=pair;break;}
                    if(rule==null || rule.edge==BorderJoin.Hard) continue;
                    int u=Dx[j]<0?x:Dx[j]>0?n-x-1:0,v=Dy[j]>0?y:Dy[j]<0?n-y-1:0;
                    int d=u+v;
                    if(d>=rule.width || ((j&1)!=0 && (around[(j+7)%8]==k||around[(j+1)%8]==k))) continue;
                    int h=Hash(x,y,rule.a*47+rule.b);
                    int other=tiles[k].Sample(x,y,n);
                    if(other<0 || color<0) continue;
                    float amount=rule.amount*.01f*(1-d/(float)rule.width);
                    switch(rule.edge)
                    {
                        case BorderJoin.Foam: other=(h+frame)%4==0?0xd7ffff:0x80d8de;break;
                        case BorderJoin.WetRock: other=0x233753;break;
                        case BorderJoin.Mud: other=0x684637;break;
                        case BorderJoin.Moss: other=h%2==0?0x70a440:0x485f32;break;
                        case BorderJoin.Scatter: amount=h%100<amount*100?1:0;break;
                    }
                    color=Palette.Mix(color,other,amount);
                }
                pixels[x+y*n]=color;
            }
            return pixels;
        }
    }
}
