using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Tilekin.Editor
{
    // All methods run on the editor thread. IDs refer to session copies, never file paths.
    internal sealed class IntegrationSession
    {
        internal sealed class Item
        {
            internal string id=Guid.NewGuid().ToString("N"),origin;
            internal TerrainBuilder set;
            internal string prompt="",reply="",parent="";
            internal bool shared;
            internal string Label=>set.Design.title+"  ·  "+id.Substring(0,5);
        }
        [Serializable] internal sealed class Ticket
        {
            public string id=Guid.NewGuid().ToString("N"),project,status="pending",folder="";
        }
        [Serializable] sealed class Layer
        {
            public string name,color,option;
            public bool visible,locked;
            public int opacity,brightness;
        }
        [Serializable] sealed class Info
        {
            public string id,name,kind,rules,starts;
            public int size,frames,fps,variation,seed,biome;
            public Layer[] layers;
            internal Info(Item item)
            {
                var d=item.set.Design;
                id=item.id;name=d.title;kind=item.set.Kind.ToString();size=d.size;biome=d.biome;
                frames=d.Frames;fps=d.fps;variation=d.speedVariation;seed=d.seed;
                starts=d.syncStart?"sync":"random";rules=d.rules.omit?"off":d.rules.layout.ToString();
                layers=d.parts.Select(p=>new Layer{name=p.type.ToString(),visible=p.visible,locked=p.locked,
                    option=p.classic?"Classic":Library.Options(p.type).ElementAtOrDefault(p.choice)??"",
                    brightness=p.brightness,opacity=p.opacity,color="#"+p.colors[3].ToString("X6")}).ToArray();
            }
        }
        [Serializable] sealed class ProjectList { public Info[] projects; }
        [Serializable] sealed class Image { public string png; }
        [Serializable] sealed class Catalog
        {
            public string[] kinds=Enum.GetNames(typeof(TerrainKind)),biomes=Library.Biomes,materials=Library.Families,
                styles=ArtDirection.Names,walls=Library.Walls,decorations=Library.Motifs,seasons=Enum.GetNames(typeof(Season)),layers=Enum.GetNames(typeof(PartType));
            public int[] sizes=Library.Sizes;
            public bool suggestions,exports;
        }
        internal readonly List<Item> items=new List<Item>();
        internal readonly List<Ticket> requests=new List<Ticket>();
        internal readonly List<string> activity=new List<string>();
        internal bool allowSuggestions,allowExports;
        internal Item selected;
        internal Ticket Pending=>requests.FirstOrDefault(t=>t.status=="pending");
        internal void Log(string message)
        {
            activity.Insert(0,DateTime.Now.ToString("HH:mm:ss")+"   "+message);
            if(activity.Count>30)activity.RemoveAt(activity.Count-1);
        }
        internal void Disconnect()
        {
            foreach(var item in items)item.shared=false;
            requests.Clear();allowExports=allowSuggestions=false;
            Log("Disconnected. All copies are private.");
        }
        internal void Remove(Item item)
        {
            if(item==null)return;
            if(Pending?.project==item.id)Pending.status="declined";
            items.Remove(item);
            if(selected==item)selected=items.LastOrDefault();
            Log("Removed a copy");
        }
        internal Item Add(TerrainBuilder set,string source,bool share=false)
        {
            if(items.Count>=16)throw new InvalidOperationException("Remove a working copy before adding more. The session holds 16.");
            var item=new Item{set=set.Validate(),origin=source,shared=share};
            items.Add(item);
            if(!share||selected==null)selected=item;
            Log(source+"   ·   "+item.id.Substring(0,5));
            return item;
        }
        internal Item Find(string id)=>items.FirstOrDefault(p=>p.id==id&&p.shared)
            ??throw new KeyNotFoundException("No shared copy with this ID.");
        internal void Decide(bool approve)
        {
            var ticket=Pending??throw new InvalidOperationException("No pending request.");
            if(approve)
            {
                if(!allowExports)throw new InvalidOperationException("Export requests are disabled.");
                var item=Find(ticket.project);
                ticket.folder=item.set.ExportPalette();
                ticket.status="approved";
            }
            else ticket.status="declined";
            Log("Export "+ticket.status);
        }
        internal static void Match(TerrainBuilder target,TerrainBuilder reference)
        {
            var a=target.Design;var b=reference.Design;
            a.look=TerrainBuilder.Copy(b.look);
            a.brightness=b.brightness;a.saturation=b.saturation;a.hue=b.hue;a.temperature=b.temperature;
            a.contrast=b.contrast;a.darkness=b.darkness;
            foreach(var p in a.parts)
            {
                var sample=b.Find(p.type);
                if(sample!=null&&!p.locked&&!p.lockColor&&(p.protectedSettings&1)==0)
                    p.colors=(int[])sample.colors.Clone();
            }
        }
        internal Item Suggest(TerrainRequest request,Item source,bool remote)
        {
            var set=source!=null?source.set.Fork():TerrainBuilder.Create(request.Layout(),request.biome);
            if(!string.IsNullOrEmpty(request.match))Match(set,Find(request.match).set);
            set=request.Apply(set,source==null);
            if(source!=null&&JsonUtility.ToJson(set.Design)==JsonUtility.ToJson(source.set.Design))
                throw new ArgumentException("No change. Try another setting or unlock the layer.");
            var item=Add(set,remote?"Client proposal":"Local suggestion",remote);
            item.prompt=request.prompt;item.parent=source?.id??"";
            return item;
        }
        internal Item[] Variants(Item source,string mode,int count,bool remote)
        {
            bool biome=mode=="biome",seasons=mode=="seasons";
            if(!biome&&!seasons&&mode!="seed"&&!string.IsNullOrEmpty(mode))throw new ArgumentException("Use seed, seasons or biome.");
            int total=biome?3:seasons?4:count;
            if(count<1||count>4)throw new ArgumentException("Choose 1–4 variants.");
            if(items.Count+total>16)throw new InvalidOperationException("Remove working copies to make room for "+total+" more.");
            var batch=new List<TerrainBuilder>();
            for(int i=0;i<total;i++)
            {
                var set=source.set;
                if(seasons)set=set.Seasonal((Season)i);
                else if(biome)
                {
                    set=TerrainBuilder.Create((TerrainKind)i,source.set.Design.biome).Size(source.set.Design.size);
                    Match(set,source.set);
                    set.Design.title=source.set.Design.title+" "+new[]{"ground","path","ledges"}[i];
                }
                else
                {
                    set=set.Fork();var d=set.Design;
                    d.seed=(int)(((long)(d.seed&int.MaxValue)+(i+1)*7919)%1000000);
                    var random=new System.Random(d.seed);
                    foreach(var p in d.parts)
                        if(!p.locked&&(p.protectedSettings&2)==0)p.seed=random.Next(100000);
                    d.title+=" "+(i+1);
                }
                batch.Add(set.Validate());
            }
            return batch.Select(b=>{
                var item=Add(b,biome?"Biome":seasons?"Seasons":"Variation",remote);
                item.parent=source.id;return item;
            }).ToArray();
        }
        internal static string Describe(Item item)=>JsonUtility.ToJson(new Info(item));
        internal static string Options()=>JsonUtility.ToJson(new Catalog());
        static string List(IEnumerable<Item> entries)=>JsonUtility.ToJson(new ProjectList{projects=entries.Select(i=>new Info(i)).ToArray()});
        internal string Execute(string method,string path,string json)
        {
            string[] parts=path.Split('/');
            if(method=="GET")
            {
                TerrainRequest.Parse(json,"read");
                if(path=="/catalog")return JsonUtility.ToJson(new Catalog{suggestions=allowSuggestions,exports=allowExports});
                if(path=="/projects")return List(items.Where(i=>i.shared));
                if(parts.Length==3&&parts[1]=="requests")
                    return JsonUtility.ToJson(requests.FirstOrDefault(t=>t.id==parts[2])??throw new KeyNotFoundException("Unknown request."));
                if(parts.Length==3&&parts[1]=="tilesets")return JsonUtility.ToJson(new Info(Find(parts[2])));
            }
            if(method!="POST"&&method!="PATCH")throw new KeyNotFoundException("Unknown endpoint.");
            var input=TerrainRequest.Parse(json,method=="PATCH"?"edit":parts.Last());
            if(method=="POST"&&path=="/tilesets/generate")
            {
                PermitSuggestions();
                return JsonUtility.ToJson(new Info(Suggest(input,null,true)));
            }
            if(parts.Length<3||parts[1]!="tilesets")throw new KeyNotFoundException("Unknown endpoint.");
            Item current=Find(parts[2]);
            if(method=="PATCH"&&parts.Length==3)
            {
                PermitSuggestions();
                if(!string.IsNullOrEmpty(input.kind)||input.biome!=0)throw new ArgumentException("Change the game type or biome with generate.");
                return JsonUtility.ToJson(new Info(Suggest(input,current,true)));
            }
            if(method!="POST"||parts.Length!=4)throw new KeyNotFoundException("Unknown endpoint.");
            switch(parts[3])
            {
                case "variants":
                    PermitSuggestions();
                    return List(Variants(current,input.mode,input.count,true));
                case "preview":
                    return JsonUtility.ToJson(new Image{png=Convert.ToBase64String(current.set.PreviewPng(input.frame))});
                case "validate":return JsonUtility.ToJson(TerrainReview.Inspect(current.set));
                case "export":
                    if(!allowExports)throw new UnauthorizedAccessException("Enable export requests in Unity.");
                    if(Pending!=null)throw new InvalidOperationException("Review the pending export in Unity first.");
                    if(requests.Count>=50)throw new InvalidOperationException("Restart this session before requesting additional exports.");
                    var ticket=new Ticket{project=current.id};
                    requests.Add(ticket);Log("Export awaiting approval");return JsonUtility.ToJson(ticket);
                default:throw new KeyNotFoundException("Unknown endpoint.");
            }
        }
        void PermitSuggestions()
        {
            if(!allowSuggestions)throw new UnauthorizedAccessException("Enable suggestions in Unity.");
        }
    }
}
