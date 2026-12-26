using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        // Match the Classic Maker palette. The two editors retain independent drafts.
        internal static Color Back = ColorOf(0x121820), Panel = ColorOf(0x202932), Card = ColorOf(0x303e4b),
            Rule = ColorOf(0x485969), Honey = ColorOf(0xffd28a), Aqua = ColorOf(0x77edc7),
            Jade = ColorOf(0x0d7060), Clay = ColorOf(0x66482e), Chalk = ColorOf(0xf5f6ed),
            Faint = ColorOf(0xb1c1cd), Selected = ColorOf(0x17493f);
        static readonly string[] Shelves = { "Starting sets", "Templates", "Looks" };
        static readonly string[] Sections = { "Layers", "Color", "Motion", "Pixels", "Build", "Style", "Setup" };
        static readonly int[] SectionOrder = { 0, 1, 5, 2, 3, 4, 6 };
        static readonly string[] PreviewModes = { "Paint", "Sheet", "Tile" };
        static readonly PartType[] PlatformParts = { PartType.Surface, PartType.Wall, PartType.Edge, PartType.Corners, PartType.Decoration };
        static readonly string[] PlatformNames = { "Top", "Wall", "Edge", "Corners", "Details" };
        [SerializeField] int shelf, shelfPage;
        [SerializeField] Vector2 stackScroll;
        float pixelWidth, pixelHeight;
        string hoverMessage;
        int CurrentLayout => D.road ? 1 : D.view==View.Platformer ? 2 : D.view==View.Isometric ? 3 : 0;

        static void PaintBox(Rect r, Color fill, Color border)
        {
            if (Event.current.type != EventType.Repaint) return;
            EditorGUI.DrawRect(r,border);
            EditorGUI.DrawRect(new Rect(r.x+1,r.y+1,r.width-2,r.height-2),fill);
        }

        bool KeyButton(Rect r, string text, bool chosen=false, string hint="", Color? background=null, int font=12)
        {
            if(string.IsNullOrEmpty(hint))hint=ToolHint(text);
            bool hover = GUI.enabled && r.Contains(Event.current.mousePosition);
            if (hover)
            {
                if (hint.Length>0) hoverMessage=hint;
                EditorGUIUtility.AddCursorRect(r,MouseCursor.Link);
            }
            bool click=Activate(r,hint);
            StudioFace(r,chosen,hover,hover&&GUIUtility.hotControl!=0,background);
            if (text.Length>0) Label(r,text,font,!GUI.enabled ? Faint : chosen ? Aqua : Chalk,true,TextAnchor.MiddleCenter);
            return click;
        }

        bool Thumbnail(Rect r, Texture2D image, string hint, bool chosen)
        {
            bool hit=KeyButton(r,"",chosen,hint,Back);
            GUI.DrawTexture(new Rect(r.x+3,r.y+3,r.width-6,r.height-6),image,ScaleMode.ScaleToFit);
            return hit;
        }

        void GoTab(int index)
        {
            if(workshop)rightScroll=Vector2.zero;
            filterText="";targetSetting=null;reveal=false;
            focusCanvas=false;workshop=false;
            if (tab!=index) { rightScroll=Vector2.zero; centerScroll=Vector2.zero; }
            tab=index; Repaint();
        }
        void OpenAdvanced()
        {
            ResumeAdvanced(); rightScroll=Vector2.zero;
            shelfPage=Mathf.Clamp(D.biome/12,0,2);
            active=Math.Max(0,D.parts.FindIndex(p=>p.type==PartType.Surface));
            FocusLayer(active);
        }
        void FocusLayer(int index)
        {
            active=Mathf.Clamp(index,0,D.parts.Count-1);
            browserLayer=-1; gradeAll=false;
            stackScroll.y=Math.Max(0,active-1)*LayerHeight;
            GoTab(0); rightScroll=Vector2.zero;
        }
        void FocusPlatform(PartType type)
        {
            int index=D.parts.FindIndex(p=>p.type==type);
            if(index<0)
            {
                var p=Library.New(type);
                if(type==PartType.Wall) p.width=Math.Max(2,D.size*3/8);
                // Keep lighting, detail and outline passes above the new face.
                index=D.parts.FindIndex(l=>!l.classic && (l.type==PartType.Highlight || l.type==PartType.Shadow ||
                    l.type==PartType.Outline || l.type==PartType.Decoration || l.type==PartType.Artwork));
                if(index<0 || type==PartType.Decoration) index=D.parts.Count;
                D.parts.Insert(index,p); Invalidate();
            }
            FocusLayer(index);
        }

        Vector2 previewScroll;
        bool showStartingSets,foldShelf;

        void AdvancedWorkspace()
        {
            var e=Event.current;
            if(e.type==EventType.KeyDown&&e.keyCode==KeyCode.F&&(e.command||e.control))
            {
                focusCanvas=false;advancedControls=true;focusSearch=true;e.Use();Repaint();
            }
            hoverMessage="";
            watching=false;
            if(workshop&&Event.current.type==EventType.MouseMove)Repaint();
            float w=TabWidth-16, height=TabHeight;
            bool narrow=TabWidth<SplitWidth;
            float top=narrow?115:55, h=height-top-8;
            EditorGUI.DrawRect(new Rect(0,0,TabWidth,height),Back);
            GUI.BeginGroup(new Rect(8,0,w,height));
            using var changes=new EditorGUI.ChangeCheckScope();
            if(focusCanvas&&tab!=3)
            {
                if(KeyButton(new Rect(0,7,95,32),"‹ Restore"))focusCanvas=false;
                top=46;h=height-top-8;
            }
            else if(focusCanvas){top=5;h=height-10;}
            else if(narrow)
            {
                CompactToolbar(w,true);
                advancedControls=PaneSwitch(0,80,w,advancedControls,tab==3?"Pixel canvas":"Preview");
            }
            else AdvancedHeader(w);
            float left=narrow||focusCanvas?w:Mathf.Clamp(Mathf.Floor(w*editorSplit),330,w-435);
            if(!narrow&&!focusCanvas)ResizeBar(new Rect(left,top,10,h),ref editorSplit,w);
            if(focusCanvas||!narrow || !advancedControls)
            {
                var preview=new Rect(0,top,left,h);
                EditorGUI.DrawRect(preview,Panel);
                if(tab==3)
                {
                    GUI.BeginGroup(preview);
                    PixelPane(left,h);
                    GUI.EndGroup();
                }
                else
                {
                    bool folding=h<420||workshop;
                    bool folded=folding?!showStartingSets:foldShelf;
                    float content=Mathf.Max(folded?268:420,h);
                    float width=left-(h<content?17:0);
                    if(lesson==0||lesson==1||PreviewTour)LessonViewport(preview);
                    previewScroll=GUI.BeginScrollView(preview,previewScroll,new Rect(0,0,width,content));
                    AdvancedPreview(width,content,h<420,folded);
                    GUI.EndScrollView();
                }
            }
            if(!focusCanvas&&(!narrow || advancedControls))
            {
                float x=narrow?0:left+10;
                var inspector=new Rect(x,top,w-x,h);
                EditorGUI.DrawRect(inspector,Panel);
                AdvancedInspector(inspector);
            }
            if(changes.changed){QueueSave();Invalidate();}
            if(hoverMessage.Length>0 && Event.current.type==EventType.Repaint)
            {
                var pos=Event.current.mousePosition;
                var hintStyle=Font(11,Chalk,true);
                var size=Math.Min(w-8,hintStyle.CalcSize(new GUIContent(hoverMessage)).x+18);
                var tip=new Rect(Mathf.Clamp(pos.x+10,3,w-size-3),Mathf.Min(pos.y+17,height-28),size,24);
                PaintBox(tip,Back,Rule); Label(tip,hoverMessage,11,Honey,true,TextAnchor.MiddleCenter);
            }
            GUI.EndGroup();
        }

        void CompactToolbar(float w,bool studio)
        {
            if(KeyButton(new Rect(0,7,57,30),"Home")) GoHome();
            Label(new Rect(66,7,93,30),studio?"ADVANCED":"GUIDED",11,Aqua,true);
            if(KeyButton(new Rect(w-203,7,75,30),studio?"Guided":"Advanced",false,"",null,11))
            {
                if(studio) EnterGuide(); else OpenAdvanced();
            }
            if(KeyButton(new Rect(w-123,7,58,30),"Save",false,"Save an editable design",Jade)) Run(SaveDesign);
            if(KeyButton(new Rect(w-60,7,60,30),"More"))
            {
                var menu=new GenericMenu();
                if(studio)
                {
                    for(int i=0;i<Desks.Length;i++)
                    {
                        int index=i;menu.AddItem(new GUIContent(Desks[i]),false,()=>ShowDesk(index));
                    }
                    menu.AddSeparator("");
                }
                menu.AddItem(new GUIContent("Classic"),false,ResumeClassic);
                menu.AddItem(new GUIContent("Open JSON"),false,()=>Run(ImportDesign));
                menu.AddItem(new GUIContent("Share JSON"),false,()=>Run(Share));
                menu.ShowAsContext();
            }
            D.title=EditorGUI.TextField(new Rect(0,47,w-176,22),D.title);
            Label(new Rect(w-170,43,51,27),D.size+" px",11,Faint);
            if(KeyButton(new Rect(w-118,43,56,27),"Undo")) Undo.PerformUndo();
            if(KeyButton(new Rect(w-58,43,58,27),"Redo")) Undo.PerformRedo();
        }

        void AdvancedHeader(float w)
        {
            Brand(6,8,"Advanced");
            if(KeyButton(new Rect(140,12,54,29),"Home")) GoHome();
            if(KeyButton(new Rect(199,12,63,29),"Guided",false,"Edit this design in Guided")) EnterGuide();
            float buttons=w-414;
            D.title=EditorGUI.TextField(new Rect(269,16,buttons-277,22),D.title);
            if(KeyButton(new Rect(buttons,12,52,29),"Undo")) Undo.PerformUndo();
            if(KeyButton(new Rect(buttons+56,12,52,29),"Redo")) Undo.PerformRedo();
            if(KeyButton(new Rect(buttons+115,12,69,29),"File  ▾",false,"Open, share or save a checkpoint"))FilesMenu();
            if(NavButton(new Rect(buttons+188,12,89,29),"Tools ▾",GridGlyph,false,"Tiles, timeline, map, rules, export and settings"))ToolsMenu();
            if(KeyButton(new Rect(buttons+281,12,59,29),"Classic",false,"Resume your separate Classic draft",null,11)) ResumeClassic();
            if(KeyButton(new Rect(buttons+344,12,70,29),"Save",false,"Save a new Studio design in Assets",Jade)) Run(SaveDesign);
        }

        Texture2D SetIcon(int id,int family)
        {
            int key=40000+id*4+family;
            if(tiles.TryGetValue(key,out var t)) return t;
            var bp=Library.Preset(id*4+family);
            bp.size=24; bp.animate=false;
            return tiles[key]=Texture(new Loom(bp).Tile(0,0),24);
        }

        void LedgeMap()
        {
            string[] rows={
                "............", ".......####.", ".####..####.", ".####.......",
                ".........###", "....###.....", "##..###..###", "############", "############"
            };
            for(int y=0;y<Patch.Height;y++)
                for(int x=0;x<Patch.Width;x++) draft.map.paint[y*Patch.Width+x]=rows[y][x]=='#';
            Invalidate();
        }

        void ChangeLayout(int kind)
        {
            D.road=kind==1;
            D.view=kind==2?View.Platformer:kind==3?View.Isometric:View.TopDown;
            Invalidate();
        }

        void StartingSets(float x,float w,float top,float rows)
        {
            float bar=w-104;
            for(int i=0;i<3;i++)
            {
                float a=i==0?0:i==1?.43f:.78f, b=i==0?.43f:i==1?.78f:1;
                if(KeyButton(new Rect(x+a*bar,top,(b-a)*bar-3,23),Shelves[i],shelf==i,
                    i==2?"Restyle the current terrain":"Replace terrain and layers",null,11)) shelf=i;
            }
            if(shelf==0)
            {
                if(KeyButton(new Rect(x+w-100,top,27,23),"‹")) shelfPage=(shelfPage+2)%3;
                Label(new Rect(x+w-72,top,44,23),(shelfPage+1)+" / 3",11,Honey,true,TextAnchor.MiddleCenter);
                if(KeyButton(new Rect(x+w-27,top,27,23),"›")) shelfPage=(shelfPage+1)%3;
            }
            else if(KeyButton(new Rect(x+w-99,top,99,23),"Blank terrain",false,"Start a flat design and retain your map",null,11))
            {
                var blank=ArtDirection.Blank(D.size); draft.design=blank; draft.physicsMaterial=null; ResetPanels();
                view=0; FocusLayer(1); return;
            }
            int columns=shelf==0?6:shelf==1?4:3;
            int count=shelf==0?26:shelf==1?8:6;
            int first=shelf==0?shelfPage*12:0;
            int kind=CurrentLayout;
            float cw=(w+4)/columns;
            if(shelf==0)Spotlight(0,new Rect(x,top+28,Math.Min(columns,count-first)*cw-4,first+columns<count?2*rows-4:rows-4));
            for(int j=0;j<columns*2 && first+j<count;j++)
            {
                int id=first+j;
                var r=new Rect(x+j%columns*cw,top+28+j/columns*rows,cw-4,rows-4);
                if(shelf==0)
                {
                    if(Thumbnail(r,SetIcon(id,kind),Library.Biomes[id]+"   /   "+Layouts[kind],D.biome==id && !FromTile && !D.parts[0].classic))
                    {
                        var next=Library.Preset(id*4+kind); next.size=D.size;
                        Set(next);LessonAction(0);
                        if(kind==2 && !keepStyle) LedgeMap();
                        FocusLayer(1); view=0;
                    }
                }
                else
                {
                    bool look=shelf==2;
                    string name=look?ArtDirection.Names[id]:((Style)id).ToString();
                    if(KeyButton(r,"",false,name+(look?"   /   Apply look":"   /   Load terrain"),Back))
                    {
                        if(look) UseLook(ArtDirection.Example(id));
                        else { var next=Library.StyleSet((Style)id); next.size=D.size; Set(next); FocusLayer(1); view=0; }
                    }
                    float icon=Mathf.Min(rows-10,cw*.31f);
                    GUI.DrawTexture(new Rect(r.x+4,r.center.y-icon/2,icon,icon),look?LookIcon(id):Icon(id,false));
                    Label(new Rect(r.x+icon+6,r.y,r.width-icon-7,r.height),name,cw<102?9:11,Chalk);
                }
            }
        }

        void AdvancedPreview(float width,float height,bool shortTab,bool folded)
        {
            bool shortView=height<565;
            float x=12,w=width-24, col=(w+4)/4;
            float y=41;
            if(KeyButton(new Rect(x+w-64,8,64,26),"Map",false,"Open the map sandbox"))NavigateDesk(Sandbox);
            if(KeyButton(new Rect(x+w-150,8,81,26),"Compare",false,"Pin a design or inspect changed pixels"))NavigateDesk(CompareDesk);
            if(KeyButton(new Rect(x,8,w-155,26),folded?"+   Starting sets":"−   Hide sets"))
            {
                if(shortTab||workshop)showStartingSets=!showStartingSets;
                else foldShelf=!foldShelf;
            }
            if(!folded)
            {
                for(int i=0;i<4;i++)
                {
                    var layoutButton=new Rect(x+col*i,y,col-4,26);
                    if(i==2)Spotlight(PlatformLayout,layoutButton);
                    if(KeyButton(layoutButton,Layouts[i],CurrentLayout==i,Hints[i]))
                    {ChangeLayout(i);if(i==2)LessonAction(PlatformLayout);}
                }
                float rows=shortView?32:Mathf.Min(50,39+(height-565)/14);
                StartingSets(x,w,y+34,rows);
                y+=66+2*rows;
            }
            float cellW=(w-112)/3;
            for(int i=0;i<3;i++)
                if(KeyButton(new Rect(x+i*cellW,y,cellW-4,24),PreviewModes[i],view==i)) view=i;
            if(KeyButton(new Rect(x+w-110,y,48,24),"Grid",grid)) grid=!grid;
            if(KeyButton(new Rect(x+w-58,y,58,24),paused?"Play":"Pause",paused)) paused=!paused;
            y+=31;
            Cache();
            var tex=view==0?MapTexture:sheets[frame];
            var frameBox=new Rect(x,y,w,height-y-(shortTab?105:shortView?135:156));
            float aspect=view==2?1:(float)tex.width/tex.height;
            float imageWidth=Mathf.Min(frameBox.width,frameBox.height*aspect);
            Rect canvasBox=new Rect(frameBox.center.x-imageWidth/2,frameBox.center.y-imageWidth/aspect/2,imageWidth,imageWidth/aspect);
            EditorGUI.DrawRect(frameBox,Back); Checker(canvasBox);
            if(view==2) GUI.DrawTextureWithTexCoords(canvasBox,tex,SheetUV(cell));
            else GUI.DrawTexture(canvasBox,tex);
            if(grid && (view!=0 || D.view!=View.Isometric)) Lines(canvasBox,view==2?D.size:view==1?Layout.Columns:12,view==2?D.size:view==1?8:9);
            if(view==0)Spotlight(1,canvasBox);
            MapInput(canvasBox);
            y=frameBox.yMax+5;
            if(view==0)
            {
                int count=CurrentLayout==2?6:5;
                float bw=(w+4)/count;
                for(int i=0;i<count;i++)
                {
                    int id=count==6?i-1:i;
                    if(KeyButton(new Rect(x+bw*i,y,bw-4,22),id<0?"Ledges":Patch.Names[id],false,"Replace the preview map",null,bw<60?10:11))
                    {
                        if(id<0) LedgeMap(); else draft.map.Reset(id);
                        Invalidate();
                    }
                }
            }
            else if(view==1)
            {
                SheetPicker(new Rect(x,y,w-103,22));
                if(KeyButton(new Rect(x+w-99,y,99,24),"Edit tiles",false,"Inspect and lock generated tiles"))NavigateDesk(Gallery);
            }
            else
            {
                Label(new Rect(x,y,50,22),"Cell",11,Honey,true);
                cell=EditorGUI.IntSlider(new Rect(x+47,y+2,w-47,19),cell,0,63);
            }
            if(!shortView) Label(new Rect(x,y+23,w,20),view==0?"Drag to paint    /    Right-drag or Shift-drag to erase":
                view==1?"Click to inspect. Shift-click to edit pixels.":CellName(cell),11,Faint);
            y=height-(shortTab?72:97);
            float sw=(w-10)*.31f;
            int choice=EditorGUI.Popup(new Rect(x,y,sw,21),Array.IndexOf(Library.Sizes,D.size),Sizes);
            if(choice>=0 && D.size!=Library.Sizes[choice]) { D.size=Library.Sizes[choice]; Invalidate(); }
            season=(Season)EditorGUI.EnumPopup(new Rect(x+sw+5,y,sw,21),season);
            light=(LightPhase)EditorGUI.EnumPopup(new Rect(x+sw*2+10,y,w-2*sw-10,21),light);
            if(!shortTab) Label(new Rect(x,height-74,w,20),(D.size*Layout.Columns)+" × "+(D.size*8*D.Frames)+" PNG    /    Frame "+(frame+1)+" of "+D.Frames+
                (season!=Season.Summer || light!=LightPhase.Day?"    /    Preview only":""),11,Chalk,true);
            float png=w*.25f, build=w*.34f;
            int font=w<385?11:12;
            if(KeyButton(new Rect(x,height-48,png-3,36),"Save PNG",false,"Save the full sprite sheet",Clay,font)) Run(SavePng);
            var exportButton=new Rect(x+png+2,height-48,build-4,36);
            Spotlight(PreviewExport,exportButton);
            if(KeyButton(exportButton,"Export…",false,"Preview and build Unity assets",Card,font))
            {LessonAction(PreviewExport);NavigateDesk(Publish);}
            var paletteButton=new Rect(x+png+build+3,height-48,w-png-build-3,36);
            Spotlight(AddPalette,paletteButton);
            Spotlight(CreatePalette,paletteButton);
            if(lesson==CreatePalette)
            {
                if(KeyButton(paletteButton,lessonDone?"Open palette":"Create new palette",false,"Create a separate Unity palette",Jade,font))
                {
                    if(lessonDone)OpenPalette(practicePalette);
                    else AddToPalette(false,null,true);
                }
            }
            else if(lesson==AddPalette&&lessonDone)
                Label(paletteButton,"New palette selected",font,Aqua,true,TextAnchor.MiddleCenter);
            else if(KeyButton(paletteButton,"Add to Tile Palette",false,"Create or extend a Unity palette",Jade,font))
            {
                if(lesson==AddPalette)LessonAction(AddPalette);
                else PaletteMenu(false);
            }
        }

        void PixelPane(float width,float height)
        {
            pixelWidth=width-44; pixelHeight=height-258;
            EditorGUI.DrawRect(new Rect(8,6,width-16,height-12),InspectorSurface);
            GUILayout.BeginArea(new Rect(10,8,width-20,height-16));
            centerScroll=EditorGUILayout.BeginScrollView(centerScroll);
            PixelArea();
            EditorGUILayout.EndScrollView(); GUILayout.EndArea();
        }

        void AdvancedInspector(Rect box)
        {
            float x=box.x+10,w=box.width-20,top=box.y+10;
            if(InspectorTop(x,ref top,w,box.yMax-8))return;
            Rect cardArea=default;
            if(workshop)
            {
                Navigate(ref x,ref top,ref w,box.yMax-8);
                cardArea=ExampleArea(x,ref top,w,box.yMax);
                if(cardArea.height>0)top+=cardArea.height+6;
            }
            else
            {
                float segment=(w+3)/SectionOrder.Length;
                for(int i=0;i<SectionOrder.Length;i++)
                {
                    int index=SectionOrder[i];
                    if(KeyButton(new Rect(x+i*segment,top,segment-3,28),Sections[index],!workshop && tab==index,"",null,w<390?10:w<500?11:12)) GoTab(index);
                }
                top+=36;
            }
            if(!workshop && CurrentLayout==2)
            {
                float inset=w<405?0:79;
                if(inset>0) Label(new Rect(x,top,78,25),"PLATFORM",11,Honey,true);
                float span=(w+3-inset)/5;
                for(int i=0;i<5;i++)
                {
                    var type=PlatformParts[i];
                    bool add=D.Find(type)==null;
                    if(KeyButton(new Rect(x+inset+i*span,top,span-3,25),(add?"+ ":"")+PlatformNames[i],tab==0&&P.type==type,
                        (add?"Add ":"Edit ")+type+" layer",null,11)) FocusPlatform(type);
                }
                top+=33;
            }
            var area=new Rect(x,top,w,box.yMax-top-8);
            EditorGUI.DrawRect(area,InspectorSurface);
            if(lesson==2||WorkshopTour||InspectorTour)LessonViewport(area);
            GUILayout.BeginArea(area);
            rightScroll=EditorGUILayout.BeginScrollView(rightScroll,Height(area.height));
            EditorGUILayout.BeginVertical(GUILayout.MaxWidth(w-19));
            watching=workshop;
            if(workshop)EditorGUIUtility.labelWidth=Mathf.Clamp(w*.31f,108,145);
            if(workshop) WorkshopPanel(); else switch(tab)
            {
                case 0: Layers(); break;
                case 1: Colors(); break;
                case 2: Motion(); break;
                case 3: PixelControls(); break;
                case 4: Output(); break;
                case 5: StylePanel(); break;
                case 6: WorkspaceOptions(); break;
            }
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndScrollView(); GUILayout.EndArea();
            watching=false;
            EndReveal();
            if(workshop && cardArea.height>0) DrawExample(cardArea);
        }

        void WorkspaceOptions()
        {
            Title("Terrain and map");
            keepStyle=Toggle("Keep style",keepStyle);
            Note("Keep style carries your patterns and painted map into a new starting set or template.");
            Row();
            if(Btn("New blank terrain"))
            {
                draft.design=ArtDirection.Blank(D.size); draft.physicsMaterial=null;
                ResetPanels(); view=0; FocusLayer(1);
            }
            if(Btn("Shuffle unlocked layers")) { D.Shuffle(Environment.TickCount); Invalidate(); }
            End();
            var asset=(StudioDesign)EditorGUILayout.ObjectField("Open design",null,typeof(StudioDesign),false);
            if(asset) Open(asset);
            D.view=(View)EditorGUILayout.EnumPopup("Projection",D.view);
            D.road=Toggle("Road network",D.road);
            if(D.road) D.roadWidth=Slide("Road width %",D.roadWidth,15,100);
            D.elevation=Slide("Elevation",D.elevation,0,Math.Max(1,D.size/4));
            D.seamless=Toggle("Seamless",D.seamless);
            D.randomFill=Toggle("Vary interiors",D.randomFill);
            Row(); D.seed=EditorGUILayout.IntField("World seed",D.seed);
            if(Btn("New seed",Width(86))) { D.seed=Environment.TickCount; Invalidate(); } End();
            if(FromTile) { Title("Source tile"); if(Btn("Draw or replace source")) EnterGuide(); DrawEdges(); }
            Note("Season and light affect the preview. Exports use Summer and Day.");
        }
    }
}
