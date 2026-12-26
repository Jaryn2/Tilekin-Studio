using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Tilekin.Editor.TilesetExport;
namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        const int Playtest=7,Showcase=8,Finder=9;
        int accessibility,performance,layoutSlot,commandRow;
        bool reduceMotion,focusFind,welcome;
        string findQuery="";
        readonly string[] extraBindings={"All tiles","Timeline","Map","Rules","Export","Projects","Settings","Playtest","Examples","Find a command"};
        void LoadOptions()
        {
            accessibility=EditorPrefs.GetInt(Pref("contrast"));
            performance=EditorPrefs.GetInt(Pref("performance"),1);
            reduceMotion=EditorPrefs.GetBool(Pref("reduce"));
            welcome=!EditorPrefs.GetBool(Pref("onboarded"));
        }
        void AccessColors()
        {
            if(accessibility==1){Aqua=ColorOf(bright?0x00577d:0x66d4ff);Honey=ColorOf(bright?0x843f00:0xffbc60);Selected=ColorOf(bright?0xc6ddf3:0x194665);}
            if(accessibility==2)
            {
                Back=Panel=ColorOf(bright?0xffffff:0x060708);
                Chalk=Faint=Rule=ColorOf(bright?0x000000:0xffffff);
                Aqua=Honey=ColorOf(bright?0x002e97:0xffed85);
                Selected=Jade=ColorOf(bright?0xffed85:0x123981);
            }
        }
        void ExtraOptions()
        {
            Title("Workspace");
            int level=easy?0:hideExamples?2:1;
            int next=Choose("Experience",level,new[]{"Beginner","Intermediate","Expert"});
            if(next!=level)
            {
                easy=next==0;hideExamples=next==2;navMode=next==2?1:0;
                EditorPrefs.SetBool(Pref("easy"),easy);EditorPrefs.SetBool(Pref("expert"),hideExamples);
                EditorPrefs.SetInt(LayoutPref,navMode);
            }
            Note(next==0?"Start in Guided with step-by-step controls.":next==1?"See setting previews as you work.":"Start with compact controls and hidden tips.");
            layoutSlot=Choose("Saved layout",layoutSlot,new[]{"Drawing","Map editing","Presentation"});
            string key=Pref("slot"+layoutSlot);
            Row();
            if(Btn("Save layout"))EditorPrefs.SetString(key,JsonUtility.ToJson(new LayoutRecord{left=editorSplit,right=divider,zoom=uiScale,nav=navMode,hide=hideExamples,fold=foldShelf}));
            bool reset=Btn("Reset");
            if(reset)EditorPrefs.DeleteKey(key);
            if(Btn("Apply")||reset)
                {
                    var s=EditorPrefs.HasKey(key)?JsonUtility.FromJson<LayoutRecord>(EditorPrefs.GetString(key)):
                        new LayoutRecord{left=new[]{.52f,.63f,.72f}[layoutSlot],right=new[]{.48f,.63f,.72f}[layoutSlot],zoom=new[]{1f,.9f,1.15f}[layoutSlot]};
                    editorSplit=s.left;divider=s.right;uiScale=s.zoom;navMode=s.nav;hideExamples=s.hide;foldShelf=s.fold;
                    EditorPrefs.SetFloat(Pref("split"),editorSplit);EditorPrefs.SetFloat(Pref("deskSplit"),divider);
                    EditorPrefs.SetFloat(Pref("zoom"),uiScale);EditorPrefs.SetInt(LayoutPref,navMode);
                    GUIUtility.ExitGUI();
                }
            End();
            int mode=Choose("Color cues",accessibility,new[]{"Accent","Blue and amber","High contrast"});
            if(mode!=accessibility){accessibility=mode;EditorPrefs.SetInt(Pref("contrast"),mode);Theme();}
            bool reduce=Toggle("Reduce motion",reduceMotion);
            if(reduce!=reduceMotion){reduceMotion=reduce;EditorPrefs.SetBool(Pref("reduce"),reduce);if(reduce)paused=true;}
            int speed=Choose("Preview budget",performance,new[]{"Economy · 12 Hz","Balanced · 30 Hz","Smooth · 60 Hz"});
            if(speed!=performance){performance=speed;EditorPrefs.SetInt(Pref("performance"),speed);}
            Health();
        }
        [Serializable] class LayoutRecord{public float left,right,zoom;public int nav;public bool hide,fold;}
        void DismissWelcome(){welcome=false;EditorPrefs.SetBool(Pref("onboarded"),true);}
        void WelcomeBar(float x,float y,float w)
        {
            var r=new Rect(x,y,w,44);
            PaintBox(r,Selected,Rule);
            if(w>655)Label(new Rect(x+12,y,w-326,44),"New to Tilekin? Choose a lesson or explore a sample.",13,Chalk,true);
            float l=x+w-310;
            if(KeyButton(new Rect(l,y+7,154,30),"Choose a tutorial",false,"Follow the highlighted controls",Jade))BeginLesson();
            if(KeyButton(new Rect(l+159,y+7,99,30),"Examples")){DismissWelcome();FromHome(Showcase);}
            if(KeyButton(new Rect(l+263,y+7,40,30),"×",false,"Dismiss welcome"))DismissWelcome();
        }
        void FromHome(int id){ResumeAdvanced();NavigateDesk(id);}
        string Recommend()=>D.view==View.Platformer?"Playtest   ·   Check your jumps and slopes":D.Frames>1?"Timeline   ·   Test motion across adjacent tiles":
            D.single?.enabled==true?"Tiles   ·   Check the corners of your source":"Rules   ·   Check how your edges connect";
        static readonly string[] Glossary={
            "Cel|The pixels of one tile on one frame.","PPU|Pixels per world unit. Set this to your tile width for one cell per unit.",
            "Mask|Eight switches describe the neighbors around a tile. A missing diagonal may create an inner corner.",
            "Rule Tile|One brush chooses pieces as you connect them. The first matching rule wins.",
            "Onion skin|A tinted guide to earlier or later frames. It stays out of the export.",
            "Seam|A visible line where two repeating edges meet. Inspect it with Neighbors in Pixels.",
            "Collider|The solid area used by Unity physics. A box covers a whole cell. A silhouette follows its shape.",
            "Atlas|One image holding several sprites. Spacing adds a gap between adjacent sprites.",
            "Dither|Two colors alternate across a region to suggest an intermediate tone.",
            "Hold|The number of playback ticks spent on a frame. Two ticks at 4 FPS take half a second.",
            "Biome|A family of matching surfaces, edges, decorations and colors.",
            "Override|A manual drawing that replaces one generated shape. Lock it to keep the final color too."};
        string definition;
        void FindStage(Rect a)
        {
            StageCaption(a,"Find a command","Search tools, Workshop settings and terms. Enter opens the selection.");
            var e=Event.current;
            bool enter=false;
            if(e.type==EventType.KeyDown)
            {
                if(e.keyCode==KeyCode.UpArrow||e.keyCode==KeyCode.DownArrow||e.keyCode==KeyCode.Return)
                {
                    enter=e.keyCode==KeyCode.Return;
                    if(!enter)commandRow+=e.keyCode==KeyCode.UpArrow?-1:1;
                    deskScroll.y=Math.Max(0,commandRow*36-48);e.Use();
                }
            }
            GUI.SetNextControlName("TilekinCommands");
            string q=EditorGUI.TextField(new Rect(a.x,a.y+52,a.width,26),findQuery);
            if(focusFind){EditorGUI.FocusTextInControl("TilekinCommands");focusFind=false;}
            if(q!=findQuery){findQuery=q;commandRow=0;deskScroll=Vector2.zero;}
            var rows=new List<(string name,int icon,Action click)>();
            void Add(string name,int id,Action go)
            {
                if(findQuery.Trim().Split(' ').All(t=>name.IndexOf(t,StringComparison.OrdinalIgnoreCase)>=0||t.Equals("water",StringComparison.OrdinalIgnoreCase)&&name.Contains("Ripples")||t.Equals("slope",StringComparison.OrdinalIgnoreCase)&&name.Contains("Rise %")))rows.Add((name,id,go));
            }
            for(int i=0;i<Desks.Length;i++){if(i==Finder)continue;int j=i;Add(Desks[j],DeskIcons[j],()=>NavigateDesk(j));}
            for(int i=0;i<Sections.Length;i++){int j=i;Add("Editor   /   "+Sections[j],StackGlyph,()=>{BackToDesign();GoTab(j);});}
            Add("Restore previous export",ClockGlyph,()=>NavigateDesk(SafetyDesk));
            Add("Unity Standard palette",10,()=>{StartAssistant();standard=true;destination=0;GUIUtility.ExitGUI();});
            Add("Save design",FolderGlyph,()=>Run(SaveDesign));Add("Tutorials",Book,BeginLesson);
            Add("Export assistant",10,StartAssistant);Add("Save portable project",FolderGlyph,()=>Run(SavePortable));
            Add("Checkpoint",ClockGlyph,()=>Run(()=>Checkpoint(D.title)));
            Add("Undo",ClockGlyph,Undo.PerformUndo);Add("Redo",ClockGlyph,Undo.PerformRedo);
            Add("User guide",Book,OpenGuide);Add("Version manager",LayoutGlyph,VersionManager.Open);
            foreach(var term in Glossary)
            {
                var t=term.Split('|');Add("Glossary   /   "+t[0],Book,()=>{definition=t[0]+"\n"+t[1];deskControls=true;panelScroll=Vector2.zero;});
            }
            for(int i=0;i<IndexText.Length;i++)
            {
                int p=i;
                foreach(string key in IndexText[i].Split('|'))
                    Add(Pages[p]+"   /   "+key,p,()=>OpenStar(p,key));
            }
            if(rows.Count==0){Label(new Rect(a.x,a.y+90,a.width,40),"No matches. Try “palette”, “rise” or “cel”.",13,Faint);return;}
            commandRow=Mathf.Clamp(commandRow,0,rows.Count-1);
            var list=new Rect(a.x,a.y+86,a.width,a.height-86);
            deskScroll=GUI.BeginScrollView(list,deskScroll,new Rect(0,0,a.width-18,36*rows.Count));
            int choose=enter?commandRow:-1;
            for(int j=(int)deskScroll.y/36;j<rows.Count&&j*36<deskScroll.y+list.height;j++)
                if(NavButton(new Rect(0,j*36,list.width-18,32),rows[j].name,rows[j].icon,j==commandRow))choose=j;
            GUI.EndScrollView();
            if(choose>=0){GUI.FocusControl(null);rows[choose].click();GUIUtility.ExitGUI();}
        }
        void FindOptions()
        {
            if(!string.IsNullOrEmpty(definition))EditorGUILayout.HelpBox(definition,MessageType.Info);
            Title("Try this next");Note(Recommend());
            if(Btn("Open recommendation"))NavigateDesk(D.view==View.Platformer?Playtest:D.Frames>1?AnimationDesk:D.single?.enabled==true?Gallery:RuleDesk);
            if(Btn("Browse tutorials"))BeginLesson();
            if(Btn("Open offline guide"))OpenGuide();
            Health();
            Title("Glossary");
            foreach(var term in Glossary){var pair=term.Split('|');if(Section(pair[0],false))Note(pair[1]);}
        }
    }
}
