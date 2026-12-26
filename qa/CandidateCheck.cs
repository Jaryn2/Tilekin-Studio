#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using System.IO;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEditor;
using Tilekin;
using Tilekin.Editor;
using Object=UnityEngine.Object;

// Requires a marked, disposable project. Every test writes only into that project.
public static class CandidateCheck
{
    public static void Run()
    {
        if(!File.Exists("AllowTilekinQA"))throw new Exception("Use a disposable project");
        int failed=0;
        void Check(bool ok,string name)
        {
            if(ok)Debug.Log("RC PASS "+name);
            else {failed++;Debug.LogError("RC MISS "+name);}
        }
        var ui=ScriptableObject.CreateInstance<StudioWindow>();
        const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static;
        var type=typeof(StudioWindow);
        object Call(string name,params object[] args)=>type.GetMethod(name,F).Invoke(ui,args);
        object Get(string name)=>type.GetField(name,F).GetValue(ui);
        void Set(string name,object value)=>type.GetField(name,F).SetValue(ui,value);
        var draft=(StudioDesign)Get("draft");
        try
        {
            Check((bool)Call("LaterVersion","v8.0.0-rc.1","8.0.0-beta.6"),"RC follows beta");
            Check(!(bool)Call("LaterVersion","v8.0.0-beta.6","8.0.0-rc.1"),"no beta downgrade");
            Check((bool)Call("LaterVersion","v8.0.0","v8.0.0-rc.1"),"stable follows RC");
            Check(!(bool)Call("LaterVersion","v8.0.0-rc.1","8.0.0"),"no stable downgrade");
            Check((bool)Call("LaterVersion","v8.0.0-rc.10+build","8.0.0-rc.9"),"numeric release ordering");
            ui.position=new Rect(10,10,380,410);Set("uiScale",1.5f);
            Check((float)type.GetProperty("DisplayScale",F).GetValue(ui)<=1.001f,"fit small dock");
            ui.position=new Rect(10,10,1024,780);
            Check((float)type.GetProperty("DisplayScale",F).GetValue(ui)==1.5f,"restore chosen zoom");
            ui.position=new Rect(10,10,380,410);Call("ShowDesk",13);
            Check((bool)Get("deskControls"),"small tab shows wizard choices");
            Call("BackToDesign");Call("ResumeAdvanced");
            draft.design=Library.Preset(0);
            draft.prop=new GameObject("Transient prop");var prop=draft.prop;
            try
            {
                Call("NewDesign",Library.Preset(1));
                Check(!draft.prop,"new design drops unrelated prop");
                draft.prop=prop;
                Call("ResumeClassic");Call("ContinueClassic");
                Check(!draft.prop,"Classic transfer drops unrelated prop");
                draft.design.title="Keep changes";Call("ResumeClassic");Call("ContinueClassic");
                Check(draft.design.title=="Keep changes","repeated Classic transfer keeps edits");
            }
            finally{Object.DestroyImmediate(prop);}
            draft.design=Library.Preset(0);draft.map.Reset(3);Call("ResetPanels");
            Call("StartAssistant");Set("destination",2);
            draft.design.rules.omit=true;
            var preset=Call("CaptureProfile");
            draft.design.rules.omit=false;
            Call("RestoreProfile",preset);
            Check(!draft.design.rules.omit,"PNG preset leaves brush rules alone");
            var d=draft.design;d.title="RC test";
            d.randomFill=false;d.animate=true;d.frames=4;
            string folder=TilesetExport.StandardBuild(draft,"Assets",SheetLayout.Hollow,true);
            var root=AssetDatabase.LoadAssetAtPath<GameObject>(folder+"/"+Path.GetFileName(folder)+" Sample.prefab");
            var map=root.GetComponentInChildren<Tilemap>();
            var center=map.GetTile(new Vector3Int(3,3,0));
            Check(center&&Enumerable.Range(1,9).All(x=>map.GetTile(new Vector3Int(x,4,0))==center),"uniform fill in Standard sample");
            var before=AssetDatabase.GetSubFolders("Assets").OrderBy(x=>x).ToArray();
            try{TilesetExport.StudioBuild(draft,"Assets",SheetLayout.Compact,"Assets/Missing.prefab");}
            catch(ArgumentException){}
            Check(before.SequenceEqual(AssetDatabase.GetSubFolders("Assets").OrderBy(x=>x)),"invalid palette creates no orphan export");
            var marker="Original terrain";
            d.title=marker;Call("StartLesson",1);Call("VisitLesson",1);Call("StopLesson",false);
            var original=(string)Get("returnCheckpoint");
            Check(File.Exists(original),"practice creates return point");
            Call("ResumeLesson");
            Check((string)Get("returnCheckpoint")==original,"resuming keeps original return point");
            Call("StopLesson",false);
            Call("OpenRecord",original,false);
            Check(draft.design.title==marker,"recover original terrain");
            Call("ShowDesk",5);Set("projectMode",1);Set("onlyStars",true);Set("projectFilter","impossible search phrase");
            var path=(string)Call("Checkpoint","Find my save",false);
            Check(((System.Collections.IList)Get("records")).Contains(path),"new checkpoint visible with previous filter");
            string saved=(string)Call("PortableJson");
            try{Call("ReadPortable","{}");}catch(TargetInvocationException){}
            Check((string)Call("PortableJson")==saved,"invalid import keeps draft");
            Call("SaveWorkspace");
            if(failed!=0)throw new InvalidOperationException(failed+" checks failed");
            Debug.Log("RC candidate passed");
        }
        finally{Object.DestroyImmediate(ui);}
    }
}
#endif
