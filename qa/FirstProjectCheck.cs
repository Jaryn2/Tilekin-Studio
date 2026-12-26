#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using Tilekin;
using Tilekin.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

// Drive the actual IMGUI controls at the compact dock width in a marked throwaway project.
#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
public static class FirstProjectCheck
{
    const BindingFlags Fields=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static StudioWindow ui;
    static int tick,phase;
    static object Get(string name)=>typeof(StudioWindow).GetField(name,Fields).GetValue(ui);
    static void Set(string name,object value)=>typeof(StudioWindow).GetField(name,Fields).SetValue(ui,value);
    static void Click(int x,int y)
    {
        foreach(var kind in new[]{EventType.MouseDown,EventType.MouseUp})
            ui.SendEvent(new Event{type=kind,mousePosition=new Vector2(x,y),button=0,clickCount=1});
    }
    static void Expect(string name,object value)
    {
        if(!Equals(Get(name),value))throw new Exception($"First project step {phase}: expected {name}={value}, found {Get(name)}");
    }
    public static void Run()
    {
        if(!File.Exists("AllowTilekinQA"))throw new Exception("Use a disposable project");
        ui=ScriptableObject.CreateInstance<StudioWindow>();ui.ShowUtility();ui.Focus();
        ui.position=new Rect(30,40,380,410);
        Set("home",true);Set("classicMode",false);Set("hasDraft",false);Set("welcome",true);
        Set("desk",-1);Set("uiScale",1.5f);Set("choosingLesson",false);
        EditorApplication.update+=Tick;
    }
    static void Tick()
    {
        try
        {
            ui.Repaint();
            if(++tick%10!=0)return;
            switch(phase++)
            {
                case 0:Click(120,174);break;
                case 1:Expect("desk",13);Expect("deskControls",true);Click(100,265);break;
                case 2:Expect("gameKind",2);Click(195,380);break;
                case 3:Expect("startStep",1);Click(200,380);break;
                case 4:Expect("startStep",2);Click(44,380);break;
                case 5:Expect("startStep",1);Click(195,380);break;
                case 6:Expect("startStep",2);Expect("hasDraft",false);Click(220,380);break;
                case 7:Expect("assistantStep",0);Expect("destination",0);Expect("standard",false);Click(190,380);break;
                case 8:Expect("assistantStep",1);Click(52,380);break;
                case 9:Expect("assistantStep",0);Click(195,380);break;
                case 10:case 11:case 12:case 13:case 14:
                    Expect("assistantStep",phase-10);Click(195,380);break;
                case 15:
                    Expect("assistantStep",6);
                    var path=(string)Get("completedPalette");
                    var map=AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentInChildren<Tilemap>();
                    if(!(map.GetTile(Vector3Int.zero) is TerrainBrush brush)||brush.profile.design.view!=Tilekin.View.Platformer||
                       !(map.GetTile(new Vector3Int(2,0)) is TilekinRuleTile rule)||rule.source!=brush)
                        throw new Exception("First palette is missing the platformer brush or its Rule Tile");
                    Debug.Log("First project passed from Home through platformer setup to "+path);
                    EditorApplication.update-=Tick;ui.Close();EditorApplication.Exit(0);break;
            }
        }
        catch(Exception e){EditorApplication.update-=Tick;Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
#endif
