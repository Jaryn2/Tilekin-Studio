using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        [SerializeField] bool unsavedCanvas;
        bool repeatView,radial,bothGhosts=true;
        float pixelZoom=1;
        Vector2 pixelPan;
        Vector2Int resizeFixed,resizeStart,resizeEnd;
        bool resizing;
        readonly List<int> recentInks=new List<int>(),savedInks=new List<int>();
        static readonly string[] ToolLabels={"Pencil","Erase","Fill","Replace","Pick","Select","Move","Stamp"};
        static readonly string[] ToolArt={"0018003c007e00fe01fc03f807f00fe01fc03f803f003e0038002000",
            "0000000003e007f00ff81ffc3ffe7ffc7ff83ff01fe00fc007fe0000",
            "018003c007e00ff01ff83ffc7ffe7ffe3ffc1ff80ff007e003c00180",
            "018003c007e00ff00180018001800180018001800ff007e003c00180",
            "0018003c007e00ff007e00fc01f803f007e00fc01f803f007e004000",
            "00007bde40024002400200004002400240020000400240027bde0000",
            "018003c007e001801188318c7ffe7ffe318c1188018007e003c00180",
            "03c007e007e007e003c003c003c01ff83ffc7ffe00007ffe7ffe0000"};
        Texture2D ToolIcon(int index)
        {
            int key=65000+index;if(tiles.TryGetValue(key,out var icon))return icon;
            var px=Enumerable.Repeat(-1,256).ToArray();
            for(int y=0;y<14;y++)
            {
                int bits=Convert.ToInt32(ToolArt[index].Substring(y*4,4),16);
                for(int x=0;x<16;x++)if((bits&(1<<x))!=0)px[16*(y+1)+15-x]=y>8?0x6fdbca:0xffd28a;
            }
            return tiles[key]=Texture(px,16);
        }
        void CanvasBar()
        {
            Row();
            Title(unsavedCanvas?"Unapplied pixels":PieceName(cell));
            GUILayout.FlexibleSpace();
            if(Btn("Fit",Width(44))){pixelZoom=1;pixelPan=Vector2.zero;}
            if(Btn(focusCanvas?"Restore":"Maximize",Width(83))){focusCanvas=!focusCanvas;Repaint();GUIUtility.ExitGUI();}
            End();
            var strip=GUILayoutUtility.GetRect(1,32,GUILayout.ExpandWidth(true));
            float unit=(strip.width+3)/8;
            for(int i=0;i<8;i++)
            {
                var r=new Rect(strip.x+i*unit,strip.y,unit-3,30);
                if(KeyButton(r,"",tool==(Tool)i,ToolLabels[i]+"  ·  "+bindings[i]))tool=(Tool)i;
                GUI.DrawTexture(new Rect(r.center.x-10,r.center.y-10,20,20),ToolIcon(i));
            }
        }
        bool ConfirmCanvas()
        {
            if(!unsavedCanvas||!HasCanvas)return true;
            int answer=EditorUtility.DisplayDialogComplex("Unapplied pixels","Save the current canvas to the design library before replacing it?","Save copy","Cancel","Discard");
            if(answer==1)return false;
            if(answer==0)D.library.Add(Composite().Copy());
            unsavedCanvas=false;return true;
        }
        void RememberInk(int c)
        {
            if(c<0)return;
            recentInks.Remove(c);recentInks.Insert(0,c);
            if(recentInks.Count>12)recentInks.RemoveAt(12);
            EditorPrefs.SetString(Pref("inks"),string.Join(",",recentInks));
        }
        void InkHistory()
        {
            Row();Title("Recent inks");GUILayout.FlexibleSpace();
            if(Btn(savedInks.Contains(color)?"Unfavorite":"Favorite ink",Width(115)))
            {
                if(!savedInks.Remove(color))savedInks.Insert(0,color);
                EditorPrefs.SetString(Pref("favorites"),string.Join(",",savedInks));
            }
            End();
            void Swatches(List<int> list)
            {
                for(int j=0;j<list.Count;j+=12)
                {
                    var row=GUILayoutUtility.GetRect(1,24,GUILayout.ExpandWidth(true));
                    for(int i=j;i<Math.Min(j+12,list.Count);i++)
                    {
                        var r=new Rect(row.x+(i-j)*row.width/12,row.y,row.width/12-2,22);
                        PaintBox(r,ColorOf(list[i]),list[i]==color?Aqua:Rule);
                        if(Activate(r,"#"+list[i].ToString("X6")))color=list[i];
                    }
                }
            }
            Swatches(recentInks);
            if(savedInks.Count>0){Title("Favorite inks");Swatches(savedInks);}
        }
        void CanvasStage(Rect r)
        {
            MapTransform(r,ref pixelZoom,ref pixelPan,.5f);
            GUI.BeginGroup(r);
            float size=r.width*pixelZoom*(repeatView?.46f:1);
            var tile=new Rect((r.width-size)*.5f+pixelPan.x,(r.height-size)*.5f+pixelPan.y,size,size);
            var bounds=new Rect(0,0,r.width,r.height);
            Checker(bounds);
            if(repeatView)for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)
                GUI.DrawTexture(new Rect(tile.x+x*size,tile.y+y*size,size,size),pixelTex);
            GUI.DrawTexture(tile,pixelTex);Onions(tile);DrawingGuides(tile);
            if(grid&&size/canvas.size>=4)Lines(tile,canvas.size,canvas.size);
            Border(tile,Aqua);MirrorGuides(tile);
            var e=Event.current;
            if(bounds.Contains(e.mousePosition)||dragging||resizing)PixelEvent(tile);
            if((tile.Contains(e.mousePosition)||repeatView&&wrap)&&bounds.Contains(e.mousePosition)&&tool!=Tool.Move&&tool!=Tool.Select)
            {
                float unit=size/canvas.size;
                var p=(e.mousePosition-tile.position)/unit;
                var brush=new Rect(tile.x+(Mathf.Floor(p.x)-brushSize/2)*unit,tile.y+(Mathf.Floor(p.y)-brushSize/2)*unit,brushSize*unit,brushSize*unit);
                void Mark(Rect b){Border(b,Color.black,3);Border(b,Color.white);}
                Mark(brush);
                var flip=brush;flip.x=2*tile.center.x-brush.xMax;
                if(mx)Mark(flip);
                if(my){brush.y=flip.y=2*tile.center.y-brush.yMax;Mark(brush);if(mx)Mark(flip);}
            }
            if(e.type==EventType.MouseMove)Repaint();
            GUI.EndGroup();
        }
        void SizeHandles(Rect tile,Vector2Int point,int l,int t,int r,int b)
        {
            float unit=tile.width/canvas.size;
            var e=Event.current;
            for(int i=0;i<4;i++)
            {
                bool right=i%2==1,bottom=i>=2;
                var h=new Rect(tile.x+(right?r+1:l)*unit-5,tile.y+(bottom?b+1:t)*unit-5,10,10);
                var hit=new Rect(h.x-3,h.y-3,16,16);
                PaintBox(h,hit.Contains(e.mousePosition)?Honey:Aqua,Back);
                EditorGUIUtility.AddCursorRect(hit,right==bottom?MouseCursor.ResizeUpLeft:MouseCursor.ResizeUpRight);
                if(hit.Contains(e.mousePosition)&&e.type==EventType.MouseDown&&e.button==0)
                {
                    resizeFixed=new Vector2Int(right?l:r,bottom?t:b);
                    resizeStart=new Vector2Int(l,t);resizeEnd=new Vector2Int(r,b);resizing=true;e.Use();
                }
            }
            if(!resizing)return;
            if(e.type==EventType.MouseDrag){start=resizeFixed;end=point;Repaint();e.Use();}
            if(e.rawType==EventType.MouseUp)
            {
                PixelToolsResize(l,t,r,b);
                resizing=false;Repaint();
            }
        }
        void PixelToolsResize(int l,int t,int r,int b)
        {
            StudioEditing.ResizeSelection(canvas,resizeStart.x,resizeStart.y,resizeEnd.x,resizeEnd.y,l,t,r,b);
            unsavedCanvas=paintDirty=true;
        }
        void ApplyCel()
        {
            if(Frozen(cell)){ShowNotification(new GUIContent("Unlock this tile in Tiles first"));return;}
            int f=allFrames?-1:frame;
            D.edits.RemoveAll(b=>b.cell==cell&&(allFrames||b.frame==f));
            var b=Composite().Copy();b.cell=cell;b.frame=f;D.edits.Add(b);
            unsavedCanvas=false;Invalidate();QueueSave();
            ShowNotification(new GUIContent("Applied to "+PieceName(cell)),.8);
        }
    }
}
