#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using Tilekin.Editor;
using UnityEditor;
using UnityEngine;

// Run with -executeMethod TutorialCheck.Run in a disposable GUI project.
// The check clicks the real controls and writes an Advanced draft.
public static class TutorialCheck
{
    const BindingFlags Fields=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static StudioWindow studio;
    static int tick;
    static object Read(string name)=>typeof(StudioWindow).GetField(name,Fields).GetValue(studio);
    static void Set(string name,object value)=>typeof(StudioWindow).GetField(name,Fields).SetValue(studio,value);
    static void Click(float x,float y)
    {
        foreach(var kind in new[]{EventType.MouseDown,EventType.MouseUp})
            studio.SendEvent(new Event{type=kind,mousePosition=new Vector2(x,y),button=0,clickCount=1});
    }
    static void Expect(int step,bool visible=false,bool done=false)
    {
        if((int)Read("lesson")!=step||step>=0&&((bool)Read("lessonVisible")!=visible||(bool)Read("lessonDone")!=done))
            throw new Exception("Unexpected tutorial state at tick "+tick+" during step "+step);
    }
    public static void Run()
    {
        if(!File.Exists("AllowTilekinQA"))throw new Exception("Use a marked disposable project.");
        studio=ScriptableObject.CreateInstance<StudioWindow>();
        studio.ShowUtility();studio.Focus();
        studio.position=new Rect(40,40,1100,710);
        Set("uiScale",1f);Set("welcome",true);Set("home",true);Set("classicMode",false);
        tick=0;EditorApplication.update+=Tick;
    }
    static void Tick()
    {
        try
        {
            studio.Repaint();
            if(++tick%10!=0)return;
            switch(tick/10)
            {
                case 1:Click(840,105);break; // Home welcome strip
                case 2:Expect(0,true);Click(1019,30);break; // Skip
                case 3:Expect(1,true);Click(870,30);break; // Back
                case 4:Expect(0,true);Click(120,143);break; // Collapse starting sets
                case 5:Expect(0);Click(946,30);break; // Show me
                case 6:Expect(0,true);Click(1019,30);break;
                case 7:Expect(1,true);Click(1019,30);break;
                case 8:Expect(2,true);studio.position=new Rect(40,40,380,420);break;
                case 9:Expect(2,true);Click(90,192);break; // Preview hides the controls
                case 10:Expect(2);Click(204,79);break;
                case 11:Expect(2,true);Click(315,79);break;
                case 12:Expect(3,true);Click(315,79);break;
                case 13:
                    Expect(4,true);
                    var target=(Rect)Read("lessonSpot");
                    Click(target.center.x,target.center.y);
                    break;
                case 14:Expect(4,true,true);Click(315,79);break;
                case 15:
                    Expect(-1);
                    if((int)Read("exportView")!=1)throw new Exception("Palette preview closed");
                    Debug.Log("Tutorial navigation passed");
                    EditorApplication.update-=Tick;studio.Close();EditorApplication.Exit(0);
                    break;
            }
        }
        catch(Exception error)
        {
            EditorApplication.update-=Tick;Debug.LogException(error);EditorApplication.Exit(1);
        }
    }
}
#endif
