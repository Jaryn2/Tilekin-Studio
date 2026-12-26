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
        bool controls, showSets;
        Vector2 previewScroll;
        static Color Bg=>StudioWindow.Back;
        static Color Panel=>StudioWindow.Panel;
        static Color Card=>StudioWindow.Card;
        static Color Muted=>StudioWindow.Faint;
        static Color White=>StudioWindow.Chalk;
        static Color Gold=>StudioWindow.Honey;
        static Color Mint=>StudioWindow.Aqua;
        static Color Teal=>StudioWindow.Jade;
        static Color Brown=>StudioWindow.Clay;
        static Color Line=>StudioWindow.Rule;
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
        VariableSpeedPreview varied;
        int lastFrame, previousCell;
        bool dirty = true, painting;
        Recipe R => draft.recipe;
        internal int CurrentFrame=>Frame;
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
            varied?.Release(); varied=null;
            DestroyTextures(presets); DestroyTextures(swatches); DestroyTextures(atlas); DestroyTextures(maps);
            presets = swatches = atlas = maps = null;
            if (checker) UnityEngine.Object.DestroyImmediate(checker);
            normal = null; dirty = true;
        }
        internal void Changed() { dirty = true; host.Repaint(); }
        internal void Tick()
        {
            if (!draft || paused || dirty) return;
            if (view==0 && varied!=null ? varied.Advance(EditorApplication.timeSinceStartup) : Frame!=lastFrame)
                host.Repaint();
        }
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
            varied?.Release(); varied=null;
            DestroyTextures(atlas); DestroyTextures(maps);
            var pixels = new PixelForge(R);
            atlas = new Texture2D[R.Frames]; maps = new Texture2D[R.Frames];
            var frames = new int[R.Frames][];
            for (int f = 0; f < frames.Length; f++) frames[f] = pixels.Sheet(f);
            if (frames.Length>1 && R.speedVariation>0)
            {
                var order = new int[frames.Length];
                for (int i=0; i<order.Length; i++) order[i]=i;
                varied = new VariableSpeedPreview(draft.patch, i=>frames[i], order, R.seed, R.speed, R.speedVariation, R.syncStart);
            }
            for (int f = 0; f < frames.Length; f++)
            {
                var sheet = frames[f];
                atlas[f] = Texture(host.Layout.Arrange(sheet,16),host.Layout.Columns*16);
                if (varied!=null) continue;
                maps[f] = Texture(draft.patch.Render(sheet, R.seed, (x,y) => R.syncStart ? sheet :
                    frames[(f + MotionCells.Offset(x,y,0,R.seed,frames.Length)) % frames.Length]), 192);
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
            if(string.IsNullOrEmpty(hint))hint=StudioWindow.ToolHint(label);
            bool hit=StudioWindow.Activate(b,hint);
            host.StudioFace(b,selected,hover,hover&&GUIUtility.hotControl!=0,color);
            StudioWindow.Label(b,label,12,selected?Mint:White,true,TextAnchor.MiddleCenter);
            EditorGUIUtility.AddCursorRect(b, MouseCursor.Link);
            return hit;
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
            Rect position = Box(0,0,host.TabWidth,host.TabHeight);
            if (evt.type == EventType.MouseDown || evt.type == EventType.MouseDrag || evt.type == EventType.MouseUp ||
                evt.type == EventType.KeyDown || evt.type == EventType.ExecuteCommand)
                Undo.RecordObject(draft, "Edit tileset");
            Refresh();
            lastFrame = Frame;
            float w = Mathf.Max(380,position.width);
            bool narrow = w < StudioWindow.SplitWidth;
            float top = narrow ? 119 : w < 928 ? 88 : 64;
            float available = Mathf.Max(1,position.height-top-9);
            Fill(Box(0,0,position.width,position.height),Bg);
            EditorGUI.BeginChangeCheck();
            Header(w);
            if (narrow) controls = host.PaneSwitch(8,84,w-16,controls);
            float left = narrow ? w-16 : Mathf.Min(w-440,Mathf.Floor(w*.455f));
            if (!narrow || !controls)
            {
                var panel = Box(8,top,left,available);
                bool shortTab=available<410;
                float height = Mathf.Max(shortTab && showSets ? 440 : 258,available);
                float width = left-(height>available ? 17 : 0);
                Fill(panel,Panel);
                previewScroll=GUI.BeginScrollView(panel,previewScroll,Box(0,0,width,height));
                Preview(width,height,shortTab);
                GUI.EndScrollView();
            }
            if (!narrow || controls)
            {
                float start = narrow ? 8 : left+18;
                var panel = Box(start,top,w-start-8,available);
                float minimum = (R.Frames>1 ? 675 : 646)+host.ClassicRuleHeight(R.rules??=new RuleSettings())+8;
                float width = panel.width-(available<minimum ? 17 : 0);
                float content = width<432 ? minimum+58 : minimum;
                if(available>=minimum && available<content) width-=17;
                Fill(panel,Panel);
                scroll=GUI.BeginScrollView(panel,scroll,Box(0,0,width,content));
                // Appearance uses the original coordinate system, starting at y=64.
                GUI.BeginGroup(Box(0,-64,width,content+64));
                Appearance(10,width-20);
                GUI.EndGroup();
                GUI.EndScrollView();
            }
            if (EditorGUI.EndChangeCheck()) Changed();
            if (!string.IsNullOrEmpty(GUI.tooltip))
            {
                var m = evt.mousePosition;
                var tip = Box(Mathf.Clamp(m.x+14,10,w-240),Mathf.Min(position.height-28,m.y+16),228,25);
                Fill(tip,Bg); Stroke(tip,Line); Text(Inset(tip,4),GUI.tooltip,Gold,small);
            }
        }

        void Header(float w)
        {
            bool wrap=w<928;
            float y=wrap?45:14;
            if (wrap)
            {
                GUI.DrawTexture(Box(8,7,30,30),presets[0]);
                Text(Box(46,9,80,24),"CLASSIC",Mint,bold);
                if (Button(Box(w-234,7,58,30),"Home",Card)) host.GoHome();
                if (Button(Box(w-170,7,162,30),"Continue in Advanced",Teal)) host.ContinueClassic();
            }
            else
            {
                host.Brand(14,11,"Classic");
                if (Button(Box(154,y,64,32),"Home",Card)) host.GoHome();
                if (Button(Box(224,y,164,32),"Continue in Advanced",Teal,"Take this set and map into Advanced")) host.ContinueClassic();
            }
            float start=wrap?8:398, save=wrap?94:122, field=Mathf.Min(170,w*.28f);
            float open=w-save-field-17;
            Text(Box(start,y+2,42,26),"Name",Muted);
            draft.title=EditorGUI.TextField(Box(start+41,y+5,open-start-88,22),draft.title);
            Text(Box(open-40,y+2,40,26),"Open",Muted);
            var item=(TilesetDesign)EditorGUI.ObjectField(Box(open,y+5,field,22),null,typeof(TilesetDesign),false);
            if (item) LoadCopy(item);
            if (Button(Box(w-save-8,y,save,30),"Save design",Card,"Save an editable copy in Assets"))
            {
                var path = EditorUtility.SaveFilePanelInProject("Save tileset", SafeName(draft.title) + " Design", "asset", "Save a copy");
                if (!string.IsNullOrEmpty(path))
                {
                    var design = Snapshot(draft, AssetDatabase.GenerateUniqueAssetPath(path));
                    EditorGUIUtility.PingObject(design);
                }
            }
        }

        void Preview(float width,float height,bool shortTab)
        {
            bool compact=height<580;
            float x=12, w=width-24, row=Mathf.Clamp((height-380)/6,30,64);
            float y=8;
            if(shortTab)
            {
                if(Button(Box(x,y,138,24),showSets?"Hide sets":"Starting sets",Card,"Toggle starting sets",showSets)) showSets=!showSets;
            }
            else Text(Box(x,7,170,21),"STARTING SETS",Gold,bold);
            if (Button(Box(x+w-110,6,110,23),"New seed",Card,"Vary the marks and placement"))
            { R.seed=Connections.Hash(R.seed,DateTime.Now.Millisecond,17)%100000; Changed(); }
            y+=30;
            if(!shortTab || height>=410)
            {
                float col=(w+5)/6;
                for (int i=0;i<12;i++)
                {
                    if (Thumb(Box(x+col*(i%6),35+row*(i/6),col-5,row-4),presets[i],Recipe.Presets[i]+"  •  Load set",draft.title==Recipe.Presets[i]))
                    { draft.recipe=Recipe.Preset(i); draft.title=Recipe.Presets[i]; active=0; showSets=false; Changed(); }
                }
                y=40+row*2;
            }
            float btn=(w-18)/4;
            if(Button(Box(x,y,btn,26),"Paint",Card,"Test the terrain brush",view==0)) view=0;
            if(Button(Box(x+btn+5,y,btn,26),"Sheet",Card,"See the export layout",view==1)) view=1;
            if(Button(Box(x+w-btn*2-5,y,btn,26),"Grid",Card,"Toggle tile boundaries",grid)) grid=!grid;
            if(Button(Box(x+w-btn,y,btn,26),paused?"Play":"Pause",Card,"Preview playback only",paused)) paused=!paused;

            y+=33;
            Rect area=Box(x,y,w,height-y-(shortTab?86:compact?121:174));
            Fill(area,Bg);
            int columns=view==0?Patch.Width:host.Layout.Columns, rows=view==0?Patch.Height:8;
            float unit=Mathf.Floor(Mathf.Min(w/columns,area.height/rows));
            var picture=Box(Mathf.Round(area.center.x-unit*columns/2),Mathf.Round(area.center.y-unit*rows/2),unit*columns,unit*rows);
            GUI.DrawTexture(picture,checker,ScaleMode.StretchToFill);
            GUI.DrawTexture(picture,view==0?(varied?.Draw() ?? maps[lastFrame]):atlas[lastFrame],ScaleMode.StretchToFill);
            if(grid)
            {
                var line=new Color(0,0,0,.27f);
                for(int i=1;i<columns;i++) Fill(Box(picture.x+unit*i,picture.y,1,picture.height),line);
                for(int i=1;i<rows;i++) Fill(Box(picture.x,picture.y+unit*i,picture.width,1),line);
            }
            y=area.yMax+6;
            if(view==0)
            {
                Paint(picture,unit);
                if(!compact)
                {
                    Text(Box(x,y,w,20),"Drag to paint    /    Right-drag or Shift-drag to erase",Muted,small);
                    y+=25;
                }
                float step=(w+4)/5;
                for (int i=0;i<5;i++)
                    if(Button(Box(x+i*step,y,step-4,25),Patch.Names[i],Card,"Replace the preview layout"))
                    { draft.patch.Reset(i); Changed(); }
            }
            else
            {
                host.SheetPicker(Box(x,y,w,22));
                if(!compact) Text(Box(x,y+23,w,20),"Frame "+(lastFrame+1)+" of "+atlas.Length+"    /    Frames stack vertically.",Muted,small);
            }
            y=height-(shortTab?77:compact?78:105);
            if(!shortTab)
            {
                Fill(Box(x,y,w,1),Line);
                int pixels=R.Size*host.Layout.Columns;
                Text(Box(x,y+4,w,22),R.Size+" px tiles    /    "+pixels+" × "+(R.Size*8*R.Frames)+" PNG    /    "+R.Frames+" frame"+(R.Frames>1?"s":""),White,bold);
            }
            float png=w*.25f, build=w*.34f;
            if(Button(Box(x,y+30,png-3,38),"Save PNG",Brown,"Write the full sheet to disk")) Export(false);
            if(Button(Box(x+png+2,y+30,build-4,38),"Build Unity set",Card,"New palette, brushes, prefab and PNG")) Export(true);
            if(Button(Box(x+png+build+3,y+30,w-png-build-3,38),"Add to Tile Palette",Teal,"Create or extend a Unity palette")) host.PaletteMenu(true);
            if(!compact) Text(Box(x,y+74,w,20),"Each build creates a new folder and editable design.",Muted,small);
        }

        void Paint(Rect picture,float unit)
        {
            var e = Event.current;
            if (e.rawType == EventType.MouseUp) painting = false;
            if (!picture.Contains(e.mousePosition)) return;
            int x = Mathf.FloorToInt((e.mousePosition.x-picture.x)/unit);
            int y = Mathf.FloorToInt((e.mousePosition.y-picture.y)/unit);
            Stroke(Box(picture.x + x * unit, picture.y + y * unit, unit, unit), White);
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
                    File.WriteAllBytes(path, Png(R,host.Layout));
                    if ((FileUtil.GetProjectRelativePath(path) ?? "").StartsWith("Assets/")) AssetDatabase.Refresh();
                    host.ShowNotification(new GUIContent("Saved " + Path.GetFileName(path)));
                    return;
                }
                string folder = EditorUtility.OpenFolderPanel("Choose a parent folder inside Assets", Application.dataPath, "");
                if (string.IsNullOrEmpty(folder)) return;
                string parent = folder == Application.dataPath ? "Assets" : FileUtil.GetProjectRelativePath(folder);
                EditorUtility.DisplayProgressBar("Tilekin", "Creating sprites and painting the sample...", .35f);
                string dir = Build(draft, parent,host.Layout);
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
                Text(Box(x, 409, w, 24), "Global adjustments apply to every layer.", Muted);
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
            float half = (w - 10) / 2, right = x + half + 10;
            bool stacked=w<412;
            if(stacked)
            {
                R.depth = Slider(x,561,w,"Edge width",R.depth,1,5);
                R.roughness = Slider(x,590,w,"Roughness",R.roughness,0,100);
                R.density = Slider(x,619,w,"Accents %",R.density,0,100);
                R.speed = Slider(x,648,w,"Speed",R.speed,1,12);
            }
            else
            {
                R.depth = Slider(x, 561, half, "Edge width", R.depth, 1, 5);
                R.roughness = Slider(right, 561, half, "Roughness", R.roughness, 0, 100);
                R.density = Slider(x, 590, half, "Accents %", R.density, 0, 100);
                R.speed = Slider(right, 590, half, "Speed", R.speed, 1, 12);
            }
            float output=stacked?677:619;
            Text(Box(x,output,62,20),"Seed",Muted);
            R.seed=EditorGUI.IntField(Box(x+64,output+1,half-64,19),R.seed);
            Text(Box(right,output,62,20),"Tile size",Muted);
            R.scale=1+EditorGUI.Popup(Box(right+64,output+1,half-64,20),R.scale-1,Sizes);
            if(Button(Box(x,output+31,half,27),R.animate?"Animation on":"Animation off",Card,"Moving tiles play automatically in Unity. Use Add to Tile Palette.",R.animate))
            { R.animate=!R.animate; Changed(); }
            if(Button(Box(right,output+31,half,27),R.solid?"Grid collider on":"Grid collider off",Card,"Solid terrain cells in the sample",R.solid))
            { R.solid=!R.solid; Changed(); }
            if(R.Frames>1)
            {
                Text(Box(x,output+91,128,20),"Speed variation ±%",White);
                R.speedVariation = EditorGUI.IntSlider(Box(x+128,output+91,w-128,20),R.speedVariation,0,MotionCells.MaxVariation);
                float delta=R.speed*R.speedVariation/100f;
                Text(Box(x,output+63,w-135,21),delta>0 ? $"Speed {R.speed-delta:0.##}–{R.speed+delta:0.##} FPS" :
                    "Speed variation off",Muted,small);
                if(Button(Box(x+w-132,output+61,132,23),R.syncStart?"Start together":"Random starts",Card,
                    "Switch between a different start per grid cell and a shared start for the whole map.",!R.syncStart))
                { R.syncStart=!R.syncStart; Changed(); }
            }
            else Text(Box(x,output+63,w,21),R.animate ? "Use water, foam or glimmer for motion." : "Turn off Base for transparent edges.",Muted,small);
            host.ClassicRulePanel(Box(x,output+(R.Frames>1?119:90),w,host.ClassicRuleHeight(R.rules)),R.rules,R.Frames,atlas);
        }

        void Layer(float x, float y, float w, int index, ref int value, string[] options, ref bool visible)
        {
            Rect row = Box(x, y, w, 35);
            Fill(row, index == active ? StudioWindow.Selected : Bg);
            if (index == 0) Text(Box(x + 3, y, 38, 35), "01", Muted, center);
            else if (Button(Box(x + 4, y + 4, 38, 27), visible ? "On" : "Off", visible ? Teal : Card, "Toggle " + Layers[index]))
            { visible = !visible; Changed(); }
            if (Button(Box(x + 47, y + 4, 77, 27), Layers[index], Card, "Edit color and shading", index == active)) active = index;
            EditorGUI.BeginChangeCheck();
            float swatch=Mathf.Clamp((w-242)/6,14,31);
            value = EditorGUI.Popup(Box(x + 131, y + 8, w - 140 - swatch*6, 21), value, options);
            if (EditorGUI.EndChangeCheck()) { active = index; visible = true; }
            var raw = new Recipe { surface = R.surface, border = R.border, ground = R.ground, detail = R.detail, ink = R.ink };
            int[] colors = Palette.Ramp(raw, index);
            for (int i = 0; i < 6; i++)
            {
                var b = Box(x + w - (6-i)*swatch, y + 6, swatch-2, 23);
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
