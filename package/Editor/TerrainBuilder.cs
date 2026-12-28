using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Tilekin.Editor
{
    public enum TerrainKind { Adventure, Roads, Platformer, Isometric }

    /// <summary>Independent editable terrain. Call on the Unity editor thread.</summary>
    public sealed class TerrainBuilder
    {
        public Blueprint Design {get;}
        public Patch Map {get;}
        sealed class SceneLinks
        {
            internal PhysicsMaterial2D material;
            internal AudioClip sound;
            internal GameObject particles,prop;
            internal int chance,spacing;
        }
        SceneLinks links;
        internal static T Copy<T>(T value)=>JsonUtility.FromJson<T>(JsonUtility.ToJson(value));
        TerrainBuilder(Blueprint design,Patch map){Design=design;Map=map??Example(Kind);}
        public TerrainKind Kind=>Design.view==View.Platformer?TerrainKind.Platformer:
            Design.view==View.Isometric?TerrainKind.Isometric:Design.road?TerrainKind.Roads:TerrainKind.Adventure;

        internal static Patch Example(TerrainKind kind)
        {
            var map=new Patch();
            if(kind==TerrainKind.Roads)map.Reset(1);
            if(kind==TerrainKind.Platformer)
                for(int i=0;i<map.paint.Length;i++)
                    map.paint[i]=i/12>=7||i/12==4&&i%12>=2&&i%12<=5||i/12==2&&i%12>7;
            return map;
        }
        public static TerrainBuilder Create(TerrainKind kind=TerrainKind.Adventure,int biome=0)
        {
            if((uint)kind>=4||(uint)biome>=Library.Biomes.Length)throw new ArgumentException("Choose a listed biome and game type.");
            return new TerrainBuilder(Library.Preset(biome*4+(int)kind),null);
        }
        public static TerrainBuilder FromDesign(StudioDesign source)
        {
            if(!source)throw new ArgumentNullException(nameof(source));
            return new TerrainBuilder(Copy(source.design),Copy(source.map)){links=new SceneLinks{
                material=source.physicsMaterial,sound=source.stepSound,particles=source.particles,prop=source.prop,
                chance=source.propChance,spacing=source.propSpacing}}.Validate();
        }
        public static TerrainBuilder FromTile(Bitmap tile,int size=16,TerrainKind kind=TerrainKind.Adventure,BorderStyle edge=BorderStyle.Soft)
        {
            if(tile==null||!tile.Valid||!tile.pixels.Any(v=>v>=0)||(uint)kind>=4||!Enum.IsDefined(typeof(BorderStyle),edge))
                throw new ArgumentException("Choose a visible square tile and valid edge style.");
            return new TerrainBuilder(SingleTile.Create(tile,size,(int)kind,edge),null).Validate();
        }
        public static TerrainBuilder FromPng(string path,int size=16,TerrainKind kind=TerrainKind.Adventure,BorderStyle edge=BorderStyle.Soft)
            =>FromTile(StudioWindow.DecodeTile(path,null),size,kind,edge);
        public TerrainBuilder Fork()=>new TerrainBuilder(Copy(Design),Copy(Map)){links=links};
        public TerrainBuilder Named(string title)
        {
            if(string.IsNullOrWhiteSpace(title)||title.Length>64||title.Any(char.IsControl))throw new ArgumentException("Use a name with 1 to 64 characters.");
            Design.title=title.Trim();return this;
        }
        public TerrainBuilder Size(int pixels)
        {
            if(!Library.Sizes.Contains(pixels))throw new ArgumentException("Choose 8, 16, 24, 32, 48 or 64 pixels.");
            Design.size=pixels;return this;
        }
        internal static int Lookup(string[] labels,string value)
        {
            int i=Array.FindIndex(labels,s=>s.Equals(value,StringComparison.OrdinalIgnoreCase));
            if(i<0)throw new ArgumentException("Choose an option from the catalog.");
            return i;
        }
        public TerrainBuilder Material(string name)=>Layer(PartType.Surface,p=>{
            if(p.classic)
            {
                p.choice=Lookup(Recipe.Surfaces,name.Equals("Grass",StringComparison.OrdinalIgnoreCase)?"Meadow":name);
                p.colors=ClassicTransfer.DefaultColors(p);return;
            }
            int id=Lookup(Library.Families,name)*6;
            p.choice=id;p.colors=Pigment.Ramp(Library.MaterialColor(id));
        });
        public TerrainBuilder Layer(PartType kind,Action<Part> edit)
        {
            if(edit==null)throw new ArgumentNullException(nameof(edit));
            int i=Design.parts.FindIndex(p=>p.type==kind);
            if(i<0)throw new ArgumentException("This terrain has no "+kind+" layer.");
            Part original=Design.parts[i];
            if(original.locked)throw new InvalidOperationException("Unlock "+kind+" before editing it.");
            Part next=Copy(original);
            edit(next);
            if(next.type!=kind)throw new ArgumentException("Keep the layer type unchanged.");
            StudioWindow.PreserveLayerLocks(original,next);
            Design.parts[i]=next;
            return this;
        }
        public TerrainBuilder Grade(int brightness,int saturation=0,int contrast=0)
        {
            if(new[]{brightness,saturation,contrast}.Any(v=>v< -100||v>100))throw new ArgumentOutOfRangeException("Use values between -100 and 100.");
            Design.brightness=brightness;Design.saturation=saturation;Design.contrast=contrast;return this;
        }
        public TerrainBuilder Rules(bool enabled=true,RuleLayout layout=RuleLayout.EightNeighbors)
        {
            if(!Enum.IsDefined(typeof(RuleLayout),layout))throw new ArgumentException("Unknown neighbor layout.");
            Design.rules.omit=!enabled;Design.rules.layout=layout;return this;
        }
        public TerrainBuilder Animation(int frames=4,int fps=5,bool randomStarts=true,int speedVariation=0)
        {
            if(frames<1||frames>16||fps<1||fps>60||speedVariation<0||speedVariation>MotionCells.MaxVariation)
                throw new ArgumentException("Use 1–16 frames, 1–60 fps and 0–20% speed variation.");
            if(Design.sourceFrames>0&&frames!=Design.frames)throw new InvalidOperationException("Edit the custom frame order in Timeline before changing its length.");
            Design.animate=frames>1;Design.frames=frames;Design.fps=fps;
            Design.syncStart=!randomStarts;Design.speedVariation=speedVariation;return this;
        }
        public TerrainBuilder Style(string name)
        {
            Design.look=ArtDirection.Example(Lookup(ArtDirection.Names,name));return this;
        }
        /// <summary>Bake the same grade used in the seasonal preview into a copy.</summary>
        public TerrainBuilder Seasonal(Season season)
        {
            int i=(int)season;
            if((uint)i>=4)throw new ArgumentOutOfRangeException(nameof(season));
            var result=Fork();
            result.Design.hue+=new[]{12,0,-28,18}[i];
            result.Design.temperature+=new[]{4,0,32,-45}[i];
            result.Design.brightness+=new[]{6,0,-4,18}[i];
            result.Design.title=Design.title+" "+season;
            return result;
        }
        public TerrainBuilder Validate()
        {
            if(Map?.paint?.Length!=Patch.Width*Patch.Height||Design.frames<1||Design.frames>16)
                throw new ArgumentException("Check the map and animation length.");
            Design.Accept();return this;
        }
        internal Texture2D MapTexture(int frame=0)
        {
            Validate();
            if((uint)frame>=Design.Frames)throw new ArgumentOutOfRangeException(nameof(frame));
            var pixels=Loom.Preview(Design,Map,new Loom(Design).Sheet(frame),out int width);
            return TilesetExport.Texture(pixels,width);
        }
        public byte[] PreviewPng(int frame=0)
        {
            var texture=MapTexture(frame);
            try{return texture.EncodeToPNG();}finally{Object.DestroyImmediate(texture);}
        }
        public byte[] SheetPng()=>TilesetExport.StudioPng(Validate().Design);
        /// <summary>Caller owns the new in-memory ScriptableObject.</summary>
        public StudioDesign Generate()
        {
            Validate();
            var result=ScriptableObject.CreateInstance<StudioDesign>();
            if(links!=null)
            {
                result.physicsMaterial=links.material;result.particles=links.particles;result.stepSound=links.sound;
                result.prop=links.prop;result.propSpacing=links.spacing;result.propChance=links.chance;
            }
            result.hideFlags=HideFlags.None;result.design=Copy(Design);result.map=Copy(Map);
            return result;
        }
        public void Open()
        {
            var asset=Generate();
            try{StudioWindow.Open(asset);}finally{Object.DestroyImmediate(asset);}
        }
        public string ExportPalette(string parent="Assets")
        {
            var asset=Generate();
            try{return TilesetExport.StudioBuild(asset,parent);}finally{Object.DestroyImmediate(asset);}
        }
        public static string[] ExportBatch(IEnumerable<TerrainBuilder> sets,string parent="Assets")
        {
            var batch=sets.ToArray();
            foreach(var set in batch)set.Validate();
            return batch.Select(t=>t.ExportPalette(parent)).ToArray();
        }
    }
}
