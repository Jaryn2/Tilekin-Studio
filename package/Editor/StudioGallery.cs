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
        int variantChoice,roll=1,seamRevision=-1,seamFrame=-1;
        readonly List<int> seamIds=new List<int>();
        float compareAt=.5f;
        Blueprint Variation(int which)
        {
            var next=CopyOf(D);
            next.seed=unchecked(next.seed+roll*107+which*47);
            if(next.single?.enabled==true)
            {
                next.single.style=new[]{BorderStyle.Tufted,BorderStyle.CutStone,BorderStyle.Foam}[which];
                next.single.fringe=(roll*13+which*18)%80;
                next.single.variation=15+which*10;
            }
            else
            {
                foreach(var p in next.parts.Where(p=>!p.locked))
                {
                    p.seed=unchecked((p.seed+roll*37+which*71)&65535);
                    if(p.type==PartType.Edge||p.type==PartType.Corners)
                    {p.width=1+which;p.roughness=10+which*29;}
                    if(!p.lockColor)p.brightness=Mathf.Clamp(p.brightness+(which-1)*12,-80,80);
                }
            }
            return next;
        }
        bool Frozen(int id)=>D.frozen!=null&&D.frozen.Exists(b=>b.cell==id);
        void LockTile(int id)
        {
            Undo.RegisterCompleteObjectUndo(draft,"Toggle tile lock");
            D.frozen??=new List<Bitmap>();StudioEditing.Freeze(D,id);Invalidate();QueueSave();
            if(Frozen(id))LessonAction(3);
        }
        void TileGallery(Rect r)
        {
            if(seamRevision!=revision||seamFrame!=frame)
            {
                seamIds.Clear();
                if(D.view!=View.Isometric)
                    for(int k=46;k<(D.HasBackground?64:56);k++)
                        if(StudioEditing.SeamPixels(loom.Tile(k,frame),D.size)>0)seamIds.Add(k);
                seamRevision=revision;seamFrame=frame;
            }
            StageCaption(r,"Generated tiles","Click to edit    ·    Right-click for locks and overrides");
            float step=Mathf.Floor(Mathf.Min(r.width/8,(r.height-78)/8));
            step=Mathf.Max(34,step);
            var box=new Rect(r.x,r.y+49,r.width,r.height-76);
            if(step*8>box.height)step=Mathf.Min(step,Mathf.Floor((r.width-17)/8));
            deskScroll=GUI.BeginScrollView(box,deskScroll,new Rect(0,0,step*8,step*8));
            for(int id=0;id<64;id++)
            {
                var b=new Rect(id%8*step,id/8*step,step-4,step-4);
                bool locked=Frozen(id),edited=D.edits.Exists(t=>t.cell==id||t.cell<0);
                bool warning=seamIds.Contains(id);
                PaintBox(b,Back,id==cell?Aqua:Rule);
                var inner=new Rect(b.x+3,b.y+3,b.width-6,b.height-6);
                GUI.DrawTextureWithTexCoords(inner,sheets[frame],SheetUV(id));
                if(locked||edited||warning)
                {
                    var pill=new Rect(b.x+1,b.y+1,16,16);
                    EditorGUI.DrawRect(pill,Back);
                    Label(pill,locked?"L":edited?"E":"!",11,locked?Honey:Aqua,true,TextAnchor.MiddleCenter);
                    if(warning)EditorGUI.DrawRect(new Rect(b.x,b.yMax-3,b.width,3),Honey);
                }
                if(id==cell)Border(b,Aqua,2);
                if(b.Contains(Event.current.mousePosition))
                {
                    hoverMessage=PieceName(id)+(locked?"   •   Locked":edited?"   •   Edited":"   •   Generated");
                    Border(b,Aqua,2);
                    if(Event.current.type==EventType.ContextClick)
                    {
                        int k=id;cell=k;var menu=new GenericMenu();
                        menu.AddItem(new GUIContent("Inspect "+PieceName(k)),false,Repaint);
                        menu.AddItem(new GUIContent(locked?"Unlock":"Lock rendered frames"),false,()=>LockTile(k));
                        if(edited&&!locked)menu.AddItem(new GUIContent("Remove this tile’s overrides"),false,()=>{
                            Undo.RegisterCompleteObjectUndo(draft,"Restore generated tile");
                            D.edits.RemoveAll(t=>t.cell==k);Invalidate();QueueSave();
                        });
                        menu.ShowAsContext();Event.current.Use();
                    }
                }
                if(Activate(b))
                {
                    cell=id;
                    if(locked)ShowNotification(new GUIContent("Unlock this tile to edit it"));
                    else EditCel(id,frame);
                }
            }
            GUI.EndScrollView();
            Label(new Rect(r.x,r.yMax-23,r.width,22),"E   Edited         L   Locked         !   Check seam",12,Faint);
        }
        void GalleryOptions()
        {
            Title(PieceName(cell)+"   /   Frame "+(frame+1));
            cell=Slide("Inspect tile",cell,0,63);
            if(D.Frames>1)frame=Slide("Frame",frame+1,1,D.Frames)-1;
            Row();if(Btn(Frozen(cell)?"Unlock":"Lock frames"))LockTile(cell);
            if(lesson==3&&!Frozen(cell))Spotlight(3,GUILayoutUtility.GetLastRect());
            using(new EditorGUI.DisabledScope(Frozen(cell)))if(Btn("Edit pixels"))EditCel(cell,frame);
            End();
            Note(D.view==View.Isometric?"Check isometric joins in Map.":seamIds.Count==0?"All opposite fill edges match on this frame.":seamIds.Count+" fills have unequal opposite edges. Intentional texture can also cause this.");
            if(seamIds.Count>0&&Btn("Inspect next seam"))cell=seamIds[(seamIds.IndexOf(cell)+1)%seamIds.Count];
            Title("Compare variations");
            Note("Choose a treatment, then slide to compare. Try an edge or a corner below.");
            string[] names=FromTile?new[]{"Grass","Stone","Foam"}:new[]{"Fine","Rough","Bold"};
            var row=GUILayoutUtility.GetRect(1,79,GUILayout.ExpandWidth(true));
            for(int j=0;j<3;j++)
            {
                float unit=(row.width+4)/3;
                var rect=new Rect(row.x+j*unit,row.y,unit-4,54);
                var tex=Thumb(2000+j,()=>Texture(new Loom(Variation(j),season,light).Tile(Connections.Index(124,0,0,0),frame),D.size));
                if(Thumbnail(rect,tex,names[j],j==variantChoice))variantChoice=j;
                Label(new Rect(rect.x,rect.yMax,rect.width,20),names[j],11,Faint,true,TextAnchor.MiddleCenter);
            }
            var sample=GUILayoutUtility.GetRect(1,134,GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(sample,Back);
            var candidate=Thumb(2100+variantChoice*64+cell,()=>Texture(new Loom(Variation(variantChoice),season,light).Tile(cell,frame),D.size));
            var middle=new Rect(sample.center.x-64,sample.y+3,128,128);
            GUI.DrawTexture(middle,Cel(cell,frame));
            GUI.BeginGroup(new Rect(middle.x,middle.y,128*compareAt,128));
            GUI.DrawTexture(new Rect(0,0,128,128),candidate);GUI.EndGroup();
            EditorGUI.DrawRect(new Rect(middle.x+128*compareAt,middle.y,2,128),Aqua);
            compareAt=GUILayout.HorizontalSlider(compareAt,0,1,Height(20));
            GUILayout.Space(5);
            Note("Variation on the left, current tile on the right. Locked frames and overrides stay in place.");
            Row();if(Btn("Roll again")){roll++;Invalidate();}
            if(Btn("Apply variation")){Checkpoint("Before variation");draft.design=Variation(variantChoice);Invalidate();}End();
            Row();foreach(int mask in new[]{124,28,253})
            {
                int id=Connections.Index(mask,0,0,0);
                if(Btn(PieceName(id).Split('·')[0].Trim()))cell=id;
            }End();
        }
    }
}
