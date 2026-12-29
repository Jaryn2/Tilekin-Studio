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
        const int Gallery=0, AnimationDesk=1, Sandbox=2, RuleDesk=3, Publish=4, Projects=5, Preferences=6;
        static readonly string[] Desks={"Tiles","Timeline","Map","Rules","Export","Projects","Settings","Playtest","Examples","Find","Compare","Workshop","Help","New project","Variations","Quality check","Style library","Project safety","Integrations"};
        static readonly int[] DeskIcons={GridGlyph,6,0,4,10,11,LayoutGlyph,21,22,Lens,24,25,Book,Sprout,24,Lens,3,FolderGlyph,31};
        int desk=-1,revision;
        bool pausedBeforeTools;
        internal static string ToolHint(string text)
        {
            switch(text)
            {
                case "Undo":return "Undo the latest design change";
                case "Redo":return "Reapply the last change you undid";
                case "Save":case "Save design":return "Create an editable design in Assets";
                case "Home":case "‹ Home":return "Return to both autosaved workspaces";
                case "Map":return "Paint and compare sandbox layouts";
                case "Grid":return "Toggle the tile grid";
                case "Pause":return "Freeze animation previews";
                case "Play":return "Resume animation previews";
                case "Apply pixels":case "Apply canvas":return "Use the scratch drawing on the chosen tile or mask";
                case "Duplicate":return "Create an independent copy";
                case "Shuffle unlocked":return "Randomize unlocked layers. Keep protected layers intact.";
                case "All tiles":return "Inspect, lock and edit individual shapes";
                case "Timeline":return "Edit frame order, holds and playback speed";
                case "Save PNG":return "Write artwork only. Save a design to keep editable settings.";
                case "Sheet":return "Show the arranged sprite sheet";
                case "Tile":return "Inspect the current tile";
                case "Editor":return "Return to the previous editor tab";
                case "More":return "Open the extra tools and file commands";
                case "Add to Tile Palette":return "Choose a new or existing Unity palette";
                case "Build Unity set":return "Create a new Unity folder with brushes, sprites and a palette";
                case "Continue in Advanced":return "Keep Classic and continue with editable Studio layers";
                default:return "";
            }
        }
        float divider=.54f,editorSplit=.45f,uiScale=1;
        Vector2 deskScroll,panelScroll;
        bool deskControls,focusCanvas,easy;
        double nextPaint;
        string projectKey;
        string Pref(string key)=> (projectKey??="Tilekin.7."+Application.dataPath+".")+key;
        string DataRoot=>Path.Combine(Path.GetDirectoryName(DraftPath),"Studio");
        void ToolsMenu()
        {
            var menu=new GenericMenu();AddTools(menu);menu.ShowAsContext();
        }
        void AddTools(GenericMenu menu)
        {
            for(int i=0;i<Desks.Length;i++)
            {
                if(i==7||i==10||i==13)menu.AddSeparator("");
                int id=i;menu.AddItem(new GUIContent(Desks[i]),desk==i,()=>ShowDesk(id));
            }
            menu.AddItem(new GUIContent("AI workspace"),desk==IntegrationDesk&&integrationPage==AIPage,()=>{ShowDesk(IntegrationDesk);integrationPage=AIPage;});
            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Export assistant"),false,StartAssistant);
            menu.AddItem(new GUIContent("Tutorials"),false,BeginLesson);
            menu.AddItem(new GUIContent("User guide"),false,OpenGuide);
        }
        void FilesMenu()
        {
            var menu=new GenericMenu();AddFiles(menu);menu.ShowAsContext();
        }
        void AddFiles(GenericMenu menu)
        {
            menu.AddItem(new GUIContent("Save portable project…"),false,()=>Run(SavePortable));
            menu.AddItem(new GUIContent("Open portable project…"),false,()=>Run(OpenPortable));
            menu.AddItem(new GUIContent("Open JSON"),false,()=>Run(ImportDesign));
            menu.AddItem(new GUIContent("Share JSON"),false,()=>Run(Share));
            menu.AddItem(new GUIContent("Save checkpoint"),false,()=>Run(()=>Checkpoint(D.title)));
            menu.AddItem(new GUIContent("Projects and history"),false,()=>ShowDesk(Projects));
        }
        void ShowDesk(int next)
        {
            if(next!=Playtest)StopCapture();
            if(desk<0)pausedBeforeTools=paused;
            if(next!=desk&&Event.current!=null)GUI.FocusControl(null);
            if(desk==Gallery&&next!=Gallery)paused=pausedBeforeTools;
            listen=-1;desk=next;deskScroll=panelScroll=Vector2.zero;deskControls=false;watching=false;
            focusCanvas=false;hoverMessage="";painting=dragging=false;
            deskControls=next==IntegrationDesk||next==StartDesk||next==Preferences||next==SafetyDesk||next==QualityDesk||next==Publish;
            if(next==StartDesk){startStep=0;RefreshStarter();}
            if(next==IntegrationDesk)PrepareIntegration();
            if(next==VariationDesk)LoadBranches();
            if(next==QualityDesk){qualityReturn=false;externalSheet=assistantStep>=0&&destination==3;qualityGap=externalSheet?spacing:EditorPrefs.GetInt(Pref("gap"),0);Run(ScanDesign);}
            if(next==LooksDesk)LoadLooks();
            if(next==SafetyDesk)ReadBackups();
            if(next==Finder){findQuery="";focusFind=true;commandRow=0;}
            if(next==Playtest){InitMap(false);StartPlay();}
            if(next==Projects)RefreshProjects();
            if(next==Publish)StartExport();
            if(next==Sandbox||next==RuleDesk)InitMap(next==RuleDesk);
            if(next==Gallery)paused=true;
            if(next==WorkshopDesk)OpenNotebook();
            if(next!=CompareDesk)FreeCompare();
            if(next==HelpDesk)LoadHelp();
            if(next==RuleDesk||next==Sandbox)mapFrom=-1;
            Repaint();
        }
        void NavigateDesk(int next){ShowDesk(next);GUIUtility.ExitGUI();}
        void BackToDesign()
        {
            if(desk==Gallery)paused=pausedBeforeTools;
            StopCapture();listen=-1;desk=-1;focusCanvas=false;Repaint();
        }
        void DeskButton(string title,int next)
        {
            if(Btn(title,Height(28)))NavigateDesk(next);
        }
        void DeskHome()
        {
            BackToDesign();GUIUtility.ExitGUI();
        }
        void ResizeBar(Rect area,ref float fraction,float available)
        {
            int id=GUIUtility.GetControlID(FocusType.Passive);
            var e=Event.current;
            EditorGUIUtility.AddCursorRect(area,MouseCursor.ResizeHorizontal);
            bool hit=area.Contains(e.mousePosition);
            EditorGUI.DrawRect(new Rect(area.center.x-1,area.center.y-21,2,42),hit||GUIUtility.hotControl==id?Aqua:Rule);
            if(hit&&e.type==EventType.MouseDown&&e.button==0){GUIUtility.hotControl=id;e.Use();}
            if(GUIUtility.hotControl!=id)return;
            if(e.type==EventType.MouseDrag)
            {fraction=Mathf.Clamp(fraction+e.delta.x/available,.22f,.78f);Repaint();e.Use();}
            if(e.rawType==EventType.MouseUp){GUIUtility.hotControl=0;EditorPrefs.SetFloat(Pref(desk<0?"split":"deskSplit"),fraction);}
        }
        void DrawDesk()
        {
            float w=TabWidth,h=TabHeight;
            bool narrow=w<820;
            var e=Event.current;
            if(e.type==EventType.KeyDown&&e.keyCode==KeyCode.Escape&&(!EditorGUIUtility.editingTextField||desk==Finder))
            {
                e.Use();
                if(focusCanvas){focusCanvas=false;GUIUtility.ExitGUI();}
                DeskHome();
            }
            hoverMessage="";watching=false;
            EditorGUI.DrawRect(new Rect(0,0,w,h),Back);
            if(KeyButton(new Rect(10,10,82,32),home?"‹ Home":"‹ Editor",false,"Return to your draft"))DeskHome();
            float menuWidth=narrow||home?w-202:Math.Min(215,w-680);
            bool creatingAI=desk==IntegrationDesk&&integrationPage==AIPage;
            if(NavButton(new Rect(98,10,menuWidth,32),(creatingAI?"AI workspace":Desks[desk])+(home?"":"   ▾"),DeskIcons[desk],true)&&!home)ToolsMenu();
            if(!narrow&&creatingAI)
            {
                float x=115+menuWidth;
                Label(new Rect(x,10,w-x-420,32),hub.selected==null?"Your draft stays unchanged.":"Previewing version "+(hub.items.IndexOf(hub.selected)+1),12,Faint);
                if(hub.selected!=null&&running==null)
                {
                    if(KeyButton(new Rect(w-398,10,140,32),"Save version…"))HandleIntegration(SaveWorkingCopy);
                    if(KeyButton(new Rect(w-252,10,146,32),"Export palette…"))WorkspaceExport();
                }
            }
            else if(!narrow&&!home)
            {
                float x=105+menuWidth;
                int[] quick={Gallery,AnimationDesk,Sandbox,CompareDesk,Publish,Projects,HelpDesk};
                float span=Mathf.Min(127,(w-x-104)/Math.Min(6,Mathf.Floor((w-x-104)/103)));
                foreach(int id in quick)
                {
                    if(id==desk||x+span>w-103)continue;
                    if(NavButton(new Rect(x,10,span-4,32),Desks[id],DeskIcons[id],false))NavigateDesk(id);
                    x+=span;
                }
            }
            if(KeyButton(new Rect(w-99,10,88,32),focusCanvas?"Restore":"Maximize",focusCanvas,"Hide the controls. Esc restores them.")){focusCanvas=!focusCanvas;deskControls=false;}
            float top=52;
            if(narrow&&!focusCanvas){deskControls=PaneSwitch(10,top,w-20,deskControls,desk==Projects?"Library":desk==StartDesk?"Example":desk==QualityDesk?"Tiles":"Preview",
                desk==IntegrationDesk?"Controls":desk==StartDesk?"Set up":desk==Projects?"Open & save":desk==Publish?"Export":desk==QualityDesk?"Findings":desk==Preferences?"Settings":desk==SafetyDesk?"Recovery":"Customize");top+=36;}
            bool one=narrow||focusCanvas;
            float left=one?w-20:Mathf.Clamp((w-30)*divider,360,w-400);
            if(!one)ResizeBar(new Rect(left+10,top,10,h-top-10),ref divider,w-30);
            if(!home)
            {
                if(e.type==EventType.MouseDown||e.type==EventType.MouseDrag||e.type==EventType.KeyDown)
                    Undo.RecordObject(draft,"Edit "+Desks[desk]);
                if(desk<=Publish||desk==Playtest||desk==CompareDesk)Cache();
            }
            using var changes=new EditorGUI.ChangeCheckScope();
            if(!one||!deskControls)
            {
                var stage=new Rect(10,top,left,h-top-10);
                EditorGUI.DrawRect(stage,Panel);
                GUI.BeginGroup(stage);
                Rect area=new Rect(9,9,left-18,stage.height-18);
                switch(desk)
                {
                    case Gallery:TileGallery(area);break;
                    case AnimationDesk:Film(area);break;
                    case Sandbox:case RuleDesk:MapStage(area);break;
                    case Publish:OutputPreview(area);break;
                    case Projects:ProjectStage(area);break;
                    case Preferences:AppearanceStage(area);break;
                    case Playtest:PlayStage(area);break;
                    case Showcase:ExampleStage(area);break;
                    case Finder:FindStage(area);break;
                    case CompareDesk:CompareStage(area);break;
                    case WorkshopDesk:NotebookStage(area);break;
                    case HelpDesk:HelpStage(area);break;
                    case StartDesk:StarterStage(area);break;
                    case VariationDesk:BranchStage(area);break;
                    case QualityDesk:QualityStage(area);break;
                    case LooksDesk:LooksStage(area);break;
                    case SafetyDesk:SafetyStage(area);break;
                    case IntegrationDesk:IntegrationStage(area);break;
                }
                GUI.EndGroup();
            }
            if(!one||deskControls)
            {
                float x=one?10:left+20;
                Rect panel=new Rect(x,top,w-x-10,h-top-10);
                EditorGUI.DrawRect(panel,InspectorSurface);
                var controls=new Rect(x+10,top+8,panel.width-20,panel.height-16);
                if(lesson==3||OptionsTour||TimelineTour||RuleTour&&(lesson!=PaintRules||D.rules.omit))LessonViewport(controls);
                GUILayout.BeginArea(controls);
                bool wizard=desk==StartDesk,assistant=desk==Publish&&assistantStep>=0&&assistantStep<6;
                bool promptFooter=PromptFooter;
                panelScroll=wizard||assistant||promptFooter
                    ?EditorGUILayout.BeginScrollView(panelScroll,GUILayout.Height(controls.height-(wizard&&startStep==2?80:44)))
                    :EditorGUILayout.BeginScrollView(panelScroll);
                EditorGUILayout.BeginVertical(GUILayout.MaxWidth(panel.width-38));
                float old=EditorGUIUtility.labelWidth;EditorGUIUtility.labelWidth=121;
                try
                {
                    switch(desk)
                    {
                        case Gallery:GalleryOptions();break;
                        case AnimationDesk:FilmOptions();break;
                        case Sandbox:case RuleDesk:MapOptions();break;
                        case Publish:ExportOptions();break;
                        case Projects:ProjectOptions();break;
                        case Preferences:OptionsPanel();break;
                        case Playtest:PlayOptions();break;
                        case Showcase:ShowcaseOptions();break;
                        case Finder:FindOptions();break;
                        case CompareDesk:CompareOptions();break;
                        case WorkshopDesk:NotebookOptions();break;
                        case HelpDesk:HelpOptions();break;
                        case StartDesk:StarterOptions();break;
                        case VariationDesk:BranchOptions();break;
                        case QualityDesk:QualityOptions();break;
                        case LooksDesk:LooksOptions();break;
                        case SafetyDesk:SafetyOptions();break;
                        case IntegrationDesk:IntegrationOptions();break;
                    }
                }
                finally{EditorGUIUtility.labelWidth=old;}
                EditorGUILayout.EndVertical();EditorGUILayout.EndScrollView();
                if(promptFooter){GUILayout.Space(5);PromptAction();}
                if(wizard)StarterFooter();
                if(assistant)AssistantFooter();
                GUILayout.EndArea();
            }
            if(changes.changed&&!home&&desk<Publish){Invalidate();QueueSave();}
            if(e.type==EventType.MouseMove)Repaint();
            if(e.type==EventType.Repaint&&!string.IsNullOrEmpty(hoverMessage))
            {
                float width=Mathf.Min(w-12,Font(12,Chalk).CalcSize(new GUIContent(hoverMessage)).x+22);
                var r=new Rect(Mathf.Clamp(e.mousePosition.x+8,6,w-width-6),Mathf.Min(h-32,e.mousePosition.y+19),width,26);
                PaintBox(r,Back,Rule);Label(r,hoverMessage,12,Honey,false,TextAnchor.MiddleCenter);
            }
        }

        // A bounded thumbnail cache. All textures are editor-only and are
        // released on a design change or when this window closes.
        readonly Dictionary<int,Texture2D> thumbs=new Dictionary<int,Texture2D>();
        int thumbRevision=-1;
        void ClearThumbs()
        {
            foreach(var t in thumbs.Values)if(t)DestroyImmediate(t);
            thumbs.Clear();
        }
        Texture2D Thumb(int key,Func<Texture2D> make)
        {
            if(thumbRevision!=revision){ClearThumbs();thumbRevision=revision;}
            if(!thumbs.TryGetValue(key,out var result)||!result)thumbs[key]=result=make();
            return result;
        }
        Texture2D Cel(int id,int f)=>Thumb(id+64*f,()=>Texture(loom.Tile(id,f),D.size));
        static void Border(Rect r,Color c,float px=1)
        {
            EditorGUI.DrawRect(new Rect(r.x,r.y,r.width,px),c);EditorGUI.DrawRect(new Rect(r.x,r.yMax-px,r.width,px),c);
            EditorGUI.DrawRect(new Rect(r.x,r.y,px,r.height),c);EditorGUI.DrawRect(new Rect(r.xMax-px,r.y,px,r.height),c);
        }
        void StageCaption(Rect r,string title,string hint)
        {
            Label(new Rect(r.x+3,r.y,r.width-6,23),title,16,Chalk,true);
            Label(new Rect(r.x+3,r.y+23,r.width-6,21),hint,12,Faint);
        }
        void EditCel(int id,int f)
        {
            if(Frozen(id)){ShowNotification(new GUIContent("Unlock this tile in Tiles before editing"));return;}
            if(!ConfirmCanvas())return;
            BackToDesign();GoTab(3);advancedControls=false;cell=id;frame=f;paused=true;allFrames=false;
            LoadTile();GUIUtility.ExitGUI();
        }
    }
}
