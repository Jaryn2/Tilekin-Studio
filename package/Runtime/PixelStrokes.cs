using System;
using System.Collections.Generic;
namespace Tilekin
{
    [Serializable] public sealed class DrawingStack
    {
        public List<Bitmap> layers=new List<Bitmap>();
        public List<int> opacity=new List<int>();
        public int active;
        public Bitmap Flatten(Bitmap current)
        {
            if(layers.Count==0)return current;
            var image=PixelTools.Blank(current.size);
            for(int k=0;k<layers.Count;k++)
            {
                var b=k==active?current:layers[k];
                int a=opacity[k];
                if(a<=0)continue;
                for(int i=0;i<image.pixels.Length;i++)
                {
                    int c=b.pixels[i],under=image.pixels[i];
                    if(c<0)continue;
                    if(under>=0)image.pixels[i]=Palette.Mix(under,c,a*.01f);
                    else if(a>PixelStrokes.Threshold(i%current.size,i/current.size))image.pixels[i]=c;
                }
            }
            return image;
        }
    }
    public enum Stroke { Freehand, Line, Rectangle, Ellipse, Circle, Curve, Gradient, Dither, Wand, SameColor }
    public static class PixelStrokes
    {
        static readonly int[] Matrix={0,8,2,10,12,4,14,6,3,11,1,9,15,7,13,5};
        public static int Threshold(int x,int y)=>Matrix[(x&3)+(y&3)*4]*100/16;
        public static bool[] Select(Bitmap b,int at,bool connected,int tolerance)
        {
            int n=b.size,c=b.pixels[at];
            var selected=new bool[n*n];
            bool Match(int k)
            {
                int v=b.pixels[k];
                if(v<0||c<0)return v==c;
                for(int i=0;i<24;i+=8)if(Math.Abs(((v>>i)&255)-((c>>i)&255))>tolerance)return false;
                return true;
            }
            if(!connected){for(int i=0;i<n*n;i++)selected[i]=Match(i);return selected;}
            var todo=new Stack<int>();todo.Push(at);
            while(todo.Count>0)
            {
                int k=todo.Pop();
                if(selected[k]||!Match(k))continue;
                selected[k]=true;
                if(k%n>0)todo.Push(k-1);
                if(k%n<n-1)todo.Push(k+1);
                if(k>=n)todo.Push(k-n);
                if(k<n*n-n)todo.Push(k+n);
            }
            return selected;
        }
        public static void Draw(Stroke mode,int x,int y,int u,int v,int bend,int ink,int second,Action<int,int,int> dab)
        {
            int dx=u-x,dy=v-y;
            void Line(int a,int b,int c,int d)
            {
                int steps=Math.Max(1,Math.Max(Math.Abs(c-a),Math.Abs(d-b)));
                for(int j=0;j<=steps;j++)dab(a+(int)Math.Round((c-a)*j/(double)steps),b+(int)Math.Round((d-b)*j/(double)steps),ink);
            }
            if(mode==Stroke.Rectangle){Line(x,y,u,y);Line(u,y,u,v);Line(u,v,x,v);Line(x,v,x,y);return;}
            if(mode==Stroke.Gradient||mode==Stroke.Dither)
            {
                for(int j=0;j<=Math.Abs(dy);j++)for(int i=0;i<=Math.Abs(dx);i++)
                {
                    int a=x+i*Math.Sign(dx),b=y+j*Math.Sign(dy);
                    float t=(i*Math.Abs(dx)+j*Math.Abs(dy))/(float)Math.Max(1,dx*dx+dy*dy);
                    dab(a,b,mode==Stroke.Dither?(t*100>Threshold(a,b)?second:ink):Palette.Mix(ink,second,t));
                }
                return;
            }
            if(mode==Stroke.Line||mode==Stroke.Freehand){Line(x,y,u,v);return;}
            if(mode==Stroke.Circle)
            {
                int side=Math.Min(Math.Abs(dx),Math.Abs(dy));dx=Math.Sign(dx)*side;dy=Math.Sign(dy)*side;
            }
            int count=Math.Max(16,(Math.Abs(dx)+Math.Abs(dy))*6);
            for(int i=0;i<=count;i++)
            {
                double t=i/(double)count,h=2*t*(1-t)*bend/100,angle=2*Math.PI*t;
                double a=mode==Stroke.Curve?x+dx*t-dy*h:x+dx*(1+Math.Cos(angle))*.5;
                double b=mode==Stroke.Curve?y+dy*t+dx*h:y+dy*(1+Math.Sin(angle))*.5;
                dab((int)Math.Round(a),(int)Math.Round(b),ink);
            }
        }
    }
}
