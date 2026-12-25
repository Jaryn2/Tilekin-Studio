using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        [SerializeField] int stylePage, patternIndex, inkIndex = 4;
        [SerializeField] bool keepStyle;
        bool drawingMark;
        int lastMarkX, lastMarkY;
        static readonly int[] MotifSizes = { 4, 8, 16, 32 };
        static readonly string[] StylePages = { "Patterns", "Contour", "Finish" };
        [Serializable] class StyleFile { public ArtDirection style; }

        void UseLook(ArtDirection look)
        {
            look.Validate();
            D.look = look; patternIndex = 0; drawingMark = false; rightScroll = Vector2.zero;
            tab = 5; stylePage = look.layers.Count > 0 ? 0 : 2; Invalidate();
        }
        void StylePanel()
        {
            Row();
            D.look.enabled = GUILayout.Toggle(D.look.enabled, "Apply style", "Button", Height(23));
            if (Btn("Save style", Height(23))) Run(() =>
            {
                var path = EditorUtility.SaveFilePanel("Save style", "", SafeName(D.title) + " Style", "json");
                if (path.Length > 0) File.WriteAllText(path, JsonUtility.ToJson(new StyleFile { style = D.look }, true));
            });
            if (Btn("Load style", Height(23))) Run(() =>
            {
                var path = EditorUtility.OpenFilePanel("Load style", "", "json");
                if (path.Length == 0) return;
                var file = JsonUtility.FromJson<StyleFile>(File.ReadAllText(path));
                if (file?.style == null) throw new InvalidDataException("Choose a Tilekin style JSON.");
                UseLook(file.style);
            });
            End();
            var a = D.look;
            if (!a.enabled) Note("Style is off in the preview and exports. Enable Apply style to edit.");
            if (D.edits.Count > 0) Note("Pixel overrides cover the style on their cells. Clear them in Pixels to show the generated result.");
            stylePage = GUILayout.Toolbar(stylePage, StylePages, Height(25));
            using (new EditorGUI.DisabledScope(!a.enabled))
            {
                switch (stylePage)
                {
                    case 0: PatternPanel(a); break;
                    case 1: ContourPanel(a); break;
                    default: FinishPanel(a); break;
                }
            }
            GUILayout.Space(7);
            if (Btn("Clear style   /   keep terrain and map")) { UseLook(new ArtDirection()); stylePage = 0; }
        }

        void PatternPanel(ArtDirection a)
        {
            var list = a.layers;
            Title("Texture stack   /   bottom to top");
            for (int i = 0; i < list.Count; i++)
            {
                var l = list[i]; Row();
                l.visible = GUILayout.Toggle(l.visible, "", Width(18));
                var old = GUI.backgroundColor;
                if (i == patternIndex) GUI.backgroundColor = Mint;
                string name = string.IsNullOrEmpty(l.name) ? l.mark.ToString() : l.name;
                if (Btn(name + "   /   " + l.zone, Width(214))) patternIndex = i;
                GUI.backgroundColor = old;
                EditorGUI.DrawRect(GUILayoutUtility.GetRect(24, 16, Width(24)), ColorOf(l.inks[3]));
                End();
            }
            Row();
            using (new EditorGUI.DisabledScope(list.Count >= 32))
            {
                if (Btn("+ Draw pattern", Height(24))) AddPattern(a, Mark.Painted);
                if (Btn("+ Procedural", Height(24))) AddPattern(a, Mark.Waves);
                if (Btn("+ Fill", Height(24))) AddPattern(a, Mark.Solid);
            }
            End();
            if (list.Count == 0)
            {
                Note("Draw a motif to repeat on every tile, or start with a generated pattern. Use Fill for a flat field of color.");
                Title("Material colors");
                foreach (var layer in D.parts.Where(part => part.type == PartType.Surface || part.type == PartType.Base))
                {
                    using (new EditorGUI.DisabledScope(layer.locked))
                    {
                        Row(); layer.visible = GUILayout.Toggle(layer.visible, layer.type.ToString(), Width(85));
                        layer.flat = GUILayout.Toggle(layer.flat, "Flat", Width(55)); layer.colors[3] = Pick(layer.colors[3]); End();
                    }
                }
                Note("Layers controls materials, imported images and decorations. Style patterns sit above materials and below decorations.");
                return;
            }
            patternIndex = Mathf.Clamp(patternIndex, 0, list.Count-1);
            var p = list[patternIndex];
            Row();
            using (new EditorGUI.DisabledScope(patternIndex == 0))
                if (Btn("Earlier")) { list.RemoveAt(patternIndex); list.Insert(--patternIndex, p); Invalidate(); }
            using (new EditorGUI.DisabledScope(patternIndex == list.Count - 1))
                if (Btn("Later")) { list.RemoveAt(patternIndex); list.Insert(++patternIndex, p); Invalidate(); }
            using (new EditorGUI.DisabledScope(list.Count >= 32))
                if (Btn("Copy")) { p = JsonUtility.FromJson<PatternLayer>(JsonUtility.ToJson(p)); list.Insert(++patternIndex, p); Invalidate(); }
            if (Btn("Remove")) { list.RemoveAt(patternIndex); End(); Invalidate(); return; }
            End();
            p.name = EditorGUILayout.TextField("Name", p.name);
            p.mark = (Mark)EditorGUILayout.EnumPopup("Pattern", p.mark);
            p.zone = (Zone)EditorGUILayout.EnumPopup("Where", p.zone);
            bool edge = p.zone >= Zone.Border && p.zone <= Zone.West;
            if (edge || p.zone == Zone.Interior) p.band = Slide(edge ? "Band width" : "Avoid rim", p.band, 1, D.size);
            if (edge)
            {
                p.inset = Slide("Inset", p.inset, 0, D.size / 2);
                p.followEdge = Toggle("Follow edge", p.followEdge);
            }
            p.blend = (MixMode)EditorGUILayout.EnumPopup("Blend", p.blend);
            p.opacity = Slide("Opacity", p.opacity, 0, 100);
            if (p.mark == Mark.Painted)
            {
                Title("Draw your repeat");
                int size = EditorGUILayout.IntPopup("Grid", p.grid, new[] { "4 × 4", "8 × 8", "16 × 16", "32 × 32" }, MotifSizes);
                if (size != p.grid)
                {
                    p.Resize(size); p.across = p.down = Math.Max(1, D.size / size); Invalidate();
                }
                if (p.grid * p.across > D.size || p.grid * p.down > D.size)
                    Note("Some pixels will be skipped. Use a larger tile or fewer repeats to show all details.");
                Row();
                if (Btn("Trace PNG")) Run(() => { var image = ReadPng(false); if (image != null) { p.Trace(image); Invalidate(); } });
                using (new EditorGUI.DisabledScope(canvas == null || !canvas.Valid))
                    if (Btn("Trace Pixels canvas")) Run(() => { p.Trace(canvas); Invalidate(); });
                End();
                if (D.library.Count > 0)
                {
                    ArtChoice();
                    if (Btn("Trace saved component")) Run(() => { p.Trace(D.library[selectedArt]); Invalidate(); });
                }
                Row();
                for (int i = 0; i < 6; i++)
                {
                    var r = GUILayoutUtility.GetRect(32, 22);
                    EditorGUI.DrawRect(r, i + 1 == inkIndex ? Gold : Ink);
                    EditorGUI.DrawRect(new Rect(r.x+3,r.y+3,r.width-6,r.height-6), ColorOf(p.inks[i]));
                    if (GUI.Button(r, "", GUIStyle.none)) inkIndex = i + 1;
                }
                End();
                Row(); GUILayout.Label("Ink " + inkIndex, Width(44)); p.inks[inkIndex-1] = Pick(p.inks[inkIndex-1]);
                if (Btn("Clear pixels")) { Array.Clear(p.pixels, 0, p.pixels.Length); Invalidate(); } End();
                DrawGrid(p, null);
                Note("Drag to draw. Right-drag erases. Change an ink color to recolor all its marks. Tracing replaces the grid with up to six inks.");
            }
            else if (p.blend != MixMode.Cutout)
            {
                if (p.mark == Mark.Solid || p.mark == Mark.Waves || p.mark == Mark.Stripes || p.mark == Mark.Diamonds || p.mark == Mark.Scales || p.mark == Mark.Hatching)
                { Row(); GUILayout.Label("Ink", Width(108)); p.inks[3] = Pick(p.inks[3]); End(); }
                else
                {
                    Row(); for (int i = 0; i < 6; i++) p.inks[i] = Pick(p.inks[i]); End();
                    if (Btn("Shade from fourth ink")) { p.inks = Pigment.Ramp(p.inks[3]); Invalidate(); }
                }
            }
            if (p.mark == Mark.Solid) return;
            Title("Repeat and variation");
            p.across = Slide("Across", p.across, 1, 16); p.down = Slide("Down", p.down, 1, 16);
            if (p.mark != Mark.Painted) p.width = Slide(p.mark == Mark.Patches ? "Tone range" : "Width", p.width, 1, 100);
            p.coverage = Slide("Coverage", p.coverage, 0, 100);
            p.warp = Slide("Warp", p.warp, 0, 100);
            p.rotation = Choose("Rotate", p.rotation, new[] { "0°", "90°", "180°", "270°" });
            p.stagger = Toggle("Stagger rows", p.stagger); p.mirror = Toggle("Mirror columns", p.mirror);
            p.shiftX = Slide("Offset X", p.shiftX, -D.size, D.size); p.shiftY = Slide("Offset Y", p.shiftY, -D.size, D.size);
            p.seed = EditorGUILayout.IntField("Pattern seed", p.seed);
            if (D.animate)
            {
                p.driftX = Slide("Travel X", p.driftX, -D.size, D.size); p.driftY = Slide("Travel Y", p.driftY, -D.size, D.size);
                Note("Travel is in pixels per animation loop. Use a full repeat for a continuous scroll.");
            }
            else Note("Enable animation in Motion to scroll this pattern.");
        }

        void AddPattern(ArtDirection a, Mark mark)
        {
            var layer = new PatternLayer { mark = mark, across = Math.Max(1,D.size / 8), down = Math.Max(1,D.size / 8) };
            if (mark == Mark.Painted) { inkIndex = 5; layer.inks[4] = 0xffdf81; }
            a.layers.Add(layer); patternIndex = a.layers.Count-1; Invalidate();
        }
        void DrawGrid(PatternLayer p, ArtDirection a)
        {
            bool profile = a != null;
            int cols = profile ? 16 : p.grid, rows = profile ? 8 : p.grid;
            float unit = profile ? 17 : 256f / p.grid;
            Row(); GUILayout.FlexibleSpace();
            Rect r = GUILayoutUtility.GetRect(cols * unit, rows * unit, Width(cols * unit), Height(rows * unit));
            GUILayout.FlexibleSpace(); End();
            Checker(r);
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < cols; i++)
                {
                    if (profile ? j < a.profile[i] : p.pixels[i + cols*j] == 0) continue;
                    var c = profile ? Mint : (Color)ColorOf(p.inks[p.pixels[i+cols*j]-1]);
                    EditorGUI.DrawRect(new Rect(r.x+i*unit,r.y+j*unit,unit,unit), c);
                }
            Lines(r, cols, rows);
            var e = Event.current;
            if (e.rawType == EventType.MouseUp) drawingMark = false;
            if (!GUI.enabled || !r.Contains(e.mousePosition) || e.button > 1) return;
            int x = Mathf.Clamp((int)((e.mousePosition.x-r.x)/unit),0,cols-1);
            int y = Mathf.Clamp((int)((e.mousePosition.y-r.y)/unit),0,rows-1);
            if (e.type == EventType.MouseDown) { drawingMark = true; lastMarkX = x; lastMarkY = y; }
            if (!drawingMark || (e.type != EventType.MouseDown && e.type != EventType.MouseDrag)) return;
            int steps = Math.Max(1, Math.Max(Math.Abs(lastMarkX-x), Math.Abs(lastMarkY-y)));
            for (int i = 1; i <= steps; i++)
            {
                int u = Mathf.RoundToInt(Mathf.Lerp(lastMarkX,x,i/(float)steps));
                int v = Mathf.RoundToInt(Mathf.Lerp(lastMarkY,y,i/(float)steps));
                if (profile) a.profile[u] = e.button == 1 ? 0 : 1 + v;
                else p.pixels[u+cols*v] = e.button == 1 ? 0 : inkIndex;
            }
            lastMarkX = x; lastMarkY = y; GUI.changed = true; Invalidate(); e.Use();
        }

        void ContourPanel(ArtDirection a)
        {
            Title("Silhouette");
            var next = (Contour)EditorGUILayout.EnumPopup("Cut", a.contour);
            if (a.contour != next && next != Contour.Straight && a.depth == 0) a.depth = 3;
            if (a.contour != next && next == Contour.Drawn) a.repeats = 1;
            a.contour = next;
            a.inset = Slide("Inset", a.inset, 0, D.size/2-1);
            if (next != Contour.Straight)
            {
                a.depth = Slide("Cut depth", a.depth, 0, D.size/2);
                a.repeats = Slide("Repeats", a.repeats, 1, 8);
                if (next == Contour.Drawn)
                {
                    DrawGrid(null, a);
                    Note("Drag to carve the edge. Right-drag restores it. Green is the remaining terrain.");
                    if (Btn("Reset profile")) { a.profile = new int[16]; Invalidate(); }
                }
            }
            var corner = D.Find(PartType.Corners);
            if (corner == null)
            {
                if (Btn("Add rounded corners")) { D.parts.Add(Library.New(PartType.Corners)); Invalidate(); }
            }
            else using (new EditorGUI.DisabledScope(corner.locked))
            {
                corner.visible = Toggle("Use corners", corner.visible);
                corner.radius = Slide("Corner radius", corner.radius, 0, D.size/2);
                corner.erosion = Slide("Erosion", corner.erosion, 0, 100);
            }
            Title("Ink and bevel");
            a.line = Slide("Ink width", a.line, 0, D.size / 2);
            Row(); GUILayout.Label("Line color", Width(108)); a.ink = Pick(a.ink); End();
            a.bevel = Slide("Bevel depth", a.bevel, 0, D.size / 2);
            if (a.bevel > 0)
            {
                a.relief = Slide("Strength", a.relief, 0, 100); a.angle = Slide("Light angle", a.angle, 0, 359);
                Row(); GUILayout.Label("Light", Width(50)); a.light = Pick(a.light);
                GUILayout.Label("Shadow", Width(54)); a.shade = Pick(a.shade); End();
            }
            Note("These effects add to the existing Edge and Outline layers. Hide those in Layers for a clean cut.");
        }
        void FinishPanel(ArtDirection a)
        {
            Title("Pixel size and tone");
            a.block = Slide("Block size", a.block, 1, Math.Min(D.size / 2,8));
            a.remap = Slide("Recolor %", a.remap, 0, 100);
            Note("Map dark to bright values onto six inks. At 100% only these inks remain before final grading.");
            Row(); for (int i = 0; i < 6; i++) a.palette[i] = Pick(a.palette[i]); End();
            scheme = Choose("Palette", scheme, Library.Schemes);
            Row();
            if (Btn("Use palette")) { a.palette = Library.Scheme(scheme); a.remap = 100; Invalidate(); }
            if (Btn("Sample image")) Run(() =>
            {
                var image = ReadPng(false);
                if (image != null) { a.palette = Pigment.Spread(Pigment.Extract(image.pixels,6),6); a.remap = 100; Invalidate(); }
            });
            End();
            a.screen = (ScreenTone)EditorGUILayout.EnumPopup("Dither", a.screen);
            if (a.screen != ScreenTone.None) a.dither = Slide("Amount", a.dither, 0, 100);
            if (a.remap == 0) Note("Raise Recolor to see the inks and dithering. Sample image accepts square PNGs up to 256 px.");
            Title("Final color grade");
            Grade(ref D.hue,ref D.saturation,ref D.brightness,ref D.contrast,ref D.temperature);
            D.darkness = Slide("Darkness", D.darkness, 0, 100);
            Note("Final color grade and corner settings belong to the design. Save style stores patterns, contour, bevel and ink settings.");
        }

        Texture2D LookIcon(int index)
        {
            int key = 30000 + index;
            if (!tiles.TryGetValue(key, out var icon))
            {
                var design = Library.Preset(0); design.look = ArtDirection.Example(index);
                icon = Texture(new Loom(design).Tile(0,0), design.size); tiles.Add(key, icon);
            }
            return icon;
        }
        void StartPanel()
        {
            var old = GUI.backgroundColor; GUI.backgroundColor = Mint;
            if (Btn("New blank terrain",Width(197),Height(28)))
            {
                var blank = ArtDirection.Blank(D.size);
                draft.design = blank; draft.physicsMaterial = null; ResetPanels();
                tab = 5; stylePage = 0; patternIndex = 0; view = 0;
            }
            GUI.backgroundColor = old;
            Title("Restyle this map");
            var button = new GUIStyle(GUI.skin.button) { fontSize = 10, imagePosition = ImagePosition.ImageLeft, padding = new RectOffset(2,2,2,2) };
            for (int j = 0; j < ArtDirection.Names.Length; j += 2)
            {
                Row();
                for (int k = j; k < j+2; k++)
                    if (GUILayout.Button(new GUIContent(" " + ArtDirection.Names[k],LookIcon(k)),button,Width(98),Height(32))) UseLook(ArtDirection.Example(k));
                End();
            }
            Note("Replaces the style only. Undo restores your edits.");
            keepStyle = GUILayout.Toggle(keepStyle, "Keep style on preset change");
        }
    }
}
