using System;
using UnityEngine;
using UnityEditor;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    internal sealed class FloatingCanvas : EditorWindow
    {
        internal StudioWindow source;
        void OnGUI()
        {
            if(!source){EditorGUILayout.HelpBox("Open Tilekin Studio to resume drawing.",MessageType.Info);return;}
            source.FloatingPixels(position.size);
        }
    }

    public sealed partial class StudioWindow
    {
        FloatingCanvas pixelWindow;
        Vector2 floatingScroll;
        bool pulseGhosts;
        int vision;
        static readonly string[] VisionModes={"Original","Grayscale","Red weakness","Green weakness","Blue weakness"};
        void DetachPixels()
        {
            if(!pixelWindow)
            {
                pixelWindow=CreateInstance<FloatingCanvas>();pixelWindow.source=this;
                pixelWindow.titleContent=new GUIContent("Tilekin Pixels");pixelWindow.minSize=new Vector2(348,350);
                pixelWindow.wantsMouseMove=true;pixelWindow.Show();
            }
            pixelWindow.Focus();advancedControls=true;
        }
        void ClosePixels(){if(pixelWindow)pixelWindow.Close();}
        internal void FloatingPixels(Vector2 size)
        {
            if(home||classicMode||!advanced||tab!=3||desk>=0)
            {
                EditorGUILayout.HelpBox("Open Pixels in Advanced to edit the current tile.",MessageType.Info);
                if(GUILayout.Button("Open Pixels")){BackToDesign();ResumeAdvanced();GoTab(3);Repaint();}
                return;
            }
            Shortcuts();
            var input=Event.current.rawType;
            if(input==EventType.MouseDown||input==EventType.MouseDrag||input==EventType.KeyDown)
            {Undo.RecordObject(draft,"Edit tile");Undo.RecordObject(this,"Edit pixels");}
            var old=centerScroll;centerScroll=floatingScroll;
            try{PixelPane(size.x,size.y);}
            finally{floatingScroll=centerScroll;centerScroll=old;}
            if(input==EventType.MouseUp||input==EventType.KeyDown||input==EventType.MouseDrag){QueueSave();Repaint();}
        }
        static int VisionPixel(int c,int mode)
        {
            if(mode==0||c<0)return c;
            int r=c>>16&255,g=c>>8&255,b=c&255;
            int Blend(int a,int d,int t)=>(a*t+d*(100-t))/100;
            int l=(r*21+g*72+b*7)/100;
            return mode switch {
                1=>l*0x10101,
                2=>Blend(r,g,57)<<16|Blend(r,g,56)<<8|Blend(b,g,76),
                3=>Blend(r,g,63)<<16|Blend(r,g,70)<<8|Blend(b,g,70),
                _=>Blend(r,g,95)<<16|Blend(g,b,43)<<8|Blend(b,g,48)
            };
        }
        int[] DisplayPixels()
        {
            var pixels=Composite().pixels;
            return vision==0?pixels:Array.ConvertAll(pixels,c=>VisionPixel(c,vision));
        }
        void NudgeSelection(int dx,int dy)
        {
            int l=Math.Min(start.x,end.x),t=Math.Min(start.y,end.y),r=Math.Max(start.x,end.x),b=Math.Max(start.y,end.y);
            if(l+dx<0||t+dy<0||r+dx>=canvas.size||b+dy>=canvas.size)return;
            PixelTools.Move(canvas,l,t,r,b,dx,dy,false);
            start+=new Vector2Int(dx,dy);end+=new Vector2Int(dx,dy);
            paintDirty=unsavedCanvas=true;QueueSave();Repaint();
        }
        void PixelExtras()
        {
            if(Btn("Detach canvas"))DetachPixels();
            int next=Choose("Color preview",vision,VisionModes);
            if(next!=vision){vision=next;paintDirty=true;Repaint();}
            if(vision!=0)Note("Approximate color check. Picks and exports use the original colors.");
            if(selected)
            {
                Title("Move selection one pixel");
                Row();if(Btn("Left"))NudgeSelection(-1,0);if(Btn("Up"))NudgeSelection(0,-1);
                if(Btn("Down"))NudgeSelection(0,1);if(Btn("Right"))NudgeSelection(1,0);End();
            }
        }
        void MirrorGuides(Rect r)
        {
            if(mx||radial)EditorGUI.DrawRect(new Rect(r.center.x-1,r.y,2,r.height),Honey);
            if(my||radial)EditorGUI.DrawRect(new Rect(r.x,r.center.y-1,r.width,2),Honey);
        }
    }
}
