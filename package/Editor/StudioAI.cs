using System;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEditor;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        const int AIPage=3;
        [NonSerialized] CodexProposal running;
        [NonSerialized] IntegrationSession.Item aiPinned,shownReference;
        [NonSerialized] string brief="";
        [NonSerialized] int aiMode,aiSource;
        [NonSerialized] bool showSetup,showHistory;
        [NonSerialized] double refreshJob;
        [NonSerialized] int inspectFrame;
        [MenuItem("Tools/Tilekin/AI Workspace",false,4)]
        public static void OpenAI()
        {
            OpenIntegrations();
            var ui=GetWindow<StudioWindow>();
            ui.integrationPage=AIPage;
            ui.deskControls=true;
            ui.panelScroll=Vector2.zero;
        }
        void AIChoose(IntegrationSession.Item item)
        {
            ChooseCopy(item);
            integrationPage=AIPage;aiSource=2;
            integrationError=integrationNotice="";
            if(Event.current!=null)GUI.FocusControl(null);
        }
        void NewProposal(IntegrationSession.Item item,string text,string reply)
        {
            item.prompt=text;item.reply=reply;
            aiPinned=hub.items.FirstOrDefault(x=>x.id==item.parent);
            if(desk==IntegrationDesk&&integrationPage==AIPage)AIChoose(item);
            else {hub.selected=item;aiSource=2;}
            brief="";
            if(desk!=IntegrationDesk||integrationPage!=AIPage)ShowNotification(new GUIContent("Your preview is ready in AI Workspace"));
        }
        IntegrationSession.Item Basis()
        {
            if(aiSource==0)return null;
            if(aiSource==1)return new IntegrationSession.Item{set=TerrainBuilder.FromDesign(draft)};
            return hub.selected??throw new InvalidOperationException("Choose a version or start a new set.");
        }
        void CheckBrief()
        {
            if(string.IsNullOrWhiteSpace(brief))throw new ArgumentException("Describe a terrain or choose an example below.");
            if(brief.Length>360)throw new ArgumentException("Shorten the prompt to 360 characters.");
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode to make a preview.");
            if(hub.items.Count>=16)throw new InvalidOperationException("Save a version and remove it from History to make room.");
        }
        void SubmitLocal()
        {
            CheckBrief();
            var input=new TerrainRequest{prompt=brief.Trim()};
            var basis=Basis();
            var item=hub.Suggest(input,basis,false);
            NewProposal(item,brief.Trim(),"");
        }
        void SubmitCodex(string executable)
        {
            CheckBrief();
            if(running!=null)throw new InvalidOperationException("Wait for the current preview or cancel it.");
            running=new CodexProposal(executable,brief.Trim(),Basis());
            EditorApplication.update+=PollCodex;
            EditorApplication.playModeStateChanged+=StopForPlay;
        }
        void StopForPlay(PlayModeStateChange change)
        {
            if(change==PlayModeStateChange.ExitingEditMode)StopCodex("Cancelled for Play Mode. Retry in Edit Mode.");
        }
        void StopCodex(string notice)
        {
            EditorApplication.update-=PollCodex;
            EditorApplication.playModeStateChanged-=StopForPlay;
            running?.Dispose();running=null;
            if(notice!="")integrationNotice=notice;
        }
        void PollCodex()
        {
            if(!this||running==null){StopCodex("");return;}
            double now=EditorApplication.timeSinceStartup;
            if(now<refreshJob)return;
            refreshJob=now+.25;
            try
            {
                if(running.Complete)
                {
                    var plan=running.Read();
                    var set=CodexProposal.Build(plan,running.source);
                    var item=hub.Add(set,"Codex");
                    item.parent=running.source?.id??"";
                    string text=running.prompt;
                    StopCodex("");
                    NewProposal(item,text,plan.summary);
                }
                else if(now-running.start>120)StopCodex("Time limit reached. Retry with a shorter prompt or use Local.");
            }
            catch(Exception e)
            {
                StopCodex("");integrationError=e.Message+" Your draft is unchanged. Revise the prompt and try again.";
            }
            Repaint();
        }
        void AIPreset(string text)
        {
            brief=text;
            if(Event.current!=null)GUI.FocusControl(null);integrationError=integrationNotice="";
        }
        void AIAlternatives(int count)
        {
            var original=hub.selected;
            var options=hub.Variants(original,"seed",count,false);
            aiPinned=original;
            AIChoose(options[0]);compareView=2;showHistory=true;
        }
        void RemoveVersion(IntegrationSession.Item item)
        {
            if(!Application.isBatchMode&&!EditorUtility.DisplayDialog("Remove working copy?",
                item.Label+" will leave this session. Save a copy first to keep it. Any export request for this copy will be declined.","Remove copy","Keep copy"))return;
            ClearVersions();
            if(aiPinned==item)aiPinned=null;
            hub.Remove(item);RefreshArt();changeMode=0;
            aiSource=hub.selected==null?0:2;panelScroll=Vector2.zero;
        }
        bool PromptFooter=>desk==IntegrationDesk&&integrationPage==AIPage&&running==null&&TabHeight<610;
        void PromptAction()
        {
            if(aiMode==0)
            {
                if(Primary("Preview a copy")){HandleIntegration(SubmitLocal);GUIUtility.ExitGUI();}
                return;
            }
            var executable=CodexProposal.Installed();
            if(executable=="")
            {
                if(Primary("Choose Codex executable…")){PickCLI();GUIUtility.ExitGUI();}
                return;
            }
            if(!Primary("Send to Codex"))return;
            if(EditorUtility.DisplayDialog("Send this prompt to Codex?",
                "Tilekin will run "+executable+" in a temporary folder with a read-only sandbox. Your CLI configuration applies. Codex receives the prompt, the terrain catalog and selected settings. You can review the result before applying it.","Send prompt","Cancel"))
                HandleIntegration(()=>SubmitCodex(executable));
            panelScroll=Vector2.zero;GUIUtility.ExitGUI();
        }
        void PickCLI()
        {
            var file=EditorUtility.OpenFilePanel("Select Codex executable","","");
            if(file=="")return;
            if(Path.GetFileName(file)=="codex"||Path.GetFileName(file)=="codex.exe")
            {
                EditorPrefs.SetString("Tilekin.CodexExecutable",file);
                integrationError="";integrationNotice="Codex selected. Send a prompt to test it.";
            }
            else integrationError="Choose the codex or codex.exe binary.";
        }
        void WorkspaceExport()
        {
            var item=hub.selected;
            if(item!=null&&EditorUtility.DisplayDialog("Create a new Unity set?",item.set.Design.title+" will be exported to a new folder in Assets. Your current draft stays unchanged.","Create palette","Cancel"))
                HandleIntegration(()=>{lastExport=item.set.ExportPalette();integrationPage=2;panelScroll=Vector2.zero;deskControls=true;},"Created a new Unity set.");
            GUIUtility.ExitGUI();
        }
        [NonSerialized] readonly Texture2D[] versionArt=new Texture2D[4];
        [NonSerialized] readonly string[] versionIds=new string[4];
        void ClearVersions()
        {
            for(int i=0;i<versionArt.Length;i++){DisposeTexture(ref versionArt[i]);versionIds[i]=null;}
        }
        void VersionStrip()
        {
            // Keep the entire history scannable without rendering 16 full map textures.
            var r=GUILayoutUtility.GetRect(1,60,GUILayout.ExpandWidth(true));
            int activeIndex=hub.items.IndexOf(hub.selected);
            int visible=Math.Min(4,hub.items.Count);
            int start=Math.Max(0,Math.Min(activeIndex-1,hub.items.Count-visible));
            float width=(r.width+5)/visible;
            for(int i=0;i<visible;i++)
            {
                int index=start+i;
                var v=hub.items[index];var d=v.set.Design;
                if(versionIds[i]!=v.id||!versionArt[i])
                {
                    DisposeTexture(ref versionArt[i]);versionArt[i]=v.set.MapTexture();versionIds[i]=v.id;
                }
                var box=new Rect(r.x+i*width,r.y+1,width-5,54);
                if(KeyButton(box,"",v==hub.selected,"View version "+(index+1)+" · "+d.title))
                {
                    AIChoose(v);GUIUtility.ExitGUI();
                }
                var thumb=new Rect(box.x+4,box.y+4,Math.Min(box.width*.47f,61),44);
                GUI.DrawTexture(thumb,versionArt[i],ScaleMode.ScaleToFit);
                var region=new Rect(thumb.xMax,box.y+4,box.xMax-thumb.xMax-2,44);
                Label(region,"V"+(index+1)+(v==aiPinned?"\nRef":""),12,v==hub.selected?Aqua:Chalk,true,TextAnchor.MiddleCenter);
            }
        }
        void AIOptions()
        {
            var item=hub.selected;
            if(running!=null)
            {
                Title("Creating a preview");
                Note(running.prompt);
                Note("Waiting for Codex   ·   "+(int)(EditorApplication.timeSinceStartup-running.start)+" s of 120 s");
                if(Btn("Cancel request",Height(32))){StopCodex("Cancelled. Your prompt is ready to edit.");GUIUtility.ExitGUI();}
                return;
            }
            if(item!=null)
            {
                if(hub.items.Count>1)VersionStrip();
                Title("Version "+(hub.items.IndexOf(item)+1)+" of "+hub.items.Count);
                Note(item.set.Design.title+"   ·   "+item.origin+(item.shared?"   ·   Shared":"   ·   Private"));
                if(!string.IsNullOrEmpty(item.prompt)&&!showHistory)Note("Prompt   ·   "+item.prompt);
                if(!string.IsNullOrEmpty(item.reply))Note(item.reply);
                Row();
                if(Btn(showHistory?"Hide history":"History ("+hub.items.Count+")",Height(28))){showHistory=!showHistory;GUIUtility.ExitGUI();}
                if(Btn("Compare variants",Height(28))){HandleIntegration(()=>AIAlternatives(3));GUIUtility.ExitGUI();}
                End();
                if(showHistory)AIHistory();
            }
            Title(item==null?"Describe your tileset":"What would you change?");
            var modeBar=GUILayoutUtility.GetRect(1,34,GUILayout.ExpandWidth(true));
            for(int i=0;i<2;i++)
            {
                float width=(modeBar.width-6)/2;
                if(KeyButton(new Rect(modeBar.x+i*(width+6),modeBar.y,width,30),i==0?"Local cues":"Codex",aiMode==i))
                {aiMode=i;integrationError=integrationNotice="";GUIUtility.ExitGUI();}
            }
            string[] sources=item==null?new[]{"New tileset","Current draft"}:new[]{"New tileset","Current draft","Selected version"};
            aiSource=Choose("Start from",Math.Min(aiSource,sources.Length-1),sources);
            Note(aiMode==0?"Offline. Try a material, color, season or speed.":"Codex receives your prompt and selected terrain settings. Your CLI account and usage limits apply.");
            GUI.SetNextControlName("Terrain prompt");
            var promptStyle=new GUIStyle(EditorStyles.textArea){wordWrap=true,fontSize=13,padding=new RectOffset(9,9,7,7)};
            brief=EditorGUILayout.TextArea(brief,promptStyle,Height(68));
            if(brief.Length>300)Note(brief.Length+" / 360 characters");
            Row();
            if(aiSource==0)
            {
                if(Btn("Moonlit moss",Height(27)))AIPreset("24 px platformer, purple moss, roots, glowing mushrooms, animated water, random starts, rule tiles");
                if(Btn("Snow path",Height(27)))AIPreset("16 px path, snow, blue, winter, rule tiles");
                if(Btn("Lava",Height(27)))AIPreset("32 px platformer, lava, orange, animated, warmer");
            }
            else
            {
                if(Btn("Cooler",Height(27)))AIPreset("Cooler, darker");
                if(Btn("Animate",Height(27)))AIPreset("Animated water, random starts");
                if(Btn("Autumn",Height(27)))AIPreset("Autumn, warmer");
            }
            End();
            GUILayout.Space(4);
            if(!PromptFooter)PromptAction();
            if(aiMode==1)
            {
                string executable=CodexProposal.Installed();
                showSetup=EditorGUILayout.Foldout(showSetup,"Codex setup",true);
                if(showSetup||executable=="")
                {
                    if(executable!="")Note(executable);
                    Note("Use a current Codex CLI. Sign in with codex login before sending. Only choose a trusted executable.");
                    if(executable!=""&&Btn("Change Codex executable…",Height(28))){PickCLI();GUIUtility.ExitGUI();}
                }
            }
            if(item!=null)
            {
                GUILayout.Space(8);
                Title("Keep this version");
                var d=item.set.Design;
                Note(item.set.Kind+"   ·   "+d.size+" px   ·   "+d.Frames+" frames"+(d.Frames>1?" at "+d.fps+" fps":""));
                Row();
                if(Btn("Apply to Advanced",Height(32))){HandleIntegration(ApplyCopy);GUIUtility.ExitGUI();}
                if(TabWidth<820&&Btn("Save copy…",Height(32)))HandleIntegration(SaveWorkingCopy);
                if(TabWidth<480){End();Row();}
                if(Btn("Check artwork",Height(32))){HandleIntegration(()=>review=TerrainReview.Inspect(item.set));GUIUtility.ExitGUI();}
                End();
                if(review!=null)
                {
                    Note(review.edgeDifferences+" differences across "+review.comparedPairs+" edge checks.");
                    foreach(string note in review.notes)Note(note);
                }
                if(TabWidth<820&&Btn("Export Unity palette…",Height(28)))WorkspaceExport();
            }
            GUILayout.Space(6);
            if(Btn("Use an external MCP client",Height(28))){integrationPage=1;panelScroll=Vector2.zero;GUIUtility.ExitGUI();}
            Note("Versions last until Studio closes or scripts reload. Save a copy to keep it.");
        }
        void AIHistory()
        {
            var item=hub.selected;
            int index=hub.items.IndexOf(item);
            string[] choices=hub.items.Select((x,i)=>(i+1)+"   "+x.set.Design.title).ToArray();
            int next=Choose("Preview",index,choices);
            if(index!=next){AIChoose(hub.items[next]);GUIUtility.ExitGUI();}
            int baseline=aiPinned==null?0:hub.items.IndexOf(aiPinned)+1;
            int other=Choose("Compare with",baseline,new[]{"Current draft"}.Concat(choices).ToArray());
            if(other!=baseline)
            {
                aiPinned=other==0?null:hub.items[other-1];compareView=2;
                if(TabWidth<820)deskControls=false;
                RefreshArt();GUIUtility.ExitGUI();
            }
            if(!string.IsNullOrWhiteSpace(item.prompt))
            {
                Note("Prompt   ·   "+item.prompt);
                if(Btn("Reuse prompt",Height(26))){AIPreset(item.prompt);aiSource=0;
                    var parent=hub.items.FirstOrDefault(x=>x.id==item.parent);
                    if(parent!=null){hub.selected=parent;aiSource=2;RefreshArt();}
                    else if(item.parent!="")aiSource=1;
                    GUIUtility.ExitGUI();}
            }
            if(Btn("Remove this version…",Height(26))){RemoveVersion(item);GUIUtility.ExitGUI();}
        }
    }
}
