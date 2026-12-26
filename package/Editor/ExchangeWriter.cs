using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using static Tilekin.Editor.TilesetExport;
namespace Tilekin.Editor
{
    public static class ExchangeWriter
    {
        [Serializable] sealed class Atlas
        {
            public int tileSize,spacing,columns=8,rows,frames,fps,ppu;
            public int[] timeline,masks;
            public string projection;
            public bool[] sample;
        }
        static byte[] Encode(int[] data,int width)
        {
            var t=Texture(data,width);
            try{return t.EncodeToPNG();}finally{UnityEngine.Object.DestroyImmediate(t);}
        }
        // No Unity objects on worker threads. Each job owns its blueprint.
        static int[][] Render(Blueprint d,CancellationToken token)
        {
            var result=new int[d.Frames][];
            var loom=new Loom(d);
            for(int i=0;i<result.Length;i++){token.ThrowIfCancellationRequested();result[i]=loom.Sheet(i);}
            return result;
        }
        internal static int[] Padded(int[][] frames,int n,int gap)
        {
            int w=8*(n+gap)-gap;
            var pixels=Enumerable.Repeat(-1,w*(frames.Length*8*(n+gap)-gap)).ToArray();
            for(int f=0;f<frames.Length;f++)
                for(int i=0;i<64;i++)
                    for(int y=0;y<n;y++)
                        Array.Copy(frames[f],((i/8*n+y)*8+i%8)*n,pixels,((i/8+8*f)*(n+gap)+y)*w+i%8*(n+gap),n);
            return pixels;
        }
        static string Tiled(Blueprint d,int gap)
        {
            int n=d.size,w=(n+gap)*8-gap,h=(n+gap)*8*d.Frames-gap;
            var text=new StringBuilder($"<?xml version='1.0' encoding='UTF-8'?>\n<tileset version='1.10' name='Terrain' tilewidth='{n}' tileheight='{n}' columns='8' spacing='{gap}' tilecount='{64*d.Frames}'>\n <image source='Atlas.png' width='{w}' height='{h}'/>\n");
            if(d.Frames>1)for(int i=0;i<64;i++)
            {
                text.AppendLine($" <tile id='{i}'><animation>");
                foreach(int f in d.Timeline())text.AppendLine($"  <frame tileid='{f*64+i}' duration='{(int)Math.Round(1000.0/d.fps)}'/>");
                text.AppendLine(" </animation></tile>");
            }
            return text.AppendLine("</tileset>").ToString();
        }
        static string Godot(Blueprint d,int gap)
        {
            var t=new StringBuilder("[gd_resource type=\"TileSet\" load_steps=3 format=3]\n\n[ext_resource type=\"Texture2D\" path=\"Atlas.png\" id=\"1_tex\"]\n\n[sub_resource type=\"TileSetAtlasSource\" id=\"TileSetAtlasSource_atlas\"]\ntexture = ExtResource(\"1_tex\")\n");
            t.AppendLine($"texture_region_size = Vector2i({d.size}, {d.size})");
            t.AppendLine($"separation = Vector2i({gap}, {gap})");
            for(int i=0;i<64*d.Frames;i++)t.AppendLine($"{i%8}:{i/8}/0 = 0");
            t.AppendLine("\n[resource]");
            t.AppendLine($"tile_size = Vector2i({d.size}, {d.size})");
            t.AppendLine("sources/0 = SubResource(\"TileSetAtlasSource_atlas\")");
            return t.ToString();
        }
        // Raw 32-bit cels, one editable atlas layer. Coalesce repeated ticks.
        static void Aseprite(string path,Blueprint d,int[][] frames)
        {
            using var s=File.Create(path);
            using var w=new BinaryWriter(s);
            int edge=8*d.size;var ticks=d.Timeline();
            void Word(int x)=>w.Write((ushort)x);
            void Patch(long pos)
            {
                long end=s.Position;s.Position=pos;w.Write((int)(end-pos));s.Position=end;
            }
            w.Write(0);Word(0xa5e0);Word(0);Word(edge);Word(edge);Word(32);w.Write(1);Word(1000/d.fps);
            w.Write(new byte[14]);w.Write((byte)1);w.Write((byte)1);w.Write(new byte[92]);
            int count=0;
            for(int j=0;j<ticks.Length;)
            {
                int f=ticks[j],start=j++;
                while(j<ticks.Length&&ticks[j]==f)j++;
                long pos=s.Position;
                w.Write(0);Word(0xf1fa);Word(count==0?2:1);Word(Math.Round(1000.0*(j-start)/d.fps)>65535?65535:(int)Math.Round(1000.0*(j-start)/d.fps));
                Word(0);w.Write(count==0?2:1);
                if(count++==0)
                {
                    long layer=s.Position;
                    w.Write(0);Word(0x2004);Word(3);Word(0);Word(0);Word(0);Word(0);Word(0);w.Write((byte)255);w.Write(new byte[3]);
                    Word(5);w.Write(Encoding.ASCII.GetBytes("Tiles"));Patch(layer);
                }
                long cel=s.Position;
                w.Write(0);Word(0x2005);Word(0);Word(0);Word(0);w.Write((byte)255);Word(0);Word(0);w.Write(new byte[5]);Word(edge);Word(edge);
                foreach(int c in frames[f])w.Write(c<0?0u:0xff000000u|(uint)((c>>16)|((c&255)<<16)|(c&0xff00)));
                Patch(cel);Patch(pos);
            }
            Patch(0);s.Position=6;Word(count);
        }
        public static void Write(StudioDesign design,string folder,int gap,int preset,int cell,bool interactive)
        {
            var d=JsonUtility.FromJson<Blueprint>(JsonUtility.ToJson(design.design));d.Accept();
            if(gap<0||gap>8||preset<0||preset>4)throw new ArgumentException("Check the export spacing or target.");
            if(Directory.Exists(folder)||File.Exists(folder))throw new IOException("Choose a new directory.");
            string temp=folder+"-"+Guid.NewGuid().ToString("N")+".tmp";
            using var cancel=new CancellationTokenSource();
            void Update(string step,float ratio)
            {
                if(interactive&&EditorUtility.DisplayCancelableProgressBar("Tilekin export",step,ratio))
                {cancel.Cancel();throw new OperationCanceledException();}
            }
            try
            {
                Directory.CreateDirectory(temp);
                var token=cancel.Token;
                var job=Task.Run(()=>Render(d,token),token);
                while(!job.IsCompleted){Update("Rendering frames",.1f);Thread.Sleep(12);}
                var frames=job.GetAwaiter().GetResult();
                int n=d.size;
                Update("Packing the atlas",.26f);
                File.WriteAllBytes(Path.Combine(temp,"Atlas.png"),Encode(Padded(frames,n,gap),8*(n+gap)-gap));
                File.WriteAllText(Path.Combine(temp,"Atlas.json"),JsonUtility.ToJson(new Atlas{
                    tileSize=n,spacing=gap,rows=d.Frames*8,frames=d.Frames,fps=d.fps,ppu=d.Ppu,
                    sample=design.map.paint,timeline=d.Timeline(),masks=Enumerable.Range(0,64).Select(Connections.Mask).ToArray(),projection=d.view.ToString()},true));
                if(preset==0||preset==1)File.WriteAllText(Path.Combine(temp,"Terrain.tsx"),Tiled(d,gap));
                if(preset==0||preset==2)File.WriteAllText(Path.Combine(temp,"Terrain.tres"),Godot(d,gap));
                if(preset==0||preset==3)Aseprite(Path.Combine(temp,"Terrain.aseprite"),d,frames);
                if(preset==0||preset==4)
                {
                    var dir=Path.Combine(temp,"Tiles");Directory.CreateDirectory(dir);
                    var pixels=new int[n*n];
                    for(int f=0;f<frames.Length;f++)for(int i=0;i<64;i++)
                    {
                        if(i%8==0)Update($"Frame {f+1}   ·   Tile {i+1}",.4f+.55f*(f+i/64f)/frames.Length);
                        for(int y=0;y<n;y++)Array.Copy(frames[f],((i/8*n+y)*8+i%8)*n,pixels,y*n,n);
                        File.WriteAllBytes(Path.Combine(dir,$"Tile-{i:00}-{f:00}.png"),Encode(pixels,n));
                    }
                    File.WriteAllBytes(Path.Combine(temp,"Motion.gif"),TileGif.Encode(d,cell));
                }
                Update("Finishing",.99f);Directory.Move(temp,folder);
            }
            finally
            {
                if(interactive)EditorUtility.ClearProgressBar();
                if(Directory.Exists(temp))Directory.Delete(temp,true);
            }
        }
    }
}
