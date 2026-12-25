using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Tilekin.Editor.TilesetExport;
namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        [SerializeField] DrawingStack drawing=new DrawingStack();
        [SerializeField] Stroke stroke;
        int secondInk=0x4186d6,bend=55,tolerance;
        bool perfect=true,compareCanvas;
        bool[] region;
        int[] strokeStart;
        Vector2Int penultimate;
        Texture2D guideImage,originalImage;
        float guideAlpha=.4f,splitImage=.5f;
        void ReleaseDrawing(){DisposeTexture(ref guideImage);DisposeTexture(ref originalImage);}
        void ResetDrawing()
        {
            drawing=new DrawingStack();region=null;strokeStart=null;compareCanvas=false;
            DisposeTexture(ref originalImage);
        }
        Bitmap Composite()=>drawing.Flatten(canvas);
        Texture2D StrokeGlyph(int k)
        {
            int key=34000+k;if(tiles.TryGetValue(key,out var tex)&&tex)return tex;
            var b=PixelTools.Blank(16);
            if(k==0)return ToolIcon(0);
            if(k>=8)
            {
                PixelTools.Dab(b,5,6,0x89eaca,6,false,false,false);
                PixelTools.Dab(b,11,11,k==8?0x758797:0x89eaca,4,false,false,false);
                for(int i=0;i<8;i++)b.pixels[(14-i)+(2+i)*16]=0xffdf8a;
            }
            else PixelStrokes.Draw((Stroke)k,2,k==1?13:3,13,k==1?2:13,66,0x85ebd4,0xffbf67,(x,y,c)=>PixelTools.Dab(b,x,y,c,1,false,false,false));
            return tiles[key]=Texture(b.pixels,16);
        }
        void DrawingOptions()
        {
            Title("Drawing tools");
            var mode=(Stroke)EditorGUILayout.EnumPopup("Pencil stroke",stroke);
            var choices=GUILayoutUtility.GetRect(1,29,GUILayout.ExpandWidth(true));
            float unit=choices.width/10;
            for(int k=0;k<10;k++)
            {
                var button=new Rect(choices.x+unit*k,choices.y,unit-2,27);
                if(KeyButton(button,"",stroke==(Stroke)k&&tool==Tool.Pencil,((Stroke)k).ToString())){tool=Tool.Pencil;mode=(Stroke)k;}
                GUI.DrawTexture(new Rect(button.center.x-10,button.center.y-10,20,20),StrokeGlyph(k));
            }
            if(stroke!=mode){stroke=mode;tool=Tool.Pencil;selected=false;}
            if(stroke==Stroke.Freehand)perfect=Toggle("Pixel perfect",perfect);
            if(stroke==Stroke.Curve)bend=Slide("Bend",bend,-150,150);
            if(stroke==Stroke.Dither||stroke==Stroke.Gradient)secondInk=InkField("End color",secondInk);
            if(stroke==Stroke.Wand||stroke==Stroke.SameColor)
            {
                tolerance=Slide("Tolerance",tolerance,0,100);
                Note("Click an ink to select. Choose a different stroke to draw inside the selection.");
            }
            if(region!=null)
            {
                Row();if(Btn("Invert selection"))for(int i=0;i<region.Length;i++)region[i]=!region[i];
                if(Btn("Deselect"))region=null;End();
            }
            if(Section("Drawing layers",false))
            {
                var layers=drawing.layers;
                for(int i=layers.Count-1;i>=0;i--)
                {
                    Row();
                    if(Btn((i==drawing.active?"●  ":"")+"Layer "+(i+1),Width(86)))
                    {
                        layers[drawing.active]=canvas;drawing.active=i;canvas=layers[i];paintDirty=true;region=null;
                    }
                    int alpha=EditorGUILayout.IntSlider(drawing.opacity[i],0,100);
                    if(alpha!=drawing.opacity[i]){drawing.opacity[i]=alpha;unsavedCanvas=paintDirty=true;}
                    End();
                }
                Row();
                using(new EditorGUI.DisabledScope(layers.Count>=12))
                if(Btn("Add layer"))
                {
                    if(layers.Count==0){layers.Add(canvas);drawing.opacity.Add(100);}else layers[drawing.active]=canvas;
                    drawing.active=layers.Count;canvas=PixelTools.Blank(canvas.size);layers.Add(canvas);drawing.opacity.Add(100);
                    unsavedCanvas=paintDirty=true;region=null;
                }
                if(layers.Count>0&&Btn("Merge layers"))
                {canvas=Composite();ResetDrawing();unsavedCanvas=paintDirty=true;}
                End();
                Note("Local layers stay in the draft. Apply pixels combines them into one cel.");
            }
            if(Section("Reference and comparison",false))
            {
                if(Btn("Load reference PNG"))Run(()=>{
                    var b=ReadPng(false);if(b==null)return;
                    DisposeTexture(ref guideImage);guideImage=Texture(b.pixels,b.size);
                    foreach(int c in SingleTile.PaletteOf(b))RememberInk(c);
                });
                if(guideImage)
                {
                    guideAlpha=EditorGUILayout.Slider("Overlay opacity",guideAlpha,0,1);
                    if(Btn("Remove reference"))DisposeTexture(ref guideImage);
                }
                if(originalImage)compareCanvas=Toggle("Before and after",compareCanvas);
                if(compareCanvas)splitImage=EditorGUILayout.Slider("Split",splitImage,0,1);
                Note("Loading a reference adds six sampled colors to Recent inks. Overlays stay out of exports.");
            }
        }
        void DrawingGuides(Rect r)
        {
            if(guideImage){var old=GUI.color;GUI.color=new Color(1,1,1,guideAlpha);GUI.DrawTexture(r,guideImage);GUI.color=old;}
            if(compareCanvas&&originalImage)
            {
                var left=new Rect(r.x,r.y,r.width*splitImage,r.height);
                EditorGUI.DrawRect(left,Back);
                GUI.DrawTextureWithTexCoords(left,originalImage,new Rect(0,0,splitImage,1));
                EditorGUI.DrawRect(new Rect(left.xMax,r.y,2,r.height),Honey);
            }
            if(region==null||region.Length!=canvas.pixels.Length||Event.current.type!=EventType.Repaint)return;
            float u=r.width/canvas.size;
            for(int i=0;i<region.Length;i++)if(region[i])EditorGUI.DrawRect(new Rect(r.x+i%canvas.size*u,r.y+i/canvas.size*u,u,u),new Color(.25f,.75f,1,.32f));
        }
        void DrawStroke(Vector2Int pos,Bitmap stamp)
        {
            int n=canvas.size;
            var mode=tool==Tool.Pencil?stroke:Stroke.Freehand;
            bool shape=mode!=Stroke.Freehand;
            if(shape)Array.Copy(strokeStart,canvas.pixels,n*n);
            var from=shape?anchor:previous;
            bool prune=!shape&&perfect&&tool==Tool.Pencil&&brushSize==1&&!mx&&!my&&!radial&&
                (previous-penultimate).sqrMagnitude==1&&(pos-previous).sqrMagnitude==1&&(pos-penultimate).sqrMagnitude==2;
            void Paint(int x,int y,int c)
            {
                for(int i=0;i<(radial?4:1);i++)
                {
                    PixelTools.Dab(canvas,x,y,c,mode==Stroke.Dither||mode==Stroke.Gradient?1:brushSize,wrap,mx,my,stamp);
                    (x,y)=(n-1-y,x);
                }
            }
            PixelStrokes.Draw(mode,from.x,from.y,pos.x,pos.y,bend,tool==Tool.Erase?-1:color,secondInk,Paint);
            if(prune){int at=previous.x+previous.y*n;canvas.pixels[at]=strokeStart[at];}
            if(previous!=pos)penultimate=previous;
        }
    }
}
