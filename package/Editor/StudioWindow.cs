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

    public sealed partial class StudioWindow : EditorWindow
    {
        const string SessionKey = "Tilekin.Studio4";
        [SerializeField] StudioDesign draft;
        [SerializeField] int active = 1, tab = 5, view, frame, preset, scheme;
        [SerializeField] bool grid, paused;
        [SerializeField] Vector2 leftScroll, rightScroll, mainScroll, centerScroll;
        [SerializeField] Season season = Season.Summer;
        [SerializeField] LightPhase light;
        Blueprint D => draft.design;
        Part P => D.parts[Mathf.Clamp(active, 0, D.parts.Count - 1)];
        Texture2D[] maps, sheets;
        readonly Dictionary<int, Texture2D> tiles = new Dictionary<int, Texture2D>();
        Loom loom;
        bool dirty = true, painting;
        int last = -1;
        int[] times;
        double epoch;
        static readonly string[] Pages = { "Style", "Layers", "Color", "Motion", "Pixels", "Build" };
        static readonly string[] Modes = { "Map", "Sheet", "Tile" };
        static readonly string[] Sizes = Library.Sizes.Select(x => x + " px").ToArray();
        static readonly Color Ink = ColorOf(0x12191d), Mint = ColorOf(0x97e8bc), Gold = ColorOf(0xf1c583);
        static GUILayoutOption Width(float w) => GUILayout.Width(w);
        static GUILayoutOption Height(float h) => GUILayout.Height(h);
        static bool Btn(string text, params GUILayoutOption[] options) => GUILayout.Button(text, options);
        static void Title(string title)
        {
            GUILayout.Space(5);
            var style = new GUIStyle(EditorStyles.boldLabel) { fontSize = 11 };
            style.normal.textColor = EditorGUIUtility.isProSkin ? Mint : ColorOf(0x156148);
            GUILayout.Label(title.ToUpperInvariant(), style); GUILayout.Space(2);
        }
        static void Note(string text) => GUILayout.Label(text, EditorStyles.wordWrappedMiniLabel);
        static int Slide(string label, int value, int min, int max) => EditorGUILayout.IntSlider(label, value, min, max);
        static int Choose(string label, int value, string[] names) => EditorGUILayout.Popup(label, value, names);
        static bool Toggle(string label, bool value) => EditorGUILayout.Toggle(label, value);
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
            catch (Exception e) when (!(e is ExitGUIException)) { Debug.LogException(e); EditorUtility.DisplayDialog("Tilekin", e.Message, "OK"); }
        }
        [MenuItem("Tools/Tilekin/Studio", false, 1)]
        public static void StartStudio()
        {
            var window = GetWindow<StudioWindow>("Tilekin Studio");
            window.minSize = new Vector2(810, 555); window.Show();
        }
        [OnOpenAsset(1)]
        public static bool OpenAsset(EntityId id, int line)
        {
            var asset = EditorUtility.EntityIdToObject(id) as StudioDesign;
            if (!asset) return false; Open(asset); return true;
        }
        public static void Open(StudioDesign asset)
        {
            StartStudio(); var window = GetWindow<StudioWindow>();
            Undo.RegisterCompleteObjectUndo(window.draft, "Open design");
            EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(asset), window.draft);
            window.draft.hideFlags = HideFlags.HideAndDontSave; window.ResetPanels(); window.EnterGuide();
        }
        void OnEnable()
        {
            if (!draft)
            {
                draft = CreateInstance<StudioDesign>(); draft.hideFlags = HideFlags.HideAndDontSave;
                string json = SessionState.GetString(SessionKey, "");
                if (json.Length > 0) { EditorJsonUtility.FromJsonOverwrite(json, draft); hasDraft=true; }
            }
            Undo.undoRedoPerformed += RefreshUndo; dirty = true; wantsMouseMove = true;
        }
        void RefreshUndo() { sourceRevision++; Invalidate(); paintDirty = true; selected = false; dragging = false; }
        void OnDisable()
        {
            Undo.undoRedoPerformed -= RefreshUndo;
            if (draft && hasDraft) SessionState.SetString(SessionKey, EditorJsonUtility.ToJson(draft));
            FreeGuide(); Release(); foreach (var t in tiles.Values) if (t) DestroyImmediate(t); tiles.Clear();
            if (pixelTex) DestroyImmediate(pixelTex); paintDirty = true;
        }
        void OnDestroy() { if (draft) DestroyImmediate(draft); }
        void Release()
        {
            if (maps != null) foreach (var t in maps) if (t) DestroyImmediate(t);
            if (sheets != null) foreach (var t in sheets) if (t) DestroyImmediate(t);
            maps = sheets = null; loom = null;
        }
        void Invalidate() { dirty = true; Repaint(); }
        void ResetPanels()
        {
            browserLayer = -1; canvas = null; selected = false;
            active = 1; frame = 0; epoch = EditorApplication.timeSinceStartup; rightScroll = Vector2.zero;
            selectedArt = 0; season = Season.Summer; light = LightPhase.Day; Invalidate();
        }
        void Set(Blueprint next)
        {
            if (keepStyle) next.look = D.look;
            next.Accept(); draft.design = next;
            if (!keepStyle) draft.map.Reset(next.road ? 1 : 0);
            ResetPanels();
        }
        void Update()
        {
            if (!draft || home || paused || dirty || times == null || times.Length < 2 || (advanced && tab == 3)) return;
            int k = (int)((EditorApplication.timeSinceStartup - epoch) * D.fps) % times.Length;
            if (k >= 0 && frame != times[k]) { frame = times[k]; Repaint(); }
        }
        void Cache()
        {
            if (dirty || maps == null)
            {
                Release(); loom = new Loom(D, season, light); maps = new Texture2D[D.Frames]; sheets = new Texture2D[D.Frames];
                times = D.Timeline(); dirty = false;
            }
            frame = Mathf.Clamp(frame, 0, D.Frames - 1);
            if (maps[frame]) return;
            int[] sheet = loom.Sheet(frame);
            int[] map = Loom.Preview(D, draft.map, sheet, out int w);
            sheets[frame] = Texture(sheet, D.size * 8); maps[frame] = Texture(map, w);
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
        void OnGUI()
        {
            if (!draft) return;
            if (D.look == null || D.look.layers == null || D.look.profile == null || D.look.profile.Length != 16) D.look = new ArtDirection();
            if (Event.current.rawType == EventType.MouseUp) { drawingMark = false; sourceDrag=false; }
            if (home) { StartScreen(); return; }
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
            mainScroll = EditorGUILayout.BeginScrollView(mainScroll);
            EditorGUILayout.BeginVertical(GUILayout.MinWidth(1040), GUILayout.MinHeight(650));
            EditorGUI.BeginChangeCheck();
            Row(); GUILayout.Space(6);
            if (Btn("‹ Guided",Width(73),Height(26))) EnterGuide();
            GUILayout.Label("TILEKIN  /  STUDIO", new GUIStyle(EditorStyles.boldLabel) { fontSize = 15 }, Width(158), Height(32));
            draft.design.title = EditorGUILayout.TextField(D.title, GUILayout.MinWidth(125), Height(24));
            if (Btn("Undo", Width(54), Height(24))) Undo.PerformUndo();
            if (Btn("Redo", Width(54), Height(24))) Undo.PerformRedo();
            if (Btn("Save design", Width(100), Height(24))) Run(SaveDesign);
            if (Btn("Open JSON", Width(90), Height(24))) Run(ImportDesign);
            if (Btn("Share JSON", Width(92), Height(24))) Run(Share);
            if (Btn("Classic", Width(70), Height(24))) TilekinWindow.ShowMaker();
            End();
            float h = Mathf.Max(605, position.height - 61);
            Row();
            EditorGUILayout.BeginVertical(EditorStyles.helpBox, Width(231), Height(h));
            leftScroll = EditorGUILayout.BeginScrollView(leftScroll, Width(225), Height(h - 10)); LibraryPanel(); EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
            EditorGUILayout.BeginVertical(GUILayout.ExpandWidth(true), Height(h), GUILayout.MinWidth(410));
            centerScroll = EditorGUILayout.BeginScrollView(centerScroll, Height(h - 6));
            if (tab == 3) PixelArea(); else PreviewPanel();
            EditorGUILayout.EndScrollView(); EditorGUILayout.EndVertical();
            EditorGUILayout.BeginVertical(EditorStyles.helpBox, Width(365), Height(h));
            int next = (GUILayout.Toolbar((tab + 1) % 6, Pages, Height(25)) + 5) % 6; if (tab != next) { tab = next; rightScroll = Vector2.zero; Repaint(); }
            rightScroll = EditorGUILayout.BeginScrollView(rightScroll, Width(357), Height(h - 42));
            switch (tab) { case 0: Layers(); break; case 1: Colors(); break; case 2: Motion(); break; case 3: PixelControls(); break; case 4: Output(); break; case 5: StylePanel(); break; }
            EditorGUILayout.EndScrollView(); EditorGUILayout.EndVertical();
            End();
            if (EditorGUI.EndChangeCheck()) Invalidate();
            EditorGUILayout.EndVertical(); EditorGUILayout.EndScrollView(); EditorGUIUtility.labelWidth = old;
        }
        void LibraryPanel()
        {
            StartPanel();
            Title("Replace terrain");
            for (int j = 0; j < 4; j++)
            {
                Row(); for (int i = 2 * j; i < 2 * j + 2; i++)
                    if (GUILayout.Button(new GUIContent(" " + (Style)i, Icon(i, false)), new GUIStyle(GUI.skin.button) { fontSize = 10, imagePosition = ImagePosition.ImageLeft, padding = new RectOffset(1, 1, 1, 1) }, Width(98), Height(33)))
                    { Set(Library.StyleSet((Style)i)); tab = keepStyle ? 5 : 0; }
                End();
            }
            Title("26 biomes   /   104 sets");
            for (int j = 0; j < 26; j += 5)
            {
                Row(); for (int i = j; i < Math.Min(j + 5, 26); i++)
                {
                    var prev = GUI.backgroundColor; if (i == D.biome) GUI.backgroundColor = Mint;
                    if (GUILayout.Button(new GUIContent(Icon(i, true), Library.Biomes[i]), Width(36), Height(34)))
                    { Set(Library.Preset(i * 4 + preset)); tab = keepStyle ? 5 : 0; }
                    GUI.backgroundColor = prev;
                }
                End();
            }
            GUILayout.Label(Library.Biomes[D.biome], EditorStyles.boldLabel);
            preset = EditorGUILayout.Popup(preset, new[] { "Heartland", "Crossing", "Cliffs", "Sanctum" }, Width(197));
            if (Btn("Load preset", Width(197))) { Set(Library.Preset(D.biome * 4 + preset)); tab = keepStyle ? 5 : 0; }
            Title("Workspace");
            D.view = (View)EditorGUILayout.EnumPopup(D.view, Width(197));
            int chosen = EditorGUILayout.Popup(Array.IndexOf(Library.Sizes, D.size), Sizes, Width(197));
            if (chosen >= 0) D.size = Library.Sizes[chosen];
            if (Btn("Shuffle unlocked layers", Width(197))) { D.Shuffle(Environment.TickCount); Invalidate(); }
            var asset = (StudioDesign)EditorGUILayout.ObjectField(null, typeof(StudioDesign), false, Width(197));
            if (asset) Open(asset);
            Note("Open a saved design above. Presets replace the draft. Undo restores it.");
        }
        int cell = 46;
        void PreviewPanel()
        {
            Cache();
            view = GUILayout.Toolbar(view, Modes, Height(25)); GUILayout.Space(5);
            Row();
            if (Btn(paused ? "Play" : "Pause", Width(66))) paused = !paused;
            grid = GUILayout.Toggle(grid, "Grid", "Button", Width(55));
            GUILayout.FlexibleSpace(); GUILayout.Label(D.size + " px    /    Frame " + (frame + 1) + " of " + D.Frames, EditorStyles.miniBoldLabel);
            End();
            var tex = view == 0 ? maps[frame] : sheets[frame];
            float aspect = view == 0 ? (float)tex.width / tex.height : 1;
            float panelWidth = Mathf.Min(760, Mathf.Max(374, position.width - 658));
            float width = Mathf.Min(panelWidth, Mathf.Max(272, position.height - 342) * aspect);
            Row(); GUILayout.FlexibleSpace();
            Rect rect = GUILayoutUtility.GetRect(width, width / aspect, Width(width), Height(width / aspect));
            GUILayout.FlexibleSpace(); End();
            Checker(rect);
            if (view == 2) GUI.DrawTextureWithTexCoords(rect, tex, new Rect(cell % 8 / 8f, (7 - cell / 8) / 8f, .125f, .125f));
            else GUI.DrawTexture(rect, tex);
            if (grid && (view != 0 || D.view != View.Isometric)) Lines(rect, view == 2 ? D.size : view == 1 ? 8 : 12, view == 2 ? D.size : view == 1 ? 8 : 9);
            MapInput(rect);
            if (view == 0)
            {
                Note("Drag to paint. Shift-drag or right-drag to erase.");
                Row(); for (int i = 0; i < 5; i++) if (Btn(Patch.Names[i])) { draft.map.Reset(i); Invalidate(); }
                End();
            }
            else { Note("Click the sheet to select a tile for the pixel editor."); cell = Slide("Tile index", cell, 0, 63); }
            Row(); season = (Season)EditorGUILayout.EnumPopup(season); light = (LightPhase)EditorGUILayout.EnumPopup(light); End();
            Note("Season and light preview the runtime component. Exports use Summer / Day.");
            Title("Terrain");
            D.road = Toggle("Road network", D.road); if (D.road) D.roadWidth = Slide("Road width %", D.roadWidth, 15, 100);
            D.elevation = Slide("Elevation", D.elevation, 0, Math.Max(1, D.size / 4));
            D.seamless = Toggle("Seamless", D.seamless);
            D.randomFill = Toggle("Vary interiors", D.randomFill);
            Row(); D.seed = EditorGUILayout.IntField("World seed", D.seed); if (Btn("Reroll", Width(64))) D.seed = Environment.TickCount; End();
            Row(); if (Btn("Sheet PNG", Height(32))) Run(SavePng);
            var col = GUI.backgroundColor; GUI.backgroundColor = Mint;
            if (Btn("Build Unity set", Height(32))) Run(Build); GUI.backgroundColor = col; End();
        }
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
            if (view == 1) { if (e.type == EventType.MouseDown) { cell = (int)(u * 8) + (int)(v * 8) * 8; view = 2; e.Use(); } return; }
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
            for (int j = 1; j <= count; j++) draft.map.paint[Mathf.RoundToInt(Mathf.Lerp(x0, x, j / (float)count)) + 12 * Mathf.RoundToInt(Mathf.Lerp(y0, y, j / (float)count))] = !e.shift && e.button == 0;
            last = x + y * 12; Invalidate(); e.Use();
        }
    }
}
