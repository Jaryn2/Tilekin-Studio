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
        const int IntegrationDesk=18;
        [NonSerialized] readonly IntegrationSession hub=new IntegrationSession();
        [NonSerialized] TilekinBridge connection;
        [NonSerialized] TerrainReview review;
        [NonSerialized] Texture2D beforeArt,afterArt;
        [NonSerialized] IntegrationSession.Item rendered;
        [NonSerialized] StudioDesign referenceDesign;
        int integrationPage,apiPort=48237,changeMode,variantType,seenRevision=-1,compareView=1;
        string cue="Darker, cooler, animated water",integrationNotice="",integrationError="";
        bool Connected=>connection?.Active==true;
        static readonly string[] IntegrationPages={"Assist","Connect","Activity","Create"};
        [MenuItem("Tools/Tilekin/Integrations",false,5)]
        public static void OpenIntegrations()
        {
            var ui=GetWindow<StudioWindow>("Tilekin Studio");
            ui.Show();ui.choosingLesson=false;
            if(ui.lesson>=0)ui.StopLesson(false);
            ui.ShowDesk(IntegrationDesk);
        }
        void PrepareIntegration()
        {
            if(hub.Pending!=null)integrationPage=2;
            if(!hasDraft&&hub.items.Count==0)changeMode=1;
            integrationNotice=integrationError="";
            RefreshArt();
        }
        void ReleaseIntegration()
        {
            ClearVersions();StopCodex("");connection?.Dispose();connection=null;
            DisposeTexture(ref beforeArt);DisposeTexture(ref afterArt);
            rendered=null;seenRevision=-1;
        }
        void RefreshArt()
        {
            if(seenRevision!=revision||!beforeArt||shownReference!=aiPinned)
            {
                DisposeTexture(ref beforeArt);
                shownReference=aiPinned;var baseline=aiPinned?.set??TerrainBuilder.FromDesign(draft);
                beforeArt=baseline.MapTexture(inspectFrame%baseline.Design.Frames);
                seenRevision=revision;
            }
            if(rendered==hub.selected&&(rendered==null||afterArt))return;
            if(inspectFrame!=0){DisposeTexture(ref beforeArt);beforeArt=(aiPinned?.set??TerrainBuilder.FromDesign(draft)).MapTexture();}
            DisposeTexture(ref afterArt);rendered=hub.selected;review=null;inspectFrame=0;
            if(rendered!=null)afterArt=rendered.set.MapTexture();
        }
        void RemoteChanged()
        {
            if(!this)return;
            if(Connected&&hub.items.LastOrDefault() is IntegrationSession.Item incoming&&incoming.shared&&incoming.origin=="Client proposal"&&lastIncoming!=incoming.id)
            {
                lastIncoming=incoming.id;
                if(desk!=IntegrationDesk)ShowNotification(new GUIContent("New working copy in Integrations"));
            }
            if(hub.Pending!=null&&desk!=IntegrationDesk&&lastRequest!=hub.Pending.id)ShowNotification(new GUIContent("Review export in Integrations"));
            lastRequest=hub.Pending?.id;
            Repaint();
        }
        string lastRequest,inspectedRequest,lastExport,lastIncoming;
        void SaveWorkingCopy()
        {
            var item=hub.selected;
            var path=EditorUtility.SaveFilePanelInProject("Save working copy",SafeName(item.set.Design.title)+" Design","asset","New editable copy");
            if(string.IsNullOrEmpty(path))return;
            var asset=item.set.Generate();
            try
            {
                AssetDatabase.CreateAsset(asset,AssetDatabase.GenerateUniqueAssetPath(path));
                AssetDatabase.SaveAssets();EditorGUIUtility.PingObject(asset);
                hub.Log("Saved an editable copy");integrationNotice="Design saved in Assets.";
            }
            finally{if(!AssetDatabase.Contains(asset))DestroyImmediate(asset);}
        }
        void ConnectLocal()
        {
            if(!Connected)connection=new TilekinBridge(hub,apiPort,RemoteChanged);
        }
        void HandleIntegration(Action action,string success="")
        {
            integrationError=integrationNotice="";
            try{action();integrationNotice=success;}
            catch(Exception e) when(!(e is ExitGUIException)){integrationError=e.Message;panelScroll=Vector2.zero;}
            Repaint();
        }
        void ChooseCopy(IntegrationSession.Item next)
        {
            hub.selected=next;compareView=1;review=null;
            RefreshArt();integrationPage=0;
            if(TabWidth<820)deskControls=false;
            panelScroll=Vector2.zero;
        }
        void ApplyCopy()
        {
            var item=hub.selected;
            if(item==null)return;
            using var temp=new DesignScope(item.set.Generate());
            if(unsavedCanvas&&HasCanvas&&!Application.isBatchMode&&!EditorUtility.DisplayDialog("Save a checkpoint and apply?",
                "Your unfinished drawing will stay in Projects → History. Applying this copy replaces the current Advanced draft.","Save and apply","Cancel"))return;
            Checkpoint("Before integration edit");
            Undo.RegisterCompleteObjectUndo(draft,"Apply Tilekin suggestion");
            EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(temp.asset),draft);
            draft.hideFlags=HideFlags.HideAndDontSave;
            ResetPanels();BackToDesign();ResumeAdvanced();SaveWorkspace();
            hub.Log("Applied "+item.id.Substring(0,5));
        }
        readonly struct DesignScope:IDisposable
        {
            internal readonly StudioDesign asset;
            internal DesignScope(StudioDesign asset){this.asset=asset;}
            public void Dispose()=>UnityEngine.Object.DestroyImmediate(asset);
        }
        void IntegrationStage(Rect a)
        {
            RefreshArt();
            var item=hub.selected;
            var reference=aiPinned?.set.Design??D;
            var d=item!=null&&compareView==0?reference:item?.set.Design??D;
            string status=item==null?(hasDraft?"Current draft":"Example"):item.shared?"Shared copy":"Private copy";
            if(item!=null&&compareView==0)status=aiPinned==null?"Current draft":"Version "+(hub.items.IndexOf(aiPinned)+1);
            if(item!=null&&compareView==2)status=(aiPinned==null?"Draft":"V"+(hub.items.IndexOf(aiPinned)+1))+"  /  V"+(hub.items.IndexOf(item)+1);
            StageCaption(a,d.title,status+"   ·   "+d.size+" px   ·   "+d.Frames+" frames   ·   "+(d.rules.omit?"Fixed tiles":"Rules on"));
            float w=(a.width-8)/3;
            using(new EditorGUI.DisabledScope(item==null))
                for(int i=0;i<3;i++)
                    if(KeyButton(new Rect(a.x+i*(w+4),a.y+49,w,29),new[]{"Before","After","Split"}[i],(item==null?0:compareView)==i))compareView=i;
            bool timeline=item!=null&&compareView!=0&&d.Frames>1&&a.height>=214;
            var art=new Rect(a.x,a.y+87,a.width,Math.Max(12,a.height-(timeline?168:134)));
            if(timeline)
            {
                float y=a.yMax-72;
                Label(new Rect(a.x,y,103,26),"Frame "+(inspectFrame+1)+" / "+d.Frames,12,Faint);
                int wanted=EditorGUI.IntSlider(new Rect(a.x+106,y+3,a.width-106,22),inspectFrame+1,1,d.Frames)-1;
                if(inspectFrame!=wanted)
                {
                    HandleIntegration(()=>{
                        var texture=item.set.MapTexture(wanted);
                        if(reference.Frames>1)
                        {
                            DisposeTexture(ref beforeArt);
                            beforeArt=(aiPinned?.set??TerrainBuilder.FromDesign(draft)).MapTexture(wanted%reference.Frames);
                        }
                        DisposeTexture(ref afterArt);afterArt=texture;inspectFrame=wanted;
                    });
                }
            }
            EditorGUI.DrawRect(art,Back);
            if(item!=null&&compareView==2)
            {
                GUI.DrawTexture(art,beforeArt,ScaleMode.ScaleToFit);
                GUI.BeginClip(new Rect(art.center.x,art.y,art.width/2,art.height));
                GUI.DrawTexture(new Rect(-art.width/2,0,art.width,art.height),afterArt,ScaleMode.ScaleToFit);
                GUI.EndClip();
                EditorGUI.DrawRect(new Rect(art.center.x-1,art.y,2,art.height),Honey);
            }
            else GUI.DrawTexture(art,item==null||compareView==0?beforeArt:afterArt,ScaleMode.ScaleToFit);
            var selected=item==null||compareView==0?reference:d;
            var colors=selected.Find(PartType.Surface)?.colors;
            if(colors!=null)
                for(int j=0;j<6;j++)
                {
                    var rect=new Rect(a.x+a.width*j/6,a.yMax-36,a.width/6-2,32);
                    EditorGUI.DrawRect(rect,ColorOf(colors[j]));
                    string hex="#"+colors[j].ToString("X6");
                    if(Activate(rect,"Copy "+hex)){EditorGUIUtility.systemCopyBuffer=hex;ShowNotification(new GUIContent(hex+" copied"));}
                }
        }
        void IntegrationOptions()
        {
            RefreshArt();
            var header=GUILayoutUtility.GetRect(1,40,GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(new Rect(header.x,header.y,header.width,36),Panel);
            GUI.DrawTexture(new Rect(header.x+6,header.y+4,26,26),Glyph(31));
            Label(new Rect(header.x+40,header.y,145,34),integrationPage==AIPage?"Terrain designer":"Integrations",16,Chalk,true);
            Label(new Rect(header.xMax-148,header.y,140,34),Connected?"API   ·   "+connection.Minutes+" min":integrationPage==AIPage?(aiMode==0?"Local":"Codex CLI"):"Offline",12,Connected?Aqua:Faint,true,TextAnchor.MiddleRight);
            var row=GUILayoutUtility.GetRect(1,34,GUILayout.ExpandWidth(true));
            float span=(row.width+4)/4;
            for(int column=0;column<4;column++)
            {
                int i=(column+3)%4;
                string label=i==2&&hub.Pending!=null?"Review":IntegrationPages[i];
                if(KeyButton(new Rect(row.x+column*span,row.y,span-4,30),label,integrationPage==i))
                {integrationPage=i;integrationError=integrationNotice="";GUI.FocusControl(null);panelScroll=Vector2.zero;GUIUtility.ExitGUI();}
            }
            if(integrationError!="")EditorGUILayout.HelpBox(integrationError,MessageType.Warning);
            if(integrationNotice!="")Note(integrationNotice);
            if(hub.Pending!=null&&integrationPage!=2&&Btn("Review export request",Height(29))){integrationPage=2;panelScroll=Vector2.zero;GUIUtility.ExitGUI();}
            var newest=hub.items.LastOrDefault(i=>i.shared);
            if(running==null&&Connected&&newest!=null&&newest.shared&&newest!=hub.selected&&newest.origin=="Client proposal"&&
                Btn("View latest client proposal",Height(28)))
            {if(integrationPage==AIPage)AIChoose(newest);else ChooseCopy(newest);GUIUtility.ExitGUI();}
            if(integrationPage==AIPage)AIOptions();
            else if(integrationPage==0)AssistOptions();
            else if(integrationPage==1)ConnectionOptions();
            else ActivityOptions();
        }
        void AssistOptions()
        {
            if(hub.items.Count>0)
            {
                int index=hub.items.IndexOf(hub.selected);
                int next=EditorGUILayout.Popup("Working copy",Math.Max(0,index),hub.items.Select(p=>p.Label).ToArray());
                if(index!=next){ChooseCopy(hub.items[next]);GUIUtility.ExitGUI();}
                var item=hub.selected;
                Note(item.origin+"   ·   "+(item.shared?"Shared":"Private")+"   ·   "+item.set.Design.size+" px");
                if(Primary("Apply to Advanced")){HandleIntegration(ApplyCopy);GUIUtility.ExitGUI();}
                Row();
                if(Btn("Check artwork")){HandleIntegration(()=>review=TerrainReview.Inspect(item.set));GUIUtility.ExitGUI();}
                if(Btn("Save copy…"))HandleIntegration(SaveWorkingCopy);
                if(Btn("Remove"))
                {
                    RemoveVersion(item);GUIUtility.ExitGUI();
                }
                End();
                if(review!=null)
                {
                    foreach(var tip in review.notes)Note(tip);
                    var chips=GUILayoutUtility.GetRect(1,30,GUILayout.ExpandWidth(true));
                    for(int j=0;j<7;j++)
                    {
                        string color=j==6?review.complement:review.palette[j];
                        float span=(chips.width-6)/7;
                        var swatch=new Rect(chips.x+span*j+(j==6?6:0),chips.y,span-2,26);
                        EditorGUI.DrawRect(swatch,ColorOf(Convert.ToInt32(color.Substring(1),16)));
                        if(Activate(swatch,"Copy "+color)){EditorGUIUtility.systemCopyBuffer=color;ShowNotification(new GUIContent("Copied "+color));}
                    }
                    Note("Suggested accent   "+review.complement);
                    Row();
                    if(Btn("Try "+review.suggestedFps+" fps"))
                    {
                        HandleIntegration(()=>ChooseCopy(hub.Suggest(new TerrainRequest{fps=review.suggestedFps,frames=Math.Max(2,item.set.Design.frames)},item,false)));
                        GUIUtility.ExitGUI();
                    }
                    if(Btn("Copy palette"))EditorGUIUtility.systemCopyBuffer=string.Join(" ",review.palette);
                    End();
                    if(review!=null&&Btn("Learn   ·   "+review.lesson)){BeginLesson();lessonQuery=review.lesson;GUIUtility.ExitGUI();}
                }
            }
            GUILayout.Space(6);
            Title("Try a change");
            string[] modes=hub.selected==null?new[]{"Current terrain","New set"}:new[]{"Current terrain","New set","Working copy"};
            changeMode=Choose("Start from",Math.Min(modes.Length-1,changeMode),modes);
            cue=EditorGUILayout.TextArea(cue,new GUIStyle(EditorStyles.textArea){wordWrap=true},Height(44));
            Row();
            if(Btn("Autumn"))cue="Autumn, warmer";
            if(Btn("Frost"))cue="Winter, cooler, slower";
            if(Btn("Forest")){cue="16 px platformer, purple grass, glowing mushrooms, animated water";changeMode=1;}
            End();
            if(Primary("Preview a copy"))
            {
                HandleIntegration(()=>{
                    var source=changeMode==1?null:changeMode==2?hub.selected:new IntegrationSession.Item{set=TerrainBuilder.FromDesign(draft)};
                    ChooseCopy(hub.Suggest(new TerrainRequest{prompt=cue},source,false));changeMode=2;
                });
                GUIUtility.ExitGUI();
            }
            Note("Offline suggestions recognize short cues such as darker, winter or faster. Connect an MCP client for open-ended AI edits.");
            GUILayout.Space(9);
            Title("Explore alternatives");
            variantType=Choose("Collection",variantType,new[]{"Three variations","Four seasons","Ground, path and ledges"});
            if(Btn("Make collection",Height(29)))
            {
                HandleIntegration(()=>{
                    var source=hub.selected??new IntegrationSession.Item{set=TerrainBuilder.FromDesign(draft)};
                    var results=hub.Variants(source,new[]{"seed","seasons","biome"}[variantType],3,false);
                    ChooseCopy(results[0]);changeMode=2;
                });
                GUIUtility.ExitGUI();
            }
            GUILayout.Space(8);Title("Match a style");
            if(Btn("Match a single PNG…",Height(28)))
            {
                var path=EditorUtility.OpenFilePanel("Match one square tile","","png");
                if(path!="")HandleIntegration(()=>{
                    var bitmap=DecodeTile(path,null);
                    var size=Library.Sizes.OrderBy(n=>Math.Abs(n-bitmap.size)).First();
                    var edge=bitmap.pixels.Contains(-1)?BorderStyle.Ink:Pigment.Extract(bitmap.pixels,9).Length<5?BorderStyle.CutStone:BorderStyle.Soft;
                    ChooseCopy(hub.Add(TerrainBuilder.FromTile(bitmap,size,TerrainBuilder.FromDesign(draft).Kind,edge),"PNG   ·   "+edge+" edge"));
                    review=TerrainReview.Inspect(hub.selected.set);changeMode=2;
                });
                GUIUtility.ExitGUI();
            }
            referenceDesign=(StudioDesign)EditorGUILayout.ObjectField("Match project",referenceDesign,typeof(StudioDesign),false);
            if(referenceDesign&&Btn("Copy colors and style"))
                HandleIntegration(()=>{
                    var set=(hub.selected?.set??TerrainBuilder.FromDesign(draft)).Fork();
                    IntegrationSession.Match(set,TerrainBuilder.FromDesign(referenceDesign));
                    ChooseCopy(hub.Add(set,"Matched style"));changeMode=2;
                });
            Note("Copies last until you close Studio or recompile scripts. Save a copy to keep it in Assets.");
        }
        [Serializable] sealed class ClientEnvironment {public string TILEKIN_PORT,TILEKIN_TOKEN;}
        [Serializable] sealed class Client {public string command;public string[] args;public ClientEnvironment env;}
        [Serializable] sealed class Servers {public Client tilekin;}
        [Serializable] sealed class Config {public Servers mcpServers;}
        internal string ClientConfig()
        {
            if(!Connected)throw new InvalidOperationException("Start a session first.");
            string script=Path.GetFullPath(Path.Combine(Path.GetDirectoryName(GuidePath()),"..","Editor","TilekinMcp.py.txt"));
            if(!File.Exists(script))throw new FileNotFoundException("Reinstall Tilekin to restore the MCP adapter.");
            var client=new Client{command=Application.platform==RuntimePlatform.WindowsEditor?"python":"python3",args=new[]{"-I",script},
                env=new ClientEnvironment{TILEKIN_PORT=apiPort.ToString(),TILEKIN_TOKEN=connection.Token}};
            return JsonUtility.ToJson(new Config{mcpServers=new Servers{tilekin=client}},true);
        }
        internal string CodexConfig()
        {
            var client=JsonUtility.FromJson<Config>(ClientConfig()).mcpServers.tilekin;
            return "[mcp_servers.tilekin]\ncommand = \""+client.command+"\"\nargs = [\"-I\", \""+
                client.args[1].Replace("\\","\\\\").Replace("\"","\\\"")+"\"]\n[mcp_servers.tilekin.env]\nTILEKIN_PORT = \""+
                client.env.TILEKIN_PORT+"\"\nTILEKIN_TOKEN = \""+client.env.TILEKIN_TOKEN+"\"\n";
        }
        void ConnectionOptions()
        {
            if(!Connected)
            {
                Title("Connect a local client");
                Note("Use REST or an AI assistant that supports MCP. Nothing is shared until you choose a copy.");
                apiPort=EditorGUILayout.IntField("Local port",apiPort);
                if(Primary("Start local session")){HandleIntegration(ConnectLocal);GUIUtility.ExitGUI();}
                Note("The session lasts one hour. Entering Play Mode, compiling scripts or closing Studio stops it.");
            }
            else
            {
                Title("Local session");
                Note(connection.Url+"   ·   "+hub.items.Count(i=>i.shared)+" copies shared");
                if(Btn("Stop and revoke access",Height(32))){connection.Dispose();GUIUtility.ExitGUI();}
                GUILayout.Space(8);Title("Permissions");
                hub.allowSuggestions=Toggle("Suggest edits",hub.allowSuggestions);
                bool export=Toggle("Request exports",hub.allowExports);
                if(!export&&hub.Pending!=null)hub.Decide(false);
                hub.allowExports=export;
                Note("Clients can inspect shared settings and rendered previews. Your AI provider may receive them. Only you can apply or export.");
                if(Btn("Share a copy of the current terrain",Height(29)))
                {
                    HandleIntegration(()=>hub.selected=hub.Add(TerrainBuilder.FromDesign(draft),"Shared terrain",true),"Shared a snapshot. Future edits stay private.");
                    GUIUtility.ExitGUI();
                }
                if(hub.selected!=null)
                {
                    var item=hub.selected;
                    Note("Selected   ·   "+item.Label);
                    if(Btn(item.shared?"Stop sharing this copy":"Share this copy"))
                    {
                        if(hub.Pending?.project==item.id)hub.Decide(false);
                        item.shared=!item.shared;hub.Log(item.shared?"Copy shared":"Copy made private");
                    }
                }
                GUILayout.Space(8);Title("Client setup");
                Note("Python 3.9+ runs the MCP adapter. Paste the configuration into your client for this session. It contains a private token. Keep it out of source control.");
                Row();
                if(Btn("Copy MCP config"))HandleIntegration(()=>EditorGUIUtility.systemCopyBuffer=ClientConfig(),"Copied the session configuration.");
                if(Btn("Copy REST token")){EditorGUIUtility.systemCopyBuffer=connection.Token;integrationNotice="Copied the session token.";}
                End();
                if(Btn("Copy Codex configuration"))HandleIntegration(()=>EditorGUIUtility.systemCopyBuffer=CodexConfig(),"Copied the Codex TOML configuration.");
            }
            Title("Developer tools");
            if(Btn("Open API and MCP guide"))
            {
                ShowDesk(HelpDesk);manualQuery="Integrations";deskControls=false;GUIUtility.ExitGUI();
            }
        }
        void ActivityOptions()
        {
            var ticket=hub.Pending;
            if(ticket!=null)
            {
                var item=hub.Find(ticket.project);
                Title("Export request");
                Note(item.Label+"   ·   "+item.set.Design.size+" px   ·   "+item.set.Design.Frames+" frames");
                Note("Creates a new folder in Assets with a native palette, tiles, design and sample prefab.");
                if(hub.selected!=item||inspectedRequest!=ticket.id||compareView!=1)
                {
                    if(Primary("Inspect requested copy")){hub.selected=item;inspectedRequest=ticket.id;compareView=1;RefreshArt();if(TabWidth<820)deskControls=false;GUIUtility.ExitGUI();}
                }
                else if(Primary("Approve new Unity set"))
                {
                    HandleIntegration(()=>{hub.Decide(true);lastExport=ticket.folder;},"Created the Unity set in Assets.");GUIUtility.ExitGUI();
                }
                if(Btn("Decline request")){hub.Decide(false);GUIUtility.ExitGUI();}
            }
            else Note("No export requests waiting.");
            if(!string.IsNullOrEmpty(lastExport)&&AssetDatabase.IsValidFolder(lastExport))
            {
                Note(lastExport);
                Row();
                if(Btn("Select folder"))Selection.activeObject=AssetDatabase.LoadMainAssetAtPath(lastExport);
                if(Btn("Open palette"))OpenPalette(lastExport+"/"+Path.GetFileName(lastExport)+" Palette.prefab");
                End();
            }
            Title("This session");
            if(hub.activity.Count==0)Note("Working copies and connection events will appear here.");
            foreach(var line in hub.activity)Note(line);
            if(hub.activity.Count>0&&Btn("Clear activity"))hub.activity.Clear();
        }
    }
}
