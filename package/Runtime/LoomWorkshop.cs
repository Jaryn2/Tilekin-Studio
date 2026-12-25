using System;
using System.Linq;
using static Tilekin.Connections;
namespace Tilekin
{
    public sealed partial class Loom
    {
        readonly Workshop settings;
        readonly Part secondary;
        readonly Bitmap[] links=new Bitmap[12];
        static bool Allowed(Part layer,int x,int y,int size) =>
            layer.mask?.Valid!=true || layer.mask.Sample(x,y,size)>=0;

        void Platform(int[] a,int mask)
        {
            var p=settings.platform;
            if(!p.enabled || d.view!=View.Platformer) return;
            int thickness=p.thickness>0?p.thickness:n;
            int grass=ramps[master][3];
            for(int x=0;x<n;x++) for(int y=0;y<n;y++)
            {
                int i=x+y*n,h=Hash(x,0,d.seed);
                int side=(mask&W)==0?x:n;
                if((mask&E)==0) side=Math.Min(side,n-x-1);
                int edge=Math.Max(0,thickness-1);
                if(p.floating && (mask&S)==0) edge=Math.Max(0,edge-Math.Max(0,n/3-side)-h%3);
                if((mask&S)==0 && y>edge)
                {
                    a[i]=-1;
                    if(edge>=0 && p.roots>0 && h%5==0 && y-edge<=1+h%p.roots) a[i]=0x775336;
                    if(edge>=0 && p.vines>0 && h%7==1 && y-edge<=1+h%p.vines) a[i]=Palette.Mix(grass,0x1f452b,y%2==0?.55f:.2f);
                    continue;
                }
                if(p.cracks>0 && (x==n/2+y%3 || (x==n/2-y/3 && y>n/3)) && y<p.cracks*n/100 && a[i]>=0)
                    a[i]=Palette.Mix(a[i],0x130f18,.85f);
                if(side<p.wallWidth && a[i]>=0) a[i]=Palette.Mix(a[i],x<n/2?p.left:p.right,.68f);
                if((mask&N)==0 && p.overhang>0 && y<1+h%p.overhang) a[i]=grass;
                if((mask&S)==0 && edge-y<p.underside && a[i]>=0) a[i]=Palette.Mix(a[i],0x180f29,.5f);
                if(p.ends==LedgeEnd.Round && side<n/4 && (mask&N)==0 && side+y<n/4) a[i]=-1;
                if(p.ends==LedgeEnd.Broken && side<2 && Hash(x,y,d.seed)%3==0) a[i]=-1;
                if((mask&N)==0 && p.slope!=0)
                {
                    int u=p.slope>0?n-1-x:x;
                    int line=(int)Math.Round(u*Math.Abs(p.slope)/100.0);
                    if(y<line) a[i]=-1; else if(y==line) a[i]=grass;
                }
                if(p.ladder && (x==n/4 || x==n-1-n/4 || (y%Math.Max(2,p.rungGap)==1 && x>n/4 && x<n-1-n/4)))
                    a[i]=y%Math.Max(2,p.rungGap)==2?0x724428:p.rail;
            }
        }

        void FinishWorkshop(int[] pixels,int id,int frame)
        {
            var s=settings;
            if(s.block>1) for(int y=0;y<n;y++) for(int x=0;x<n;x++)
                pixels[y*n+x]=pixels[(y/s.block*s.block)*n+x/s.block*s.block];
            for(int i=0;i<pixels.Length;i++)
            {
                int c=pixels[i]; if(c<0) continue;
                if(s.replace && Math.Abs((c>>16)-(s.from>>16))<=s.tolerance &&
                    Math.Abs((c>>8&255)-(s.from>>8&255))<=s.tolerance && Math.Abs((c&255)-(s.from&255))<=s.tolerance) c=s.to;
                foreach(var grade in s.adjustments) if(grade.visible)
                    c=Pigment.Grade(c,grade.hue,grade.saturation,grade.light,grade.contrast,grade.warmth);
                if(s.levels>=2)
                {
                    int Shade(int v)=>(int)Math.Round((v&255)*(s.levels-1)/255.0)*255/(s.levels-1);
                    c=Shade(c>>16)<<16|Shade(c>>8)<<8|Shade(c);
                }
                int x=i%n,y=i/n;
                for(int k=1;k<=s.outline && k<n;k++)
                    if((x>=k && pixels[i-k]<0)||(x+k<n && pixels[i+k]<0)||(y>=k && pixels[i-n*k]<0)||(y+k<n && pixels[i+n*k]<0))
                    { c=s.ink; break; }
                pixels[i]=c;
            }
            if(s.repair && id>=Filled) Workshop.Seams(pixels,n,true);
            if(frame>0 && s.motionMask?.Valid==true)
            {
                var still=Tile(id,0);
                for(int i=0;i<pixels.Length;i++) if(s.motionMask.Sample(i%n,i/n,n)<0) pixels[i]=still[i];
            }
            foreach(var b in s.locks) if(b.cell<0 || b.cell==id)
                for(int i=0;i<pixels.Length;i++) {int c=b.Sample(i%n,i/n,n);if(c!=-1)pixels[i]=c==-2?-1:c;}
        }
    }
}
