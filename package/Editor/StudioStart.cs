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
        [SerializeField] bool home = true, advanced, hasDraft;
        [SerializeField] int sizeIndex = 1, layout, guidedPage, homeTab, biomeIndex;
        [SerializeField] BorderStyle edgeChoice;
        [SerializeField] string searchBiomes = "";
        [SerializeField] Vector2 startScroll, guideScroll;
        Texture2D exampleMap, exampleTile, sourceTexture;
        int exampleKey = -1, sourceRevision;
        int sourceCache = -1;
        static readonly string[] Layouts = { "Ground", "Path", "Platform", "Isometric" };
        static readonly string[] Hints = { "Connected land and floors", "Roads, bends and crossings", "Ledges and cliff faces", "Diamond grid and depth" };
        static readonly string[] Edges = { "Soft", "Stone", "Grass", "Foam", "Ink", "Plain" };
        static Color Slate=>Panel;
        static Color Muted=>Faint;
        static Color Snow=>Chalk;
        static Color Sea=>Selected;
        Part InputPart => D.parts.Find(p => p.type == PartType.Surface && p.visible);
        bool FromTile => D.single != null && D.single.enabled && InputPart != null && !InputPart.flat && InputPart.art.Valid;
        static GUIStyle Font(int size, Color color, bool bold = false, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var s = new GUIStyle(EditorStyles.label) { fontSize = size, alignment = alignment,
                fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, clipping = TextClipping.Clip, padding = new RectOffset() };
            s.normal.textColor = color; s.hover.textColor = color; return s;
        }
        internal static void Label(Rect rect, string text, int size, Color color, bool bold = false, TextAnchor align = TextAnchor.MiddleLeft)
            {
            if(rect.width<=0||rect.height<=0)return;
            var style=Font(Math.Max(11,size),color,bold,align);
            var content=new GUIContent(text);
            if(!string.IsNullOrEmpty(text)&&style.CalcSize(content).x>rect.width)
            {
                content.tooltip=text;
                while(style.fontSize>11&&style.CalcSize(content).x>rect.width)style.fontSize--;
                if(style.CalcSize(content).x>rect.width&&rect.width>=28)
                {
                    int start=0,end=text.Length;
                    while(start<end)
                    {
                        int mid=(start+end+1)/2;content.text=text.Substring(0,mid)+"…";
                        if(style.CalcSize(content).x<=rect.width)start=mid;else end=mid-1;
                    }
                    content.text=text.Substring(0,start)+"…";
                }
            }
            GUI.Label(rect,content,style);
        }
        internal static bool ActionButton(Rect r, string title, bool accent = false, string hint = "")
        {
            if(string.IsNullOrEmpty(hint))hint=ToolHint(title);
            bool hover = r.Contains(Event.current.mousePosition) && GUI.enabled;
            bool hit=Activate(r,hint);
            ControlFace(r,accent,hover,hover&&GUIUtility.hotControl!=0);
            Label(r,title,12,accent?Aqua:Chalk,true,TextAnchor.MiddleCenter);
            return hit;
        }
        static int Chips(float x, float y, float w, int selectedIndex, string[] names, int columns)
        {
            float cellWidth = (w + 5) / columns;
            for (int i=0;i<names.Length;i++)
                if (ActionButton(new Rect(x+i%columns*cellWidth,y+i/columns*35,cellWidth-5,30),names[i],i==selectedIndex))
                    selectedIndex=i;
            return selectedIndex;
        }
        static void DisposeTexture(ref Texture2D t) { if (t) DestroyImmediate(t); t = null; }
        void FreeGuide() { DisposeTexture(ref exampleMap); DisposeTexture(ref exampleTile); DisposeTexture(ref sourceTexture); exampleKey=-1; }
        void PreviewExample()
        {
            int key = ((sizeIndex*4+layout)*32+biomeIndex)*20 + (int)edgeChoice*2+homeTab;
            if (exampleMap && exampleKey==key) return;
            DisposeTexture(ref exampleMap); DisposeTexture(ref exampleTile);
            var size=Library.Sizes[sizeIndex];
            var bp=Library.Preset(biomeIndex*4+layout); bp.size=size;
            if (homeTab==0)
            {
                var surface=bp.Find(PartType.Surface);
                bp.parts.RemoveAll(p => p!=surface);
                bp.view=View.TopDown; bp.road=false; bp.animate=false; bp.seamless=false;
                var b=new Bitmap(size,new Loom(bp).Tile(46,0));
                exampleTile=Texture(b.pixels,size); bp=SingleTile.Create(b,size,layout,edgeChoice);
            }
            var map=new Patch(); map.Reset(layout==1?1:layout==2?2:0);
            var pixels=Loom.Preview(bp,map,new Loom(bp).Sheet(0),out int w);
            exampleMap=Texture(pixels,w); exampleKey=key;
        }
        void NewSetScreen()
        {
            bool narrow=TabWidth<SplitWidth;
            float h=Mathf.Max(narrow?986:566,TabHeight), w=TabWidth-(h>TabHeight?17:0);
            startScroll = GUI.BeginScrollView(new Rect(0,0,TabWidth,TabHeight), startScroll,new Rect(0,0,w,h));
            EditorGUI.DrawRect(new Rect(0,0,w,h),Back);
            float width=w-(narrow?24:42), x=(w-width)/2, y=Mathf.Max(14,(h-(narrow?960:540))/2);
            float left=narrow?width:width*.46f, right=narrow?width:width-left-20, rx=narrow?x:x+left+20;
            Label(new Rect(x,y,width,19),"T I L E K I N    /    S T U D I O",11,Mint,true);
            Label(new Rect(x,y+21,width,38),"Create a tileset",27,Snow,true);
            if (ActionButton(new Rect(x+width-116,y+11,116,34),"‹ Home")) GoHome();
            y+=74;
            EditorGUI.DrawRect(new Rect(x,y,left,404),Slate); EditorGUI.DrawRect(new Rect(rx,y+(narrow?416:0),right,404),Slate);
            float lx=x+16, span=left-32;
            homeTab=Chips(lx,y+15,span,homeTab,new[]{"One tile","Browse presets"},2);
            Label(new Rect(lx,y+56,span,21),"1   TILE SIZE",11,Muted,true);
            sizeIndex=Chips(lx,y+80,span,sizeIndex,Library.Sizes.Select(v=>v.ToString()).ToArray(),6);
            Label(new Rect(lx,y+120,span,22),"2   TERRAIN TYPE",11,Muted,true);
            float cw=(span-6)/2;
            for (int i=0;i<4;i++)
            {
                var r=new Rect(lx+(i%2)*(cw+6),y+147+i/2*53,cw,47);
                if (GUI.Button(r,new GUIContent("",Hints[i]),GUIStyle.none)) layout=i;
                EditorGUI.DrawRect(r,layout==i?Aqua:r.Contains(Event.current.mousePosition)?Muted:ColorOf(0x334651));
                EditorGUI.DrawRect(new Rect(r.x+1,r.y+1,cw-2,45),layout==i?Sea:Card);
                DrawLayoutIcon(new Rect(r.x+9,r.y+8,30,30),i,layout==i?Aqua:Muted);
                Label(new Rect(r.x+48,r.y,cw-50,47),Layouts[i],13,Snow,true);
            }
            Label(new Rect(lx,y+252,span,21),Hints[layout],12,Muted);
            bool canStart=true;
            if (homeTab==0)
            {
                Label(new Rect(lx,y+282,span,22),"3   EDGE STYLE",11,Muted,true);
                edgeChoice=(BorderStyle)Chips(lx,y+307,span,(int)edgeChoice,Edges,3);
            }
            else
            {
                Label(new Rect(lx,y+278,span,22),"3   FIND A BIOME",11,Muted,true);
                searchBiomes=GUI.TextField(new Rect(lx,y+304,span,23),searchBiomes,EditorStyles.toolbarSearchField);
                var matches=Enumerable.Range(0,26).Where(i=>Library.Biomes[i].IndexOf(searchBiomes,StringComparison.OrdinalIgnoreCase)>=0 ||
                    Library.Families[Library.Preset(4*i+layout).Find(PartType.Surface).choice/6].IndexOf(searchBiomes,StringComparison.OrdinalIgnoreCase)>=0).ToArray();
                if (matches.Length>0)
                {
                    int bi=Math.Max(0,Array.IndexOf(matches,biomeIndex));
                    biomeIndex=matches[EditorGUI.Popup(new Rect(lx,y+335,span,23),bi,matches.Select(i=>Library.Biomes[i]).ToArray())];
                    Label(new Rect(lx,y+363,span,20),matches.Length+" matches   ·   Filter by biome or material",11,Muted);
                }
                else { canStart=false; Label(new Rect(lx,y+336,span,22),"No matches. Try grass, water or stone.",12,Gold); }
            }
            if(narrow) y+=416;
            PreviewExample();
            Label(new Rect(rx+16,y+12,right-32,21),homeTab==0?"ONE TILE  →  47 CONNECTIONS":Library.Biomes[biomeIndex].ToUpperInvariant(),11,Mint,true);
            var box=new Rect(rx+16,y+44,right-32,229);
            EditorGUI.DrawRect(box,ColorOf(0x0f191e));
            float scale=Mathf.Min((box.width-8)/exampleMap.width,(box.height-8)/exampleMap.height);
            GUI.DrawTexture(new Rect(box.center.x-exampleMap.width*scale/2,box.center.y-exampleMap.height*scale/2,exampleMap.width*scale,exampleMap.height*scale),exampleMap);
            if (exampleTile)
            {
                EditorGUI.DrawRect(new Rect(box.x+9,box.y+9,50,50),Mint);
                GUI.DrawTexture(new Rect(box.x+11,box.y+11,46,46),exampleTile);
            }
            Label(new Rect(rx+16,y+280,right-32,22),Library.Sizes[sizeIndex]+" × "+Library.Sizes[sizeIndex]+" px    /    "+Layouts[layout]+"    /    Example map",12,Snow,true);
            if (homeTab==0)
            {
                float bw=(right-40)/2;
                if (ActionButton(new Rect(rx+16,y+314,bw,38),"Draw a tile",true))
                {
                    var blank=PixelTools.Blank(Library.Sizes[sizeIndex]); blank.name="My terrain";
                    BeginSource(blank,false);
                }
                if (ActionButton(new Rect(rx+24+bw,y+314,bw,38),"Import PNG")) Run(()=>PickSingle(false));
                Label(new Rect(rx+16,y+361,right-32,24),"Or drop a square PNG or Unity sprite here.",12,Muted);
                ReceiveDrop(new Rect(rx,y,right,404),false);
            }
            else if (canStart && ActionButton(new Rect(rx+16,y+316,right-32,43),"Edit "+Library.Biomes[biomeIndex],true))
            {
                var b=Library.Preset(biomeIndex*4+layout); b.size=Library.Sizes[sizeIndex];
                if (ConfirmNew()) { NewDesign(b); EnterGuide(); }
            }
            y+=420;
            if(narrow)
                Label(new Rect(x,y,width,26),hasDraft?"Save your Advanced draft before replacing it.":"Start in Guided. Switch to Advanced for layers.",12,hasDraft?Gold:Muted);
            else Label(new Rect(x,y,width,26),hasDraft ? "Starting a new set replaces the Advanced draft. Save a design first to keep a permanent copy." :
                "Start in Guided, then switch to Advanced to edit individual layers.",12,hasDraft?Gold:Muted);
            GUI.EndScrollView();
        }
        static void DrawLayoutIcon(Rect r,int type,Color ink)
        {
            for(int y=0;y<7;y++) for(int x=0;x<7;x++)
            {
                bool on=type==0 ? x>=1 && x<=5 && y>=1 && y<=5 && !(x>=4 && y<3) :
                    type==1 ? x==3 || y==3 && x>3 :
                    type==2 ? y==2 || y==3 || y==4 && x!=0 && x!=6 :
                    Math.Abs(x-3)+2*Math.Abs(y-3)<=4;
                if(on) EditorGUI.DrawRect(new Rect(r.x+x*4,r.y+y*4,4,4),ink);
            }
        }
        void EnterGuide(int pageIndex=0)
        {
            classicMode=creating=false; hasDraft=true; home=advanced=false; guidedPage=pageIndex; view=0;
            guidedControls=true; guideScroll=Vector2.zero; sourceRevision++; QueueSave(); Invalidate();
        }
        void ClearSceneLinks()
        {
            draft.physicsMaterial=null;draft.prop=null;draft.stepSound=null;draft.particles=null;
            draft.propChance=20;draft.propSpacing=3;
        }
        void NewDesign(Blueprint next)
        {
            Checkpoint("Before new design");
            next.Accept(); Undo.RegisterCompleteObjectUndo(draft,"New Tilekin design");
            draft.design=next; ClearSceneLinks(); draft.map=new Patch();
            draft.map.Reset(next.road?1:next.view==View.Platformer?2:0);
            ResetPanels(); paused=false;
        }
        void BeginSource(Bitmap b,bool replacing)
        {
            if (replacing && FromTile)
            {
                Undo.RegisterCompleteObjectUndo(draft,"Replace source");
                InputPart.art=SingleTile.Resize(b,D.size); SourceChanged();
            }
            else
            {
                if (creating && !ConfirmNew()) return;
                var bp=SingleTile.Create(b,Library.Sizes[sizeIndex],layout,edgeChoice);
                NewDesign(bp); EnterGuide();
            }
            sourceTool=0; sourceBrush=1; sourceRevision++; Invalidate();
            int target=D.size;
            if (b.size!=target) ShowNotification(new GUIContent("Resized "+b.size+" → "+target+" px"));
        }
        void PickSingle(bool replace)
        {
            string path=EditorUtility.OpenFilePanel("Select one unbordered material tile","","png");
            if (!string.IsNullOrEmpty(path)) BeginSource(DecodeTile(path,null),replace);
        }
        void ReceiveDrop(Rect r,bool replace)
        {
            var e=Event.current;
            if (!r.Contains(e.mousePosition) || (e.type!=EventType.DragUpdated && e.type!=EventType.DragPerform)) return;
            var sprite=DragAndDrop.objectReferences.OfType<Sprite>().FirstOrDefault();
            string path=sprite?AssetDatabase.GetAssetPath(sprite):DragAndDrop.paths.FirstOrDefault();
            if (string.IsNullOrEmpty(path) || !path.EndsWith(".png",StringComparison.OrdinalIgnoreCase)) return;
            DragAndDrop.visualMode=DragAndDropVisualMode.Copy;
            if (e.type==EventType.DragPerform) { DragAndDrop.AcceptDrag(); Run(()=>BeginSource(DecodeTile(path,sprite),replace)); }
            e.Use();
        }
        internal static Bitmap DecodeTile(string path,Sprite sprite)
        {
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                if (!tex.LoadImage(File.ReadAllBytes(path))) throw new InvalidDataException("This PNG could not be decoded.");
                int x=0,y=0,w=tex.width,h=tex.height;
                if (sprite)
                {
                    var asset=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    if (!asset) throw new InvalidDataException("Drop a sprite from a PNG in Assets.");
                    var r=sprite.rect;
                    x=Mathf.RoundToInt(r.x*tex.width/asset.width); y=Mathf.RoundToInt(r.y*tex.height/asset.height);
                    w=Mathf.RoundToInt(r.width*tex.width/asset.width);h=Mathf.RoundToInt(r.height*tex.height/asset.height);
                }
                if (w<1 || w!=h || w>256 || x<0 || y<0 || x+w>tex.width || y+h>tex.height)
                    throw new InvalidDataException("Use one square tile up to 256 px. For a sheet, drag a sliced sprite.");
                var colors=tex.GetPixels32();
                var b=PixelTools.Blank(w); b.name=sprite?sprite.name:Path.GetFileNameWithoutExtension(path);
                for(int j=0;j<w;j++) for(int i=0;i<w;i++)
                {
                    var c=colors[x+i+(y+h-1-j)*tex.width];
                    b.pixels[i+j*w]=c.a<128?-1:(c.r<<16)|(c.g<<8)|c.b;
                }
                if (!b.pixels.Any(c=>c>=0)) throw new InvalidDataException("This tile is fully transparent.");
                return b;
            }
            finally { DestroyImmediate(tex); }
        }
    }
}
