using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        enum Tool { Pencil, Erase, Fill, Replace, Pick, Select, Move, Stamp }
        [SerializeField] Bitmap canvas;
        [SerializeField] int color = 0xffd276, brushSize = 1;
        [SerializeField] Tool tool;
        [SerializeField] bool wrap = true, mx, my, allFrames;
        Texture2D pixelTex;
        bool paintDirty = true, dragging;
        Vector2Int start, end, previous, anchor;
        bool selected;
        void Canvas(Bitmap b)
        {
            if(!ConfirmCanvas())return;
            ResetDrawing();canvas = b;originalImage=Texture(b.pixels,b.size);unsavedCanvas=false; selected = false; paintDirty = true; Repaint();
        }
        void LoadTile()
        {
            int f = Mathf.Clamp(frame, 0, D.Frames - 1);
            var copy = JsonUtility.FromJson<Blueprint>(JsonUtility.ToJson(D));
            copy.hue = copy.saturation = copy.brightness = copy.darkness = copy.contrast = copy.temperature = copy.limit = 0;
            Canvas(new Bitmap(D.size, new Loom(copy).Tile(cell, f)) { name = "Tile " + cell + " · " + f });
        }
        void PixelArea()
        {
            if (canvas == null || !canvas.Valid) LoadTile();
            if (paintDirty || !pixelTex)
            {
                if (pixelTex) DestroyImmediate(pixelTex);
                pixelTex = Texture(DisplayPixels(), canvas.size); paintDirty = false;
            }
            CanvasBar();
            float w = Mathf.Max(180, Mathf.Min(pixelWidth,pixelHeight));
            Row(); GUILayout.FlexibleSpace();
            Rect r = GUILayoutUtility.GetRect(w, w, Width(w), Height(w)); GUILayout.FlexibleSpace(); End();
            CanvasStage(r);
            Row();if(Btn("Apply pixels"))ApplyCel();
            if(Btn("All tiles"))NavigateDesk(Gallery);
            if(Btn("Timeline"))NavigateDesk(AnimationDesk);End();
            Row();repeatView=GUILayout.Toggle(repeatView,"Neighbors","Button");radial=GUILayout.Toggle(radial,"4-way rotation","Button");End();
            Row(); grid = GUILayout.Toggle(grid, "Grid", "Button"); wrap = GUILayout.Toggle(wrap, "Wrap", "Button");
            mx = GUILayout.Toggle(mx, "Mirror X", "Button"); my = GUILayout.Toggle(my, "Mirror Y", "Button"); End();
            Row(); if (Btn("Rotate 90°")) TransformPixels(false, false, true);
            if (Btn("Flip X")) TransformPixels(true, false, false); if (Btn("Flip Y")) TransformPixels(false, true, false); End();
            if(repeatView)Note(wrap?"Draw across the seam with Pencil, Erase or Stamp.":"Enable Wrap to paint across neighboring tiles.");
            Note("Scroll to zoom. Alt-drag to pan. Right-click to sample. Drag selection corners to resize or use Move.");
            Note("The canvas is a scratch copy. Apply it or save a component before loading another tile.");
        }
        void TransformPixels(bool x, bool y, bool r) { PixelTools.Transform(canvas, x, y, r);unsavedCanvas=true; selected = false; paintDirty = true; Repaint(); }
        void PixelEvent(Rect r)
        {
            int n = canvas.size;
            var e = Event.current;
            bool tiled=repeatView&&wrap&&(tool==Tool.Pencil||tool==Tool.Erase||tool==Tool.Stamp);
            var local=(e.mousePosition-r.position)*(n/r.width);
            int x=Mathf.FloorToInt(local.x),y=Mathf.FloorToInt(local.y);
            bool continuous=tiled&&e.button==0&&(tool!=Tool.Pencil||stroke!=Stroke.SameColor&&stroke!=Stroke.Wand);
            if(!tiled){x=Mathf.Clamp(x,0,n-1);y=Mathf.Clamp(y,0,n-1);}
            else if(!continuous){x=(x%n+n)%n;y=(y%n+n)%n;}
            var pos = new Vector2Int(x, y);
            int left = Math.Min(start.x, end.x), top = Math.Min(start.y, end.y), right = Math.Max(start.x, end.x), bottom = Math.Max(start.y, end.y);
            if (selected)
            {
                float unit = r.width / n;
                Rect sel = new Rect(r.x + left * unit, r.y + top * unit, (right - left + 1) * unit, (bottom - top + 1) * unit);
                if (tool == Tool.Move && dragging) sel.position += (Vector2)(pos - anchor) * unit;
                EditorGUI.DrawRect(sel, new Color(.4f, 1, .75f, .25f));
                GUI.Box(sel, "");
                if(tool==Tool.Move||tool==Tool.Select)SizeHandles(r,pos,left,top,right,bottom);
                if(resizing)return;
            }
            if (e.rawType == EventType.MouseUp && dragging)
            {
                if (tool == Tool.Move && selected)
                {
                    PixelTools.Move(canvas, left, top, right, bottom, x - anchor.x, y - anchor.y, wrap);
                    selected = false; unsavedCanvas=paintDirty = true;
                }
                dragging = false; Repaint();
            }
            if ((!tiled&&!r.Contains(e.mousePosition))||e.alt||e.button==2)return;
            if(tiled&&!new Rect(r.x-r.width,r.y-r.height,3*r.width,3*r.height).Contains(e.mousePosition))return;
            if (e.type == EventType.MouseDown)
            {
                if (e.button == 1 || tool == Tool.Pick) { color = canvas.pixels[x + n * y]; RememberInk(color);if (color < 0) { tool = Tool.Erase; color = 0; } e.Use(); Repaint(); return; }
                if(tool!=Tool.Select&&tool!=Tool.Move&&tool!=Tool.Erase)RememberInk(color);
                if(tool==Tool.Pencil&&(stroke==Stroke.Wand||stroke==Stroke.SameColor))
                {region=PixelStrokes.Select(canvas,x+n*y,stroke==Stroke.Wand,tolerance);e.Use();Repaint();return;}
                strokeStart=(int[])canvas.pixels.Clone();
                dragging = true; penultimate=previous = anchor = pos;
                if (tool == Tool.Select) { selected = true; start = end = pos; }
            }
            if (!dragging || (e.type != EventType.MouseDown && e.type != EventType.MouseDrag)) return;
            if (tool == Tool.Select) end = pos;
            else if (tool == Tool.Fill || tool == Tool.Replace)
            {
                PixelTools.Fill(canvas, x, y, color, wrap, tool == Tool.Replace); dragging = false;
            }
            else if (tool != Tool.Move)
            {
                Bitmap stamp = null;
                if (tool == Tool.Stamp)
                {
                    if (D.library.Count == 0) { ShowNotification(new GUIContent("Save a component first")); dragging = false; return; }
                    stamp = D.library[Mathf.Clamp(selectedArt, 0, D.library.Count - 1)];
                }
                DrawStroke(pos,stamp);
            }
            if(region?.Length==n*n&&strokeStart!=null)
                for(int i=0;i<region.Length;i++)if(!region[i])canvas.pixels[i]=strokeStart[i];
            if(tool!=Tool.Select&&tool!=Tool.Move)unsavedCanvas=true;
            previous = pos; paintDirty = true; e.Use(); Repaint();
        }
        void PixelControls()
        {
            if (canvas == null || !canvas.Valid) LoadTile();
            Title(PieceName(cell)+"   ·   Frame "+(frame+1));
            PixelExtras();DrawingOptions();OnionPanel();
            Title("Scratch bitmap");
            Row(); if (Btn("Blank")) Canvas(PixelTools.Blank(D.size));
            if (Btn("Load PNG")) Run(() => { var b = ReadPng(false); if (b != null) Canvas(b); });
            if (Btn("Save PNG")) Run(() =>
            {
                string path = EditorUtility.SaveFilePanel("Save bitmap", "", SafeName(canvas.name), "png"); if (path.Length == 0) return;
                var t = Texture(Composite().pixels, canvas.size); try { File.WriteAllBytes(path, t.EncodeToPNG()); } finally { DestroyImmediate(t); }
            }); End();
            brushSize = Slide("Brush size", brushSize, 1, Math.Max(1, canvas.size));
            Row(); GUILayout.Label("Ink", Width(54)); color = Pick(color); End();
            InkHistory();
            active = Choose("Sample layer", active, LayerNames());
            Row(); foreach (int c in P.colors)
            {
                var r = GUILayoutUtility.GetRect(30, 24); EditorGUI.DrawRect(r, ColorOf(c));
                if (GUI.Button(r, "", GUIStyle.none)) color = c;
            }
            End();
            if (Btn("Generate connected set from canvas", Height(27))) { MakeSource(Composite()); return; }
            if(Btn("Use as center and keep links"))
            {
                var surface=D.Find(PartType.Surface);
                if(surface==null || surface.classic)ShowNotification(new GUIContent("Select a Studio surface first"));
                else if(Array.Exists(canvas.pixels,c=>c>=0))
                {
                    unsavedCanvas=false;surface.art=Scratch();surface.flat=false;surface.visible=true;D.single.enabled=true;
                    D.single.Suggest(surface.art);surface.colors=SingleTile.PaletteOf(surface.art);D.tools.sequence.Clear();Jump(8);
                }
            }
            Note("Uses this artwork as a new fill, keeping the preview map. Undo restores the previous design.");
            Title("Frame overrides");
            cell = Slide("Cell", cell, 0, 63); frame = Slide("Frame", frame+1, 1, D.Frames)-1;
            allFrames = Toggle("Every frame", allFrames);
            if (Btn("Load chosen tile into canvas")) LoadTile();
            Row();
            if (Btn("Apply canvas"))ApplyCel();
            if (Btn("Clear override")) { D.edits.RemoveAll(b => b.cell == cell && (allFrames || b.frame == frame || b.frame < 0)); Invalidate(); }
            End();
            Note(D.edits.Count + " overrides. Edits are stored before whole-set grading. Change the frame and apply again to copy a cel.");
            Title("Components & custom brushes");
            canvas.name = EditorGUILayout.TextField("Name", canvas.name);
            if (Btn("Save copy to design")) { unsavedCanvas=false;D.library.Add(Composite().Copy()); selectedArt = D.library.Count - 1; }
            if (D.library.Count > 0)
            {
                ArtChoice(); Row();
                if (Btn("Open")) Canvas(D.library[selectedArt].Copy());
                if (Btn("Stamp")) { tool = Tool.Stamp; brushSize = Math.Min(canvas.size, D.library[selectedArt].size); }
                if (Btn("Add as layer")) { var p = Library.New(PartType.Artwork); p.art = D.library[selectedArt].Copy(); D.parts.Add(p); active = D.parts.Count - 1; Invalidate(); }
                End();
                if (Btn("Remove saved component")) { D.library.RemoveAt(selectedArt); selectedArt = 0; }
            }
        }
    }
}
