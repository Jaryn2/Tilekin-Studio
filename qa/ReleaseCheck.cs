#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEngine.Tilemaps;
using Tilekin;
using Tilekin.Editor;
using Object=UnityEngine.Object;

// Run exclusively in a disposable project. Exercises workspace recovery by
// intentionally truncating its own generated draft and then restoring it.
public static class ReleaseCheck
{
    static void Check(bool b,string m){if(!b)throw new InvalidOperationException("Beta check failed: "+m);}
    public static void Run()
    {
        var type=typeof(StudioWindow);
        var ui=ScriptableObject.CreateInstance<StudioWindow>();
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        object Call(string key,params object[] args)=>type.GetMethod(key,flags).Invoke(ui,args);
        object Get(string name)=>type.GetField(name,flags).GetValue(ui);
        void Set(string name,object value)=>type.GetField(name,flags).SetValue(ui,value);
        var s=(StudioDesign)Get("draft");Call("ResumeAdvanced");
        string dir="UserSettings/Tilekin/Workspace.json";
        Check(File.Exists("Temp/AllowTilekinQA")||File.Exists("AllowTilekinQA"),"disposable project marker");
        try
        {
            for(int i=0;i<10;i++)
            {
                type.GetMethod("Tour",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{s,i});
                var loom=new Loom(s.design);var data=loom.Sheet(0);
                var texture=TilesetExport.Texture(Loom.Preview(s.design,s.map,data,out int width),width,3);
                File.WriteAllBytes($"World{i}.png",texture.EncodeToPNG());Object.DestroyImmediate(texture);
                Check(data.Distinct().Count()>4,"tour colors");
            }
            s.design=Library.Preset(0);s.map.Reset(0);s.design.holds[1]=3;s.design.pingPong=true;
            Call("InitMap",false);Call("StartPlay");float x=(float)Get("ax");
            for(int k=0;k<120;k++)Call("StepPlay",1/120f,1f,0f);
            Check((float)Get("ax")>x,"walk");
            s.design=Library.Preset(2);s.map.Reset(4);for(int i=84;i<96;i++)s.map.paint[i]=true;
            Set("testMap",null);Call("InitMap",false);Call("StartPlay");
            for(int i=0;i<120;i++)Call("StepPlay",1/120f,0f,0f);
            Check((bool)Get("grounded"),"landing");
            Set("jump",true);
            for(int i=0;i<24;i++)Call("StepPlay",1/120f,0f,0f);
            Check((float)Get("ay")<6.3f,"jump");
            s.design=Library.Preset(0);s.map.Reset(0);s.design.holds[1]=3;s.design.pingPong=true;
            s.design.title="Recovery A";Call("SaveWorkspace");
            s.design.title="Recovery B";Call("SaveWorkspace");
            File.WriteAllText(dir,"{}");Call("RestoreWorkspace");Check(s.design.title=="Recovery A","automatic backup");
            for(int k=0;k<9;k++){Set("nextBackup",0d);Call("RotateBackup",File.ReadAllText(dir+".bak"));}
            Check(Directory.GetFiles("UserSettings/Tilekin/Studio/Recovery","*.json").Length==8,"rotation");
            string folder="Exchange"+DateTime.Now.Ticks;
            ExchangeWriter.Write(s,folder,2,0,56,false);
            Check(Directory.GetFiles(folder+"/Tiles").Length==256,"export count");
            Debug.Log("EXPORT8 "+folder);
            var watch=System.Diagnostics.Stopwatch.StartNew();
            s.design.size=64;s.design.frames=16;s.design.animate=true;
            int sum=0;
            for(int i=0;i<16;i++)sum+=new Loom(s.design).Sheet(i).Length;
            Check(sum==4194304,"stress");
            Debug.Log("PASS8 recovery, rotation, motion, jump and exports. 64px x 16 frames rendered in "+watch.ElapsedMilliseconds+" ms");
        }
        finally{Object.DestroyImmediate(ui);}
    }
}
#endif
