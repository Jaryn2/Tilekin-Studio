using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    [CustomEditor(typeof(StudioDesign))]
    public sealed class StudioInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var asset = (StudioDesign)target;
            EditorGUILayout.LabelField(asset.design.title, EditorStyles.boldLabel);
            EditorGUILayout.LabelField(asset.design.size + " px     " + asset.design.view + "     " + asset.design.Frames + " frame(s)");
            if (GUILayout.Button("Open copy in Studio", GUILayout.Height(30))) StudioWindow.Open(asset);
        }
    }

#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed partial class StudioWindow : EditorWindow
    {
        const string SessionKey = "Tilekin.Studio4";
        [SerializeField] StudioDesign draft;
        [SerializeField] int active = 1, tab = 5, view, frame, scheme;
        [SerializeField] bool grid, paused;
        [SerializeField] Vector2 rightScroll, mainScroll, centerScroll;
        [SerializeField] Season season = Season.Summer;
        [SerializeField] LightPhase light;
        Blueprint D => draft.design;
        Part P => D.parts[Mathf.Clamp(active, 0, D.parts.Count - 1)];
        Texture2D[] maps, sheets;
        int tick;
        int[][] rawFrames;
        int[] mapTicks;
        VariableSpeedPreview varied;
        Texture2D MapTexture => varied?.Draw() ?? maps[frame];
        readonly Dictionary<int, Texture2D> tiles = new Dictionary<int, Texture2D>();
        Loom loom;
        bool dirty = true, painting;
        int last = -1;
        int[] times;
        double epoch;
        static readonly string[] Sizes = Library.Sizes.Select(x => x + " px").ToArray();
        static readonly Color Ink = ColorOf(0x12191d), Mint = ColorOf(0x97e8bc), Gold = ColorOf(0xf1c583);
        static GUILayoutOption Width(float w) => GUILayout.Width(w);
        static GUILayoutOption Height(float h) => GUILayout.Height(h);
        GUIStyle toolSize;
        bool Btn(string text, params GUILayoutOption[] options)
        {
            if (toolSize==null) toolSize=new GUIStyle(GUI.skin.button) { fontSize=12, stretchWidth=true, fixedHeight=0, padding=new RectOffset(6,6,5,5) };
            var r=GUILayoutUtility.GetRect(new GUIContent(text),toolSize,options);
            ExampleAction(text,r);TrackSetting(text,r);
            bool clicked=KeyButton(r,text,false,"",null,12);
            if(watching||InspectorTour)GuideSetting(text,r,clicked);
            if(!GUI.enabled&&r.Contains(Event.current.mousePosition))
            {
                if(text.Contains("canvas")||text=="Apply pixels")hoverMessage="Draw or load an image in Pixels first.";
                else if(text.Contains("stamp"))hoverMessage="Save a component in Pixels to use it here.";
                else if(text=="Paste settings")hoverMessage="Copy settings from a layer first.";
                else if(text=="Load preset")hoverMessage="Choose a saved preset slot first.";
                else if(text=="Earlier"||text=="Later")hoverMessage="There is no available layer in that direction.";
            }
            if(!clicked)return false;
            GUI.changed=true; return true;
        }
        void Title(string title)
        {
            GUILayout.Space(5);
            var style = new GUIStyle(EditorStyles.boldLabel) { fontSize = 13 };
            style.normal.textColor = EditorGUIUtility.isProSkin ? (advanced ? (Color)ColorOf(0xffd28a) : Mint) : (Color)ColorOf(0x156148);
            GUILayout.Label(title, style); GUILayout.Space(2);
        }
        static void Note(string text)
        {
            var style=new GUIStyle(EditorStyles.wordWrappedLabel){fontSize=12};
            style.normal.textColor=EditorGUIUtility.isProSkin?ColorOf(0xbccad5):Ink;
            GUILayout.Label(text,style);
        }
        int Slide(string label,int value,int min,int max)
        {
            var rect=EditorGUILayout.GetControlRect(false,22);
            SliderHelp(label,rect,min,max);
            int v=FieldMenu(label,value,ref rect);
            int next=EditorGUI.IntSlider(rect,label,Mathf.Clamp(v,min,max),min,max);
            if(InspectorTour)GuideSetting(label,rect,next!=value);
            return next;
        }
        int Choose(string label,int value,string[] names)
        {
            var rect=EditorGUILayout.GetControlRect(false,22);
            int v=FieldMenu(label,value,ref rect);
            return EditorGUI.Popup(rect,label,v>=0&&v<names.Length?v:value,names);
        }
        bool Toggle(string label,bool value)
        {
            var rect=EditorGUILayout.GetControlRect(false,22);
            bool v=FieldMenu(label,value,ref rect);
            return EditorGUI.Toggle(rect,label,v);
        }
        static int Pick(int c)
        {
            Color32 rgb = EditorGUILayout.ColorField(GUIContent.none, ColorOf(c), false, false, false, GUILayout.MinWidth(21));
            return (rgb.r << 16) | (rgb.g << 8) | rgb.b;
        }
        static void Row() => EditorGUILayout.BeginHorizontal();
        static void End() => EditorGUILayout.EndHorizontal();
        static void Run(Action act)
        {
            try { act(); }
            catch(OperationCanceledException){Debug.Log("Tilekin canceled the operation.");}
            catch (Exception e) when (!(e is ExitGUIException)) { if(Application.isBatchMode)throw;
                EditorUtility.DisplayDialog("Tilekin could not finish", e.Message+"\n\nCheck your selection and destination, then try again.", "Close"); }
        }
        [MenuItem("Tools/Tilekin/Studio", false, 1)]
        public static void StartStudio()
        {
            var window = GetWindow<StudioWindow>("Tilekin Studio");
            window.minSize = MinimumSize; window.Show(); window.GoHome();
        }
        [OnOpenAsset(1)]
        public static bool OpenAsset(EntityId id, int line)
        {
            var asset = EditorUtility.EntityIdToObject(id) as StudioDesign;
            if (!asset) return false; Open(asset); return true;
        }
        public static void Open(StudioDesign asset)
        {
            var window = GetWindow<StudioWindow>("Tilekin Studio");
            window.Show();
            window.Checkpoint("Before open");window.BackToDesign();
            Undo.RegisterCompleteObjectUndo(window.draft, "Open design");
            EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(asset), window.draft);
            window.draft.hideFlags = HideFlags.HideAndDontSave; window.ResetPanels(); window.EnterGuide();
        }
        void OnEnable()
        {
            LoadComfort();hideExamples=EditorPrefs.GetBool(Pref("expert"));
            SceneView.duringSceneGui+=SceneCard;
            minSize = MinimumSize;
            classic.Attach(this);
            if (!draft)
            {
                draft = CreateInstance<StudioDesign>(); draft.hideFlags = HideFlags.HideAndDontSave;
                string json = SessionState.GetString(SessionKey, "");
                if (json.Length > 0) { EditorJsonUtility.FromJsonOverwrite(json, draft); hasDraft=true; }
                classicStarted = SessionState.GetString("Tilekin.draft.v1","").Length > 0;
                RestoreWorkspace();if(reduceMotion)paused=true;
                if (!hasDraft) { draft.design=Library.Preset(2); LedgeMap(); }
                home = true; classicMode = creating = false;
            }
            Undo.undoRedoPerformed += RefreshUndo; dirty = true; wantsMouseMove = true;
        }
        void RefreshUndo() { QueueSave(); classic.Changed(); FreeCards(); sourceRevision++; Invalidate(); paintDirty = true; selected = false; dragging = false; }
        void OnDisable()
        {
            ReleaseIntegration();StopCapture();SaveLessonResume();ClearNotebook();FreeCompare();ClosePixels();ReleaseDrawing();ClearThumbs();DisposeTexture(ref referenceMap);
            SceneView.duringSceneGui-=SceneCard; SceneView.RepaintAll();
            Undo.undoRedoPerformed -= RefreshUndo;
            SaveWorkspace(); classic.Release(); FreeCards();
            FreeGuide(); Release(); foreach (var t in tiles.Values) if (t) DestroyImmediate(t); tiles.Clear();
            ClearMiniatures(); ReleaseExamples();
            if(onionTex)DestroyImmediate(onionTex);
            if(junctionPreview)DestroyImmediate(junctionPreview);
            if (pixelTex) DestroyImmediate(pixelTex); paintDirty = true;
        }
        void OnDestroy() { if (draft) DestroyImmediate(draft); if (classic.Draft) DestroyImmediate(classic.Draft); }
        void Release()
        {
            varied?.Release(); varied = null;
            if (maps != null) foreach (var t in maps) if (t) DestroyImmediate(t);
            if (sheets != null) foreach (var t in sheets) if (t) DestroyImmediate(t);
            maps = sheets = null; loom = null; rawFrames = null; mapTicks = null;
        }
        void Invalidate() { revision++; exampleDirty=true; onionKey=null; dirty = true; Repaint(); }
        void ResetPanels()
        {
            lastFieldDesign=null;ResetDrawing();testMap=null;mapUndo.Clear();originals.Clear();unsavedCanvas=false;
            workshop=false;filterText="";targetSetting=null;reveal=false;priorTab=0;options.Clear();ClearMiniatures();junctionKey=null;
            browserLayer = -1; canvas = null; selected = false;
            active = 1; frame = 0; epoch = EditorApplication.timeSinceStartup; rightScroll = Vector2.zero;
            selectedArt = 0; season = Season.Summer; light = LightPhase.Day; Invalidate();
        }
        void Set(Blueprint next)
        {
            if(hasDraft)Checkpoint("Before preset");
            originals.Clear();
            if(D.frozen!=null)next.frozen=D.frozen.Select(t=>t.Copy()).ToList();
            if (keepStyle) next.look = D.look;
            next.Accept(); draft.design = next;
            if (!keepStyle) draft.map.Reset(next.road ? 1 : 0);
            ResetPanels();
        }
        double nextRender;
        void Update()
        {
            TickPolish();
            if(desk==StartDesk&&!reduceMotion&&!starterStill&&EditorApplication.timeSinceStartup>nextStarter){nextStarter=EditorApplication.timeSinceStartup+.12;Repaint();}
            if(desk==Playtest){if(capturePath!=null&&EditorApplication.timeSinceStartup>=recordNext)Repaint();TickPlay();if(saveAt>0&&EditorApplication.timeSinceStartup>=saveAt)SaveWorkspace();return;}
            if(!reduceMotion)TickExample();
            if(highlightUntil>0&&EditorApplication.timeSinceStartup>=highlightUntil)
            {highlightUntil=0;targetSetting=null;Repaint();}
            if(showLive && !home && !classicMode && EditorApplication.timeSinceStartup>=sceneAt){sceneAt=EditorApplication.timeSinceStartup+.08;SceneView.RepaintAll();}
            if (saveAt > 0 && EditorApplication.timeSinceStartup >= saveAt){RememberStep();SaveWorkspace();}
            if(EditorApplication.timeSinceStartup<nextRender)return;
            nextRender=EditorApplication.timeSinceStartup+1.0/(performance==0?12:performance==1?30:60);
            if(!paused&&(desk==AnimationDesk||mapActor&&desk==Sandbox)&&EditorApplication.timeSinceStartup>nextPaint)
            {nextPaint=EditorApplication.timeSinceStartup+.033;Repaint();}
            if (classicMode) { classic.Tick(); return; }
            if (!draft || home || paused || dirty || times == null || times.Length < 2 || (advanced && tab == 3&&desk<0)) return;
            double elapsed = EditorApplication.timeSinceStartup - epoch;
            if (view == 0 && varied != null && varied.Advance(elapsed)) Repaint();
            int k = (int)(elapsed * D.fps*(desk==AnimationDesk?playRate:1)) % times.Length;
            if (k >= 0 && (tick != k || frame != times[k])) { tick = k; frame = times[k]; Repaint(); }
        }
        void Cache()
        {
            if (dirty || maps == null)
            {
                if(dirty&&Event.current?.type==EventType.MouseDrag&&performance<2&&maps?.Length==D.Frames&&
                    (uint)frame<maps.Length&&maps[frame]&&sheets[frame]&&EditorApplication.timeSinceStartup<previewAt)return;
                previewAt=EditorApplication.timeSinceStartup+(performance==0?.12:.05);
                Release(); loom = new Loom(D, season, light); maps = new Texture2D[D.Frames]; sheets = new Texture2D[D.Frames];
                rawFrames = new int[D.Frames][];
                mapTicks = Enumerable.Repeat(-1,D.Frames).ToArray();
                times = D.Timeline(); dirty = false;
                if (D.Frames > 1 && (D.speedVariation > 0 || W.delay>0 || W.gust || W.continuous || W.phase!=0 || W.playChance<100 || W.chance<100))
                    varied = new VariableSpeedPreview(draft.map, FrameAt, times, D.seed, D.fps, D.speedVariation, D.syncStart, D);
            }
            frame = Mathf.Clamp(frame, 0, D.Frames - 1);
            // A held or reversed frame can have different neighbours on each tick.
            if (tick >= times.Length || times[tick] != frame) tick = Math.Max(0, Array.IndexOf(times, frame));
            int phase = D.syncStart ? frame : tick;
            LimitFrames();
            if (maps[frame] && mapTicks[frame] == phase) return;
            int[] FrameAt(int f) => rawFrames[f] ?? (rawFrames[f] = loom.Sheet(f));
            if (varied != null && sheets[frame]) return;
            int[] sheet = FrameAt(frame);
            if (!sheets[frame]) sheets[frame] = Texture(Layout.Arrange(sheet,D.size),D.size*Layout.Columns);
            if (varied != null) return;
            int[] map = Loom.Preview(D, draft.map, sheet, out int w, (x,y) => D.syncStart ? sheet :
                FrameAt(times[(tick + MotionCells.Offset(x,y,0,D.seed,times.Length)) % times.Length]));
            if (maps[frame]) DestroyImmediate(maps[frame]);
            maps[frame] = Texture(map, w);
            mapTicks[frame] = phase;
        }
        Texture2D Icon(int index, bool biome)
        {
            int key = index + (biome ? 1000 : 0);
            if (!tiles.TryGetValue(key, out var icon))
            {
                var bp = biome ? Library.Preset(index * 4) : Library.StyleSet((Style)index);
                bp.size = 24; icon = Texture(new Loom(bp).Tile(0, 0), 24); tiles.Add(key, icon);
            }
            return icon;
        }
        static readonly Vector2 MinimumSize = new Vector2(380,340);
        internal const float SplitWidth = 784;
        bool advancedControls, guidedControls;

        // Narrow tabs share the large preview and inspector, one at a time.
        // Keep the navigation outside their scroll views so it stays reachable.
        internal bool PaneSwitch(float x,float y,float width,bool controls,string preview="Preview",string action="Customize")
        {
            float half=(width-6)/2;
            if(KeyButton(new Rect(x,y,half,28),preview,!controls)) controls=false;
            if(KeyButton(new Rect(x+half+6,y,half,28),action,controls)) controls=true;
            return controls;
        }

        // Keep the chosen zoom for larger docks, but always leave space for the minimum layout.
        internal float DisplayScale => Mathf.Min(uiScale,Mathf.Max(.8f,Mathf.Min(position.width/MinimumSize.x,position.height/MinimumSize.y)));
        internal float TabWidth => Mathf.Max(MinimumSize.x,position.width/DisplayScale);
        internal float TabHeight => Mathf.Max(MinimumSize.y,position.height/DisplayScale-LessonHeight);

        void OnGUI()
        {
            if(!draft)return;
            if(capturePath!=null&&desk==Playtest&&Event.current.type==EventType.Repaint&&EditorApplication.timeSinceStartup>=recordNext)
            {CapturePlay();return;}
            PaintWindow();
        }
        void PaintWindow()
        {
            if(choosingLesson)
            {
                var matrix=GUI.matrix;
                GUI.matrix=Matrix4x4.Scale(new Vector3(DisplayScale,DisplayScale,1))*matrix;
                try{LessonPicker();}finally{GUI.matrix=matrix;}
                return;
            }
            if(desk==Playtest&&Event.current.type==EventType.KeyUp)HandlePlay(Event.current);
            Shortcuts();
            if(home||classicMode||!advanced&&!DrawingTour)lesson=-1;
            var old=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(DisplayScale,DisplayScale,1))*old;
            float top=LessonHeight;
            try
            {
                if(lesson>=0)LessonBar();
                var box=new Rect(0,top,position.width/DisplayScale,Math.Max(1,position.height/DisplayScale-top));
                bool scroll=box.width<MinimumSize.x||box.height<MinimumSize.y;
                if(scroll)mainScroll=GUI.BeginScrollView(box,mainScroll,new Rect(0,0,TabWidth,TabHeight));
                else GUI.BeginGroup(box);
                try{if(desk>=0)DrawDesk();else DrawWorkspace();}
                finally{if(scroll)GUI.EndScrollView();else GUI.EndGroup();}
                LessonOverlay(box);
            }
            finally{GUI.matrix=old;}
        }

        void DrawWorkspace()
        {
            if (!draft) return;
            if (D.look == null || D.look.layers == null || D.look.profile == null || D.look.profile.Length != 16) D.look = new ArtDirection();
            if (Event.current.rawType == EventType.MouseUp) { drawingMark = false; sourceDrag=false; }
            var input = Event.current.rawType;
            if (input == EventType.MouseUp || input == EventType.KeyDown || input == EventType.ExecuteCommand ||
                input == EventType.DragPerform || input == EventType.MouseDrag) QueueSave();
            if (classicMode) { classic.Draw(); return; }
            if (home) { if (creating) NewSetScreen(); else HomeScreen(); return; }
            if (Event.current.type == EventType.MouseDown || Event.current.type == EventType.MouseDrag ||
               Event.current.type == EventType.MouseUp || Event.current.type == EventType.KeyDown || Event.current.type == EventType.ExecuteCommand)
            { Undo.RecordObject(draft, "Edit Tilekin design"); if (advanced && tab == 3) Undo.RecordObject(this, "Edit pixels"); }
            active = Mathf.Clamp(active, 0, D.parts.Count - 1);
            float old = EditorGUIUtility.labelWidth; EditorGUIUtility.labelWidth = 108;
            if (!advanced)
            {
                try { Guide(); } finally { EditorGUIUtility.labelWidth = old; }
                return;
            }
            try { AdvancedWorkspace(); } finally { EditorGUIUtility.labelWidth = old; }
        }

        int cell = 46;
        static void Checker(Rect r)
        {
            if (Event.current.type != EventType.Repaint) return;
            EditorGUI.DrawRect(r, Ink); float w = r.width / 16, h = r.height / 16;
            for (int i = 0; i < 256; i++) if ((i + i / 16) % 2 == 0) EditorGUI.DrawRect(new Rect(r.x + i % 16 * w, r.y + i / 16 * h, w, h), ColorOf(0x253138));
        }
        static void Lines(Rect rect, int w, int h)
        {
            var color = new Color(0, 0, 0, .25f);
            for (int i = 1; i < w; i++) EditorGUI.DrawRect(new Rect(rect.x + i * rect.width / w, rect.y, 1, rect.height), color);
            for (int i = 1; i < h; i++) EditorGUI.DrawRect(new Rect(rect.x, rect.y + i * rect.height / h, rect.width, 1), color);
        }
        void MapInput(Rect r)
        {
            var e = Event.current; if (e.rawType == EventType.MouseUp) { painting = false; last = -1; }
            if (!r.Contains(e.mousePosition) || view == 2) return;
            float u = (e.mousePosition.x - r.x) / r.width, v = (e.mousePosition.y - r.y) / r.height;
            if (view == 1)
            {
                int id=Layout.Cell((int)(u*Layout.Columns),(int)(v*8));
                if(id<0 || (id>=Connections.Background && !D.HasBackground)) return;
                hoverMessage=PieceName(id);
                if(e.type==EventType.MouseDown && e.button==0) { if(e.shift)EditCel(id,frame);cell=id; view=2; e.Use(); }
                return;
            }
            int x = (int)(u * 12), y = (int)(v * 9);
            if (D.view == View.Isometric)
            {
                float a = u * 22 - 1, b = v * 24 - 13;
                x = Mathf.RoundToInt((a - b) * .5f); y = Mathf.RoundToInt((a + b) * .5f);
            }
            if (x < 0 || x >= 12 || y < 0 || y >= 9) return;
            if (e.type == EventType.MouseDown && e.button < 2) painting = true;
            if (!painting || (e.type != EventType.MouseDown && e.type != EventType.MouseDrag)) return;
            int x0 = last < 0 ? x : last % 12, y0 = last < 0 ? y : last / 12;
            int count = Math.Max(1, Math.Max(Math.Abs(x - x0), Math.Abs(y - y0)));
            bool fill=!e.shift && e.button==0;
            for(int j=1;j<=count;j++)
            {
                int index=Mathf.RoundToInt(Mathf.Lerp(x0,x,j/(float)count))+12*Mathf.RoundToInt(Mathf.Lerp(y0,y,j/(float)count));
                if(draft.map.paint[index]!=fill)LessonAction(DrawingTour?PaintSource:1);
                draft.map.paint[index]=fill;
            }
            last = x + y * 12; Invalidate(); e.Use();
        }
    }
}
