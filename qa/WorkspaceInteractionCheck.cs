#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using Tilekin;
using Tilekin.Editor;
#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
public static class WorkspaceInteractionCheck
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static StudioWindow ui;
    static object Get(string name)=>typeof(StudioWindow).GetField(name,F).GetValue(ui);
    static void Set(string name,object value)=>typeof(StudioWindow).GetField(name,F).SetValue(ui,value);
    static object Call(string name,params object[] args)=>typeof(StudioWindow).GetMethod(name,F).Invoke(ui,args);
    static bool Connected=>(bool)typeof(StudioWindow).GetProperty("Connected",F).GetValue(ui);
    static int frames,step;
    static bool oldMode;
    static EnterPlayModeOptions prior;
    static string before;
    static void Check(bool ok,string name)
    {
        if(!ok)throw new Exception("Step "+step+" "+name);
        Debug.Log("UI RC PASS "+name);
    }
    static void Click(int x,int y)
    {
        foreach(var t in new[]{EventType.MouseDown,EventType.MouseUp})
            ui.SendEvent(new Event{type=t,button=0,mousePosition=new Vector2(x,y),clickCount=1});
    }
    public static void Run()
    {
        if(!File.Exists("AllowTilekinQA"))throw new Exception();
        ui=ScriptableObject.CreateInstance<StudioWindow>();ui.ShowUtility();StudioWindow.OpenAI();ui.Focus();
        ui.position=new Rect(20,20,380,410);Set("uiScale",1f);
        before=JsonUtility.ToJson(((StudioDesign)Get("draft")).design);
        EditorApplication.update+=Tick;
    }
    static void Tick()
    {
        try{
            ui.Repaint();if(++frames%8!=0)return;
            switch(step++){
                case 0:Debug.Log("Window "+ui.position+" footer "+typeof(StudioWindow).GetProperty("PromptFooter",F).GetValue(ui));Check((int)Get("integrationPage")==3&&(bool)Get("deskControls"),"menu and compact controls");Click(170,370);break;
                case 1:Check((string)Get("integrationError")!="","empty prompt feedback");Set("brief","24 px platformer, purple moss, roots, glowing mushrooms, animated water");Click(170,370);break;
                case 2:Check(!(bool)Get("deskControls")&&Get("afterArt")!=null,"sticky action and compact preview");Click(288,166);break;
                case 3:Check((int)Get("compareView")==2,"split compare");Click(268,68);break;
                case 4:Check((bool)Get("deskControls"),"return to controls");Set("brief","Cooler, winter");Click(165,370);break;
                case 5:Check(Get("aiPinned")!=null,"previous version as baseline");ui.position=new Rect(30,30,1140,745);break;
                case 6:Check(before==JsonUtility.ToJson(((StudioDesign)Get("draft")).design),"preview preserved draft");
                    Check(((Texture2D[])Get("versionArt"))[1],"rendered thumbnails");
                    Set("apiPort",int.Parse(Environment.GetEnvironmentVariable("TILEKIN_TEST_PORT")));
                    Call("ConnectLocal");Check(Connected,"session started");
                    var con=Get("connection");
                    con.GetType().GetField("expires",F).SetValue(con,EditorApplication.timeSinceStartup-1);break;
                case 7:Check(!Connected,"forced session expiry");Call("ConnectLocal");Check(Connected,"same-port reconnect");
                    EditorApplication.update-=Tick;oldMode=EditorSettings.enterPlayModeOptionsEnabled;prior=EditorSettings.enterPlayModeOptions;
                    EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
                    EditorApplication.playModeStateChanged+=Play;
                    EditorApplication.delayCall+=EditorApplication.EnterPlaymode;break;
            }
        }catch(Exception ex){Debug.LogException(ex);EditorApplication.Exit(1);}
    }
    static void Play(PlayModeStateChange state)
    {
        try{
            if(state==PlayModeStateChange.EnteredPlayMode){Check(!Connected,"Play Mode revocation");EditorApplication.ExitPlaymode();}
            if(state==PlayModeStateChange.EnteredEditMode)
            {
                EditorSettings.enterPlayModeOptions=prior;EditorSettings.enterPlayModeOptionsEnabled=oldMode;
                EditorApplication.playModeStateChanged-=Play;Check(!Connected,"no implicit access on return");
                ui.Close();EditorApplication.Exit(0);
            }
        }catch(Exception ex){Debug.LogException(ex);EditorApplication.Exit(1);}
    }
}
#endif
