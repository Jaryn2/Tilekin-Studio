using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
namespace Tilekin.Editor
{
    // GIF89a. Use an exact local palette for pixel art, reducing to a 6×7×6
    // cube only when a frame exceeds 255 colors plus transparency.
    internal static class TileGif
    {
        public static byte[] Encode(Blueprint design,int cell)
        {
            var loom=new Loom(design);
            return Frames(design.size,design.size,design.fps,design.Timeline(),f=>loom.Tile(cell,f));
        }
        internal static byte[] Frames(int width,int height,int fps,int[] timeline,Func<int,int[]> read)
        {
            using var stream=new MemoryStream();
            using var writer=new BinaryWriter(stream);
            void Bytes(params byte[] data)=>writer.Write(data);
            void Number(int n)=>writer.Write((ushort)n);
            void Text(string s)=>writer.Write(Encoding.ASCII.GetBytes(s));

            Text("GIF89a");Number(width);Number(height);Bytes(0x80,0,0,0,0,0,0,0,0);
            Bytes(33,255,11);Text("NETSCAPE2.0");Bytes(3,1,0,0,0);

            for(int i=0;i<timeline.Length;)
            {
                int start=i,f=timeline[i++];
                while(i<timeline.Length&&timeline[i]==f)i++;
                var pixels=read(f);
                var palette=pixels.Where(c=>c>=0).Distinct().Take(256).ToList();
                if(palette.Count>255)
                {
                    for(int j=0;j<pixels.Length;j++)
                    {
                        int c=pixels[j];if(c<0)continue;
                        int Reduce(int shift,int k)=>(((c>>shift&255)*k+127)/255)*255/k;
                        pixels[j]=Reduce(16,5)<<16|Reduce(8,6)<<8|Reduce(0,5);
                    }
                    palette=pixels.Where(c=>c>=0).Distinct().ToList();
                }
                Bytes(33,249,4,9);Number((int)Math.Round(i*100.0/fps)-(int)Math.Round(start*100.0/fps));Bytes(0,0);
                Bytes(44);Number(0);Number(0);Number(width);Number(height);Bytes(135);
                var indices=new Dictionary<int,int>();
                for(int k=0;k<256;k++)
                {
                    int rgb=k>0&&k<=palette.Count?palette[k-1]:0;
                    if(k>0&&k<=palette.Count)indices[rgb]=k;
                    Bytes((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb);
                }
                Bytes(8);
                // A clear code before the dictionary can reach 512 keeps all
                // codes nine bits wide, even with a high-entropy palette.
                int bits=0,buffer=0;
                var data=new List<byte>();
                void Code(int value)
                {
                    buffer|=value<<bits;bits+=9;
                    while(bits>=8){data.Add((byte)buffer);buffer>>=8;bits-=8;}
                }
                for(int j=0;j<pixels.Length;j++)
                {
                    if(j%250==0)Code(256);
                    Code(pixels[j]<0?0:indices[pixels[j]]);
                }
                Code(257);if(bits!=0)data.Add((byte)buffer);
                var raw=data.ToArray();
                for(int j=0;j<raw.Length;j+=255)
                {int size=Math.Min(255,raw.Length-j);Bytes((byte)size);writer.Write(raw,j,size);}
                Bytes(0);
            }
            Bytes(59);writer.Flush();return stream.ToArray();
        }
    }
}
