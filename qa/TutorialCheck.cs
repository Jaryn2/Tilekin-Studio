#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using Tilekin;
using Tilekin.Editor;
using UnityEditor;
using UnityEngine;

// Run with -executeMethod TutorialCheck.Run in a disposable GUI project.
// The check clicks the real controls and writes an Advanced draft.
#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
public static class TutorialCheck
{
    const BindingFlags Fields=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static StudioWindow studio;
    static int tick,course,step,phase;
    static string original;
    static readonly int[] Counts={0,5,7,6};
    static StudioDesign Draft=>(StudioDesign)Read("draft");
    static void Picker()=>typeof(StudioWindow).GetMethod("BeginLesson",Fields).Invoke(studio,null);
    static string Snapshot()=>JsonUtility.ToJson(Draft.design)+JsonUtility.ToJson(Draft.map);
    static void Practice()
    {
        switch(phase)
        {
            case 0:
                Expect(-1);
                Picker();phase++;break;
            case 1:
                Click(course==1?550:course==2?861:240,course==3?443:130);phase++;break;
            case 2:
                if((int)Read("pendingPractice")!=course)throw new Exception("Wrong practice set");
                Click(652,405);phase++;break;
            case 3:
                Expect(step,true);
                var r=(Rect)Read("lessonSpot");
                float x=r.center.x,y=r.center.y;
                if(step==11||step==13){x=r.x+r.width*.84f;y=r.y+r.height*.24f;}
                if(step==14||step==35){x=r.x+r.width*.04f;y=r.y+r.height*.055f;}
                if(step==20||step==24)x=r.x+128;
                if(step==22||step==23||step==25)x=r.x+r.width*.69f;
                Click(x,y);phase++;break;
            case 4:
                Expect(step,true,true);
                Click(1019,30);
                if(++step%10<Counts[course])phase=3;
                else if(++course<=3){step=course*10;phase=0;}
                else phase=5;
                break;
            case 5:
                Expect(-1);Picker();phase++;break;
            case 6:
                Click(544,677);phase++;break;
            case 7:
                if((bool)Read("choosingLesson"))throw new Exception("Restore button was missed");
                if(Snapshot()!=original)throw new Exception("Pre-tutorial draft did not restore");
                Debug.Log("Tutorial navigation passed, including all practice steps and draft restoration");
                EditorApplication.update-=Tick;studio.Close();EditorApplication.Exit(0);break;
        }
    }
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
        Draft.design=Library.Preset(4);Draft.design.title="Original custom terrain";
        Draft.map.Reset(0);Draft.map.paint[0]=true;Set("hasDraft",true);
        original=Snapshot();tick=0;EditorApplication.update+=Tick;
    }
    static void Tick()
    {
        try
        {
            studio.Repaint();
            if(++tick%7!=0)return;
            int stage=tick/7;
            if(stage==2){Click(300,130);return;}
            if(stage>16){Practice();return;}
            switch(stage==1?1:stage-1)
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
                    studio.position=new Rect(40,40,1100,710);
                    phase=0;course=1;step=10;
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
