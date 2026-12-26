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
public static class StudioPolishCheck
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
                    Call("StartLesson",4);Call("StopLesson",false);
                    Call("PinDesign",Draft.design,"Before");Call("RenderComparison");
                    Check((int)Read("deltaCount")==0,"identical designs");
                    Call("ApplyCombo",0);break;
                case 2:
                    Check((int)Read("deltaCount")>0,"changed pixel count");
                    Set("compareMode",2);Set("compareCollision",true);Set("compareRepeat",true);
                    Set("compareScene",4);Call("FreeCompare");break;
                case 3:
                    var json=JsonUtility.ToJson(Draft.design);
                    int n=0;
                    var pages=(string[])Read("IndexText");
                    for(int i=0;i<pages.Length;i++)foreach(var key in pages[i].Split('|'))
                    {
                        try{Call("RangeExample",i+"/"+key);}
                        catch(Exception err){throw new Exception("Example failed on "+i+"/"+key,err);}
                        n++;
                    }
                    Check(json==JsonUtility.ToJson(Draft.design),n+" setting examples preserve the design");
                    Call("ShowDesk",11);break;
                case 4:
                    Call("ShowDesk",12);
                    Check(((IList)Read("helpArticles")).Count>20,"offline documentation");
                    Check((bool)Call("LaterVersion","v8.0.0-beta.10","8.0.0-beta.9")&&!(bool)Call("LaterVersion","v7.0.0","8.0.0-beta.1"),"version ordering");
                    Call("InstallExamples","Assets",5);break;
                case 5:
                    Call("StartLesson",13);Call("StopLesson",false);
                    var pixels=((Bitmap)Read("canvas")).pixels.ToArray();
                    var bundle=(string)Call("PortableJson");
                    Call("ResetPanels");Call("ReadPortable",bundle);
                    Check(pixels.SequenceEqual(((Bitmap)Read("canvas")).pixels),"portable artwork");
                    Call("StartLesson",5);Call("VisitLesson",2);Call("SaveLessonResume");Call("StopLesson",false);
                    Draft.design.title="Test";Call("ResumeLesson");
                    Check((int)Read("lesson")==52&&Draft.design.title!="Test","lesson resume");Call("StopLesson",false);
                    Call("BackToDesign");Call("GoTab",3);Call("LoadTile");Call("DetachPixels");break;
                case 6:
                    Check((EditorWindow)Read("pixelWindow"),"detached canvas");
                    Call("ClosePixels");Call("StartAssistant");Set("destination",0);Set("standard",false);
                    Set("outputFolder","Assets");Set("folderPattern","");Set("namePattern","Assistant check");break;
                case 7:
                    var profile=Call("CaptureProfile");Set("destination",3);Call("RestoreProfile",profile);
                    Check((int)Read("destination")==0,"export preset round trip");
                    var before=Directory.GetDirectories("Assets").OrderBy(x=>x).ToArray();
                    var method=typeof(TilesetExport).GetMethod("BuildChecked",F);
                    Action<float,string> cancel=(f,s)=>{if(f>=.6f)throw new OperationCanceledException();};
                    bool canceled=false;
                    try{method.Invoke(null,new object[]{Draft,"Assets",null,null,cancel});}
                    catch(TargetInvocationException ex)when(ex.InnerException is OperationCanceledException){canceled=true;}
                    Check(canceled&&before.SequenceEqual(Directory.GetDirectories("Assets").OrderBy(x=>x)),"canceled build cleans up");
                    Call("GoAssistant",2);break;
                case 8:Call("GoAssistant",3);break;
                case 9:Call("GoAssistant",4);break;
                case 10:Call("ExecuteAssistant");break;
                case 11:
                    string path=(string)Read("completedPalette");
                    Check((int)Read("assistantStep")==6&&AssetDatabase.LoadAssetAtPath<GameObject>(path),"assistant builds a palette");
                    Call("StartAssistant");Set("destination",1);Set("paletteTarget",path);Call("ExecuteAssistant");
                    Check((string)Read("completedPalette")==path,"assistant appends to selected palette");
                    Call("ShowDesk",5);break;
                case 12:
                    Call("ReleasePreviews");EditorApplication.update-=Tick;ui.Close();EditorApplication.Exit(0);break;
            }
        }
        catch(Exception e){EditorApplication.update-=Tick;Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
#endif
