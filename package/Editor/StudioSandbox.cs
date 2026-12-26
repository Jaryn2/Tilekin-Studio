using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        [Serializable] class TestMap
        {
            public int w=12,h=9;
            public bool[] bits;
            public bool Valid=>w>=3&&h>=3&&w<=48&&h<=48&&bits?.Length==w*h;
        }
        TestMap testMap;
        readonly Stack<TestMap> mapUndo=new Stack<TestMap>();
        static readonly string[] PaintModes={"Brush","Line","Rectangle","Fill"};
        int paintTool,mapFrom=-1,mapLast=-1,newWidth=12,newHeight=9,ruleDrag=-1;
        bool mapInk,mapCollision,mapActor,mapCompare,mapGrid=true,ruleFilter;
        int mapColor=0x16202c;
        float actorHeight=1.75f,mapZoom=1;
        Vector2 mapPan;
        Texture2D referenceMap;
        int[] overlapping=Array.Empty<int>(),missing=Array.Empty<int>();
        string ruleSignature;
        Vector2 ruleScroll;
        int testMaskIndex;
        void InitMap(bool rules)
        {
            if(testMap==null)LoadTest(new TestMap{bits=(bool[])draft.map.paint.Clone()});
            if(rules){studioRules.open=true;ruleSignature=null;}
        }
        void LoadTest(TestMap layout)
        {
            if(layout==null||!layout.Valid)throw new InvalidDataException("Choose a Tilekin test layout.");
            testMap=layout;newWidth=layout.w;newHeight=layout.h;mapFrom=-1;mapPan=Vector2.zero;mapZoom=1;
        }
        void SaveMapStep()
        {
            if(mapUndo.Count>=40)
            {
                var keep=mapUndo.Take(39).Reverse().ToArray();mapUndo.Clear();
                foreach(var step in keep)mapUndo.Push(step);
            }
            mapUndo.Push(new TestMap{w=testMap.w,h=testMap.h,bits=(bool[])testMap.bits.Clone()});
        }
        void MapTransform(Rect r,ref float zoom,ref Vector2 offset, float min)
        {
            var e=Event.current;
            if(!r.Contains(e.mousePosition))return;
            if(e.type==EventType.ScrollWheel)
            {
                var prev=zoom;
                zoom=Mathf.Clamp(zoom*Mathf.Pow(1.12f,-e.delta.y),min,12);
                offset+=(e.mousePosition-r.center-offset)*(1-zoom/prev);e.Use();Repaint();
            }
            if(e.type==EventType.MouseDrag&&(e.button==2||e.alt))
            {offset+=e.delta;e.Use();Repaint();}
            offset.x=Mathf.Clamp(offset.x,-r.width*zoom*.52f,r.width*zoom*.52f);
            offset.y=Mathf.Clamp(offset.y,-r.height*zoom*.52f,r.height*zoom*.52f);
        }
        int TestCell(int x,int y,out int match)
        {
            var m=testMap;int mask=StudioEditing.Neighbors(m.bits,m.w,m.h,x,y);
            bool empty=!m.bits[x+y*m.w];match=-1;
            if(!empty&&desk==RuleDesk&&!D.rules.omit)return D.rules.Resolve(mask,out match);
            int id=Connections.Index(mask,x,m.h-1-y,D.seed,empty);
            if(!D.randomFill&&id>=46)id=id<56?46:56;
            if(id>=46&&id<56&&W.variants.weighted)id=W.variants.Fill(x,m.h-1-y,D.seed);
            return id;
        }
        void DrawCollision(Rect r,int id,int f,int custom)
        {
            if(id>=56||Event.current.type!=EventType.Repaint)return;
            var p=W.platform;
            var option=p.shapes[id];
            if(custom>=0)
            {
                var c=D.rules.custom[custom].collision;
                if(c==RuleCollision.None)return;
                if(c==RuleCollision.Grid)option=ShapeCollision.Box;
            }
            if(option==ShapeCollision.None)return;
            if(option==ShapeCollision.Silhouette||option==ShapeCollision.Inherit&&p.autoCollider)
            {
                var t=Thumb(9000+f*64+id,()=>{
                    var a=loom.Tile(id,f);int n=D.size;
                    var lines=Enumerable.Repeat(-1,n*n).ToArray();
                    for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                    {
                        int i=x+y*n;
                        if(a[i]>=0&&(x==0||y==0||x==n-1||y==n-1||a[i-1]<0||a[i+1]<0||a[i-n]<0||a[i+n]<0))lines[i]=0xffcd54;
                    }
                    return Texture(lines,n);
                });
                GUI.DrawTexture(r,t);return;
            }
            if(option==ShapeCollision.Box||p.oneWay||D.collision==Collision.Grid){Border(r,Honey);return;}
            if(D.collision!=Collision.Polygon)return;
            var vertices=SeasonPlayer.Shape(D,r.width);
            var old=Handles.color;Handles.color=Honey;
            Vector2 At(Vector2 v)=>r.center+new Vector2(v.x,-v.y);
            for(int j=0;j<vertices.Length;j++)Handles.DrawLine(At(vertices[j]),At(vertices[(j+1)%vertices.Length]));
            Handles.color=old;
        }
        void MapStage(Rect area)
        {
            var m=testMap;bool rules=desk==RuleDesk&&!D.rules.omit;
            StageCaption(area,rules?"Paint with rules":"Test map   ·   "+m.w+" × "+m.h,"Right-drag erases. Scroll to zoom. Alt-drag pans.");
            var r=new Rect(area.x,area.y+49,area.width,area.height-88);
            var e=Event.current;
            float pane=mapCompare&&referenceMap?(r.width-6)/2:r.width;
            if(pane<r.width)
            {
                var before=new Rect(r.x,r.y,pane,r.height);EditorGUI.DrawRect(before,ColorOf(mapColor));
                GUI.DrawTexture(before,referenceMap,ScaleMode.ScaleToFit);
                r.xMin+=pane+6;
            }
            EditorGUI.DrawRect(r,ColorOf(mapColor));MapTransform(r,ref mapZoom,ref mapPan,.4f);
            GUI.BeginGroup(r);
            float step=Mathf.Min(r.width/m.w,r.height/m.h)*mapZoom;
            Vector2 origin=new Vector2((r.width-step*m.w)*.5f,(r.height-step*m.h)*.5f)+mapPan;
            bool guideMap=!rules&&(lesson==DrawLine&&paintTool==1||lesson==DrawBox&&paintTool==2);
            if(rules&&lesson==PaintRules||guideMap)
            {
                var board=new Rect(origin,new Vector2(step*m.w,step*m.h));
                Spotlight(lesson,VisibleLessonPart(board,new Rect(0,0,r.width,r.height)));
            }
            Vector2 point=(e.mousePosition-origin)/step;
            int u=Mathf.FloorToInt(point.x),v=Mathf.FloorToInt(point.y);
            bool inside=(uint)u<m.w&&(uint)v<m.h&&new Rect(0,0,r.width,r.height).Contains(e.mousePosition);
            int at=inside?u+v*m.w:-1;
            if(inside&&e.type==EventType.MouseDown&&e.button<2&&!e.alt)
            {
                SaveMapStep();mapFrom=mapLast=at;mapInk=e.button==0&&!e.shift;
                if(paintTool==0||paintTool==3)StudioEditing.Paint(m.bits,m.w,m.h,at,at,paintTool,mapInk);
                e.Use();Repaint();
            }
            if(inside&&mapFrom>=0&&e.type==EventType.MouseDrag&&paintTool==0&&!e.alt)
            {StudioEditing.Paint(m.bits,m.w,m.h,mapLast,at,0,mapInk);mapLast=at;e.Use();Repaint();}
            if(mapFrom>=0&&e.rawType==EventType.MouseUp)
            {
                if(inside&&(paintTool==1||paintTool==2))StudioEditing.Paint(m.bits,m.w,m.h,mapFrom,at,paintTool,mapInk);
                if((rules||guideMap)&&mapUndo.Count>0&&!m.bits.SequenceEqual(mapUndo.Peek().bits))LessonAction(rules?PaintRules:lesson);
                mapFrom=-1;Repaint();
            }
            if(inside&&rules&&(e.type==EventType.Used||e.rawType==EventType.MouseUp))studioRules.test=StudioEditing.Neighbors(m.bits,m.w,m.h,u,v);
            if(e.type==EventType.Repaint)
            {
                var bits=m.bits;
                if(inside&&mapFrom>=0&&(paintTool==1||paintTool==2))
                {
                    m.bits=(bool[])bits.Clone();StudioEditing.Paint(m.bits,m.w,m.h,mapFrom,at,paintTool,mapInk);
                }
                try
                {
                for(int y=0;y<m.h;y++)for(int x=0;x<m.w;x++)
                {
                    var rect=new Rect(origin.x+x*step,origin.y+y*step,step,step);
                    if(rect.xMax<0||rect.yMax<0||rect.x>=r.width||rect.y>=r.height)continue;
                    int id=TestCell(x,y,out int match);
                    bool still=rules&&(D.rules.freeze||(match>=0?D.rules.custom[match].still:D.rules.layout==RuleLayout.CustomOnly||
                        id==46&&D.rules.Randomize(D.randomFill,D.Frames)));
                    int f=still?times[0]:frame;
                    if(id<56||D.HasBackground)GUI.DrawTexture(rect,Cel(id,f));
                    if(mapGrid&&step>=10)Border(rect,new Color(1,1,1,.12f));
                    if(mapCollision)DrawCollision(rect,id,f,match);
                    if(rules&&id<56&&ruleFilter)
                    {
                        int mask=StudioEditing.Neighbors(m.bits,m.w,m.h,x,y);
                        if(Array.IndexOf(missing,mask)>=0||Array.IndexOf(overlapping,mask)>=0)Border(rect,Honey,3);
                    }
                    if(inside&&x==u&&y==v)Border(rect,Aqua,2);
                }
                }
                finally{m.bits=bits;}
                if(mapActor)
                {
                    float size=step*actorHeight;
                    float x=origin.x+step*m.w*.5f,y=origin.y+step*Mathf.Ceil(m.h*.5f)-size;
                    float swing=paused?0:Mathf.Sin((float)EditorApplication.timeSinceStartup*8);
                    void Block(float a,float b,float w,float h,Color c)=>EditorGUI.DrawRect(new Rect(x+a*size/16,y+b*size/16,w*size/16,h*size/16),c);
                    Block(-3,0,6,6,Honey);Block(-3,0,6,2,Ink);Block(1,3,1,1,Ink);Block(-3,6,6,6,Aqua);
                    Block(-3-swing*2,11,2,5,Chalk);Block(1+swing*2,11,2,5,Chalk);Block(2+swing*2,7,2,4,Honey);
                }
            }
            GUI.EndGroup();
            float cw=(area.width+4)/5;
            for(int i=0;i<4;i++)
            {
                var mode=new Rect(area.x+cw*i,area.yMax-30,cw-4,30);
                if(!rules&&i==1)Spotlight(ChooseLine,mode);
                if(!rules&&i==2)Spotlight(ChooseBox,mode);
                if(!KeyButton(mode,PaintModes[i],paintTool==i,"",null,11))continue;
                paintTool=i;
                if(!rules&&i==1)LessonAction(ChooseLine);
                if(!rules&&i==2)LessonAction(ChooseBox);
            }
            if(KeyButton(new Rect(area.x+4*cw,area.yMax-30,cw-4,30),"Fit")){mapPan=Vector2.zero;mapZoom=1;}
        }
        void MapOptions()
        {
            if(desk==Sandbox)DeskButton("Play this map",Playtest);
            if(desk==RuleDesk)
            {
                RulesLab();
                return;
            }
            Title("Sandbox");
            Note("This test grid is separate from your sample map. Isometric tiles use a square inspection grid here.");
            newWidth=Slide("Columns",newWidth,3,48);newHeight=Slide("Rows",newHeight,3,48);
            Row();
            if(Btn("Resize"))
            {
                SaveMapStep();
                var next=new TestMap{w=newWidth,h=newHeight,bits=new bool[newWidth*newHeight]};
                for(int y=0;y<Math.Min(newHeight,testMap.h);y++)Array.Copy(testMap.bits,y*testMap.w,next.bits,y*newWidth,Math.Min(newWidth,testMap.w));
                LoadTest(next);
            }
            if(Btn("Clear")){SaveMapStep();Array.Clear(testMap.bits,0,testMap.bits.Length);}
            using(new EditorGUI.DisabledScope(mapUndo.Count==0))if(Btn("Undo stroke"))LoadTest(mapUndo.Pop());End();
            Row();
            if(Btn("Save layout"))Run(()=>{var path=EditorUtility.SaveFilePanel("Save map","","Layout","json");if(path!="")File.WriteAllText(path,JsonUtility.ToJson(testMap));});
            if(Btn("Load layout"))Run(()=>{var path=EditorUtility.OpenFilePanel("Load map","","json");if(path!=""){SaveMapStep();LoadTest(JsonUtility.FromJson<TestMap>(File.ReadAllText(path)));}});
            End();
            Row();if(Btn("Read sample")){SaveMapStep();testMap=null;InitMap(false);}
            using(new EditorGUI.DisabledScope(testMap.w!=12||testMap.h!=9))if(Btn("Apply 12 × 9 sample")){draft.map.paint=(bool[])testMap.bits.Clone();Invalidate();}End();
            Title("View");
            mapColor=InkField("Background",mapColor);
            mapGrid=Toggle("Grid",mapGrid);mapCollision=Toggle("Collider outlines",mapCollision);
            mapActor=Toggle("Walking figure",mapActor);
            if(mapActor)actorHeight=EditorGUILayout.Slider("Height in tiles",actorHeight,.5f,4);
            if(Btn(paused?"Play":"Pause"))paused=!paused;
            if(Btn("Capture comparison"))
            {
                int n=Math.Min(32,D.size),width=testMap.w*n;
                var pixels=new int[width*n*testMap.h];
                for(int y=0;y<testMap.h;y++)for(int x=0;x<testMap.w;x++)
                {
                    int id=TestCell(x,y,out _);
                    var b=new Bitmap(D.size,loom.Tile(id,frame));
                    for(int j=0;j<n;j++)for(int i=0;i<n;i++)pixels[(y*n+j)*width+x*n+i]=id>=56&&!D.HasBackground?-1:b.Sample(i,j,n);
                }
                DisposeTexture(ref referenceMap);referenceMap=Texture(pixels,width);mapCompare=true;
            }
            if(referenceMap){mapCompare=Toggle("Side by side",mapCompare);Note("Left is your capture. Edit the design and reopen Map to compare.");}
            DeskButton("Test Rule Tiles",RuleDesk);
        }

        void AuditRules(RuleSettings settings)
        {
            var json=JsonUtility.ToJson(settings);if(ruleSignature==json)return;
            ruleSignature=json;
            var overlap=new List<int>();var gaps=new List<int>();
            for(int mask=0;mask<256;mask++)
            {
                int count=settings.custom.Count(t=>t.Matches(mask));
                if(count>1)overlap.Add(mask);
                if(count==0&&settings.layout==RuleLayout.CustomOnly)gaps.Add(mask);
            }
            missing=gaps.ToArray();overlapping=overlap.ToArray();testMaskIndex=0;
        }
        void NeighborInspector(RuleSettings settings)
        {
            int result=settings.Resolve(studioRules.test,out int priority);
            var area=GUILayoutUtility.GetRect(1,165,GUILayout.ExpandWidth(true));
            float px=53;
            for(int i=0;i<8;i++)
            {
                var slot=new Rect(area.x+(1+Connections.Dx[i])*px,area.y+(1-Connections.Dy[i])*px,px-3,px-3);
                bool on=(studioRules.test&(1<<i))!=0;
                if(i==0)Spotlight(TestNeighbor,slot);
                if(KeyButton(slot,on?"":"+",on,"Toggle neighbor "+(i+1)))
                {studioRules.test^=1<<i;LessonAction(TestNeighbor);}
                if(on)GUI.DrawTextureWithTexCoords(new Rect(slot.x+4,slot.y+4,42,42),sheets[frame],SheetUV(46));
            }
            var center=new Rect(area.x+px,area.y+px,50,50);
            bool still=settings.freeze||(priority<0?settings.layout==RuleLayout.CustomOnly||result==46&&settings.Randomize(D.randomFill,D.Frames):settings.custom[priority].still);
            RuleSprite(center,result,null,still);Border(center,Honey,2);
            var style=Font(12,EditorGUIUtility.isProSkin?Color.white:Ink,true,TextAnchor.UpperLeft);style.wordWrap=true;
            GUI.Label(new Rect(area.x+170,area.y+5,area.width-174,90),"Mask "+studioRules.test+"\n"+(priority>=0?"Rule "+(priority+1):settings.layout==RuleLayout.CustomOnly?"Fallback":"Automatic")+"\n"+PieceName(result),style);
            if(KeyButton(new Rect(area.x+170,area.y+106,area.width-174,31),"Clear test"))studioRules.test=0;
        }
        void RulesLab()
        {
            Title("Rules   /   First match wins");
            var s=D.rules??=new RuleSettings();
            Row();
            if(Btn("Save rules"))Run(()=>{var path=EditorUtility.SaveFilePanel("Export rules","","Rules","json");if(path!="")File.WriteAllText(path,JsonUtility.ToJson(s,true));});
            if(Btn("Load rules"))Run(()=>{var path=EditorUtility.OpenFilePanel("Import rules","","json");if(path!=""){var t=JsonUtility.FromJson<RuleSettings>(File.ReadAllText(path));t.Validate();D.rules=t;studioRules.open=true;}});End();
            AuditRules(s);
            if(!s.omit)
            {
                NeighborInspector(s);
                Note("256 patterns   ·   "+overlapping.Length+" overlaps   ·   "+missing.Length+" fallback only");
                Row();
                if(Btn("Inspect overlap")&&overlapping.Length>0)studioRules.test=overlapping[testMaskIndex++%overlapping.Length];
                if(Btn("Inspect gap")&&missing.Length>0)studioRules.test=missing[testMaskIndex++%missing.Length];End();
                ruleFilter=Toggle("Highlight on map",ruleFilter);
                if(s.custom.Count!=0)
                {
                    Title("Drag to change priority");
                    var box=GUILayoutUtility.GetRect(1,Math.Min(150,38*s.custom.Count+4),GUILayout.ExpandWidth(true));
                    float w=box.width-17;
                    ruleScroll=GUI.BeginScrollView(box,ruleScroll,new Rect(0,0,w,38*s.custom.Count));
                    var e=Event.current;
                    for(int i=0;i<s.custom.Count;i++)
                    {
                        var t=s.custom[i];var row=new Rect(0,i*38,w,35);
                        bool over=row.Contains(e.mousePosition);
                        PaintBox(row,studioRules.row==i?Selected:Back,over?Aqua:Rule);
                        RuleSprite(new Rect(6,row.y+2,31,31),t.piece,null,t.still||s.freeze);
                        Label(new Rect(45,row.y,w-49,35),(i+1)+"    "+PieceName(t.piece)+(t.muted?"   •   Off":""),12,Chalk,true);
                        EditorGUIUtility.AddCursorRect(row,MouseCursor.Pan);
                        if(over&&e.type==EventType.MouseDown){studioRules.row=ruleDrag=i;studioRules.test=t.required;e.Use();}
                        if(over&&e.type==EventType.MouseUp&&ruleDrag>=0&&ruleDrag<s.custom.Count)
                        {
                            var old=s.custom[ruleDrag];s.custom.RemoveAt(ruleDrag);s.custom.Insert(i,old);
                            studioRules.row=i;GUI.changed=true;e.Use();
                        }
                    }
                    if(e.rawType==EventType.MouseUp)ruleDrag=-1;
                    GUI.EndScrollView();
                }
            }
            StudioRulePanel();
            Row();if(Btn("Undo map stroke")&&mapUndo.Count>0)LoadTest(mapUndo.Pop());
            if(Btn("Map settings"))NavigateDesk(Sandbox);End();
        }
    }
}
