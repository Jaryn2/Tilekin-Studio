using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEngine;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        string folderPattern,outputFolder,namePattern,completedFolder,completedPalette,completion;
        int exportView,estimateRevision=-1;
        byte[] encoded;
        string OutputName=>ExpandPattern(namePattern);
        string ExpandPattern(string pattern)=>SafeName(pattern.Replace("{name}",D.title).Replace("{size}",D.size.ToString())
            .Replace("{view}",D.view.ToString()).Replace("{date}",DateTime.Now.ToString("yyyy-MM-dd")));
        void StartExport()
        {
            folderPattern=EditorPrefs.GetString(Pref("subfolder"),"");
            outputFolder=EditorPrefs.GetString(Pref("folder"),"Assets");
            namePattern=EditorPrefs.GetString(Pref("pattern"),"{name}");
            if(EditorPrefs.GetString(Pref("lastTitle"),"")!=D.title)updateTarget=null;
            else if(!updateTarget)updateTarget=AssetDatabase.LoadAssetAtPath<TerrainBrush>(EditorPrefs.GetString(Pref("brush"),""));
            assistantStep=-1;completion=null;estimateRevision=-1;
        }
        string ExportError()
        {
            try
            {
                D.Accept();
                if(string.IsNullOrWhiteSpace(namePattern)||string.IsNullOrWhiteSpace(OutputName))return "Add a name or use {name}.";
                if((assistantStep<0||destination<2)&&outputFolder!="Assets"&&(!outputFolder.StartsWith("Assets/",StringComparison.Ordinal)||!AssetDatabase.IsValidFolder(outputFolder)))
                    return "Choose an existing project folder under Assets.";
                if(!D.parts.Any(p=>p.visible))return "Enable a visible layer before building.";
                if(D.size*8*D.Frames>SystemInfo.maxTextureSize&&SystemInfo.maxTextureSize>0)return "Reduce frame count or resolution to fit the texture limit.";
                return "";
            }
            catch(Exception ex){return ex.Message;}
        }
        void OutputPreview(Rect r)
        {
            var options=new[]{"Sheet","Tile Palette","Sample"};
            float w=(r.width+5)/3;
            for(int i=0;i<3;i++)
                {
                    var choice=new Rect(r.x+w*i,r.y,w-5,30);
                    if(KeyButton(choice,options[i],i==exportView))
                    {
                        exportView=i;
                        if(i==0)LessonAction(SheetPreview);
                        if(i==2)LessonAction(SamplePreview);
                        if(i==1){LessonAction(4);LessonAction(PreviewPalette);}
                    }
                    if(i==0)Spotlight(SheetPreview,choice);
                    if(i==2)Spotlight(SamplePreview,choice);
                    if(i==1){Spotlight(4,choice);Spotlight(PreviewPalette,choice);}
                }
            var box=new Rect(r.x,r.y+40,r.width,r.height-99);
            EditorGUI.DrawRect(box,Back);
            if(assistantStep>=0&&destination==3&&exportView==0)
            {
                int n=D.size+spacing,atlasWidth=8*n-spacing,h=8*D.Frames*n-spacing;
                var atlas=Thumb(14900+spacing,()=>{
                    var render=new Loom(D);
                    var frames=Enumerable.Range(0,D.Frames).Select(render.Sheet).ToArray();
                    return Texture(ExchangeWriter.Padded(frames,D.size,spacing),atlasWidth);
                });
                GUI.DrawTexture(box,atlas,ScaleMode.ScaleToFit);
                Label(new Rect(r.x,r.yMax-52,r.width,24),"Atlas.png   ·   "+atlasWidth+" × "+h+" px",13,Chalk,true);
                Label(new Rect(r.x,r.yMax-27,r.width,22),"Compact atlas   /   "+spacing+" px spacing",12,Faint);
                return;
            }
            if(exportView==2)GUI.DrawTexture(box,MapTexture,ScaleMode.ScaleToFit);
            else
            {
                int rows=exportView==1?(StandardOutput?8:10):8*D.Frames,cols=Layout.Columns;
                float n=Mathf.Min(box.width/cols,box.height/rows);
                var image=new Rect(box.center.x-n*cols/2,box.center.y-n*rows/2,n*cols,n*rows);
                if(exportView==0)
                {
                    for(int f=0;f<D.Frames;f++)
                    {
                        var t=Thumb(7000+f,()=>Texture(Layout.Arrange(new Loom(D).Sheet(f),D.size),D.size*cols));
                        GUI.DrawTexture(new Rect(image.x,image.y+n*8*f,image.width,n*8),t);
                    }
                }
                else
                {
                    var t=Thumb(7100,()=>Texture(Layout.Arrange(new Loom(D).Sheet(times[0]),D.size),D.size*cols));
                    GUI.DrawTexture(new Rect(image.x,image.y+(StandardOutput?0:2*n),image.width,8*n),t);
                    var moving=Thumb(7101,()=>{
                        var renderer=new Loom(D);var counts=new int[64];var first=renderer.Sheet(0);
                        for(int f=1;f<D.Frames;f++)MotionCells.Compare(first,renderer.Sheet(f),D.size,counts);
                        int k=MotionCells.Moving(counts).FirstOrDefault(i=>i<56||D.HasBackground);
                        return counts[k]==0?Texture(new[]{-1},1):Texture(renderer.Tile(k,times[0]),D.size);
                    });
                    for(int j=0;!StandardOutput&&j<4;j++)
                    {
                        if(j==1&&!D.HasBackground||j==2&&D.rules.omit||j==3&&moving.width==1)continue;
                        var slot=new Rect(image.x+j*n,image.y,n,n);
                        if(j==3)GUI.DrawTexture(slot,moving);
                        else GUI.DrawTextureWithTexCoords(slot,t,SheetUV(j==0?46:j==1?56:D.rules.fallback));
                        Border(slot,Aqua);
                    }
                    Lines(image,cols,rows);
                }
            }
            Label(new Rect(r.x,r.yMax-52,r.width,24),exportView==1?StandardOutput?"Standard Unity tiles":"Brush   /   Base   /   Rules   /   Motion":"Sheet   ·   "+(D.size*Layout.Columns)+" × "+(D.size*8*D.Frames)+" px",13,Chalk,true);
            Label(new Rect(r.x,r.yMax-27,r.width,22),exportView==1?StandardOutput?"Fixed pieces in sheet order.":"Unused shortcut slots stay empty.":"Preview uses "+D.Frames+" unique frame slots.",12,Faint);
        }
        void FinishBuild(string folder,string palette=null)
        {
            completedFolder=folder;
            string prefix=folder+"/"+Path.GetFileName(folder);
            completedPalette=palette??prefix+" Palette.prefab";
            updateTarget=AssetDatabase.LoadAssetAtPath<TerrainBrush>(prefix+" Brush.asset");
            EditorPrefs.SetString(Pref("brush"),prefix+" Brush.asset");
            EditorPrefs.SetString(Pref("lastTitle"),D.title);
            EditorPrefs.SetString(Pref("palette."+folder),completedPalette);
            completion="Created "+folder;
        }
        void PublishSet(string palette=null)
        {
            string error=ExportError();if(error!="")throw new InvalidOperationException(error);
            if(palette!=null)CheckTarget(palette,D.view==View.Isometric);
            var temp=Instantiate(draft);
            try
            {
                temp.design.title=OutputName;
                EditorUtility.DisplayProgressBar("Tilekin","Creating sprites and palette",.3f);
                string parent=outputFolder;
                if(!string.IsNullOrWhiteSpace(folderPattern))
                {
                    string sub=ExpandPattern(folderPattern);
                    if(!AssetDatabase.IsValidFolder(parent+"/"+sub))parent=Folder(parent,sub);
                    else parent+="/"+sub;
                }
                if(StandardOutput)
                {
                    completedFolder=StandardBuild(temp,parent,Layout,staticBake,Progress);
                    completedPalette=completedFolder+"/"+Path.GetFileName(completedFolder)+" Palette.prefab";
                    completion="Created "+completedFolder+" without Tilekin scripts.";
                }
                else FinishBuild(BuildChecked(temp,parent,Layout,palette,Progress),palette);
            }
            finally{DestroyImmediate(temp);EditorUtility.ClearProgressBar();}
        }
        void RememberOutput()
        {
            EditorPrefs.SetString(Pref("subfolder"),folderPattern);
            EditorPrefs.SetString(Pref("folder"),outputFolder);
            EditorPrefs.SetString(Pref("pattern"),namePattern);
            EditorPrefs.SetBool(Pref("compact"),compactSheet);
        }
        int targetPreset,spacing;
        void ExchangeOptions()
        {
            targetPreset=Choose("Target",targetPreset,new[]{"All formats","Tiled","Godot 4","Aseprite","PNG files and GIF"});
            spacing=Slide("Tile spacing",spacing,0,8);
            int n=D.size+spacing;
            string[] descriptions={"TSX, TRES, Aseprite, individual PNGs and one GIF.","TSX with timing on the first 64 cells.","Static TileSet with all frames. Keep Atlas.png next to Terrain.tres.","Editable RGBA layer with timed frames and no spacing.","One PNG per tile per frame. GIF uses the selected tile."};
            string issue=ExportError();
            EditorGUILayout.HelpBox((issue!=""?issue+"\n":"")+descriptions[targetPreset]+"\nCompact atlas   ·   "+(8*n-spacing)+" × "+(D.Frames*8*n-spacing)+" px   ·   JSON included",issue==""?MessageType.Info:MessageType.Warning);
            if(unsavedCanvas)Note("Apply your drawing first to include it.");
            using(new EditorGUI.DisabledScope(issue!=""))
            if(Btn("Export to new folder…",Height(32)))Run(()=>{
                if(!ConfirmAppliedArt())return;
                var parent=EditorUtility.OpenFolderPanel("Choose a destination","","");
                if(parent.Length==0)return;
                string folder=Path.Combine(parent,OutputName+" Exchange");
                int count=1;while(Directory.Exists(folder))folder=Path.Combine(parent,OutputName+" Exchange "+(++count));
                try{ExchangeWriter.Write(draft,folder,spacing,targetPreset,cell,true);EditorUtility.RevealInFinder(folder);}
                catch(OperationCanceledException){ShowNotification(new GUIContent("Export canceled"));}
            });
            Note("Spacing applies to Atlas.png. The preview shows the Unity sheet. Enable Lighting maps in Unity export for normals and emission.");
        }
        bool exchange;
        void ExportOptions()
        {
            if(assistantStep>=0){AssistantOptions();return;}
            if(lesson<0&&completion==null&&Primary("Export assistant   ›")){StartAssistant();GUIUtility.ExitGUI();}
            if(completion!=null)
            {
                Title("Export complete");Note(completion);
                Row();
                if(Btn("Select folder"))Selection.activeObject=AssetDatabase.LoadMainAssetAtPath(completedFolder);
                if(Btn("Open palette"))OpenPalette(completedPalette);End();
                if(Btn("Select brush"))Selection.activeObject=updateTarget;
                string prefix=completedFolder+"/"+Path.GetFileName(completedFolder);
                Row();
                if(Btn("Select sprite sheet"))Selection.activeObject=AssetDatabase.LoadAssetAtPath<Texture2D>(prefix+".png");
                if(Btn("Select sample"))Selection.activeObject=AssetDatabase.LoadAssetAtPath<GameObject>(prefix+" Sample.prefab");
                End();
                if(Btn("New export"))completion=null;
                return;
            }
            exchange=GUILayout.Toolbar(exchange?1:0,new[]{"Unity","Other formats"},Height(28))==1;
            if(exchange){ExchangeOptions();return;}
            Title("Destination");
            Row();GUILayout.Label(outputFolder,EditorStyles.wordWrappedLabel);
            if(Btn("Choose folder",Width(112)))Run(()=>{var next=Parent();if(next!=null){outputFolder=next;RememberOutput();}});End();
            string sub=EditorGUILayout.TextField("Subfolder",folderPattern);
            if(sub!=folderPattern){folderPattern=sub;RememberOutput();}
            string pattern=EditorGUILayout.TextField("Name template",namePattern);
            if(pattern!=namePattern){namePattern=pattern;RememberOutput();}
            Note("{name}   {view}   {size}   {date}");
            Note("New folder   /   "+(string.IsNullOrWhiteSpace(folderPattern)?"":ExpandPattern(folderPattern)+"/")+OutputName);
            bool oldLayout=compactSheet;SheetPicker(GUILayoutUtility.GetRect(1,24,GUILayout.ExpandWidth(true)));
            if(oldLayout!=compactSheet)RememberOutput();
            using var edited=new EditorGUI.ChangeCheckScope();
            D.rules.omit=!Toggle("Include Rule Tile",!D.rules.omit);
            W.lighting=Toggle("Lighting maps",W.lighting);
            W.manifest=Toggle("Settings JSON",W.manifest);
            if(edited.changed){Invalidate();QueueSave();}
            string error=ExportError();
            long bytes=(long)D.size*Layout.Columns*D.size*8*D.Frames*4;
            Note((bytes/1024f).ToString("0.#")+" KiB raw RGBA"+(estimateRevision==revision?"   ·   "+(encoded.Length/1024f).ToString("0.#")+" KiB PNG":""));
            if(error!="")EditorGUILayout.HelpBox(error,MessageType.Error);
            if(unsavedCanvas)EditorGUILayout.HelpBox("Unapplied canvas pixels are excluded. Apply them in Pixels before export.",MessageType.Warning);
            if(D.rules.layout==RuleLayout.CustomOnly&&!D.rules.omit&&D.rules.custom.Count==0)Note("All Rule Tile cells will use the fallback. Add a custom rule or switch layouts.");
            using(new EditorGUI.DisabledScope(error!=""))
            {
                if(Btn("Measure PNG size"))Run(()=>{encoded=StudioPng(D,Layout);estimateRevision=revision;LessonAction(MeasureSize);});
                Spotlight(MeasureSize,GUILayoutUtility.GetLastRect());
                var action=GUILayoutUtility.GetRect(1,34,GUILayout.ExpandWidth(true));
                if(KeyButton(action,"Build Unity set",false,"Create a new folder. Existing exports stay intact.",Jade))Run(()=>{if(!ConfirmAppliedArt())return;RememberOutput();PublishSet();});
                Row();if(Btn("Append to palette"))Run(()=>{
                    var menu=new GenericMenu();var paths=ProjectPalettes();
                    foreach(var path in paths)menu.AddItem(new GUIContent(path),false,()=>Run(()=>{if(ConfirmAppliedArt())PublishSet(path);}));
                    if(paths.Length==0)menu.AddDisabledItem(new GUIContent("Build a palette first"));menu.ShowAsContext();
                });
                if(Btn("Save PNG"))Run(()=>{
                    if(!ConfirmAppliedArt())return;
                    var path=EditorUtility.SaveFilePanel("Save sprite sheet",Path.GetFullPath(outputFolder),OutputName,"png");
                    if(path!=""){File.WriteAllBytes(path,StudioPng(D,Layout));AssetDatabase.Refresh();}
                });End();
            }
            Title("Update painted artwork");
            updateTarget=(TerrainBrush)EditorGUILayout.ObjectField("Existing brush",updateTarget,typeof(TerrainBrush),false);
            if(Btn("Restore previous export"))NavigateDesk(SafetyDesk);
            using(new EditorGUI.DisabledScope(!updateTarget))
            {
                if(Btn("Re-export artwork with backup",Height(29)))Run(()=>{
                    if(!ConfirmAppliedArt()||!EditorUtility.DisplayDialog("Update painted tiles?",UpdateSet(draft,updateTarget,false)+"\nA backup is saved before replacing generated artwork and rules.","Update","Cancel"))return;
                    string result=UpdateSet(draft,updateTarget,true);
                    completedFolder=Path.GetDirectoryName(AssetDatabase.GetAssetPath(updateTarget)).Replace('\\','/');
                    completedPalette=EditorPrefs.GetString(Pref("palette."+completedFolder),completedFolder+"/"+Path.GetFileName(completedFolder)+" Palette.prefab");
                    completion="Updated artwork. Backup saved in "+result;
                });
            }
            Note("Updates keep painted references. Build a new set for structural changes.");
        }
    }
}
