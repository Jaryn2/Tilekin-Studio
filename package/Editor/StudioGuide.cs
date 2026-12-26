using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        [SerializeField] int sourceTool, sourceColor=0x85bd56, sourceBrush=1;
        [SerializeField] bool sourceGrid=true, sourceWrap;
        [SerializeField] Vector2 guidedMain;
        bool sourceDrag;
        Vector2Int sourceLast;
        static readonly string[] Steps = { "1   Source", "2   Edges", "3   Color", "4   Export" };
        static readonly string[] EdgeHints = {
            "A gentle highlight and shadow sampled from your tile.",
            "Dark mortar and beveled edges for masonry and metal.",
            "Broken tufts with bright tips for moss, foliage and grass.",
            "A pale broken rim for shorelines, snow or clouds.",
            "A bold solid border. Choose a custom line color below.",
            "Clip the silhouette without shading your artwork."
        };
        void Guide()
        {
            float w=TabWidth,h=TabHeight;
            bool narrow=w<SplitWidth;
            float top=narrow?115:51;
            EditorGUI.DrawRect(new Rect(0,0,w,h),InspectorSurface);
            if(narrow)
            {
                EditorGUI.DrawRect(new Rect(0,0,w,top),Back);
                GUI.BeginGroup(new Rect(8,0,w-16,top));
                CompactToolbar(w-16,false);
                guidedControls=PaneSwitch(0,80,w-16,guidedControls);
                GUI.EndGroup();
            }
            else
            {
                EditorGUI.DrawRect(new Rect(0,0,w,51),Back);
                if (ActionButton(new Rect(9,9,72,32),"‹ Home")) GoHome();
                D.title=EditorGUI.TextField(new Rect(95,14,w-578,23),D.title);
                Label(new Rect(w-471,9,79,31),D.size+" px",12,Muted,true);
                if(ActionButton(new Rect(w-409,9,56,32),"Undo")) Undo.PerformUndo();
                if(ActionButton(new Rect(w-348,9,56,32),"Redo")) Undo.PerformRedo();
                if(ActionButton(new Rect(w-284,9,98,32),"Advanced")) OpenAdvanced();
                if(ActionButton(new Rect(w-179,9,84,32),"Save")) Run(SaveDesign);
                if(ActionButton(new Rect(w-88,9,80,32),"Export",true)) ChangeStep(3);
            }
            float cut=narrow?w:w-Mathf.Clamp(w*.39f,354,650);
            if(!narrow || !guidedControls)
            {
                float content=Mathf.Max(340,h-top);
                float width=cut-(content>h-top?17:0);
                var box=new Rect(0,top,cut,h-top);
                EditorGUI.DrawRect(box,Slate);
                if(lesson==PaintSource)LessonViewport(box);
                guidedMain=GUI.BeginScrollView(box,guidedMain,new Rect(0,0,width,content));
                DrawPreview(width,content);
                GUI.EndScrollView();
            }
            if(narrow && !guidedControls) return;
            float start=narrow?0:cut;
            GUILayout.BeginArea(new Rect(start+9,top+9,w-start-17,h-top-13));
            var strip=GUILayoutUtility.GetRect(1,30,GUILayout.ExpandWidth(true));
            float unit=(strip.width+4)/4;
            for(int i=0;i<Steps.Length;i++)
                if(KeyButton(new Rect(strip.x+unit*i,strip.y,unit-4,30),Steps[i],i==guidedPage,"",null,11))ChangeStep(i);
            GUILayout.Space(5);
            if(DrawingTour&&lesson!=PaintSource)LessonViewport(new Rect(0,35,w-start-17,h-top-92));
            guideScroll=EditorGUILayout.BeginScrollView(guideScroll,Height(h-top-92));
            EditorGUI.BeginChangeCheck();
            if(guidedPage==0) { if (FromTile) DrawSource(); else PresetBasics(); }
            if(guidedPage==1) DrawEdges();
            if(guidedPage==2) QuickColor();
            if(guidedPage==3) QuickExport();
            if (EditorGUI.EndChangeCheck()) Invalidate();
            EditorGUILayout.EndScrollView();
            GUILayout.Space(4);
            if(guidedPage<3)
            {
                var next=GUILayoutUtility.GetRect(1,31,GUILayout.ExpandWidth(true));
                if(KeyButton(next,new[]{"Adjust edges  ›","Adjust colors  ›","Review export  ›"}[guidedPage],false,"",Jade))ChangeStep(guidedPage+1);
            }
            else if(Btn("Back to editing",Height(29))) ChangeStep(0);
            GUILayout.EndArea();
        }
        void ChangeStep(int step) { guidedControls=true; guidedPage=step; guideScroll=Vector2.zero; sourceDrag=false; Repaint(); }
        void DrawPreview(float width,float height)
        {
            Cache();
            float x=16,w=width-32;
            view=Chips(x,17,w-66,view,new[]{"Map","Sheet","Tile"},3);
            if(ActionButton(new Rect(width-77,17,61,30),"Grid",grid)) grid=!grid;
            var texture=view==0?MapTexture:sheets[frame];
            float aspect=view==2?1:(float)texture.width/texture.height;
            var box=new Rect(x,62,w,height-212);
            EditorGUI.DrawRect(box,Ink);
            float draw=Mathf.Min(w-8,(box.height-8)*aspect);
            var rect=new Rect(box.center.x-draw/2,box.center.y-draw/(2*aspect),draw,draw/aspect);
            Checker(rect);
            if(view==2) GUI.DrawTextureWithTexCoords(rect,texture,SheetUV(cell));
            else GUI.DrawTexture(rect,texture);
            if(grid && (view!=0||D.view!=View.Isometric)) Lines(rect,view==2?D.size:view==1?Layout.Columns:12,view==2?D.size:view==1?8:9);
            if(view==0)Spotlight(PaintSource,rect);
            MapInput(rect);
            float foot=box.yMax+5;
            if(view==0)
            {
                Label(new Rect(x,foot,w,20),"Drag to paint the map. Right-drag to erase.",12,Muted);
                for(int i=0;i<5;i++) if(ActionButton(new Rect(x+i*w/5,foot+25,w/5-4,25),Patch.Names[i]))
                { draft.map.Reset(i); Invalidate(); }
            }
            else if(view==1)
            {
                SheetPicker(new Rect(x,foot,w,22));
                Label(new Rect(x,foot+24,w,20),"Select a tile to inspect it.",12,Muted);
            }
            else
            {
                Label(new Rect(x,foot,w,21),CellName(cell)+"   ·   Cell "+cell,12,Snow,true);
                cell=EditorGUI.IntSlider(new Rect(x,foot+24,w,18),cell,0,63);
            }
            Label(new Rect(x,foot+60,w,18),"CONNECTED TILES",10,Mint,true);
            if(D.animate && ActionButton(new Rect(width-112,foot+54,96,24),paused?"Play":"Pause")) paused=!paused;
            int[] slots={46,Connections.Index(124,0,0,0),Connections.Index(28,0,0,0),Connections.Index(253,0,0,0),0};
            string[] names={"Fill","Side","Outer","Inner","Alone"};
            for(int i=0;i<5;i++)
            {
                var r=new Rect(x+w/5*i,foot+82,w/5-4,48);
                int k=slots[i];
                EditorGUI.DrawRect(r,view==2 && cell==k?Sea:Back);
                var tile=new Rect(r.center.x-15,r.y+1,30,30);
                GUI.DrawTextureWithTexCoords(tile,sheets[frame],SheetUV(k));
                Label(new Rect(r.x,r.y+30,r.width,17),names[i],10,Muted,false,TextAnchor.MiddleCenter);
                if(GUI.Button(r,"",GUIStyle.none)) { view=2; cell=k; }
            }
        }
        static string CellName(int k) => PieceName(k);
        void SourceChanged()
        {
            var p=InputPart;
            p.colors=SingleTile.PaletteOf(p.art);
            if(!D.single.customColors) D.single.Suggest(p.art);
            sourceRevision++; Invalidate();
        }
        void DrawSource()
        {
            var p=InputPart; var b=p.art;
            Title("Draw one full tile");
            Note("Paint the middle of your material. Leave the border to Tilekin.");
            using(new EditorGUI.DisabledScope(p.locked))
            {
                Row();
                if(Btn("Replace PNG")) Run(()=>PickSingle(true));
                if(Btn("Fill tile")) { Array.Fill(b.pixels,sourceColor); SourceChanged(); LessonAction(FillSource); }
                if(lesson==FillSource)Spotlight(FillSource,GUILayoutUtility.GetLastRect());
                if(Btn("Clear")) { Array.Fill(b.pixels,-1); SourceChanged(); }
                End();
                if(b.size!=D.size)
                {
                    Note("Your original is "+b.size+" px. It is scaled for the "+D.size+" px set.");
                    if(Btn("Resize source to match")) { p.art=SingleTile.Resize(b,D.size); SourceChanged(); }
                }
                sourceTool=GUILayout.Toolbar(sourceTool,new[]{"Pen","Erase","Fill","Pick"},Height(22));
                Row(); GUILayout.Label("Ink",Width(26)); sourceColor=Pick(sourceColor);
                sourceGrid=GUILayout.Toggle(sourceGrid,"Grid","Button",Width(48));
                sourceWrap=GUILayout.Toggle(sourceWrap,"Wrap","Button",Width(55));End();
                Row();
                // A solid fill has just one sampled ink. Offer contrasting inks for the detail step.
                var inks=DrawingTour?Pigment.Ramp(0x599547):p.colors;
                Rect strip=default;
                foreach(int c in inks)
                {
                    Rect region=GUILayoutUtility.GetRect(40,17);
                    EditorGUI.DrawRect(region,ColorOf(c));
                    if(strip.width==0)strip=region;else strip.xMax=region.xMax;
                    if(GUI.Button(region,"",GUIStyle.none))
                    {
                        if(c!=sourceColor)LessonAction(ChooseInk);
                        sourceColor=c;sourceTool=0;
                    }
                }
                End();
                Spotlight(ChooseInk,strip);
                float size=Mathf.Min(288,Mathf.Max(168,position.height-397));
                Row();GUILayout.FlexibleSpace(); var r=GUILayoutUtility.GetRect(size,size,Width(size),Height(size));GUILayout.FlexibleSpace();End();
                if(!sourceTexture||sourceCache!=sourceRevision)
                {
                    DisposeTexture(ref sourceTexture); sourceTexture=Texture(b.pixels,b.size); sourceCache=sourceRevision;
                }
                Checker(r); GUI.DrawTexture(r,sourceTexture);
                if(sourceGrid) Lines(r,b.size,b.size);
                Spotlight(DrawSourcePixels,r);
                if(GUI.enabled) { SourceInput(r,b); ReceiveDrop(r,true); }
                if (b.pixels.All(c=>c<0)) Note("Start with Fill tile, then draw details in a second color.");
                else if (b.pixels.Count(c=>c<0)>b.pixels.Length/2) Note("Most pixels are transparent. Fill empty areas for continuous ground.");
                else Note("Right-click samples ink. Wrap carries strokes across seams.");
                sourceBrush=Slide("Brush size",sourceBrush,1,Math.Max(1,b.size/2));
                Row();
                if(Btn("Rotate")) { PixelTools.Transform(b,false,false,true); SourceChanged(); }
                if(Btn("Flip X")) { PixelTools.Transform(b,true,false,false); SourceChanged(); }
                if(Btn("Flip Y")) { PixelTools.Transform(b,false,true,false); SourceChanged(); }
                End();
                bool stitch=Toggle("Match seams",D.seamless);
                if(stitch!=D.seamless) { D.seamless=stitch; Invalidate(); }
                Note("Match seams copies opposite edges in generated tiles. The source stays editable.");
            }
            if(p.locked) Note("Unlock Surface in Advanced → Layers to draw.");
            if(D.edits.Count>0) Note("Per-cell pixel overrides take priority. Clear them in Advanced → Pixels.");
        }
        void SourceInput(Rect rect, Bitmap b)
        {
            var e=Event.current;
            if(e.rawType==EventType.MouseUp) sourceDrag=false;
            if(!rect.Contains(e.mousePosition) || (e.type!=EventType.MouseDown && e.type!=EventType.MouseDrag)) return;
            int x=Mathf.Clamp((int)((e.mousePosition.x-rect.x)*b.size/rect.width),0,b.size-1);
            int y=Mathf.Clamp((int)((e.mousePosition.y-rect.y)*b.size/rect.height),0,b.size-1);
            if(e.type==EventType.MouseDown)
            {
                if(e.button==1 || sourceTool==3)
                {
                    var c=b.pixels[x+y*b.size];
                    if(c>=0) { sourceColor=c; sourceTool=0; } else sourceTool=1;
                    e.Use(); Repaint(); return;
                }
                if(e.button!=0) return;
                Undo.RegisterCompleteObjectUndo(draft,"Draw source tile");
                sourceDrag=true;sourceLast=new Vector2Int(x,y);
            }
            if(!sourceDrag) return;
            if(lesson==DrawSourcePixels&&sourceTool==0&&b.pixels[x+y*b.size]!=sourceColor)LessonAction(DrawSourcePixels);
            if(sourceTool==2) { PixelTools.Fill(b,x,y,sourceColor,sourceWrap,false);sourceDrag=false; }
            else
            {
                int steps=Math.Max(1,Math.Max(Math.Abs(sourceLast.x-x),Math.Abs(sourceLast.y-y)));
                for(int i=1;i<=steps;i++) PixelTools.Dab(b,Mathf.RoundToInt(Mathf.Lerp(sourceLast.x,x,i/(float)steps)),
                    Mathf.RoundToInt(Mathf.Lerp(sourceLast.y,y,i/(float)steps)),sourceTool==1?-1:sourceColor,sourceBrush,sourceWrap,false,false);
            }
            sourceLast=new Vector2Int(x,y); SourceChanged(); e.Use();
        }
        void PresetBasics()
        {
            Title("Material");
            var p=InputPart;
            if(p!=null)
            {
                using(new EditorGUI.DisabledScope(p.locked))
                {
                    if (p.classic) ApplyVariant(p,Choose("Surface",p.choice,Recipe.Surfaces));
                    else
                    {
                        int family=Choose("Surface",p.choice/6,Library.Families);
                        if(family!=p.choice/6)
                        {
                            p.choice=family*6; p.flat=false;p.art=new Bitmap();
                            if(!p.lockColor) p.colors=Pigment.Ramp(Library.MaterialColor(p.choice));
                        }
                        p.flat=Toggle("Flat color",p.flat);
                    }
                    Row();GUILayout.Label("Main color",Width(108)); p.colors[3]=Pick(p.colors[3]);End();
                }
            }
            foreach(var part in D.parts.Where(item=>item.type==PartType.Decoration||item.type==PartType.Texture||item.type==PartType.Base))
                using(new EditorGUI.DisabledScope(part.locked)) part.visible=Toggle(part.type.ToString(),part.visible);
            Title("Build from this fill");
            Note("Use the current interior as one editable source. This starts a new design and keeps your map. Undo restores the layers.");
            if(Btn("Turn fill into source", Height(28))) MakeSource(new Bitmap(D.size,new Loom(D).Tile(46,0)){name=D.title});
            AdvancedLink(0,"All material layers");
        }
        void MakeSource(Bitmap b)
        {
            if(!b.Valid || !b.pixels.Any(c=>c>=0)) { ShowNotification(new GUIContent("Paint a material first")); return; }
            int type=D.road?1:D.view==View.Isometric?3:D.view==View.Platformer?2:0;
            var patch=draft.map;
            var next=SingleTile.Create(b,D.size,type,edgeChoice);
            next.frozen=D.frozen?.Select(t=>t.Copy()).ToList()??new System.Collections.Generic.List<Bitmap>();
            NewDesign(next); draft.map=patch; EnterGuide(1);
        }
        void DrawEdges()
        {
            Title("Edges and corners");
            if(FromTile)
            {
                var a=D.single;
                var oldStyle=a.style;
                a.style=(BorderStyle)GUILayout.SelectionGrid((int)a.style,Edges,3,Height(45));
                if(a.style!=oldStyle)LessonAction(ChooseRim);
                if(lesson==ChooseRim)Spotlight(ChooseRim,GUILayoutUtility.GetLastRect());
                Note(EdgeHints[(int)a.style]);
                a.thickness=Slide("Edge width",a.thickness,0,D.size/2);
                a.inset=Slide("Cut inward",a.inset,0,D.size/2-1);
                a.outer=Slide("Outer curve",a.outer,0,D.size/2);
                if(!D.road) a.inner=Slide("Inner cut",a.inner,0,D.size/2-1);
                a.fringe=Slide("Roughness",a.fringe,0,100);
                if(a.style!=BorderStyle.Unshaded)
                {
                    Title("Shading");
                    a.relief=Slide("Strength",a.relief,0,100);
                    if(a.style==BorderStyle.Soft || a.style==BorderStyle.CutStone) a.angle=Slide("Light angle",a.angle,0,359);
                    a.exactColors=Toggle("Source inks",a.exactColors);
                    if(a.exactColors) Note("Uses the first 256 unique source colors. A single color produces a flat edge.");
                    bool custom=Toggle("Pick colors",a.customColors);
                    if(a.customColors && !custom) a.Suggest(InputPart.art);
                    a.customColors=custom;
                    if(custom) { Row();GUILayout.Label("Dark",Width(38));a.dark=Pick(a.dark);GUILayout.Label("Light",Width(42));a.bright=Pick(a.bright);End(); }
                }
                Title("Interior tiles");
                int variation=Slide("Variation",a.variation,0,100);
                if (variation!=a.variation) { a.variation=variation; D.randomFill=variation>0; }
                Note("Zero keeps your fill. Increase to mix small patches from this tile into nine extra fills.");
            }
            else
            {
                var corner=D.Find(PartType.Corners);var edge=D.Find(PartType.Edge);
                if(corner!=null && !corner.locked) { corner.radius=Slide("Round corners",corner.radius,0,D.size/2);corner.erosion=Slide("Erosion",corner.erosion,0,100); }
                if(edge!=null && !edge.locked) { edge.width=Slide("Rim width",edge.width,1,edge.classic?5:D.size/2);edge.roughness=Slide("Roughness",edge.roughness,0,100); }
                Note("For automatic borders, choose Turn fill into source on the Source tab.");
            }
            if(D.road) D.roadWidth=Slide("Path width %",D.roadWidth,15,100);
            if(D.view!=View.TopDown) D.elevation=Slide("Height",D.elevation,0,D.size/4);
            AdvancedLink(5,"Draw a custom contour");
        }
        void QuickColor()
        {
            Title("Color the entire set");
            D.hue=Slide("Hue",D.hue,-180,180);D.saturation=Slide("Saturation",D.saturation,-100,100);
            D.brightness=Slide("Brightness",D.brightness,-100,100);D.darkness=Slide("Darkness",D.darkness,0,100);
            D.contrast=Slide("Contrast",D.contrast,-100,100);
            if(Btn("Reset adjustments")) { D.hue=D.saturation=D.brightness=D.darkness=D.contrast=0; Invalidate(); }
            var bg=D.Find(PartType.Base);
            if(bg!=null && !bg.locked)
            {
                Title("Outside the terrain");
                bg.visible=Toggle("Background",bg.visible);
                if(bg.visible) { Row();GUILayout.Label("Base color",Width(108));bg.colors[3]=Pick(bg.colors[3]);End(); }
                else Note("The checkerboard means transparency.");
            }
            Title("Style and motion");
            Note("Open Advanced to add repeating patterns, change individual layer colors or animate the set.");
            AdvancedLink(5,"Edit style and patterns"); AdvancedLink(1,"Edit color palettes"); AdvancedLink(2,"Animate tiles");
        }
        void QuickExport()
        {
            Title("Use in Unity");
            StudioRulePanel();
            Note("Build creates a new folder with sprites, connected brushes, a Tile Palette, sample prefab and editable design.");
            D.ppu=Mathf.Clamp(EditorGUILayout.IntField("Pixels per unit",D.ppu),0,4096);
            Note("Leave at zero for one tile per grid unit.");
            D.collision=(Collision)EditorGUILayout.EnumPopup("Collision",D.collision);
            if(D.Frames>1) AnimationTiming();
            bool empty=FromTile && InputPart.art.pixels.All(c=>c<0);
            if(empty) EditorGUILayout.HelpBox("Draw or import a tile on the Source tab first.",MessageType.Warning);
            using(new EditorGUI.DisabledScope(empty))
            {
                SheetPicker(GUILayoutUtility.GetRect(1,24,GUILayout.ExpandWidth(true)));
                if(Btn("Add to Tile Palette",Height(30))) PaletteMenu(false);
                if(Btn("Build Unity set",Height(32))) Run(Build);
                Title("Save files");
                Note(Layout.Columns*D.size+" × "+(8*D.size*D.Frames)+" px  ·  47 shapes, 9 extra fills and 8 background slots.");
                if(Btn("Export sheet PNG",Height(26))) Run(SavePng);
                if(FromTile && Btn("Save source tile PNG")) Run(()=>
                {
                    var path=EditorUtility.SaveFilePanel("Save source","",SafeName(D.title)+" Source","png");
                    if(path.Length==0) return;
                    var b=InputPart.art;var t=Texture(b.pixels,b.size);
                    try { System.IO.File.WriteAllBytes(path,t.EncodeToPNG()); } finally { DestroyImmediate(t); }
                });
            }
            if(Btn("Share editable JSON")) Run(Share);
            AdvancedLink(4,"Batch and collision settings");
        }
        void AdvancedLink(int index,string text)
        {
            if(!Btn(text+"  ›",Height(24))) return;
            OpenAdvanced(); GoTab(index);
            if(index==5) stylePage=guidedPage==1?1:0;
        }
    }
}
