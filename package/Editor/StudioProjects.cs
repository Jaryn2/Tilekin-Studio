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
        readonly List<string> records=new List<string>();
        readonly List<string> undoSteps=new List<string>(),undoLabels=new List<string>();
        int projectMode,chosenProject,projectPage,recordRevision=-1;
        string[] folderList=Array.Empty<string>();
        string checkpointName="First pass",projectFilter="";
        bool onlyStars;
        string PresetRoot=>Path.Combine(DataRoot,"Presets");
        static readonly string[] ProjectTabs={"Recent","History","Presets","Undo"};
        void RememberStep()
        {
            if(!hasDraft||home||classicMode||desk==Projects||recordRevision==revision||!draft)return;
            recordRevision=revision;
            string json=JsonUtility.ToJson(AdvancedSnapshot());
            if(undoSteps.Count!=0&&undoSteps[0]==json)return;
            undoSteps.Insert(0,json);
            undoLabels.Insert(0,DateTime.Now.ToString("HH:mm:ss")+"   "+D.title+"   ·   "+(desk>=0?Desks[desk]:workshop?Pages[workPage]:Sections[tab]));
            while(undoSteps.Count>1&&(undoSteps.Count>25||undoSteps.Sum(s=>(long)s.Length)>12000000))
            {undoSteps.RemoveAt(undoSteps.Count-1);undoLabels.RemoveAt(undoLabels.Count-1);}
        }
        string Checkpoint(string title,bool preset=false)
        {
            if(!hasDraft)return null;
            string root=preset?PresetRoot:HistoryFolder;
            Directory.CreateDirectory(root);
            string file=Path.Combine(root,DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss-fffffff")+"  "+SafeName(title)+".json");
            using(var output=new StreamWriter(new FileStream(file,FileMode.CreateNew,FileAccess.Write)))
                output.Write(JsonUtility.ToJson(AdvancedSnapshot()));
            if(desk==Projects){projectMode=preset?2:1;onlyStars=false;projectFilter=filterFolder="";RefreshProjects();}
            return file;
        }
        string RecordLabel(string id)
        {
            if(id.StartsWith("#"))return undoLabels[int.Parse(id.Substring(1))];
            if(id.StartsWith(Rotations+Path.DirectorySeparatorChar))return "Recovery   ·   "+File.GetLastWriteTime(id).ToString("MMM d   HH:mm:ss");
            if(id.EndsWith(".bak"))return "Previous autosave";
            var name=Path.GetFileNameWithoutExtension(id);
            int cut=name.IndexOf("  ",StringComparison.Ordinal);
            if(cut<19||id.StartsWith("Assets/"))return name;
            return name.Substring(cut+2)+"    ·    "+name.Substring(5,5)+"  "+name.Substring(11,5).Replace('-',':');
        }
        bool IsFavorite(string id)=>EditorPrefs.GetBool(Pref("star."+id));
        void RefreshProjects()
        {
            records.Clear();chosenProject=projectPage=0;deskScroll=Vector2.zero;ClearThumbs();
            if(projectMode==0)
            {
                records.AddRange(AssetDatabase.FindAssets("t:StudioDesign",new[]{"Assets"})
                    .Concat(AssetDatabase.FindAssets("t:TilesetDesign",new[]{"Assets"}))
                    .Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderByDescending(File.GetLastWriteTimeUtc));
            }
            else if(projectMode==3)
            {
                for(int i=0;i<undoSteps.Count;i++)records.Add("#"+i);
            }
            else
            {
                var folder=projectMode==1?HistoryFolder:PresetRoot;
                if(Directory.Exists(folder))records.AddRange(Directory.GetFiles(folder,"*.json").OrderByDescending(x=>x));
                if(projectMode==1)
                {
                    if(File.Exists(DraftPath+".bak"))records.Insert(0,DraftPath+".bak");
                    if(Directory.Exists(Rotations))records.AddRange(Directory.GetFiles(Rotations,"*.json").OrderByDescending(f=>f));
                }
            }
            folderList=projectMode==3?Array.Empty<string>():records.Select(id=>Property(id,"folder")).Where(s=>s!="").Distinct().OrderBy(s=>s).ToArray();
            if(!folderList.Contains(filterFolder))filterFolder="";
            records.RemoveAll(id=>filterFolder!=""&&Property(id,"folder")!=filterFolder||(onlyStars&&projectMode!=3&&!IsFavorite(id))||RecordSearch(id).IndexOf(projectFilter,StringComparison.OrdinalIgnoreCase)<0);
        }
        WorkspaceState ReadRecord(string id)=>JsonUtility.FromJson<WorkspaceState>(id.StartsWith("#")?undoSteps[int.Parse(id.Substring(1))]:File.ReadAllText(id));
        Texture2D ProjectImage(string id)
        {
            StudioDesign temporary=null;
            try
            {
                StudioDesign design;
                if(id.StartsWith("Assets/"))
                {
                    var asset=AssetDatabase.LoadMainAssetAtPath(id);
                    if(asset is TilesetDesign c)return Texture(c.patch.Render(new PixelForge(c.recipe).Sheet(0),c.recipe.seed),192);
                    design=asset as StudioDesign;
                }
                else
                {
                    temporary=CreateInstance<StudioDesign>();design=temporary;
                    EditorJsonUtility.FromJsonOverwrite(ReadRecord(id).studio,design);
                }
                var d=CopyOf(design.design);d.Accept();d.size=Math.Min(16,d.size);
                return Texture(Loom.Preview(d,design.map,new Loom(d).Sheet(0),out int width),width);
            }
            catch(Exception){return Texture(new[]{0x593e4a},1);}
            finally{if(temporary)DestroyImmediate(temporary);}
        }
        void OpenRecord(string id,bool copy)
        {
            if(id.StartsWith("Assets/"))
            {
                if(copy)
                {
                    string dest=AssetDatabase.GenerateUniqueAssetPath(Path.ChangeExtension(id,null)+" Copy.asset");
                    if(!AssetDatabase.CopyAsset(id,dest))throw new IOException("Could not duplicate design.");
                    id=dest;
                }
                var asset=AssetDatabase.LoadMainAssetAtPath(id);
                if(asset is TilesetDesign c)
                {
                    if(classicStarted&&!EditorUtility.DisplayDialog("Open Classic copy?","This replaces the Classic draft. Save it first if needed.","Open","Cancel"))return;
                    BackToDesign();ResumeClassic();classic.LoadCopy(c);QueueSave();return;
                }
                var other=asset as StudioDesign;
                if(!other)throw new InvalidDataException("Design missing.");
                Checkpoint("Before open");Undo.RegisterCompleteObjectUndo(draft,"Open design");
                EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(other),draft);ResetPanels();GoTab(0);
            }
            else
            {
                var state=ReadRecord(id);
                if(state==null||!state.hasStudio||string.IsNullOrEmpty(state.studio))throw new InvalidDataException("No Advanced draft in this backup.");
                var old=AdvancedSnapshot();Checkpoint("Before restore");
                Undo.RegisterCompleteObjectUndo(draft,"Restore project");
                try{ApplySnapshot(state);D.Accept();}
                catch{ApplySnapshot(old);throw;}
                if(copy){D.title+=" Copy";hasDraft=true;Checkpoint(D.title);}
            }
            BackToDesign();hasDraft=true;paintDirty=true;originals.Clear();ResumeAdvanced();SaveWorkspace();
        }
        void ProjectStage(Rect r)
        {
            float span=(r.width+4)/4;
            for(int j=0;j<4;j++)
            {
                var button=new Rect(r.x+span*j,r.y,span-4,30);
                if(j==1)Spotlight(ViewHistory,button);
                if(j==2)Spotlight(ViewTemplates,button);
                if(!KeyButton(button,ProjectTabs[j],projectMode==j,"",null,11))continue;
                projectMode=j;RefreshProjects();
                if(j==1)LessonAction(ViewHistory);
                if(j==2)LessonAction(ViewTemplates);
            }
            var filter=EditorGUI.TextField(new Rect(r.x,r.y+40,r.width-110,23),projectFilter,EditorStyles.toolbarSearchField);
            if(filter!=projectFilter){projectFilter=filter;RefreshProjects();}
            if(KeyButton(new Rect(r.xMax-102,r.y+38,102,26),"Favorites",onlyStars)&&projectMode!=3){onlyStars=!onlyStars;RefreshProjects();}
            int cols=r.width>620?3:2;
            float w=(r.width-16)/cols;
            var box=new Rect(r.x,r.y+74,r.width,r.height-112);
            int start=projectPage*12,count=Math.Min(records.Count-start,12);
            if(count==0)
            {
                bool filtered=onlyStars||filterFolder!=""||projectFilter!="";
                Label(new Rect(box.x,box.y,box.width,28),filtered?"No results match your filters.":"Nothing saved here yet. Try another tab.",12,Faint);
                if(filtered&&KeyButton(new Rect(box.x,box.y+31,120,28),"Clear filters"))
                {onlyStars=false;projectFilter=filterFolder="";RefreshProjects();GUIUtility.ExitGUI();}
            }
            deskScroll=GUI.BeginScrollView(box,deskScroll,new Rect(0,0,w*cols,Mathf.Ceil(count/(float)cols)*154));
            int open=-1;
            for(int j=0;j<count;j++)
            {
                int i=start+j;string id=records[i];
                var item=new Rect(j%cols*w,j/cols*154,w-6,148);
                bool hover=item.Contains(Event.current.mousePosition);
                PaintBox(item,Back,i==chosenProject?Aqua:hover?Honey:Rule);
                GUI.DrawTexture(new Rect(item.x+5,item.y+5,item.width-10,110),Thumb(30000+i,()=>ProjectImage(id)),ScaleMode.ScaleToFit);
                Label(new Rect(item.x+7,item.yMax-30,item.width-14,25),(IsFavorite(id)?"★  ":"")+RecordLabel(id),11,Chalk,true);
                if(hover&&Event.current.type==EventType.MouseDown&&Event.current.clickCount==2)open=i;
                if(Activate(item,RecordLabel(id))){chosenProject=i;if(TabWidth<820)deskControls=true;}
            }
            GUI.EndScrollView();
            if(open>=0)Run(()=>OpenRecord(records[open],false));
            using(new EditorGUI.DisabledScope(projectPage==0))
            if(KeyButton(new Rect(r.x,r.yMax-30,68,28),"Previous",false,"",null,11)&&projectPage>0){projectPage--;chosenProject-=12;deskScroll=Vector2.zero;}
            Label(new Rect(r.x+72,r.yMax-30,r.width-144,28),records.Count+(records.Count==1?" design":" designs")+"   ·   "+(projectPage+1)+" / "+Math.Max(1,(records.Count+11)/12),12,Faint,false,TextAnchor.MiddleCenter);
            using(new EditorGUI.DisabledScope(start+12>=records.Count))
            if(KeyButton(new Rect(r.xMax-68,r.yMax-30,68,28),"Next")&&start+12<records.Count){projectPage++;chosenProject=start+12;deskScroll=Vector2.zero;}
        }
        void ProjectOptions()
        {
            Title("Current draft");Note(DraftStatus);RecordFolders();
            Note(D.title+"   ·   "+D.size+" px   ·   "+D.Frames+" frames");
            if(hasDraft)
            {
                checkpointName=EditorGUILayout.TextField("Save point",checkpointName);
                Row();if(Btn("Save checkpoint"))Run(()=>{Checkpoint(checkpointName);LessonAction(SavePoint);});
                Spotlight(SavePoint,GUILayoutUtility.GetLastRect());
                if(Btn("Save preset"))Run(()=>{Checkpoint(checkpointName,true);LessonAction(SaveTemplate);});
                Spotlight(SaveTemplate,GUILayoutUtility.GetLastRect());End();
            }
            Title(ProjectTabs[projectMode]);
            Note(new[]{"Project assets, newest edits first.","Restore an earlier Advanced draft. The current draft is backed up first.","Open a reusable design as a working copy.","Recent editing checkpoints in this session. Use Unity Undo for individual strokes."}[projectMode]);
            if((uint)chosenProject<records.Count)
            {
                string id=records[chosenProject];Note(RecordLabel(id));
                Row();if(Btn(projectMode==0?"Open design":"Restore"))Run(()=>OpenRecord(id,false));
                if(Btn("Duplicate"))Run(()=>OpenRecord(id,true));End();
                RecordDetails(id);
                if(projectMode!=3&&Btn(IsFavorite(id)?"Remove favorite":"Favorite")){EditorPrefs.SetBool(Pref("star."+id),!IsFavorite(id));RefreshProjects();}
            }
            Title("Portable projects");
            Note("Includes imported pixels, layers and scratch artwork. Unity object links need matching assets in the destination project.");
            Row();using(new EditorGUI.DisabledScope(!hasDraft))if(Btn("Save portable…"))Run(SavePortable);if(Btn("Open portable…"))Run(OpenPortable);End();
            if(Btn("Browse tutorials"))BeginLesson();
        }
    }
}
