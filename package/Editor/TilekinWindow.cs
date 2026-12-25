using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Callbacks;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    [CustomEditor(typeof(TilesetDesign))]
    public sealed class DesignInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var design = (TilesetDesign)target;
            EditorGUILayout.LabelField(design.title, EditorStyles.boldLabel);
            EditorGUILayout.LabelField(Recipe.Surfaces[design.recipe.surface] + "   /   " + design.recipe.Size + " px");
            if (GUILayout.Button("Open in Tilekin", GUILayout.Height(30))) TilekinWindow.Open(design);
            EditorGUILayout.HelpBox("The maker works on a copy. Save a new design or build a set to keep changes.", MessageType.Info);
        }
    }

    public sealed class TilekinWindow : EditorWindow
    {
        // Keep the original window type so an existing Unity layout can transfer its draft.
        [SerializeField] TilesetDesign draft = null;
        void OnEnable() => EditorApplication.delayCall += Migrate;
        void Migrate()
        {
            if (!this) return;
            if (draft) Open(draft); else ShowMaker();
            Close();
        }

        [MenuItem("Tools/Tilekin/Classic Maker")]
        public static void ShowMaker() => StudioWindow.ShowClassic(null);
        public static void Open(TilesetDesign source) => StudioWindow.ShowClassic(source);

        [OnOpenAsset]
        public static bool OnOpen(EntityId id, int line)
        {
            var obj = EditorUtility.EntityIdToObject(id) as TilesetDesign;
            if (!obj) return false;
            Open(obj); return true;
        }

    }

    [Serializable]
    internal sealed class ClassicPane
    {
        [NonSerialized] StudioWindow host;
        internal TilesetDesign Draft => draft;
        const int Height = 724;
        static readonly Color Bg = Hex(0x14181e), Panel = Hex(0x22282f), Card = Hex(0x323a42),
            Muted = Hex(0xa6b3b8), White = Hex(0xf7f2e4), Gold = Hex(0xffcf80), Mint = Hex(0x74e3c1),
            Teal = Hex(0x117267), Brown = Hex(0x805736), Line = Hex(0x414952);
        static readonly int[] Dyes ={0x303045,0x586077,0x98a1ab,0xeee8ce,0x9a5743,0xdd7040,0xffac42,0xffdf62,
            0xb5d74e,0x62b552,0x299969,0x37cebb,0x43a9dd,0x4155ad,0x8153b6,0xc364c0,0xf08097,0xd74756};
        static readonly string[] Layers = { "Surface", "Edge", "Accent", "Base", "All layers" };
        static readonly string[] Sizes = { "16 px", "32 px", "48 px", "64 px" };
        [SerializeField] TilesetDesign draft = null;
        [SerializeField] int active, view;
        [SerializeField] bool grid, paused;
        [SerializeField] Vector2 scroll;
        Texture2D[] presets, swatches, atlas, maps;
        Texture2D checker;
        GUIStyle normal, bold, small, center, large;
        int lastFrame, previousCell;
        bool dirty = true, painting;
        Recipe R => draft.recipe;
        int Frame => paused ? lastFrame % R.Frames : (int)(EditorApplication.timeSinceStartup * R.speed) % R.Frames;

        internal void LoadCopy(TilesetDesign source)
        {
            Undo.RegisterCompleteObjectUndo(draft, "Open tileset");
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(source), draft);
            Changed();
        }

        internal void Attach(StudioWindow window)
        {
            host = window;
            if (!draft)
            {
                draft = ScriptableObject.CreateInstance<TilesetDesign>();
                draft.hideFlags = HideFlags.HideAndDontSave;
                var old = SessionState.GetString("Tilekin.draft.v1", "");
                if (old.Length != 0) JsonUtility.FromJsonOverwrite(old,draft);
            }
            dirty = true;
        }
        internal void Release()
        {
            DestroyTextures(presets); DestroyTextures(swatches); DestroyTextures(atlas); DestroyTextures(maps);
            presets = swatches = atlas = maps = null;
            if (checker) UnityEngine.Object.DestroyImmediate(checker);
            normal = null; dirty = true;
        }
        internal void Changed() { dirty = true; host.Repaint(); }
        internal void Tick() { if (draft && !paused && Frame != lastFrame) host.Repaint(); }
        internal void WriteState(WorkspaceState state)
        {
            state.classic = JsonUtility.ToJson(draft);
            state.classicLayer = active; state.classicView = view;
            state.classicGrid = grid; state.classicPaused = paused;
        }
        internal void ReadState(WorkspaceState state)
        {
            JsonUtility.FromJsonOverwrite(state.classic, draft);
            if (draft.patch?.paint?.Length != 108 || draft.recipe?.ink?.Length != 4)
                throw new System.IO.InvalidDataException("Invalid Classic draft.");
            active = Mathf.Clamp(state.classicLayer,0,4); view = Mathf.Clamp(state.classicView,0,1);
            grid = state.classicGrid; paused = state.classicPaused;
            dirty = true;
        }
        static void DestroyTextures(Texture2D[] textures)
        {
            if (textures != null) foreach (var t in textures) if (t) UnityEngine.Object.DestroyImmediate(t);
        }
        void Refresh()
        {
            if (presets == null)
            {
                presets = new Texture2D[12]; swatches = new Texture2D[24];
                for (int i = 0; i < 12; i++)
                {
                    var forge = new PixelForge(Recipe.Preset(i));
                    presets[i] = Texture(forge.Tile(0, 0), 16);
                }
                for (int i = 0; i < 24; i++)
                    swatches[i] = Texture(new PixelForge(new Recipe { surface = i, decorate = false }).Tile(46, 0), 16);
                int[] squares = new int[192 * 144];
                for (int i = 0; i < squares.Length; i++) squares[i] = ((i % 192 / 4 + i / 192 / 4) % 2 == 0) ? 0x323740 : 0x454b55;
                checker = Texture(squares, 192);
            }
            if (!dirty) return;
            DestroyTextures(atlas); DestroyTextures(maps);
            var pixels = new PixelForge(R);
            atlas = new Texture2D[R.Frames]; maps = new Texture2D[R.Frames];
            for (int f = 0; f < R.Frames; f++)
            {
                var sheet = pixels.Sheet(f);
                atlas[f] = Texture(sheet, 128);
                maps[f] = Texture(draft.patch.Render(sheet, R.seed), 192);
            }
            dirty = false;
        }

        static Color Hex(int c) => ColorOf(c);
        static Rect Box(float x, float y, float w, float h) => new Rect(x, y, w, h);
        static Rect Inset(Rect b, float n) => new Rect(b.x + n, b.y + n, b.width - 2 * n, b.height - 2 * n);
        static void Fill(Rect b, Color c) => EditorGUI.DrawRect(b, c);
        static void Stroke(Rect b, Color c)
        {
            Fill(Box(b.x, b.y, b.width, 1), c); Fill(Box(b.x, b.yMax - 1, b.width, 1), c);
            Fill(Box(b.x, b.y, 1, b.height), c); Fill(Box(b.xMax - 1, b.y, 1, b.height), c);
        }
        static GUIStyle Style(int size, bool strong = false, bool centered = false)
        {
            return new GUIStyle(EditorStyles.label)
            {
                fontSize = size,
                fontStyle = strong ? FontStyle.Bold : FontStyle.Normal,
                padding = new RectOffset(),
                alignment = centered ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft,
                clipping = TextClipping.Clip,
                wordWrap = false
            };
        }
        void Text(Rect b, string text, Color c, GUIStyle style = null)
        {
            style = style ?? normal;
            style.normal.textColor = c; style.hover.textColor = c;
            GUI.Label(b, text, style);
        }
        bool Button(Rect b, string label, Color color, string hint = "", bool selected = false)
        {
            bool hover = b.Contains(Event.current.mousePosition);
            Fill(b, hover ? Color.Lerp(color, Color.white, .12f) : color);
            Fill(Box(b.x, b.yMax - 2, b.width, 2), new Color(0, 0, 0, .25f));
            Stroke(b, selected ? Mint : new Color(1, 1, 1, .1f));
            Text(b, label, selected ? Mint : White, center);
            EditorGUIUtility.AddCursorRect(b, MouseCursor.Link);
            return GUI.Button(b, new GUIContent("", hint), GUIStyle.none);
        }
        bool Thumb(Rect b, Texture2D img, string hint, bool selected)
        {
            bool clicked = Button(b, "", selected ? Teal : Bg, hint, selected);
            GUI.DrawTexture(Inset(b, 3), img, ScaleMode.ScaleToFit);
            return clicked;
        }

        internal void Draw()
        {
            if (!draft) return;
            if (normal == null)
            {
                normal = Style(12); small = Style(11); bold = Style(12, true);
                center = Style(12, true, true); large = Style(18, true);
            }
            var evt = Event.current;
            if (evt.type == EventType.MouseMove) host.Repaint();
            Rect position = host.position;
            if (evt.type == EventType.MouseDown || evt.type == EventType.MouseDrag || evt.type == EventType.MouseUp ||
                evt.type == EventType.KeyDown || evt.type == EventType.ExecuteCommand)
                Undo.RecordObject(draft, "Edit tileset");
            Refresh();
            lastFrame = Frame;
            float w = Mathf.Max(942, Mathf.Min(position.width - (position.height < Height ? 17 : 0), 1210));
            Fill(Box(0, 0, position.width, position.height), Bg);
            scroll = GUI.BeginScrollView(Box(0, 0, position.width, position.height), scroll, Box(0, 0, w, Height));
            GUI.BeginGroup(Box(Mathf.Max(0, (position.width - w - 17) / 2), 0, w, Height));
            float left = 414;
            EditorGUI.BeginChangeCheck();
            Header(w);
            Fill(Box(10, 64, left, 646), Panel);
            Fill(Box(left + 20, 64, w - left - 30, 646), Panel);
            Preview();
            Appearance(left + 36, w - left - 62);
            if (EditorGUI.EndChangeCheck()) Changed();
            if (!string.IsNullOrEmpty(GUI.tooltip))
            {
                var m = evt.mousePosition;
                var tip = Box(Mathf.Clamp(m.x + 14, 10, w - 240), Mathf.Min(686, m.y + 16), 228, 25);
                Fill(tip, Bg); Stroke(tip, Line); Text(Inset(tip, 4), GUI.tooltip, Gold, small);
            }
            GUI.EndGroup(); GUI.EndScrollView();
        }

        void Header(float w)
        {
            GUI.DrawTexture(Box(13, 9, 44, 44), presets[0]);
            Text(Box(66, 6, 200, 28), "TILEKIN", White, large);
            Text(Box(67, 31, 80, 18), "CLASSIC", Mint, small);
            if (Button(Box(154, 14, 64, 32), "Home", Card)) host.GoHome();
            if (Button(Box(224, 14, 164, 32), "Continue in Advanced", Teal, "Take this set and map into Advanced")) host.ContinueClassic();
            Text(Box(398, 18, 49, 26), "Name", Muted);
            draft.title = EditorGUI.TextField(Box(441, 20, w - 816, 22), draft.title);
            Text(Box(w - 356, 18, 42, 26), "Open", Muted);
            var item = (TilesetDesign)EditorGUI.ObjectField(Box(w - 315, 20, 170, 22), null, typeof(TilesetDesign), false);
            if (item) LoadCopy(item);
            if (Button(Box(w - 133, 14, 122, 32), "Save design", Card, "Save an editable copy in Assets"))
            {
                var path = EditorUtility.SaveFilePanelInProject("Save tileset", SafeName(draft.title) + " Design", "asset", "Save a copy");
                if (!string.IsNullOrEmpty(path))
                {
                    var design = Snapshot(draft, AssetDatabase.GenerateUniqueAssetPath(path));
                    EditorGUIUtility.PingObject(design);
                }
            }
        }

        void Preview()
        {
            Text(Box(25, 74, 200, 21), "STARTING SETS", Gold, bold);
            if (Button(Box(299, 72, 110, 23), "New seed", Card, "Vary the marks and placement"))
            {
                R.seed = Connections.Hash(R.seed, DateTime.Now.Millisecond, 17) % 100000; Changed();
            }
            for (int i = 0; i < 12; i++)
            {
                if (Thumb(Box(25 + 65 * (i % 6), 102 + 43 * (i / 6), 59, 40), presets[i], Recipe.Presets[i] + "  •  Load set", draft.title == Recipe.Presets[i]))
                {
                    draft.recipe = Recipe.Preset(i); draft.title = Recipe.Presets[i]; active = 0; Changed();
                }
            }
            if (Button(Box(25, 201, 87, 27), "Paint", Card, "Test the terrain brush", view == 0)) view = 0;
            if (Button(Box(116, 201, 87, 27), "Sheet", Card, "Inspect one 8 x 8 frame", view == 1)) view = 1;
            if (Button(Box(253, 201, 70, 27), "Grid", Card, "Toggle tile boundaries", grid)) grid = !grid;
            if (Button(Box(327, 201, 82, 27), paused ? "Play" : "Pause", Card, "Preview playback only", paused)) paused = !paused;
            Rect area = Box(25, 237, 384, 288);
            Fill(area, Bg);
            Rect picture = view == 0 ? area : Box(89, 253, 256, 256);
            GUI.DrawTexture(picture, checker, ScaleMode.StretchToFill);
            GUI.DrawTexture(picture, view == 0 ? maps[lastFrame] : atlas[lastFrame], ScaleMode.StretchToFill);
            if (grid)
            {
                for (int x = 1; x < picture.width / 32; x++) Fill(Box(picture.x + 32 * x, picture.y, 1, picture.height), new Color(0, 0, 0, .27f));
                for (int y = 1; y < picture.height / 32; y++) Fill(Box(picture.x, picture.y + 32 * y, picture.width, 1), new Color(0, 0, 0, .27f));
            }
            if (view == 0)
            {
                Paint(picture);
                Text(Box(25, 530, 385, 22), "Drag to paint    /    Right-drag or Shift-drag to erase", Muted, small);
                for (int i = 0; i < 5; i++)
                    if (Button(Box(25 + i * 78, 558, 72, 25), Patch.Names[i], Card, "Replace the preview layout"))
                    { draft.patch.Reset(i); Changed(); }
            }
            else
            {
                Text(Box(25, 534, 384, 20), "47 connections   +   9 extra fills   +   8 base slots", White);
                Text(Box(25, 557, 384, 20), "Frame " + (lastFrame + 1) + " of " + atlas.Length + "     /     Animated frames stack vertically.", Muted);
            }
            Fill(Box(25, 599, 384, 1), Line);
            int width = R.Size * 8;
            Text(Box(25, 605, 384, 23), R.Size + " px tiles     /     " + width + " × " + (width * R.Frames) + " PNG     /     " + R.Frames + " frame" + (R.Frames > 1 ? "s" : ""), White, bold);
            if (Button(Box(25, 637, 144, 42), "Save PNG", Brown, "Write the full sheet to disk")) Export(false);
            if (Button(Box(177, 637, 232, 42), "Build Unity set", Teal, "New palette, brushes, prefab and PNG")) Export(true);
            Text(Box(25, 683, 385, 20), "Each build creates a new folder with an editable design.", Muted, small);
        }

        void Paint(Rect picture)
        {
            var e = Event.current;
            if (e.rawType == EventType.MouseUp) painting = false;
            if (!picture.Contains(e.mousePosition)) return;
            int x = (int)(e.mousePosition.x - picture.x) / 32, y = (int)(e.mousePosition.y - picture.y) / 32;
            Stroke(Box(picture.x + x * 32, picture.y + y * 32, 32, 32), White);
            if (e.type == EventType.MouseDown && e.button < 2) { painting = true; previousCell = x + y * 12; }
            if (!painting || (e.type != EventType.MouseDown && e.type != EventType.MouseDrag)) return;
            int x0 = previousCell % 12, y0 = previousCell / 12;
            int steps = Math.Max(1, Math.Max(Math.Abs(x - x0), Math.Abs(y - y0)));
            for (int i = 1; i <= steps; i++)
            {
                int px = Mathf.RoundToInt(Mathf.Lerp(x0, x, (float)i / steps));
                int py = Mathf.RoundToInt(Mathf.Lerp(y0, y, (float)i / steps));
                draft.patch.paint[py * 12 + px] = e.button == 0 && !e.shift;
            }
            previousCell = x + y * 12;
            Changed(); e.Use();
        }

        void Export(bool project)
        {
            try
            {
                if (!project)
                {
                    string path = EditorUtility.SaveFilePanel("Export sheet", "", SafeName(draft.title), "png");
                    if (string.IsNullOrEmpty(path)) return;
                    File.WriteAllBytes(path, Png(R));
                    if ((FileUtil.GetProjectRelativePath(path) ?? "").StartsWith("Assets/")) AssetDatabase.Refresh();
                    host.ShowNotification(new GUIContent("Saved " + Path.GetFileName(path)));
                    return;
                }
                string folder = EditorUtility.OpenFolderPanel("Choose a parent folder inside Assets", Application.dataPath, "");
                if (string.IsNullOrEmpty(folder)) return;
                string parent = folder == Application.dataPath ? "Assets" : FileUtil.GetProjectRelativePath(folder);
                EditorUtility.DisplayProgressBar("Tilekin", "Creating sprites and painting the sample...", .35f);
                string dir = Build(draft, parent);
                Selection.activeObject = AssetDatabase.LoadMainAssetAtPath(dir);
                EditorGUIUtility.PingObject(Selection.activeObject);
                host.ShowNotification(new GUIContent("Created " + dir));
            }
            catch (Exception ex) when (!(ex is ExitGUIException))
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("Tilekin export", ex.Message + "\nCheck the Console for details.", "OK");
            }
            finally { if (project) EditorUtility.ClearProgressBar(); }
        }

        void Appearance(float x, float w)
        {
            Text(Box(x, 74, w - 110, 20), active == 3 ? "BASE LIBRARY" : "SURFACE LIBRARY", Gold, bold);
            Text(Box(x + w - 110, 74, 110, 20), "24 materials", Muted, small);
            float col = w / 12;
            for (int i = 0; i < 24; i++)
            {
                bool under = active == 3;
                if (Thumb(Box(x + (i % 12) * col, 101 + 42 * (i / 12), col - 4, 38), swatches[i], Recipe.Surfaces[i], (under ? R.ground : R.surface) == i))
                {
                    if (under) { R.ground = i; R.backdrop = true; }
                    else { R.surface = i; active = 0; }
                    Changed();
                }
            }
            Text(Box(x, 192, 200, 20), "LAYERS", Gold, bold);
            Text(Box(x + w - 189, 192, 190, 20), "Select a color to edit its stop", Muted, small);
            bool visible = true;
            Layer(x, 218, w, 0, ref R.surface, Recipe.Surfaces, ref visible);
            Layer(x, 257, w, 1, ref R.border, Recipe.Borders, ref R.trim);
            Layer(x, 296, w, 2, ref R.detail, Recipe.Details, ref R.decorate);
            Layer(x, 335, w, 3, ref R.ground, Recipe.Surfaces, ref R.backdrop);

            Text(Box(x, 378, 190, 26), Layers[active].ToUpperInvariant() + " COLOR", Gold, bold);
            if (Button(Box(x + w - 201, 377, 98, 26), "All layers", Card, "Adjust the whole tileset", active == 4)) active = 4;
            if (Button(Box(x + w - 97, 377, 97, 26), "Reset color", Card, "Reset this group's colors"))
            {
                if (active == 4) R.darkness = R.saturation = R.hue = 0;
                else R.ink[active].Reset();
                Changed();
            }

            if (active == 4)
            {
                Text(Box(x, 409, w, 24), "Global adjustments combine with each layer's own settings.", Muted);
                Sliders(x, w, ref R.hue, ref R.saturation, ref R.darkness);
            }
            else
            {
                Ink ink = R.ink[active];
                float cell = w / Dyes.Length;
                for (int i = 0; i < Dyes.Length; i++)
                {
                    Rect b = Box(x + i * cell, 411, cell - 3, 21);
                    Fill(b, Hex(Dyes[i]));
                    if (ink.dye == Dyes[i] || b.Contains(Event.current.mousePosition)) Stroke(Inset(b, -1), White);
                    if (GUI.Button(b, new GUIContent("", "Dye " + Layers[active] + "  #" + Dyes[i].ToString("X6")), GUIStyle.none))
                    { ink.Reset(); ink.dye = Dyes[i]; Changed(); }
                }
                Sliders(x, w, ref ink.hue, ref ink.saturation, ref ink.darkness);
            }
            Fill(Box(x, 528, w, 1), Line);
            Text(Box(x, 535, w, 20), "TEXTURE & OUTPUT", Gold, bold);
            float half = (w - 20) / 2, right = x + half + 20;
            R.depth = Slider(x, 561, half, "Edge width", R.depth, 1, 5);
            R.roughness = Slider(right, 561, half, "Roughness", R.roughness, 0, 100);
            R.density = Slider(x, 590, half, "Accents %", R.density, 0, 100);
            R.speed = Slider(right, 590, half, "Speed", R.speed, 1, 12);
            Text(Box(x, 619, 80, 20), "Seed", Muted);
            R.seed = EditorGUI.IntField(Box(x + 84, 620, half - 84, 19), R.seed);
            Text(Box(right, 619, 80, 20), "Tile size", Muted);
            R.scale = 1 + EditorGUI.Popup(Box(right + 84, 620, half - 84, 20), R.scale - 1, Sizes);
            if (Button(Box(x, 650, half, 27), R.animate ? "Animation on" : "Animation off", Card, "Bake movement for liquids or glimmer", R.animate))
            { R.animate = !R.animate; Changed(); }
            if (Button(Box(right, 650, half, 27), R.solid ? "Grid collider on" : "Grid collider off", Card, "Solid terrain cells in the sample", R.solid))
            { R.solid = !R.solid; Changed(); }
            Text(Box(x, 682, w, 21), active == 3 ? "Choose a base above, or turn it off for transparent edges." :
                "Turn off Base for transparent edges.   •   Use Undo to step back.", Muted, small);
        }

        void Layer(float x, float y, float w, int index, ref int value, string[] options, ref bool visible)
        {
            Rect row = Box(x, y, w, 35);
            Fill(row, index == active ? Hex(0x23403e) : Bg);
            if (index == 0) Text(Box(x + 3, y, 38, 35), "01", Muted, center);
            else if (Button(Box(x + 4, y + 4, 38, 27), visible ? "On" : "Off", visible ? Teal : Card, "Toggle " + Layers[index]))
            { visible = !visible; Changed(); }
            if (Button(Box(x + 47, y + 4, 77, 27), Layers[index], Card, "Edit color and shading", index == active)) active = index;
            EditorGUI.BeginChangeCheck();
            value = EditorGUI.Popup(Box(x + 131, y + 8, w - 330, 21), value, options);
            if (EditorGUI.EndChangeCheck()) { active = index; visible = true; }
            var raw = new Recipe { surface = R.surface, border = R.border, ground = R.ground, detail = R.detail, ink = R.ink };
            int[] colors = Palette.Ramp(raw, index);
            for (int i = 0; i < 6; i++)
            {
                var b = Box(x + w - 188 + i * 31, y + 6, 29, 23);
                EditorGUI.BeginChangeCheck();
                Color32 c = EditorGUI.ColorField(b, GUIContent.none, Hex(colors[i]), false, false, false);
                if (EditorGUI.EndChangeCheck())
                {
                    // Bake local adjustments into this ramp before editing an individual stop.
                    Ink ink = R.ink[index];
                    int[] current = Palette.Ramp(raw, index);
                    ink.Reset(); ink.custom = current;
                    ink.custom[i] = (c.r << 16) | (c.g << 8) | c.b;
                    active = index; visible = true; Changed();
                }
            }
        }
        void Sliders(float x, float w, ref int hue, ref int sat, ref int dark)
        {
            hue = Slider(x, 442, w, "Hue", hue, -180, 180);
            sat = Slider(x, 470, w, "Saturation", sat, -100, 100);
            dark = Slider(x, 498, w, "Darkness", dark, -80, 95);
        }
        int Slider(float x, float y, float w, string label, int value, int low, int high)
        {
            Text(Box(x, y, 84, 20), label, White);
            return EditorGUI.IntSlider(Box(x + 84, y, w - 84, 20), value, low, high);
        }
    }
}
