using System;
using static Tilekin.Connections;

namespace Tilekin
{
    [Serializable] public sealed class Relief
    {
        public bool enabled,ramps;
        public int turf,snow,weathering,light,azimuth=315,depth,blend,biome;
        public int Rise(int mask)
        {
            if(!enabled||!ramps||(mask&N)!=0||(mask&(E|W))==(E|W))return 0;
            return (mask&E)!=0?1:(mask&W)!=0?-1:0;
        }
    }
    public sealed partial class Loom
    {
        void TerrainPass(int[] data,int mask)
        {
            var a=d.relief;
            if(a==null||!a.enabled)return;
            int direction=d.view==View.Platformer?a.Rise(mask):0;
            float sunX=(float)Math.Cos(a.azimuth*Math.PI/180),sunY=(float)Math.Sin(a.azimuth*Math.PI/180);
            int alt=Library.Mid[Math.Max(0,Math.Min(Library.Mid.Length-1,a.biome))];
            for(int x=0;x<n;x++)
            {
                int hash=Hash(x,0,d.seed);
                int line=direction==0?0:direction>0?n-1-x:x;
                int cap=(mask&N)==0?line:n*2;
                for(int y=0;y<n;y++)
                {
                    int i=x+y*n;
                    if(y<line){data[i]=-1;continue;}
                    int c=data[i];if(c<0)continue;
                    int h=Hash(x,y,d.seed);
                    int side=(mask&W)==0?x:n;
                    if((mask&E)==0)side=Math.Min(side,n-1-x);
                    int floor=(mask&S)==0?n-1-y:n;
                    int border=Math.Min(Math.Min(side,floor),Math.Abs(y-cap));
                    if(a.blend>0&&h%100<a.blend*(n-border)/n)c=Palette.Mix(c,alt,.56f);
                    if(a.weathering>0&&h%100<a.weathering)
                    {
                        c=Palette.Mix(c,0x392a43,border<2?.36f:.13f);
                        if(border==0&&h%113<a.weathering/4&&direction==0){data[i]=-1;continue;}
                    }
                    if(a.depth>0&&floor<a.depth)c=Palette.Mix(c,0x271b37,(1-floor/(float)a.depth)*.6f);
                    int dist=y-cap;
                    if(dist>=0&&dist<=n*a.turf/250&&hash%100<a.turf)
                        c=dist==0?0xc0da70:dist<=hash%3?0x7fac43:Palette.Mix(c,0x407750,.6f);
                    if(dist>=0&&dist<=(1+hash%3)*a.snow*n/1600&&hash%100<a.snow)
                        c=dist==0?0xfffcfb:0xb6dffa;
                    if(a.light>0&&border<Math.Max(2,n/5))
                    {
                        float dot=border==side?(x<n/2?-sunX:sunX):border==floor?sunY:-sunY;
                        c=Palette.Mix(c,dot>0?0xffefa1:0x20173d,Math.Abs(dot)*a.light*.007f/(1+border));
                    }
                    data[i]=c;
                }
            }
            if(mask==255&&d.seamless)
                for(int i=0;i<n;i++){data[i*n+n-1]=data[i*n];data[(n-1)*n+i]=data[i];}
        }
    }
}
