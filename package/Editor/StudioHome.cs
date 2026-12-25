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
            SaveWorkspace(); FreeCards();
            home=true; classicMode=creating=false;
            painting=sourceDrag=dragging=false;
            Repaint();
        }

        void ResumeClassic()
        {
            SaveWorkspace(); FreeCards();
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
            EditorGUI.DrawRect(new Rect(0,0,position.width,position.height),Back);
            float width=Mathf.Max(786,position.width-16), height=Mathf.Max(534,position.height-16);
            startScroll=GUI.BeginScrollView(new Rect(0,0,position.width,position.height),startScroll,new Rect(0,0,width,height));
            float w=Mathf.Min(width-48,1000), h=Mathf.Min(height-28,685);
            float x=(width-w)/2, y=(height-h)/2, half=(w-16)/2;
            GUI.DrawTexture(new Rect(x,y+5,43,43),Icon(0,true));
            Label(new Rect(x+55,y+4,260,20),"T I L E K I N     /     S T U D I O",11,Aqua,true);
            Label(new Rect(x+55,y+21,330,32),"Your workspaces",23,Chalk,true);
            if (KeyButton(new Rect(x+w-417,y+12,147,32),"Advanced history",false,"Restore a draft saved before a Classic transfer")) Run(ShowHistory);
            if (KeyButton(new Rect(x+w-262,y+12,116,32),"User guide",false,"Open the offline handbook")) OpenGuide();
            if (KeyButton(new Rect(x+w-138,y+12,138,32),"Version Manager")) VersionManager.Open();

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
            float top=y+69, cardH=h-184;
            bool left=WorkspaceCard(new Rect(x,top,half,cardH),false,classicCard,classicStarted,classic.Draft.title,classic.Draft.recipe.Size);
            bool right=WorkspaceCard(new Rect(x+half+16,top,half,cardH),true,studioCard,hasDraft,D.title,D.size);

            float row=y+h-98, unit=(w+8)/5;
            Label(new Rect(x,row,w,18),"MORE WAYS TO START",11,Honey,true);
            row+=23;
            if (KeyButton(new Rect(x,row,unit-8,34),"One tile",false,"Draw or import a new source")) { creating=true; homeTab=0; }
            if (KeyButton(new Rect(x+unit,row,unit-8,34),"Browse presets")) { creating=true; homeTab=1; }
            if (KeyButton(new Rect(x+unit*2,row,unit-8,34),"Guided",false,"Step through the Advanced draft")) EnterGuide(guidedPage);
            if (KeyButton(new Rect(x+unit*3,row,unit-8,34),"Open JSON")) Run(ImportDesign);
            if (KeyButton(new Rect(x+unit*4,row,unit-8,34),"Open design")) Run(OpenSavedAsset);
            Label(new Rect(x,row+43,w,23),saveNotice ?? "Use Continue in Advanced inside Classic to bring your tiles across. Both drafts autosave here.",
                12,saveNotice == null ? Faint : Honey);
            GUI.EndScrollView();
            if (left) ResumeClassic();
            if (right) ResumeAdvanced();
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

        bool WorkspaceCard(Rect box,bool studio,Texture2D texture,bool started,string title,int size)
        {
            float x=box.x+15, y=box.y+11, w=box.width-30;
            var accent=studio ? Aqua : Honey;
            var name=studio ? "Advanced" : "Classic";
            bool hover=box.Contains(Event.current.mousePosition);
            PaintBox(box,Panel,hover ? accent : Rule);
            Label(new Rect(x,y,w,26),name,20,Chalk,true);
            Label(new Rect(x,y,w,26),started ? "DRAFT" : "STARTER",10,accent,true,TextAnchor.MiddleRight);
            Label(new Rect(x,y+27,w,20),studio ? "Build platforms, edit layers and draw pixels." : "Pick a terrain, tint its colors and paint a map.",12,Faint);
            var preview=new Rect(x,y+56,w,box.height-157);
            Checker(preview);
            GUI.DrawTexture(preview,texture,ScaleMode.ScaleToFit);
            Label(new Rect(x,box.yMax-83,w-65,23),title,13,Chalk,true);
            Label(new Rect(x+w-65,box.yMax-83,65,23),size+" px",12,Faint,true,TextAnchor.MiddleRight);
            var button=new Rect(x,box.yMax-52,w,37);
            bool hit=KeyButton(button,(started?"Resume ":"Open ")+name,false,"",studio?Jade:Clay,13);
            var upper=new Rect(box.x,box.y,box.width,box.height-53);
            EditorGUIUtility.AddCursorRect(upper,MouseCursor.Link);
            return GUI.Button(upper,"",GUIStyle.none) || hit;
        }
    }
}
