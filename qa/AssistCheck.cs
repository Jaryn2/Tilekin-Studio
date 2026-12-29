#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Tilekin;
using Tilekin.Editor;
#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
public static class AssistCheck
{
    static StudioWindow ui;
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static object Read(string name)=>typeof(StudioWindow).GetField(name,Flags).GetValue(ui);
    static void Set(string name,object value)=>typeof(StudioWindow).GetField(name,Flags).SetValue(ui,value);
    static void Call(string name,params object[] values)=>typeof(StudioWindow).GetMethod(name,Flags).Invoke(ui,values);
    static void Check(bool ok,string name){if(!ok)throw new Exception(name+" at step "+step);}
    static void Click(int x,int y)
    {
        foreach(var e in new[]{EventType.MouseDown,EventType.MouseUp})
            ui.SendEvent(new Event{type=e,button=0,mousePosition=new Vector2(x,y),clickCount=1});
    }
    static int step,tick;
    static StudioDesign Draft=>(StudioDesign)Read("draft");
    public static void Run()
    {
        if(!File.Exists("AllowTilekinQA"))throw new Exception("Use a disposable project");
        ui=ScriptableObject.CreateInstance<StudioWindow>();ui.ShowUtility();ui.Focus();
        ui.position=new Rect(10,10,380,410);Set("uiScale",1f);Call("ResumeAdvanced");
        Draft.design=Library.Preset(0);Draft.map.Reset(0);Call("ResetPanels");
        Call("ShowDesk",18);EditorApplication.update+=Tick;
    }
    static void Tick()
    {
        try
        {
            ui.Repaint();
            if(++tick%8!=0)return;
            switch(step++)
            {
                case 0:Check((bool)Read("deskControls"),"compact controls");Click(265,284);break;
                case 1:Check(((string)Read("cue")).Contains("mushrooms"),"Forest example");Click(157,319);break;
                case 2:Check(!(bool)Read("deskControls")&&Draft.design.view==Tilekin.View.TopDown,"preview without applying");Click(293,165);break;
                case 3:Check((int)Read("compareView")==2,"split");Click(273,62);break;
                case 4:Click(55,258);break;
                case 5:Check(Read("review")!=null,"artwork checks");Click(216,150);break;
                case 6:Check((int)Read("integrationPage")==1,"Connect");Click(296,150);break;
                case 7:Check((int)Read("integrationPage")==2,"Activity");Click(134,149);break;
                case 8:Click(150,228);break;
                case 9:
                    Check((int)Read("desk")==-1&&Draft.design.view==Tilekin.View.Platformer,"apply");
                    Undo.PerformUndo();break;
                case 10:
                    Check(Draft.design.view==Tilekin.View.TopDown,"Undo");
                    Debug.Log("Compact Assist clicks passed");
                    EditorApplication.update-=Tick;ui.Close();EditorApplication.Exit(0);break;
            }
        }
        catch(Exception e){Debug.LogException(e);EditorApplication.update-=Tick;ui.Close();EditorApplication.Exit(1);}
    }
}
#endif
