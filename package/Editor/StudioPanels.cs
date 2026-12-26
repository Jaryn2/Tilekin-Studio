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
        PartType newType = PartType.Decoration;
        bool gradeAll;
        int selectedArt;
        string[] LayerNames() => D.parts.Select((p, i) => (i + 1) + "   " + p.type).ToArray();
        void Layers()
        {
            LayerTable();
            var part=P;
            Materials(part);
            var options=ClassicTransfer.Options(part);
            if (part.classic && (part.type == PartType.Surface || part.type == PartType.Base))
                ClassicMaterials(part);
            if(options.Length>32 && !part.flat)
            {
                using(new EditorGUI.DisabledScope(part.locked))
                {
                    if(part.art.Valid)
                    {
                        Note("Your own pixels are active. Choosing a different material replaces those pixels.");
                        if(FromTile && part.type==PartType.Surface && Btn("Edit source tile in Guided")) EnterGuide();
                    }
                    ApplyVariant(part,Browse(part,options));
                }
            }
            if (part.type==PartType.Wall)
            {
                Title("Wall library");
                using(new EditorGUI.DisabledScope(part.locked))
                {
                    var bar=GUILayoutUtility.GetRect(1,55,GUILayout.ExpandWidth(true));
                    float width=(bar.width+4)/Library.Walls.Length;
                    for(int i=0;i<Library.Walls.Length;i++)
                    {
                        var item=new Rect(bar.x+i*width,bar.y,width-4,37);
                        if(Thumbnail(item,Sample(PartType.Wall,i),Library.Walls[i],i==part.choice)) ApplyVariant(part,i);
                        Label(new Rect(item.x,item.yMax,item.width,17),Library.Walls[i],10,EditorGUIUtility.isProSkin?Chalk:Ink,false,TextAnchor.MiddleCenter);
                    }
                }
            }
            Row();
            Title((CurrentLayout==2 && part.type==PartType.Surface?"Platform top":part.type.ToString())+" color");
            GUILayout.FlexibleSpace();
            using(new EditorGUI.DisabledScope(part.locked))
            {
                if(Btn("Reset sliders",Width(104))) { part.hue=part.saturation=part.brightness=0; Invalidate(); }
                End();
                DyeStrip(part);
                part.hue=Slide("Hue",part.hue,-180,180);
                part.saturation=Slide("Saturation",part.saturation,-100,100);
                part.brightness=-Slide("Darkness",-part.brightness,-100,100);
            }
            if(!part.visible) Note("This layer is hidden. Enable its checkbox to see your edits.");
            if(part.locked) Note("Unlock this layer to edit it.");
            if (part.classic)
            {
                ClassicSettings(part,options);
                return;
            }
            Title("Edit   /   " + part.type);
            using (new EditorGUI.DisabledScope(part.locked))
            {
                Row();
                if (Btn("Earlier") && active > 0 && !D.parts[active - 1].classic && !D.parts[active - 1].locked) { D.parts.RemoveAt(active); D.parts.Insert(--active, part); Invalidate(); }
                if (Btn("Later") && active < D.parts.Count - 1 && !D.parts[active + 1].locked) { D.parts.RemoveAt(active); D.parts.Insert(++active, part); Invalidate(); }
                if (Btn("Duplicate")) { D.parts.Insert(++active, JsonUtility.FromJson<Part>(JsonUtility.ToJson(part))); Invalidate(); }
                End();
                var list = Library.Options(part.type);
                if (part.type == PartType.Base || part.type == PartType.Surface)
                    part.flat = Toggle("Flat color", part.flat);
                if (list.Length > 0 && list.Length <= 32 && !part.flat)
                    ApplyVariant(part, Choose("Variant", part.choice, list));
                part.seed = EditorGUILayout.IntField("Layer seed", part.seed);
                if (part.type == PartType.Corners || part.type == PartType.Artwork || part.art.Valid) part.tint = Slide("Ramp tint", part.tint, 0, 100);
                if (part.type != PartType.Corners) part.opacity = Slide("Opacity", part.opacity, 0, 100);
                switch (part.type)
                {
                    case PartType.Surface:
                    case PartType.Base:
                        if (part.flat) { Row(); GUILayout.Label("Fill", Width(80)); part.colors[3] = Pick(part.colors[3]); End(); }
                        else Note("Shape and grain use the first visible Texture layer. A PNG replaces the procedural material.");
                        if (!part.flat) SourceArt(part); break;
                    case PartType.Texture:
                        part.density = Slide("Density", part.density, 0, 100); part.noise = Slide("Noise scale", part.noise, 1, 20);
                        part.grain = Slide("Grain", part.grain, 0, 100); part.smooth = Slide("Smoothness", part.smooth, 0, 100);
                        part.cluster = Slide("Cluster size", part.cluster, 1, 16); part.grass = Slide("Blade height", part.grass, 1, 12);
                        part.stone = Slide("Stone size", part.stone, 2, 32); part.shape = Slide("Round stones", part.shape, 0, 100);
                        part.brickW = Slide("Brick width", part.brickW, 2, 32); part.brickH = Slide("Brick height", part.brickH, 2, 24);
                        part.gap = Slide("Grout", part.gap, 0, 5); part.cracks = Slide("Cracks", part.cracks, 0, 100); part.wear = Slide("Weathering", part.wear, 0, 100);
                        if (part.choice == 7) SourceArt(part); break;
                    case PartType.Corners:
                        part.radius = Slide("Radius", part.radius, 0, D.size / 2); part.sharpness = Slide("Sharpness", part.sharpness, 0, 100);
                        part.erosion = Slide("Erosion", part.erosion, 0, 100); part.width = Slide("Blend width", part.width, 1, D.size / 2);
                        if (part.choice == 5) SourceArt(part);
                        Note("Use one Corners layer. Custom transitions read the blue channel as depth."); break;
                    case PartType.Wall:
                    case PartType.Edge:
                    case PartType.Outline:
                        part.width = Slide("Thickness", part.width, 1, D.size / 2);
                        if (part.type == PartType.Edge) part.roughness = Slide("Irregularity", part.roughness, 0, 100);
                        if (part.type == PartType.Outline) part.internalLines = Toggle("Internal lines", part.internalLines);
                        break;
                    case PartType.Shadow:
                    case PartType.Highlight:
                        part.angle = Slide("Direction", part.angle, 0, 359); part.width = Slide("Depth", part.width, 1, D.size / 2);
                        part.strength = Slide("Intensity", part.strength, 0, 100); part.softness = Slide("Softness", part.softness, 0, 100); break;
                    case PartType.Overlay: part.density = Slide("Coverage", part.density, 0, 100); part.cluster = Slide("Patch size", part.cluster, 1, 16); break;
                    case PartType.Decoration:
                        part.density = Slide("Frequency %", part.density, 0, 100); part.count = Slide("Max per tile", part.count, 1, 16);
                        part.scale = Slide("Size %", part.scale, 5, 100); part.rotation = Slide("Rotation", part.rotation, -180, 180);
                        part.variation = Slide("Variation", part.variation, 0, 100); part.spacing = Slide("Spacing", part.spacing, 0, 12);
                        part.placement = (Placement)EditorGUILayout.EnumPopup("Placement", part.placement);
                        part.flip = Toggle("Flip", part.flip); break;
                    case PartType.Artwork: SourceArt(part); break;
                }
            }
            if (Btn("Edit layer colors")) { GoTab(1); gradeAll = false; }
        }
        void SourceArt(Part p)
        {
            if (Btn("Import square PNG")) Run(() => { var b = ReadPng(false); if (b != null) { p.art = b; Invalidate(); } });
            if (D.library.Count > 0) { ArtChoice(); if (Btn("Use component")) { p.art = D.library[selectedArt].Copy(); Invalidate(); } }
            if (p.art.Valid)
            {
                Note(p.art.name + "   /   " + p.art.size + " px");
                p.flip = Toggle("Flip pixels", p.flip);
                if (Btn("Remove source")) { p.art = new Bitmap(); Invalidate(); }
            }
        }
        void ArtChoice()
        {
            selectedArt = Mathf.Clamp(selectedArt, 0, D.library.Count - 1);
            selectedArt = EditorGUILayout.Popup("Component", selectedArt, D.library.Select(a => a.name).ToArray());
        }
        void Colors()
        {
            gradeAll = GUILayout.Toolbar(gradeAll ? 1 : 0, new[] { "Selected layer", "Whole set" }) == 1;
            active = Choose("Layer", active, LayerNames()); var p = P;
            Title("Color grading");
            if (gradeAll)
            {
                Grade(ref D.hue, ref D.saturation, ref D.brightness, ref D.contrast, ref D.temperature);
                D.darkness = Slide("Darkness", D.darkness, 0, 100);
                if (Btn("Reset whole set grade")) { D.hue = D.saturation = D.brightness = D.contrast = D.temperature = D.darkness = 0; Invalidate(); }
            }
            else using (new EditorGUI.DisabledScope(p.locked))
                {
                    Grade(ref p.hue, ref p.saturation, ref p.brightness, ref p.contrast, ref p.temperature);
                    p.lockColor = Toggle("Lock on roll", p.lockColor);
                    DyeStrip(p);
                    Row(); for (int i = 0; i < 6; i++) p.colors[i] = Pick(p.colors[i]); End();
                    Row();
                    if (Btn("Shade from midtone")) { p.colors = Pigment.Ramp(p.colors[3]); Invalidate(); }
                    if (Btn("Reset layer")) { p.colors = ClassicTransfer.DefaultColors(p); p.hue = p.saturation = p.brightness = p.contrast = p.temperature = 0; Invalidate(); }
                    End();
                    Note("Stop 4 sets the midtone. Artwork uses its own pixels with the layer grade.");
                }
            Title("Palette library");
            scheme = Choose("78 palettes", scheme, Library.Schemes);
            Row();
            foreach (int c in Library.Scheme(scheme)) EditorGUI.DrawRect(GUILayoutUtility.GetRect(29, 22), ColorOf(c)); End();
            Row();
            if (Btn("Use palette")) ApplyPalette(Library.Scheme(scheme));
            if (Btn("Sample PNG")) Run(() => ReadPng(true)); End();
            Row();
            if (Btn("Load JSON")) Run(() =>
            {
                string path = EditorUtility.OpenFilePanel("Palette", "", "json"); if (path.Length == 0) return;
                var sw = JsonUtility.FromJson<Swatches>(File.ReadAllText(path));
                if (sw.colors == null || sw.colors.Length < 1 || sw.colors.Length > 256 || sw.colors.Any(c => c < 0 || c > 0xffffff)) throw new InvalidDataException("Invalid palette.");
                ApplyPalette(sw.colors);
            });
            if (Btn("Save JSON")) Run(() =>
            {
                string path = EditorUtility.SaveFilePanel("Save palette", "", "Palette", "json");
                if (path.Length > 0) File.WriteAllText(path, JsonUtility.ToJson(new Swatches { colors = gradeAll && D.customPalette.Length > 0 ? D.customPalette : P.colors }, true));
            }); End();
            Title("Retro output");
            D.limit = Slide("Max colors", D.limit, 0, 32);
            if (D.customPalette.Length > 0) { Note(D.customPalette.Length + " swatches loaded."); if (Btn("Release custom palette")) { D.customPalette = Array.Empty<int>(); Invalidate(); } }
            Note("Set the limit to zero for unrestricted colors. Whole set mode maps all pixels to the selected palette.");
        }
        [Serializable] class Swatches { public int[] colors; }
        void ApplyPalette(int[] colors)
        {
            if (gradeAll) { D.customPalette = colors; D.limit = Math.Min(32, colors.Length); }
            else if (!P.locked) P.colors = Pigment.Spread(colors, 6);
            else ShowNotification(new GUIContent("Unlock this layer first"));
            Invalidate();
        }
        void Grade(ref int hue, ref int sat, ref int lightness, ref int contrast, ref int temp)
        {
            hue = Slide("Hue", hue, -180, 180); sat = Slide("Saturation", sat, -100, 100);
            lightness = Slide("Brightness", lightness, -100, 100); contrast = Slide("Contrast", contrast, -100, 100);
            temp = Slide("Temperature", temp, -100, 100);
        }
        void AnimationTiming()
        {
            bool synced=D.syncStart;
            D.syncStart = Explain("Random starts", D.syncStart, !Toggle("Random starts", !D.syncStart));
            if(TimelineTour&&D.animate)
            {
                Spotlight(RandomPhase,GUILayoutUtility.GetLastRect());
                if(synced&&!D.syncStart)LessonAction(RandomPhase);
            }
            int previousSpread=D.speedVariation;
            float labelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 130;
            try { D.speedVariation = Explain("Speed variation ±%", D.speedVariation, Slide("Speed variation ±%", D.speedVariation, 0, MotionCells.MaxVariation)); }
            finally { EditorGUIUtility.labelWidth = labelWidth; }
            if(TimelineTour&&D.animate)
            {
                Spotlight(SpeedSpread,GUILayoutUtility.GetLastRect());
                if(previousSpread!=D.speedVariation&&D.speedVariation>0)LessonAction(SpeedSpread);
            }
            float delta = D.fps * D.speedVariation / 100f;
            Note(delta > 0 ? $"Each tile keeps a speed between {D.fps-delta:0.##} and {D.fps+delta:0.##} FPS." :
                "Try 5–10% for gentle variation. Set 0 for a shared speed.");
        }

        void Motion()
        {
            DeskButton("Open visual timeline",AnimationDesk);
            Title("Animation");
            D.animate = Toggle("Animate", D.animate);
            if (D.parts[0].classic) D.originalMotion = Toggle("Classic only", D.originalMotion);
            if (!D.parts[0].classic || !D.originalMotion)
                D.effect = Choose("42 motions", D.effect, Library.Effects);
            D.frames = Slide("Frames", D.frames, 1, 16); D.fps = Slide("Speed", D.fps, 1, 16);
            if (!D.parts[0].classic || !D.originalMotion)
            {
                D.direction = Slide("Flow angle", D.direction, 0, 359); D.amplitude = Slide("Amplitude", D.amplitude, 1, 8);
            }
            else Note("Classic motion uses four frames for water, foam and glimmer. Turn off Classic only to add an effect.");
            D.pingPong = Toggle("Ping-pong", D.pingPong);
            AnimationTiming();
            Note(D.Frames>1 ? "Use Add to Tile Palette. Moving tiles play as you paint in the Scene view and in Play Mode." :
                "Enable Animate and choose at least two frames to export motion.");
            Title("Frame timing");
            for (int i = 0; i < D.Frames; i++)
            {
                Row(); if (Btn((i == frame ? "• " : "") + ("0" + (i + 1)).Substring(i >= 9 ? 1 : 0), Width(46))) { frame = i; paused = true; }
                D.holds[i] = EditorGUILayout.IntSlider(D.holds[i], 1, 8); End();
            }
            GUILayout.Label((D.Timeline().Length / (float)D.fps).ToString("0.00") + " seconds per cycle");
            if (Btn("Edit selected frame"))EditCel(cell,frame);
            Note("Holds repeat each frame for the selected number of ticks. Exported PNGs store unique frame slots. Unity brushes apply the timing.");
        }

        Bitmap ReadPng(bool palette)
        {
            string path = EditorUtility.OpenFilePanel("Import PNG", "", "png"); if (path.Length == 0) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!tex.LoadImage(File.ReadAllBytes(path))) throw new InvalidDataException("Could not decode PNG.");
                int w = tex.width, h = tex.height;
                if (!palette && (w != h || w > 256)) throw new InvalidDataException("Use a square component up to 256 × 256.");
                var a = tex.GetPixels32(); var rgb = new int[w * h];
                for (int i = 0; i < a.Length; i++) { var c = a[i]; rgb[(h - 1 - i / w) * w + i % w] = c.a < 128 ? -1 : c.r << 16 | c.g << 8 | c.b; }
                if (palette) { ApplyPalette(Pigment.Extract(rgb, gradeAll ? 32 : 6)); return null; }
                return new Bitmap(w, rgb) { name = Path.GetFileNameWithoutExtension(path) };
            }
            finally { DestroyImmediate(tex); }
        }
    }
}
