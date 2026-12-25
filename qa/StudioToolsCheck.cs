#if UNITY_EDITOR
// Run in a disposable project. This creates and restores a checkpoint, writes
// GIFs into Temp, and builds a fresh Unity set under Assets.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Tilekin;
using Tilekin.Editor;
using UnityEngine;
using UnityEditor;
using UnityEngine.Tilemaps;
using Object=UnityEngine.Object;

public static class StudioToolsCheck
{
    const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
    static void Require(bool ok,string label)
    {
        if(!ok)throw new InvalidOperationException("Studio tools check failed for "+label);
    }
    public static void Run()
    {
        var window=ScriptableObject.CreateInstance<StudioWindow>();
        var type=typeof(StudioWindow);
        object Call(string key,params object[] args)=>type.GetMethod(key,Flags).Invoke(window,args);
        object Get(string key)=>type.GetField(key,Flags).GetValue(window);
        void Set(string key,object value)=>type.GetField(key,Flags).SetValue(window,value);
        try
        {
            var draft=(StudioDesign)Get("draft");
            var d=draft.design=Library.Preset(0);
            draft.map.Reset(0);
            d.size=16;d.frames=4;d.animate=true;d.fps=8;
            d.title="Studio Tools";
            Call("ResetPanels");Call("OpenAdvanced");
            var gif=type.Assembly.GetType("Tilekin.Editor.TileGif").GetMethod("Encode");
            foreach(int size in new[]{8,16,64})
            {
                d.size=size;
                var bytes=(byte[])gif.Invoke(null,new object[]{d,56});
                Require(bytes[0]==71&&bytes.Last()==59,"GIF structure");
                Directory.CreateDirectory("Temp");
                File.WriteAllBytes("Temp/animation"+size+".gif",bytes);
            }
            d.size=16;
            var layer=d.Find(PartType.Overlay);layer.visible=true;layer.blend=LayerBlend.Screen;
            var ink=new Bitmap(1,new[]{0xfdce53}){cell=5,frame=2};
            d.edits.Add(ink);d.holds[2]=3;
            int lockedInk=new Loom(d).Tile(5,2)[0];
            Require(lockedInk!=new Loom(d).Tile(5,0)[0],"distinct source cels");
            Call("LockTile",5);
            StudioEditing.Remap(d,new[]{2,1,0,3,2});
            d.brightness=-20;d.Accept();
            Require(new Loom(d).Tile(5,0)[0]==lockedInk&&new Loom(d).Tile(5,4)[0]==lockedInk,"duplicate frozen cel");
            Call("Checkpoint","Test checkpoint",false);
            string folder=Path.Combine("UserSettings","Tilekin","History");
            var path=Directory.GetFiles(folder,"*Test checkpoint.json").OrderByDescending(x=>x).First();
            d.title="Changed";Call("OpenRecord",path,false);
            d=draft.design;
            Require(d.title=="Studio Tools"&&d.frozen.Count==5&&d.holds[0]==3&&d.order.SequenceEqual(new[]{2,1,0,3,2}),"checkpoint round trip");
            Require(d.Find(PartType.Overlay).blend==LayerBlend.Screen,"blend serialization");
            for(int i=0;i<3;i++)
            {
                var alt=(Blueprint)Call("Variation",i);
                alt.Accept();Require(new Loom(alt).Tile(5,0)[0]==lockedInk,"variation preserves lock");
            }
            var rules=d.rules;
            rules.layout=RuleLayout.CustomOnly;
            rules.custom.Add(new TileCondition{piece=0,required=1});
            rules.custom.Add(new TileCondition{piece=12,required=5});
            Call("AuditRules",rules);
            Require(((int[])Get("overlapping")).Length==64&&((int[])Get("missing")).Length==128,"rule coverage");
            rules.layout=RuleLayout.EightNeighbors;
            Call("StartExport");Set("namePattern","{name} {size}");Set("outputFolder","Assets");
            Require((string)Call("ExportError")=="","export preflight");
            Call("PublishSet",new object[]{null});
            string dir=(string)Get("completedFolder");
            string prefix=dir+"/"+Path.GetFileName(dir);
            var brush=AssetDatabase.LoadAssetAtPath<TerrainBrush>(prefix+" Brush.asset");
            var asset=AssetDatabase.LoadAssetAtPath<StudioDesign>(prefix+" Design.asset");
            Require(brush&&asset&&asset.design.frozen.Count==5&&asset.design.Frames==5,"Unity build");
            Require(AssetDatabase.LoadAssetAtPath<GameObject>((string)Get("completedPalette")),"palette");
            string backup=TilesetExport.UpdateSet(draft,brush,true);
            Require(Directory.Exists(backup),"backup on refresh");
            Debug.Log("STUDIO7 passed locks, variations, timeline, GIF, checkpoints, rule audit, export and refresh");
        }
        finally{Object.DestroyImmediate(window);}
    }
}
#endif
