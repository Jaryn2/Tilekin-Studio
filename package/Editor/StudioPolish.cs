using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        struct Feedback { public float level,target; public double at; }
        readonly Dictionary<(int,int,int),Feedback> highlights=new Dictionary<(int,int,int),Feedback>();
        internal void StudioFace(Rect rect,bool selected,bool hover,bool pressed,Color? tint=null)
        {
            ControlFace(rect,selected,hover,pressed,tint);
            if(reduceMotion||pressed||Event.current.type!=EventType.Repaint||!GUI.enabled)return;
            var pos=GUIUtility.GUIToScreenPoint(rect.position);
            var id=(desk,(int)pos.x,(int)pos.y);
            float target=selected?1:hover?.58f:0;
            double now=EditorApplication.timeSinceStartup;
            if(!highlights.TryGetValue(id,out var f))
            {
                if(target==0)return;
                f=new Feedback{level=selected?1:0,target=target,at=now};
            }
            if(f.target!=target){f.target=target;f.at=now;}
            float progress=Mathf.Clamp01((float)(now-f.at)/.14f);
            f.level=Mathf.Lerp(f.level,target,1-Mathf.Pow(1-progress,3));
            if(progress<1)Repaint();
            if(f.level==0&&target==0)highlights.Remove(id);
            else
            {
                if(highlights.Count>512)highlights.Clear();
                highlights[id]=f;
                var wash=Aqua;wash.a=f.level*.065f;
                EditorGUI.DrawRect(new Rect(rect.x+1,rect.y+1,rect.width-2,rect.height-2),wash);
            }
        }
        string DraftStatus=>saveNotice??(unsavedCanvas?"Unapplied pixels  ·  Apply in Pixels before exporting":
            saveAt>0?"Saving draft…":"Draft saved locally");
        double previewAt,refreshAt;
        void TickPolish()
        {
            if(EditorApplication.timeSinceStartup<refreshAt)return;
            refreshAt=EditorApplication.timeSinceStartup+.08;
            if(!reduceMotion&&(desk==CompareDesk&&cycleLight||desk==WorkshopDesk&&animateExample||tab==3&&onion&&pulseGhosts))Repaint();
            if(pixelWindow&&focusedWindow==this)pixelWindow.Repaint();
        }
        // Keep the frame being displayed. Variable playback may need any source
        // sheet on the next tick, so it owns its own buffer policy.
        void LimitFrames()
        {
            if(sheets==null||sheets.Length<3)return;
            int budget=performance==0?2:performance==1?6:12;
            for(int i=0;i<sheets.Length;i++)
            {
                if((frame-i+sheets.Length)%sheets.Length<budget)continue;
                DisposeTexture(ref sheets[i]);DisposeTexture(ref maps[i]);
                if(varied==null&&D.syncStart)rawFrames[i]=null;
            }
        }
        void ReleasePreviews()
        {
            ClearThumbs();ClearMiniatures();FreeCards();FreeCompare();ReleaseExamples();
            foreach(var t in tiles.Values)if(t)DestroyImmediate(t);
            tiles.Clear();Release();Invalidate();ShowNotification(new GUIContent("Preview cache cleared"));
        }
        void SliderHelp(string name,Rect r,int low,int high)
        {
            if(!advanced||desk>=0||!r.Contains(Event.current.mousePosition))return;
            string tip=name switch {
                "Block size"=>"Try 2–3 px to keep edges readable.",
                "Mix %"=>"Start at 20–40% to preserve the base.",
                "Thickness"=>"Try half the tile height for roots.",
                "Speed"=>"Try 6–10 FPS for water.",
                "Outline"=>"Start with 1–2 px.",
                "Opacity"=>"Try 30–60% for a soft overlay.",
                "Rise %"=>"Try 25–50% for walkable slopes.",
                "Speed variation"=>"Try 5–10% for subtle variation.",
                "Hue"=>"Try a small shift of 10–20 degrees.",
                _=>name+"   "+low+" to "+high
            };
            hoverMessage=tip+"   ·   Double-click label to reset";
        }
    }
}
