using System;
using System.Linq;
using System.Collections.Generic;

namespace Tilekin
{
    public enum LayerBlend { Normal, Multiply, Screen, Overlay, SoftLight, Add, Difference, Darken, Lighten }

    // Keep procedural phases separate from playback slots. Editing one cel must
    // never retime every other wave or change an imported frame's pixels.
    public static class StudioEditing
    {
        public static int Composite(int a,int b,LayerBlend mode)
        {
            if(mode==LayerBlend.Normal||a<0||b<0)return b;
            int Channel(int shift)
            {
                int x=a>>shift&255,y=b>>shift&255;
                switch(mode)
                {
                    case LayerBlend.Multiply:return x*y/255;
                    case LayerBlend.Screen:return 255-(255-x)*(255-y)/255;
                    case LayerBlend.Overlay:return x<128?2*x*y/255:255-2*(255-x)*(255-y)/255;
                    case LayerBlend.SoftLight:
                        double v=x/255.0,t=2*y/255.0-1;
                        double f=v<=.25?((16*v-12)*v+4)*v:Math.Sqrt(v);
                        return (int)Math.Round(255*(v+t*(t<0?v*(1-v):f-v)));
                    case LayerBlend.Add:return Math.Min(255,x+y);
                    case LayerBlend.Difference:return Math.Abs(x-y);
                    case LayerBlend.Darken:return Math.Min(x,y);
                    case LayerBlend.Lighten:return Math.Max(x,y);
                    default:return y;
                }
            }
            return Channel(16)<<16|Channel(8)<<8|Channel(0);
        }

        public static void Remap(Blueprint d,int[] slots)
        {
            if(slots.Length<1||slots.Length>16||slots.Any(s=>s< -1||s>=d.Frames))throw new ArgumentOutOfRangeException(nameof(slots));
            var order=new int[slots.Length];
            var durations=Enumerable.Repeat(1,16).ToArray();
            var edits=d.edits.Where(b=>b.frame<0).ToList();
            var locked=new List<Bitmap>();
            int count=d.Phases;
            for(int i=0;i<slots.Length;i++)
            {
                int old=slots[i];
                if(old<0)
                {
                    order[i]=i%count;
                    edits.Add(new Bitmap(1,new[]{-1}){frame=i});
                    continue;
                }
                order[i]=d.SourceFrame(old);
                durations[i]=d.holds[old];
                void Copy(List<Bitmap> source,List<Bitmap> output)
                {
                    foreach(var b in source.Where(b=>b.frame==old))
                    {var next=b.Copy();next.frame=i;output.Add(next);}
                }
                Copy(d.edits,edits);Copy(d.frozen,locked);
            }
            d.sourceFrames=count;d.order=order;d.frames=slots.Length;d.animate=true;
            d.holds=durations;d.edits=edits;d.frozen=locked;
        }
        public static void Freeze(Blueprint d,int cell)
        {
            if(cell<0||cell>=64)throw new ArgumentOutOfRangeException(nameof(cell));
            if(d.frozen.RemoveAll(b=>b.cell==cell)>0)return;
            var loom=new Loom(d);
            // Render every frame before registering any locks. The fallback for
            // added slots would otherwise copy the first cel over later motion.
            var captured=new List<Bitmap>();
            for(int i=0;i<d.Frames;i++)
                captured.Add(new Bitmap(d.size,loom.Tile(cell,i)){cell=cell,frame=i});
            d.frozen.AddRange(captured);
        }
        public static int SeamPixels(int[] pixels,int n)
        {
            int hits=0;
            for(int i=0;i<n;i++)
            {
                if(pixels[i]!=pixels[i+n*(n-1)])hits++;
                if(pixels[i*n]!=pixels[i*n+n-1])hits++;
            }
            return hits;
        }
        public static void ResizeSelection(Bitmap image,int left,int top,int right,int bottom,int x0,int y0,int x1,int y1)
        {
            int n=image.size;
            var src=(int[])image.pixels.Clone();
            for(int y=top;y<=bottom;y++)for(int x=left;x<=right;x++)image.pixels[x+n*y]=-1;
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
                image.pixels[x+n*y]=src[left+(x-x0)*(right-left+1)/(x1-x0+1)+n*(top+(y-y0)*(bottom-top+1)/(y1-y0+1))];
        }
        public static int Neighbors(bool[] data,int w,int h,int x,int y)
        {
            int mask=0;
            for(int i=0;i<8;i++)
            {
                int u=x+Connections.Dx[i],v=y-Connections.Dy[i];
                if((uint)u<w&&(uint)v<h&&data[u+v*w])mask|=1<<i;
            }
            return mask;
        }
        public static void Paint(bool[] data,int w,int h,int a,int b,int tool,bool value)
        {
            if(a<0||b<0||a>=data.Length||b>=data.Length)return;
            int x=a%w,y=a/w,u=b%w,v=b/w;
            if(tool==3)
            {
                var pending=new Queue<int>();
                void Visit(int index){if(data[index]==value)return;data[index]=value;pending.Enqueue(index);}
                Visit(a);
                while(pending.Count!=0)
                {
                    int i=pending.Dequeue();
                    if(i%w>0)Visit(i-1);if(i%w<w-1)Visit(i+1);
                    if(i>=w)Visit(i-w);if(i+w<w*h)Visit(i+w);
                }
            }
            else if(tool==2)
            {
                for(int j=Math.Min(y,v);j<=Math.Max(y,v);j++)
                for(int i=Math.Min(x,u);i<=Math.Max(x,u);i++)data[i+j*w]=value;
            }
            else
            {
                int count=Math.Max(1,Math.Max(Math.Abs(u-x),Math.Abs(v-y)));
                for(int j=0;j<=count;j++)data[(int)Math.Round(x+(u-x)*j/(double)count)+w*(int)Math.Round(y+(v-y)*j/(double)count)]=value;
            }
        }
    }
}
