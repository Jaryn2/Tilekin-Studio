using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        Texture2D classicCard, studioCard;
        void FreeCards() { DisposeTexture(ref classicCard); DisposeTexture(ref studioCard); }

        internal static void ShowClassic(TilesetDesign source)
        {
            var window=GetWindow<StudioWindow>("Tilekin Studio");
            window.Show(); window.ResumeClassic();
            if (source) { window.classic.LoadCopy(source); window.QueueSave(); }
        }

        internal void GoHome()
        {
            choosingLesson=false;BackToDesign();StopLesson(false);SaveWorkspace(); FreeCards();
            home=true; classicMode=creating=false; startScroll=Vector2.zero;
            painting=sourceDrag=dragging=false;
            Repaint();
        }

        void ResumeClassic()
        {
            BackToDesign();StopLesson(false);SaveWorkspace(); FreeCards();
            classicMode=classicStarted=true; home=creating=false;
            QueueSave(); Repaint();
        }

        internal void ResumeAdvanced()
        {
            SaveWorkspace(); FreeCards();
            if (!hasDraft)
            {
                tab=0; active=Math.Max(0,D.parts.FindIndex(p=>p.type==PartType.Surface));
                shelfPage=Mathf.Clamp(D.biome/12,0,2);
            }
            classicMode=home=creating=false; advanced=hasDraft=true;
            QueueSave(); Invalidate();
        }

        bool ConfirmNew() => !hasDraft || EditorUtility.DisplayDialog("Replace the Advanced draft?",
            "Guided and Advanced share one draft. Save the current design first if you want to keep it. Classic stays unchanged.",
            "Start new set", "Cancel");

        [MenuItem("Tools/Tilekin/User Guide", false, 4)]
        public static void OpenGuide()
        {
            var path=GuidePath();
            if (File.Exists(path)) EditorUtility.OpenWithDefaultApp(path);
            else EditorUtility.DisplayDialog("Tilekin guide","Restore Documentation/StartHere.html from the Tilekin download.","OK");
        }

        internal static string GuidePath()
        {
            var package=UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(StudioWindow).Assembly);
            string folder=package == null ? Path.Combine(Application.dataPath,"Tilekin/Documentation") :
                Path.Combine(package.resolvedPath,"Documentation~");
            var path=Path.Combine(folder,"StartHere.html");
            if (!File.Exists(path))
            {
                var script=Array.Find(AssetDatabase.FindAssets("StudioWindow t:MonoScript"),
                    guid=>AssetDatabase.GUIDToAssetPath(guid).EndsWith("/Editor/StudioWindow.cs",StringComparison.Ordinal));
                if (script!=null) path=Path.GetFullPath(Path.Combine(Path.GetDirectoryName(AssetDatabase.GUIDToAssetPath(script)),"../Documentation/StartHere.html"));
            }
            return path;
        }

        void HomeScreen()
        {
            EditorGUI.DrawRect(new Rect(0,0,TabWidth,TabHeight),Back);
            bool narrow=TabWidth<748;
            float height=Mathf.Max((narrow?570:535)+(welcome?50:0),TabHeight);
            float width=TabWidth-(height>TabHeight?17:0);
            startScroll=GUI.BeginScrollView(new Rect(0,0,TabWidth,TabHeight),startScroll,new Rect(0,0,width,height));
            float w=width-(narrow?24:44), h=height-28;
            float x=(width-w)/2, y=14, half=(w-16)/2;
            GUI.DrawTexture(new Rect(x,y+4,48,48),Glyph(Sprout));
            Label(new Rect(x+55,y+4,217,20),"Tilekin Studio",13,Aqua,true);
            Label(new Rect(x+55,y+21,220,32),"Your workspaces",23,Chalk,true);
            float bar=narrow?w:417, start=x+w-bar, line=y+(narrow?62:12);
            if (NavButton(new Rect(start,line,bar*.36f-5,32),"Projects",FolderGlyph,false,"Recent designs, checkpoints and history"))NavigateDesk(Projects);
            if (NavButton(new Rect(start+bar*.36f,line,bar*.28f-5,32),bar<400?"Help":"Search help",Book,false,"Search installed guides, updates and tutorials"))NavigateDesk(HelpDesk);
            if (KeyButton(new Rect(start+bar*.64f,line,bar*.36f,32),bar<400?"Versions":"Version Manager",false,"",null,narrow?11:12)) VersionManager.Open();

            if (!classicCard)
            {
                var c=classic.Draft;
                var sheet=new PixelForge(c.recipe).Sheet(0);
                classicCard=Texture(c.patch.Render(sheet,c.recipe.seed),192);
            }
            if (!studioCard)
            {
                var sheet=new Loom(D,season,light).Sheet(0);
                studioCard=Texture(Loom.Preview(D,draft.map,sheet,out int columns),columns);
            }
            float top=y+(narrow?105:69), row=y+h-(narrow?185:143);
            if(welcome){WelcomeBar(x,top,w);top+=50;}
            if(NavButton(new Rect(x,top,w,34),"New project   ·   Start with a game type",Sprout,false,"Preview a set and build your first palette"))NavigateDesk(StartDesk);
            top+=45;row+=45;
            float cardH=narrow?(row-top-24)/2:row-top-16;
            var first=new Rect(x,top,narrow?w:half,cardH);
            var second=narrow?new Rect(x,top+cardH+10,w,cardH):new Rect(x+half+16,top,half,cardH);
            bool left=WorkspaceCard(first,false,classicCard,classicStarted,classic.Draft.title,classic.Draft.recipe.Size,narrow);
            bool right=WorkspaceCard(second,true,studioCard,hasDraft,D.title,D.size,narrow);

            Label(new Rect(x,row,w-110,18),narrow?"Create or open":"Create or open a tileset",14,Honey,true);
            if(!welcome&&w>430&&KeyButton(new Rect(x+w-218,row-6,106,24),"Examples"))FromHome(Showcase);
            if(!welcome&&KeyButton(new Rect(x+w-107,row-6,107,24),"Tutorials",false,"Learn drawing, animation, Rule Tiles and the basics",null,11))BeginLesson();
            row+=23;
            Rect ButtonAt(int i)
            {
                int count=narrow?(i<3?3:2):5;
                float unit=(w+6)/count;
                return new Rect(x+(count==2?i-3:i)*unit,row+(count==2?40:0),unit-6,34);
            }
            if (NavButton(ButtonAt(0),"One tile",Pen,false,"Draw or import a new source")) { creating=true; homeTab=0; }
            if (NavButton(ButtonAt(1),narrow?"Presets":"Browse presets",GridGlyph)) { creating=true; homeTab=1; }
            if (NavButton(ButtonAt(2),"Guided",StackGlyph,false,"Step through the Advanced draft")) EnterGuide(guidedPage);
            if (NavButton(ButtonAt(3),"Open file ▾",11,false,"Open a portable project or a shared JSON design"))
            {
                var menu=new GenericMenu();
                menu.AddItem(new GUIContent("Open portable project…"),false,()=>Run(OpenPortable));
                menu.AddItem(new GUIContent("Open JSON…"),false,()=>Run(ImportDesign));
                menu.ShowAsContext();
            }
            if (NavButton(ButtonAt(4),"Open design",FolderGlyph)) Run(OpenSavedAsset);
            Label(new Rect(x,y+h-31,w,23),saveNotice ?? (narrow?"Both drafts autosave in this project.":"Both drafts autosave in this project. Choose Continue in Advanced from Classic to bring your tiles and map across."),
                12,saveNotice == null ? Faint : Honey);
            GUI.EndScrollView();
            if (creating) startScroll=Vector2.zero;
            if (left) ResumeClassic();
            if(left||right)DismissWelcome();
            if (right){if(easy)EnterGuide();else ResumeAdvanced();}
        }

        void OpenSavedAsset()
        {
            var path=EditorUtility.OpenFilePanel("Open a Tilekin design in this project",Application.dataPath,"asset");
            if (string.IsNullOrEmpty(path)) return;
            var source=AssetDatabase.LoadMainAssetAtPath(FileUtil.GetProjectRelativePath(path));
            string target = source is StudioDesign && hasDraft ? "Advanced" :
                source is TilesetDesign && classicStarted ? "Classic" : null;
            if (target != null && !EditorUtility.DisplayDialog("Open saved design?",
                "This will replace the current " + target + " draft. Your saved assets will stay unchanged.", "Open copy", "Cancel")) return;
            if (source is StudioDesign studio) Open(studio);
            else if (source is TilesetDesign recipe) ShowClassic(recipe);
            else EditorUtility.DisplayDialog("Open design","Choose a Studio Design or a Classic Tileset Design in this project's Assets folder.","OK");
        }

        bool WorkspaceCard(Rect box,bool studio,Texture2D texture,bool started,string title,int size,bool stacked)
        {
            float x=box.x+15, y=box.y+11, w=box.width-30;
            var accent=studio ? Aqua : Honey;
            var name=studio ? "Advanced" : "Classic";
            bool hover=box.Contains(Event.current.mousePosition);
            PaintBox(box,Panel,hover ? accent : Rule);
            Rect preview;
            if(stacked)
            {
                float span=Mathf.Min(w*.46f,(box.height-22)*1.34f);
                preview=new Rect(x,y,span,box.height-22);
                x+=span+12; w-=span+12;
            }
            else preview=new Rect(x,y+56,w,box.height-157);
            Label(new Rect(x,y,w,26),name,20,Chalk,true);
            if(w>167) Label(new Rect(x,y,w,26),started ? "DRAFT" : "STARTER",10,accent,true,TextAnchor.MiddleRight);
            if(!stacked || (box.height>165 && w>260))
                Label(new Rect(x,y+27,w,20),studio ? "Build platforms, edit layers and draw pixels." : "Pick a terrain, tint its colors and paint a map.",12,Faint);
            Checker(preview);
            GUI.DrawTexture(preview,texture,ScaleMode.ScaleToFit);
            var titleArea=new Rect(x,box.yMax-83,w-50,23);
            var titleStyle=Font(13,Chalk,true);
            string shown=title??"";
            if(titleStyle.CalcSize(new GUIContent(shown)).x>titleArea.width)
            {
                shown=shown.Substring(0,Math.Min(shown.Length,100));
                while(shown.Length>0&&titleStyle.CalcSize(new GUIContent(shown+"…")).x>titleArea.width)
                    shown=shown.Substring(0,shown.Length-1);
                shown+="…";
            }
            GUI.Label(titleArea,new GUIContent(shown,title),titleStyle);
            Label(new Rect(x+w-65,box.yMax-83,65,23),size+" px",12,Faint,true,TextAnchor.MiddleRight);
            var button=new Rect(x,box.yMax-52,w,37);
            bool hit=KeyButton(button,(started?"Resume ":"Open ")+name,false,"",studio?Jade:Clay,13);
            var upper=new Rect(box.x,box.y,box.width,box.height-53);
            bool previewHit=stacked && GUI.Button(preview,"",GUIStyle.none);
            EditorGUIUtility.AddCursorRect(upper,MouseCursor.Link);
            return GUI.Button(upper,new GUIContent("",title),GUIStyle.none) || hit || previewHit;
        }
    }
}
