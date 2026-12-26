using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        static readonly string[] BuildSteps={"Destination","Layout","Behavior","Check","Preview","Export","Finish"};
        static readonly string[] Destinations={"New Unity set","Existing Unity palette","Sprite sheet PNG","Other engines and formats"};
        static readonly string[] External={"All formats","Tiled","Godot 4","Aseprite","PNG tiles and GIF"};
        [Serializable] sealed class ExportProfile
        {
            public string name="My export",folder="Assets",pattern="{name}",subfolder="",palette="";
            public int destination,format,gap;
            public bool standard,staticBake,compact,rules,lighting,settings,split;
            public Collision collision;
        }
        bool standard,staticBake;
        bool StandardOutput=>assistantStep>=0&&destination==0&&standard;
        const string StandardNote="Fixed pieces only. Connected brushes, custom rules, effects, random timing and editable design stay in Tilekin.";
        int assistantStep=-1,destination,outputSlot;
        string paletteTarget="",savedPath,profileName="My export",dependencyNote;
        bool showProfiles;
        string[] paletteChoices;
        void StartAssistant()
        {
            if(desk!=Publish)ShowDesk(Publish);
            standard=EditorPrefs.GetBool(Pref("standard"));staticBake=EditorPrefs.GetBool(Pref("staticBake"));
            completion=savedPath=null;deskControls=true;focusCanvas=false;
            paletteChoices=ProjectPalettes();
            destination=Mathf.Clamp(EditorPrefs.GetInt(Pref("destination")),0,3);
            targetPreset=Mathf.Clamp(EditorPrefs.GetInt(Pref("external")),0,4);
            spacing=Mathf.Clamp(EditorPrefs.GetInt(Pref("gap")),0,8);
            dependencyNote=Dependencies();
            GoAssistant(0);
        }
        static string Dependencies()
        {
            var packages=UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages();
            var expected=VersionManager.TestedExtras(Application.unityVersion);
            string extras=packages.FirstOrDefault(p=>p.name=="com.unity.2d.tilemap.extras")?.version;
            if(extras==null)return "Install 2D Tilemap Extras in Package Manager.";
            if(expected==null)return "This Unity version is outside the 6000.3 and 6000.7 test targets.";
            if(extras!=expected)return "Tilemap Extras "+extras+" is installed. Tested version for this editor is "+expected+".";
            return "";
        }
        void GoAssistant(int step)
        {
            assistantStep=step;panelScroll=Vector2.zero;GUIUtility.keyboardControl=0;
            exportView=step==2?2:step>=4&&destination<2?1:0;
            Repaint();
        }
        ExportProfile CaptureProfile()=>new ExportProfile{name=profileName,folder=outputFolder,pattern=namePattern,subfolder=folderPattern,
            palette=paletteTarget,destination=destination,format=targetPreset,gap=spacing,standard=standard,staticBake=staticBake,compact=compactSheet,
            rules=!D.rules.omit,lighting=W.lighting,settings=W.manifest,split=W.split,collision=D.collision};
        void RestoreProfile(ExportProfile s)
        {
            Undo.RecordObject(draft,"Load export preset");
            profileName=s.name;outputFolder=s.folder;namePattern=s.pattern;folderPattern=s.subfolder;
            paletteTarget=s.palette;destination=s.destination;targetPreset=s.format;spacing=s.gap;standard=s.standard;staticBake=s.staticBake;compactSheet=s.compact;
            if(destination<2)
            {
                D.collision=s.collision;
                if(!StandardOutput)
                {
                    D.rules.omit=!s.rules;W.lighting=s.lighting;W.manifest=s.settings;W.split=s.split;
                }
            }
            QueueSave();Invalidate();
        }
        void Profiles()
        {
            showProfiles=EditorGUILayout.Foldout(showProfiles,"Export presets",true);
            if(!showProfiles)return;
            var list=Enumerable.Range(0,6).Select(i=>EditorPrefs.GetString(Pref("build."+i))).ToArray();
            outputSlot=Choose("Slot",outputSlot,list.Select((s,i)=>(i+1)+"   "+(s==""?"Empty":JsonUtility.FromJson<ExportProfile>(s).name)).ToArray());
            profileName=EditorGUILayout.TextField("Preset name",profileName);
            Row();
            if(Btn(list[outputSlot]==""?"Save preset":"Replace preset"))
            {
                EditorPrefs.SetString(Pref("build."+outputSlot),JsonUtility.ToJson(CaptureProfile()));
                ShowNotification(new GUIContent("Preset saved"));
            }
            using(new EditorGUI.DisabledScope(list[outputSlot]==""))
                if(Btn("Load preset"))RestoreProfile(JsonUtility.FromJson<ExportProfile>(list[outputSlot]));
            End();Note("Presets store layout and output options. Animation timing stays with the design.");
        }
        string AssistantIssue()
        {
            string issue=ExportError();
            if(issue!="")return issue;
            if(destination==3&&SystemInfo.maxTextureSize>0&&8*D.Frames*(D.size+spacing)-spacing>SystemInfo.maxTextureSize)
                return "Reduce atlas spacing or frame count for this device.";
            if(destination==1)
            {
                try{CheckTarget(paletteTarget,D.view==View.Isometric);}
                catch(Exception error){return error.Message;}
            }
            return "";
        }
        string PlannedFiles()
        {
            if(StandardOutput)return "PNG   ·   Sliced artwork\nTile assets   ·   Fixed pieces\nPalette and sample   ·   Unity prefabs\nDependencies.txt   ·   Runtime requirements";
            if(destination==2)return "PNG   ·   Sprite sheet with all frames.";
            if(destination==3)return "Atlas.png   ·   Compact tile grid\nAtlas.json   ·   Timing, masks and map"+
                (targetPreset==0||targetPreset==1?"\nTerrain.tsx   ·   Tiled tileset":"")+
                (targetPreset==0||targetPreset==2?"\nTerrain.tres   ·   Godot tileset":"")+
                (targetPreset==0||targetPreset==3?"\nTerrain.aseprite   ·   Editable frames":"")+
                (targetPreset==0||targetPreset==4?"\nTiles   ·   "+64*D.Frames+" PNGs\nMotion.gif   ·   Selected piece":"");
            return "Design   ·   Editable Unity asset\nPNG   ·   Sliced artwork\nBrush   ·   Connected terrain"+
                (D.HasBackground?"\nBase   ·   Background brush":"")+
                (D.rules.omit?"":"\nRules   ·   Paint by neighbor pattern")+
                (D.Frames>1?"\nMotion   ·   Animated pieces where frames differ":"")+
                "\nSample   ·   Playable map prefab\nPalette   ·   "+(destination==1?"Append rows to "+paletteTarget:"New paintable palette")+
                (W.lighting?"\nLighting PNGs   ·   Normal, height, occlusion, alpha and emission":"")+
                (W.manifest?"\nJSON   ·   Design settings":"")+(W.customFriction?"\nPhysics material   ·   Surface friction":"");
        }
        bool Primary(string label)
        {
            var rect=GUILayoutUtility.GetRect(1,34,GUILayout.ExpandWidth(true));
            return KeyButton(rect,label,false,"",Jade,13);
        }
        void DestinationCards()
        {
            int[] icons={FolderGlyph,GridGlyph,LayoutGlyph,10};
            string[] captions={"Create a palette","Add rows below","Artwork only","Tiled, Godot and more"};
            var area=GUILayoutUtility.GetRect(1,118,GUILayout.ExpandWidth(true));
            float span=(area.width+6)/2;
            for(int i=0;i<4;i++)
            {
                var r=new Rect(area.x+i%2*span,area.y+i/2*59,span-6,54);
                if(KeyButton(r,"",destination==i,Destinations[i]))destination=i;
                GUI.DrawTexture(new Rect(r.x+8,r.y+8,18,18),Glyph(icons[i]));
                Label(new Rect(r.x+32,r.y+4,r.width-36,24),new[]{"Unity set","Add to palette","PNG sheet","Other formats"}[i],12,Chalk,true);
                Label(new Rect(r.x+9,r.y+27,r.width-16,21),captions[i],11,Faint);
            }
        }
        void AssistantOptions()
        {
            var header=GUILayoutUtility.GetRect(1,38,GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(header,Panel);
            GUI.DrawTexture(new Rect(header.x+8,header.y+7,24,24),Glyph(10));
            Label(new Rect(header.x+40,header.y,header.width-104,38),"Export assistant",15,Chalk,true);
            Label(new Rect(header.xMax-62,header.y,53,38),(assistantStep+1)+" of 7",12,Aqua,true,TextAnchor.MiddleRight);
            var progress=GUILayoutUtility.GetRect(1,6,GUILayout.ExpandWidth(true));
            float unit=(progress.width+3)/7;
            for(int i=0;i<7;i++)EditorGUI.DrawRect(new Rect(progress.x+i*unit,progress.y,unit-3,4),i<=assistantStep?Aqua:Rule);
            Title(BuildSteps[assistantStep]);
            string issue=assistantStep>=3&&assistantStep<6?AssistantIssue():"";
            switch(assistantStep)
            {
                case 0:
                    DestinationCards();
                    if(destination==0)
                    {
                        standard=Choose("Unity output",standard?1:0,new[]{"Tilekin Native","Unity Standard"})==1;
                        if(standard)
                        {
                            staticBake=Toggle("Bake static tiles",staticBake);
                            Note(StandardNote);
                            Note(staticBake?"Uses built-in Unity tiles, first frame only.":"Moving pieces use Unity 2D Tilemap Extras.");
                        }
                        else Note("Connected brushes and effects require the Tilekin runtime.");
                    }
                    if(destination==1)
                    {
                        var names=new[]{"Select a palette"}.Concat(paletteChoices).ToArray();
                        int sel=Choose("Append to",Array.IndexOf(paletteChoices,paletteTarget)+1,names);
                        paletteTarget=sel==0?"":names[sel];
                        Note(paletteChoices.Length==0?"Create a new Unity set first.":"Adds rows below existing tiles. The original rows stay in place.");
                    }
                    if(destination==3)targetPreset=Choose("Format",targetPreset,External);
                    namePattern=EditorGUILayout.TextField("Name template",namePattern);
                    if(destination<2)
                    {
                        folderPattern=EditorGUILayout.TextField("Subfolder",folderPattern);
                        Note("Parent folder   /   "+outputFolder);
                        if(Btn("Choose Assets folder"))Run(()=>{var path=Parent();if(path!=null)outputFolder=path;});
                    }
                    else Note("Choose the file location during Export.");
                    Profiles();break;
                case 1:
                    if(destination==3)
                    {
                        spacing=Slide("Atlas spacing",spacing,0,8);
                        Note("External atlases use a compact grid. Aseprite uses unpadded frames.");
                    }
                    else SheetPicker(GUILayoutUtility.GetRect(1,26,GUILayout.ExpandWidth(true)));
                    Note("Hollow groups neighbors around openings. Compact minimizes empty space.");
                    break;
                case 2:
                    EditorGUI.BeginChangeCheck();
                    if(destination<2)
                    {
                        if(!StandardOutput)D.rules.omit=!Toggle("Include Rule Tile",!D.rules.omit);
                        D.collision=(Collision)EditorGUILayout.EnumPopup("Collisions",D.collision);
                        if(!StandardOutput){W.split=Toggle("Separate maps",W.split);W.lighting=Toggle("Lighting PNGs",W.lighting);
                        W.manifest=Toggle("Settings JSON",W.manifest);}
                    }
                    else Note("Unity brushes and colliders stay in Unity. The sheet contains artwork.");
                    D.animate=Toggle("Animate",D.animate);
                    if(D.animate)
                    {
                        D.fps=Slide("Frames/sec",D.fps,1,60);
                        if(destination<2&&!StandardOutput){D.syncStart=!Toggle("Random starts",!D.syncStart);D.speedVariation=Slide("Speed variation",D.speedVariation,0,MotionCells.MaxVariation);}
                    }
                    if(EditorGUI.EndChangeCheck()){Invalidate();QueueSave();}
                    Note("Changes here update your design. Use Undo to revert.");
                    Profiles();break;
                case 3:
                    if(StandardOutput)Note(StandardNote);
                    else if(destination<2)Note("The native palette needs the Tilekin runtime. Use Unity Standard for fixed pieces without Tilekin.");
                    if(Btn("Review tile quality")){Run(()=>{ShowDesk(QualityDesk);qualityReturn=true;});GUIUtility.ExitGUI();}
                    if(issue=="")EditorGUILayout.HelpBox("Design, dimensions and destination passed.",MessageType.Info);
                    if(dependencyNote!="")EditorGUILayout.HelpBox(dependencyNote,MessageType.Warning);
                    if(unsavedCanvas)EditorGUILayout.HelpBox("Unapplied pixels will be excluded. Return to Pixels and apply them first.",MessageType.Warning);
                    if(!D.rules.omit&&D.rules.layout==RuleLayout.CustomOnly&&D.rules.custom.Count==0)Note("Custom rules are empty. Only the fallback will paint.");
                    if(D.animate&&D.Frames<2)Note("Add frames in Timeline for visible motion.");
                    break;
                case 4:case 5:
                    Note(Destinations[destination]+"   /   "+OutputName);
                    if(destination<2)Note(outputFolder+(folderPattern!=""?"/"+ExpandPattern(folderPattern):""));
                    if(destination==1)EditorGUILayout.HelpBox("Append to "+paletteTarget+". Existing rows are preserved.",MessageType.Warning);
                    foreach(var file in PlannedFiles().Split('\n'))
                    {
                        var row=GUILayoutUtility.GetRect(1,25,GUILayout.ExpandWidth(true));
                        EditorGUI.DrawRect(row,Panel);
                        GUI.DrawTexture(new Rect(row.x+6,row.y+5,15,15),Glyph(file.StartsWith("PNG")?LayoutGlyph:StackGlyph));
                        Label(new Rect(row.x+28,row.y,row.width-32,25),file,12,Chalk);
                    }
                    break;
                case 6:
                    if(destination<2)
                    {
                        Note(completion);
                        Note(StandardOutput?"Paint with individual fixed pieces. Select a Tilemap as your target in Unity.":"Select the first brush, choose a Tilemap in Unity and paint connected ground.");
                        if(Btn("Open Tile Palette"))OpenPalette(completedPalette);
                        if(Btn("Select export folder"))Selection.activeObject=AssetDatabase.LoadMainAssetAtPath(completedFolder);
                        if(Btn("Select sample prefab"))Selection.activeObject=AssetDatabase.LoadMainAssetAtPath(completedFolder+"/"+Path.GetFileName(completedFolder)+" Sample.prefab");
                    }
                    else {Note(savedPath);if(Btn("Show output"))EditorUtility.RevealInFinder(savedPath);}
                    if(Btn("Start another export")){StartAssistant();GUIUtility.ExitGUI();}
                    break;
            }
            if(issue!="")EditorGUILayout.HelpBox(issue+" Return to Destination to change output settings.",MessageType.Error);
            if(Btn("Return to export tools")){if(StandardOutput)completion=null;assistantStep=-1;panelScroll=Vector2.zero;GUIUtility.ExitGUI();}
        }
        void AssistantFooter()
        {
            string issue=assistantStep>=3?AssistantIssue():"";
            GUILayout.Space(5);Row();
            if(assistantStep>0&&Btn("Back",Width(75),Height(32))){GoAssistant(assistantStep-1);GUIUtility.ExitGUI();}
            using(new EditorGUI.DisabledScope(issue!=""||assistantStep==0&&destination==1&&paletteTarget==""))
                if(Primary(assistantStep==5?new[]{"Build Unity set","Append to palette","Save PNG…","Export files…"}[destination]:"Next   ›"))
                {
                    if(assistantStep==5)Run(()=>ExecuteAssistant());
                    else GoAssistant(assistantStep+1);
                    GUIUtility.ExitGUI();
                }
            End();
        }
        void ExecuteAssistant()
        {
            if(!ConfirmAppliedArt())return;
            string issue=AssistantIssue();if(issue!="")throw new InvalidOperationException(issue);
            try
            {
                if(destination<=1){PublishSet(destination==1?paletteTarget:null);EditorPrefs.SetBool(Pref("firstPalette"),true);}
                else if(destination==2)
                {
                    var path=EditorUtility.SaveFilePanel("Save sprite sheet","",OutputName,"png");
                    if(path=="")return;
                    File.WriteAllBytes(path,StudioPng(D,Layout));savedPath=path;AssetDatabase.Refresh();
                }
                else
                {
                    var dir=EditorUtility.OpenFolderPanel("Choose parent folder","","");if(dir=="")return;
                    string folder=Path.Combine(dir,OutputName+" Exchange");
                    string dest=folder;int n=1;
                    while(Directory.Exists(dest)||File.Exists(dest))dest=folder+" "+(++n);
                    ExchangeWriter.Write(draft,dest,spacing,targetPreset,cell,true);savedPath=dest;
                }
                EditorPrefs.SetBool(Pref("standard"),standard);EditorPrefs.SetBool(Pref("staticBake"),staticBake);
                RememberOutput();EditorPrefs.SetInt(Pref("destination"),destination);
                EditorPrefs.SetInt(Pref("external"),targetPreset);EditorPrefs.SetInt(Pref("gap"),spacing);
                GoAssistant(6);
            }
            catch(OperationCanceledException){ShowNotification(new GUIContent("Export canceled"));}
        }
    }
}
