#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Diagnostics;
using UnityEditor;
using UnityEngine;
using Tilekin;
using Tilekin.Editor;
using Debug=UnityEngine.Debug;
using Object=UnityEngine.Object;

#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
public static class IntegrationCheck
{
    static StudioWindow ui;
    static object session;
    static Process client;
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static object Call(object target,string name,params object[] args)=>target.GetType().GetMethod(name,F).Invoke(target,args);
    static object Get(object target,string name)=>target.GetType().GetField(name,F).GetValue(target);
    static void Set(object target,string name,object value)=>target.GetType().GetField(name,F).SetValue(target,value);
    static void Assert(bool condition,string label)
    {
        if(!condition)throw new Exception(label);
        Debug.Log("INTEGRATION OK "+label);
    }
    static string stage,original;
    static double deadline;
    static StudioDesign Draft=>(StudioDesign)Get(ui,"draft");
    static string Snapshot()=>JsonUtility.ToJson(Draft.design)+JsonUtility.ToJson(Draft.map);
    public static void Run()
    {
        if(!File.Exists("AllowTilekinQA"))throw new Exception("Use a disposable test project.");
        var python=Environment.GetEnvironmentVariable("TILEKIN_PYTHON");
        var check=Environment.GetEnvironmentVariable("TILEKIN_CHECK");
        if(!File.Exists(python)||!File.Exists(check))throw new Exception("Specify absolute Python and check script paths.");
        ui=ScriptableObject.CreateInstance<StudioWindow>();
        ui.ShowUtility();ui.position=new Rect(20,20,1100,710);
        Call(ui,"ResumeAdvanced");
        Draft.design=Library.Preset(0);Draft.map.Reset(0);Draft.design.title="Secret project";
        Call(ui,"ResetPanels");Call(ui,"ShowDesk",18);
        original=Snapshot();session=Get(ui,"hub");
        var builder=TerrainBuilder.Create(TerrainKind.Platformer,1).Named("API ground").Material("Grass")
            .Size(32).Rules(true,RuleLayout.FourSides).Animation(4,6,true,15).Grade(6,2,-3);
        Assert(builder.Design.view==Tilekin.View.Platformer&&builder.Design.size==32&&builder.Design.speedVariation==15,"builder settings");
        var fall=builder.Seasonal(Season.Autumn);
        Assert(fall.Design.hue!=builder.Design.hue&&fall.PreviewPng().Length>100&&builder.SheetPng().Length>100,"season and PNG");
        var sample=builder.Generate();
        var clone=TerrainBuilder.FromDesign(sample).Style("Woodcut");
        Object.DestroyImmediate(sample);
        Assert(clone.Design.look.layers.Count>0&&builder.Design.look.layers.Count==0,"independent design and art direction");
        var png=TilesetExport.Texture(new Loom(builder.Design).Tile(46,0),32);
        File.WriteAllBytes("Temp/source.png",png.EncodeToPNG());Object.DestroyImmediate(png);
        var one=TerrainBuilder.FromPng("Temp/source.png",16);
        Assert(one.Design.single.enabled&&one.Design.Find(PartType.Surface).colors.Length==6&&one.PreviewPng().Length>100,"one tile import");
        var batch=TerrainBuilder.ExportBatch(new[]{builder,fall});
        Assert(batch.Distinct().Count()==2&&batch.All(path=>File.Exists(path+"/"+Path.GetFileName(path)+" Palette.prefab")),"batch palettes");
        builder.Design.Find(PartType.Surface).locked=true;
        bool blocked=false;
        try{builder.Material("Snow");}catch(InvalidOperationException){blocked=true;}
        Assert(blocked,"lock respected");
        var port=int.Parse(Environment.GetEnvironmentVariable("TILEKIN_TEST_PORT"));
        Set(ui,"apiPort",port);
        Call(ui,"ConnectLocal");
        object privateItem=Call(session,"Add",one,"Private",false);
        var config=(string)Call(ui,"ClientConfig");
        stage="Temp/BridgeTest"+Guid.NewGuid().ToString("N");
        client=Process.Start(new ProcessStartInfo(python,"-I \""+check+"\" "+stage){
            UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true});
        client.StandardInput.WriteLine(Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes((string)Call(ui,"CodexConfig"))));
        client.StandardInput.WriteLine(config);client.StandardInput.Close();
        deadline=EditorApplication.timeSinceStartup+120;
        EditorApplication.update+=Tick;
    }
    static void Tick()
    {
        try
        {
            if(File.Exists(stage+".permit"))
            {
                File.Delete(stage+".permit");
                Set(session,"allowSuggestions",true);Set(session,"allowExports",true);
                File.WriteAllText(stage+".ready","ok");
            }
            foreach(var action in new[]{"decline","approve"})
            {
                if(!File.Exists(stage+"."+action))continue;
                File.Delete(stage+"."+action);
                Assert(Snapshot()==original,"client leaves draft intact");
                Call(session,"Decide",action=="approve");
                File.WriteAllText(stage+"."+action+"d","ok");
            }
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException();
            if(!client.HasExited)return;
            string result=client.StandardOutput.ReadToEnd();
            string errors=client.StandardError.ReadToEnd();
            if(client.ExitCode!=0)throw new Exception(errors+" "+result);
            Debug.Log(result);
            Assert(Snapshot()==original,"original after export");
            var entries=(System.Collections.IList)Get(session,"items");
            Set(session,"selected",entries[1]);
            Call(ui,"ApplyCopy");
            Assert(Draft.design.view==Tilekin.View.Platformer&&Draft.design.size==24,"apply proposal");
            Undo.FlushUndoRecordObjects();Undo.PerformUndo();
            Assert(Snapshot()==original,"undo restores original");
            Call(ui,"ReleaseIntegration");
            Assert(!(bool)ui.GetType().GetProperty("Connected",F).GetValue(ui)&&
                entries.Cast<object>().All(e=>!(bool)Get(e,"shared")),"stop revokes sharing");
            Debug.Log("INTEGRATIONS PASSED");
            Exit(0);
        }
        catch(Exception ex){Debug.LogException(ex);Exit(1);}
    }
    static void Exit(int code)
    {
        EditorApplication.update-=Tick;
        if(!client.HasExited)client.Kill();
        client.Dispose();ui.Close();EditorApplication.Exit(code);
    }
}
#endif
