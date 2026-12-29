#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Tilekin.Editor;
using Tilekin;

#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
public static class WorkspaceCheck
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static StudioWindow ui;
    static string original,cli;
    static double deadline;
    static int phase;
    static object Get(object o,string field)=>o.GetType().GetField(field,F).GetValue(o);
    static void Set(string field,object value)=>typeof(StudioWindow).GetField(field,F).SetValue(ui,value);
    static object Call(string name,params object[] args)=>typeof(StudioWindow).GetMethod(name,F).Invoke(ui,args);
    static object Selected=>Get(Get(ui,"hub"),"selected");
    static StudioDesign Draft=>(StudioDesign)Get(ui,"draft");
    static void Check(bool value,string label)
    {
        if(!value)throw new Exception(label);
        Debug.Log("WORKSPACE OK "+label);
    }
    public static void Run()
    {
        if(!File.Exists("AllowTilekinQA"))throw new Exception("Use a disposable project");
        ui=ScriptableObject.CreateInstance<StudioWindow>();ui.ShowUtility();
        Call("ResumeAdvanced");Call("ShowDesk",18);Set("integrationPage",3);
        original=JsonUtility.ToJson(Draft.design);
        Set("brief","24 px platformer, purple moss, glowing mushrooms, animated water, random starts, rule tiles");
        Call("SubmitLocal");var first=Selected;
        Set("brief","Darker, colder, winter");Call("SubmitLocal");
        Check(Get(Selected,"parent").Equals(Get(first,"id")),"follow-up links to prior version");
        Call("AIAlternatives",3);
        Check(Get(ui,"aiPinned")!=null&&(int)Get(ui,"compareView")==2,"compare variants");
        Call("RemoveVersion",Selected);
        Check(JsonUtility.ToJson(Draft.design)==original,"draft untouched");
        cli=Environment.GetEnvironmentVariable("TILEKIN_CODEX_TEST");
        if(!File.Exists(cli)){Finish(0);return;}
        Set("aiSource",0);Set("brief","Make a 24 px platformer named Fern Hollow. Purple moss over organic root walls, golden glowing mushrooms, animated water, eight-neighbor rules, 4 frames at 6 fps, random starts, 12 percent speed variation.");
        Call("SubmitCodex",cli);deadline=EditorApplication.timeSinceStartup+250;EditorApplication.update+=Tick;
    }
    static void Tick()
    {
        try{
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException();
            if(Get(ui,"running")!=null)return;
            if((string)Get(ui,"integrationError")!="")throw new Exception((string)Get(ui,"integrationError"));
            var item=Selected;var set=(TerrainBuilder)Get(item,"set");var d=set.Design;
            Check((string)Get(item,"origin")=="Codex"&&JsonUtility.ToJson(Draft.design)==original,"real Codex preview, private draft unchanged");
            Debug.Log("RESULT "+d.title+" "+d.size+" "+d.Frames+" "+d.speedVariation+" wall "+d.Find(PartType.Wall).choice);
            if(phase++==0)
            {
                Check(d.view==Tilekin.View.Platformer&&d.size==24&&d.Frames==4&&d.fps==6&&d.speedVariation==12&&!d.syncStart&&d.HasBackground,"prompt matched");
                Set("brief","Keep everything else unchanged. Change the surface color to #50BAA0 and the frame rate to 8 fps.");
                Call("SubmitCodex",cli);return;
            }
            Check(d.fps==8&&d.Find(PartType.Surface).colors[3]==0x50BAA0&&d.HasBackground&&d.speedVariation==12,"follow-up retained settings");
            var folder=set.ExportPalette();
            Check(File.Exists(folder+"/"+Path.GetFileName(folder)+" Palette.prefab"),"native palette");
            Set("brief","Try a warmer surface");Call("SubmitCodex",cli);Call("StopCodex","Cancelled");
            Check(Get(ui,"running")==null&&item==Selected,"cancel retained version");
            Finish(0);
        }catch(Exception e){Debug.LogException(e);Finish(1);}
    }
    static void Finish(int code){EditorApplication.update-=Tick;ui.Close();EditorApplication.Exit(code);}
}
#endif
