#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections;
using UnityEditor;
using UnityEngine;
using Tilekin;
using Tilekin.Editor;

// Only run in a marked, disposable project. Creates design and palette assets.
#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
public static class LaunchCheck
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Public;
    static StudioWindow ui;
    static object Read(string field)=>typeof(StudioWindow).GetField(field,F).GetValue(ui);
    static void Set(string field,object value)=>typeof(StudioWindow).GetField(field,F).SetValue(ui,value);
    static object Call(string name,params object[] args)=>typeof(StudioWindow).GetMethod(name,F).Invoke(ui,args);
    static StudioDesign Draft=>(StudioDesign)Read("draft");
    static void Check(bool ok,string test)
    {
        if(!ok)throw new Exception(test);
        Debug.Log("STUDIO PASS "+test);
    }
    static int tick;
    public static void Run()
    {
        if(!File.Exists("AllowTilekinQA"))throw new Exception("Use a disposable project.");
        ui=ScriptableObject.CreateInstance<StudioWindow>();ui.ShowUtility();ui.Focus();ui.position=new Rect(35,45,1150,745);
        EditorApplication.update+=Tick;
    }
    static void Tick()
    {
        try
        {
            ui.Repaint();if(++tick%6!=0)return;
            switch(tick/6)
            {

                case 1:
                    Check(!(bool)Call("ReleaseAllowed","v9.0.0-beta.1",true,false)&&(bool)Call("ReleaseAllowed","v9.0.0-beta.1",true,true),"release channel");
                    Call("ShowDesk",13);Set("gameKind",2);Call("RefreshStarter");Set("hasDraft",false);Call("StartFromExample",false);
                    Check(Draft.design.view==View.Platformer,"starter");
                    Call("ShowDesk",14);break;
                case 2:
                    var layer=Draft.design.parts[1];layer.protectedSettings=2;
                    int seed=layer.seed;Call("SaveBranch");Call("ShuffleWithLocks",-1);
                    Check(layer.seed==seed,"protected seed");
                    layer.seed=13;Set("active",1);Set("branchSlot",0);Set("restoreField",1);Call("RestoreValue");
                    Check(layer.seed==seed,"restore single value");
                    Call("ShowDesk",15);Set("externalSheet",true);Set("qualityGap",0);Call("ScanDesign");
                    Check(((IList)Read("findings")).Count>0,"sheet check");
                    Call("FixFinding",4);Check((int)Read("qualityGap")==2,"fix spacing");
                    break;
                case 3:
                    Call("ShowDesk",16);
                    var pack=Read("styles");string json=JsonUtility.ToJson(pack);
                    File.WriteAllText("Test.tilekinstyles",json);
                    Call("ReadStyles","Test.tilekinstyles",false);
                    Check(((IList)pack.GetType().GetField("entries").GetValue(pack)).Count==12,"style pack import");
                    Check(((Blueprint)Call("Styled",Draft.design,0)).view==View.Platformer,"style preserves projection");
                    break;
                case 4:
                    Call("ShowDesk",17);Call("BenchmarkTiles");Debug.Log("BENCHMARK "+Read("timingReport"));
                    Call("ShowDesk",7);Call("GenerateRun");break;
                case 5:
                    Draft.design=Library.Preset(0);Draft.design.title="No runtime";Draft.design.animate=true;
                    Call("ResetPanels");Call("StartAssistant");Set("destination",0);Set("standard",true);
                    Set("outputFolder","Assets");Set("namePattern","{name}");Set("folderPattern","");Set("staticBake",false);
                    Call("ExecuteAssistant");
                    string folder=(string)Read("completedFolder");
                    Check(File.Exists(folder+"/Dependencies.txt"),"standard export");
                    Debug.Log("STANDARD_FOLDER "+folder);
                    string still=TilesetExport.StandardBuild(Draft,"Assets",SheetLayout.Compact,true);
                    Debug.Log("STATIC_FOLDER "+still);
                    Check(!AssetDatabase.FindAssets("t:AnimatedTile",new[]{still}).Any(),"static bake");break;
                case 6:
                    var dir=TilesetExport.StudioBuild(Draft,"Assets");
                    string prefix=dir+"/"+Path.GetFileName(dir);
                    var original=File.ReadAllBytes(prefix+".png");
                    var brush=AssetDatabase.LoadAssetAtPath<TerrainBrush>(prefix+" Brush.asset");
                    Draft.design.brightness=15;
                    var backup=TilesetExport.UpdateSet(Draft,brush,true);
                    Check(!original.SequenceEqual(File.ReadAllBytes(prefix+".png")),"changed export");
                    Call("RestoreExport",backup);
                    Check(original.SequenceEqual(File.ReadAllBytes(prefix+".png")),"restored original PNG");
                    Call("ScanImpact");Check(((string[])Read("impact")).Any(t=>t.StartsWith(dir+"/")),"removal scan");
                    ui.position=new Rect(25,40,385,475);Call("ShowDesk",13);Set("deskControls",true);break;
                case 7:Call("ShowDesk",15);break;
                case 8:Call("ShowDesk",16);break;
                case 9:Call("ShowDesk",17);break;
                case 10:
                    Call("ReleasePreviews");EditorApplication.update-=Tick;ui.Close();EditorApplication.Exit(0);break;
            }
        }
        catch(Exception e){EditorApplication.update-=Tick;Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
#endif
