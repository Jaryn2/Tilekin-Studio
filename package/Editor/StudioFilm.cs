using System;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEditor;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        int grabbed=-1,durationSlot=-1,originalHold;
        float dragX,playRate=1;
        bool motionPatch=true;
        void MoveFrame(int from,int to,int add=0)
        {
            if(!ConfirmCanvas())return;
            var list=Enumerable.Range(0,D.Frames).ToList();
            if(add==1)list.Insert(to,from);
            else if(add==2)list.Insert(to,-1);
            else{list.RemoveAt(from);if(add==0)list.Insert(to,from);}
            Undo.RegisterCompleteObjectUndo(draft,"Edit timeline");
            StudioEditing.Remap(D,list.ToArray());frame=Mathf.Clamp(to,0,D.Frames-1);
            paused=true;ResetDrawing();canvas=null;Invalidate();QueueSave();Repaint();if(Event.current!=null)GUIUtility.ExitGUI();
        }
        void Film(Rect r)
        {
            StageCaption(r,"Frame "+(frame+1)+"   /   "+D.Frames+"     ·     "+PieceName(cell),"Drag a thumbnail to move it. Drag the bar to change its hold.");
            float side=Mathf.Max(36,Mathf.Min(r.width,r.height-186));
            var preview=new Rect(r.center.x-side/2,r.y+46,side,side);
            Checker(preview);
            if(motionPatch)
            {
                float step=side/4;
                double elapsed=EditorApplication.timeSinceStartup-epoch;
                for(int y=0;y<4;y++)for(int x=0;x<4;x++)
                {
                    int offset=D.syncStart?0:MotionCells.Offset(x,y,0,D.seed,times.Length);
                    int t=paused?tick:(int)(elapsed*playRate*MotionCells.Rate(D.fps,D.speedVariation,x,y,0,D.seed));
                    GUI.DrawTexture(new Rect(preview.x+x*step,preview.y+y*step,step,step),Cel(cell,times[(t+offset)%times.Length]));
                }
            }
            else GUI.DrawTexture(preview,Cel(cell,frame));
            var strip=new Rect(r.x,r.yMax-128,r.width,128);
            deskScroll=GUI.BeginScrollView(strip,deskScroll,new Rect(0,0,84*D.Frames,107));
            var e=Event.current;
            for(int i=0;i<D.Frames;i++)
            {
                var thumb=new Rect(i*84,0,78,78);
                var bar=new Rect(thumb.x,80,78,24);
                PaintBox(thumb,Back,i==frame?Aqua:Rule);
                GUI.DrawTexture(new Rect(thumb.x+6,5,66,66),Cel(cell,i));
                EditorGUI.DrawRect(new Rect(thumb.x+1,1,22,18),Panel);
                Label(new Rect(thumb.x+1,1,22,18),(i+1).ToString(),11,Chalk,true,TextAnchor.MiddleCenter);
                PaintBox(bar,Back,Rule);
                EditorGUI.DrawRect(new Rect(bar.x+1,bar.y+1,76*D.holds[i]/8f,22),Selected);
                Label(bar,D.holds[i]+(D.holds[i]==1?" tick":" ticks"),11,Chalk,true,TextAnchor.MiddleCenter);
                EditorGUIUtility.AddCursorRect(bar,MouseCursor.ResizeHorizontal);
                EditorGUIUtility.AddCursorRect(thumb,MouseCursor.Pan);
                if(e.type==EventType.MouseDown&&e.button==0)
                {
                    if(thumb.Contains(e.mousePosition)){frame=grabbed=i;paused=true;e.Use();Repaint();}
                    else if(bar.Contains(e.mousePosition)){durationSlot=i;dragX=e.mousePosition.x;originalHold=D.holds[i];e.Use();}
                }
                if(grabbed>=0&&thumb.Contains(e.mousePosition))Border(thumb,Honey,2);
            }
            if(e.type==EventType.MouseDrag&&durationSlot>=0)
            {D.holds[durationSlot]=Mathf.Clamp(originalHold+Mathf.RoundToInt((e.mousePosition.x-dragX)/9),1,8);GUI.changed=true;e.Use();}
            int from=grabbed,target=-1;
            if(e.rawType==EventType.MouseUp)
            {
                if(grabbed>=0&&new Rect(0,0,84*D.Frames,80).Contains(e.mousePosition))target=(int)e.mousePosition.x/84;
                durationSlot=grabbed=-1;
            }
            GUI.EndScrollView();
            if(target>=0&&target!=from)MoveFrame(from,target);
        }
        void FilmOptions()
        {
            Title("Playback");
            Note("Tile "+cell+"  ·  "+PieceName(cell)+"     "+(D.Timeline().Length/(float)D.fps).ToString("0.00")+" s per cycle");
            Row();if(Btn(paused?"Play":"Pause"))
            {
                paused=!paused;epoch=EditorApplication.timeSinceStartup;
                if(!paused&&D.Frames>1){LessonAction(WatchLoop);if(lesson==WatchLoop)deskControls=false;}
            }
            if(lesson==WatchLoop&&D.Frames>1)Spotlight(WatchLoop,GUILayoutUtility.GetLastRect());
            if(Btn("Edit frame"))EditCel(cell,frame);End();
            cell=Slide("Tile",cell,0,63);
            if(D.Frames>1&&Btn("Find a moving tile"))
            {
                var changes=new int[64];var first=loom.Sheet(0);
                for(int i=1;i<D.Frames;i++)MotionCells.Compare(first,loom.Sheet(i),D.size,changes);
                int[] moving=MotionCells.Moving(changes).Where(k=>D.HasBackground||k<56).ToArray();
                if(moving.Length==0)ShowNotification(new GUIContent("No changing pixels. Try Motion effects."));
                else {cell=moving[(Array.IndexOf(moving,cell)+1)%moving.Length];LessonAction(FindMotion);}
            }
            if(lesson==FindMotion&&D.Frames>1)Spotlight(FindMotion,GUILayoutUtility.GetLastRect());
            motionPatch=Toggle("4 × 4 timing test",motionPatch);
            bool animate=Toggle("Animate",D.animate);
            if(animate&&!D.animate)LessonAction(EnableMotion);
            D.animate=animate;
            if(TimelineTour&&(lesson==EnableMotion||!animate))Spotlight(lesson,GUILayoutUtility.GetLastRect());
            int fps=Slide("Export FPS",D.fps,1,16);
            if(animate&&fps!=D.fps)LessonAction(LoopFPS);
            D.fps=fps;
            if(lesson==LoopFPS&&animate)Spotlight(LoopFPS,GUILayoutUtility.GetLastRect());
            playRate=EditorGUILayout.Slider("Preview speed",playRate,.25f,2);
            D.pingPong=Toggle("Ping-pong",D.pingPong);
            AnimationTiming();
            Title("Frame "+(frame+1));
            int hold=Slide("Hold in ticks",D.holds[frame],1,8);
            if(animate&&hold!=D.holds[frame]&&hold>1)LessonAction(FrameHold);
            D.holds[frame]=hold;
            if(lesson==FrameHold&&animate)Spotlight(FrameHold,GUILayoutUtility.GetLastRect());
            Row();
            using(new EditorGUI.DisabledScope(!D.animate||D.Frames>=16))
            {
                if(Btn("Duplicate"))MoveFrame(frame,frame+1,1);
                if(Btn("Insert blank"))MoveFrame(frame,frame+1,2);
            }
            using(new EditorGUI.DisabledScope(D.Frames<=1))if(Btn("Delete"))MoveFrame(frame,frame,3);
            End();
            Note(D.animate?"A blank frame clears unlocked tiles. Use Edit frame to draw a new cel.":"Enable Animate to insert or duplicate frames.");
            if(Btn("Export selected tile as GIF",Height(30)))Run(()=>{
                var path=EditorUtility.SaveFilePanel("Export animated tile","",SafeName(D.title)+"-"+cell,"gif");
                if(path.Length>0)File.WriteAllBytes(path,TileGif.Encode(D,cell));
            });
            if(Btn("Reset generated timing")&&EditorUtility.DisplayDialog("Use generated order?","Frame holds and manual edits stay in their slots. Procedural motion and source images return to their original order.","Reset","Cancel"))
            {D.order=Array.Empty<int>();D.sourceFrames=0;Invalidate();}
            if(Btn("Motion effects")){BackToDesign();GoTab(2);GUIUtility.ExitGUI();}
        }
    }
}
