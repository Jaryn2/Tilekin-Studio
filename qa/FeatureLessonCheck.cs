#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Tilekin;
using Tilekin.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

// Run only in a disposable project. Exercises real inputs and writes a new palette.
#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
public static class FeatureLessonCheck
{
    const BindingFlags Fields=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static StudioWindow studio;
    static int tick,course,step,phase,errors,sequence;
    // Use the finished platformer as input to the Unity palette tutorial.
    static readonly int[] Order={4,5,16,6,7,8,9,10,11,12,13,14,15,17,18,19,20,21,22,23};
    static bool compact;
    static string original;
    static readonly int[] Counts={6,6,3,4,4,3,4,4,4,3,3,3,4,3,4,4,4,4,4,3};
    static readonly int[] Checks={44,55,73,81,83,110,121,140,170,171,172};
    static readonly int[] Sliders={41,42,43,52,53,54,60,61,62,70,71,72,90,91,92,100,101,102,103,111,112,113,120,122,123,141,142,201,202,203,211,212,213};
    static object Read(string name)=>typeof(StudioWindow).GetField(name,Fields).GetValue(studio);
    static void Set(string name,object value)=>typeof(StudioWindow).GetField(name,Fields).SetValue(studio,value);
    static void Call(string name,params object[] args)=>typeof(StudioWindow).GetMethod(name,Fields).Invoke(studio,args);
    static void Pointer(EventType kind,float x,float y,int button=0)=>
        studio.SendEvent(new Event{type=kind,mousePosition=new Vector2(x,y),button=button,clickCount=1});
    static void Click(float x,float y){Pointer(EventType.MouseDown,x,y);Pointer(EventType.MouseUp,x,y);}
    static string Snapshot()=>JsonUtility.ToJson(((StudioDesign)Read("draft")).design);
    static void Act(Rect r)
    {
        if(step==190||step==191)
        {
            foreach(var kind in new[]{EventType.KeyDown,EventType.KeyUp})
                studio.SendEvent(new Event{type=kind,keyCode=step==190?KeyCode.D:KeyCode.Space});
            return;
        }
        if(step==181||step==183)
        {
            float y=r.y+r.height*.05f;
            Pointer(EventType.MouseDown,r.x+r.width*.04f,y);
            Pointer(EventType.MouseDrag,r.center.x,y+r.height*.16f);
            Pointer(EventType.MouseUp,r.center.x,y+r.height*.16f);
            return;
        }
        float x=r.center.x;
        if(Checks.Contains(step))x=r.x+Mathf.Clamp(((Rect)Read("lessonClip")).width*.31f,108,145)+7;
        if(Sliders.Contains(step))x=r.x+r.width*.69f;
        Click(x,r.center.y);
    }
    static void CheckPalette()
    {
        string path=(string)Read("practicePalette");
        if(string.IsNullOrEmpty(path)||!path.StartsWith("Assets/Tilekin Exports/")||
           !AssetDatabase.LoadAllAssetsAtPath(path).OfType<GridPalette>().Any())throw new Exception("Palette missing");
        var map=AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentInChildren<Tilemap>();
        if(!(map.GetTile(Vector3Int.zero) is TerrainBrush brush)||!(map.GetTile(new Vector3Int(2,0)) is TilekinRuleTile rule)||rule.source!=brush)
            throw new Exception("Missing brushes");
        if(brush.profile.design.view!=Tilekin.View.Platformer||!brush.Options.platform.oneWay||brush.Options.platform.roots==0)
            throw new Exception("Platformer settings were lost");
        if(original!=Snapshot())throw new Exception("Export modified design");
        Debug.Log("Verified Unity Tile Palette and unchanged draft at "+path);
    }
    public static void Run()
    {
        if(!File.Exists("AllowTilekinQA"))throw new Exception("Use a marked disposable project.");
        compact=Environment.GetCommandLineArgs().Contains("-compactLessons");
        studio=ScriptableObject.CreateInstance<StudioWindow>();
        studio.ShowUtility();studio.Focus();
        studio.position=compact?new Rect(40,40,380,465):new Rect(40,40,1100,710);
        Set("uiScale",1f);Set("hasDraft",true);course=4;
        EditorApplication.update+=Tick;
    }
    static void Tick()
    {
        try
        {
            studio.Repaint();
            if(++tick%7!=0)return;
            switch(phase)
            {
                case 0:
                    step=10*course;
                    if(course==16)
                    {
                        original=Snapshot();Call("BeginLesson");phase=4;break;
                    }
                    Call("StartLesson",course);phase++;break;
                case 1:
                    if((int)Read("lesson")!=step)throw new Exception("Unexpected navigation "+step);
                    if((bool)Read("lessonDone"))throw new Exception("Premature completion "+step);
                    if((bool)Read("lessonVisible"))Act((Rect)Read("lessonSpot"));
                    phase++;break;
                case 2:
                    if(!(bool)Read("lessonDone"))
                    {
                        Debug.LogError("FAILED "+step+" spot "+Read("lessonSpot")+" raw "+Read("lessonTarget")+" clip "+Read("lessonClip"));
                        errors++;
                    }
                    else if(step==163)CheckPalette();
                    if(compact)Click(315,79);else Click(1019,30);
                    if(++step%10<Counts[course-4])phase=1;
                    else if(++sequence<Order.Length){course=Order[sequence];phase=0;}
                    else phase=3;
                    break;
                case 4:
                    Click(compact?325:920,68);phase++;break;
                case 5:
                    Click(compact?166:241,190);phase=1;break;
                case 3:
                    if((int)Read("lesson")!=-1)throw new Exception("Finish failed");
                    Debug.Log("Finished "+Counts.Sum()+" feature steps with "+errors+" errors");
                    EditorApplication.update-=Tick;studio.Close();EditorApplication.Exit(errors==0?0:1);break;
            }
        }
        catch(Exception error)
        {
            EditorApplication.update-=Tick;Debug.LogException(error);EditorApplication.Exit(1);
        }
    }
}
#endif
