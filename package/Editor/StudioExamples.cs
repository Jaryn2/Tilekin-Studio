using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        // The help strip lives above the scroll view. Its selection and pin are
        // editor state only. Hovering must never edit the design or its undo stack.
        static readonly string[] FirstExample={"Block size","Thickness","Layer","Replace","Patch size","Transition",
            "Random starts","Rain","Feature","Trace alpha","Rule Tile","First layer"};
        readonly Dictionary<string,Texture2D> examples=new Dictionary<string,Texture2D>();
        bool watching,exampleDirty=true,pinned,hideExamples,hasExample;
        int helpPage=-1,helpIndex;
        string helpKey;
        Rect helpViewport;
        Texture2D beforeExample,afterExample;
        Comparison example;
        double exampleStart,exampleNext;
        void ResetExample(int page)
        {
            helpPage=page;helpKey=FirstExample[page];helpIndex=0;
            pinned=false;exampleDirty=true;
        }
        void ReleaseExamples()
        {
            foreach(var icon in examples.Values)if(icon)DestroyImmediate(icon);
            examples.Clear();
            if(beforeExample)DestroyImmediate(beforeExample);
            if(afterExample)DestroyImmediate(afterExample);
            example=null;exampleDirty=true;
        }
        void TickExample()
        {
            if(home||classicMode||!advanced||!workshop||!hasExample||paused||example?.motion==null||
                (TabWidth<SplitWidth&&!advancedControls))return;
            double now=EditorApplication.timeSinceStartup;
            if(now>=exampleNext){exampleNext=now+1.0/20;Repaint();}
        }
        Rect ExampleArea(float x,ref float top,float width,float bottom)
        {
            hasExample=false;
            if(!workshop)return default;
            if(helpPage!=workPage||helpKey==null)ResetExample(workPage);
            // At short dock heights, devote the space to usable controls.
            if(bottom-top<195)
            {
                helpViewport=new Rect(x,top,width,bottom-top-8);
                return default;
            }
            if(sidebarVisible)
            {
                GUI.DrawTexture(new Rect(x+3,top+2,20,20),Glyph(workPage));
                Label(new Rect(x+31,top,width-182,25),Pages[workPage],15,Chalk,true);
            }
            else Label(new Rect(x,top,width-152,25),"Setting preview",13,Faint,true);
            if(TabWidth<SplitWidth&&KeyButton(new Rect(x+width-145,top,59,25),paused?"Play":"Pause",paused,"Toggle preview animation",null,11))paused=!paused;
            if(KeyButton(new Rect(x+width-81,top,81,25),hideExamples?"Show tips":"Hide tips",false,"Toggle the setting preview",null,11))
            {
                hideExamples=!hideExamples;
                if(hideExamples)pinned=false;
            }
            float available=bottom-top-40;
            float h=hideExamples||available<155?0:available<260?64:width<397?96:92;
            helpViewport=new Rect(x,top+32+(h>0?h+6:0),width,available-(h>0?h+6:0));
            hasExample=h>0;
            top+=32;
            return new Rect(x,top,width,h);
        }
        void SelectExample(string key,int index=0)
        {
            if(helpKey==key&&helpIndex==index)return;
            helpKey=key;helpIndex=index;exampleDirty=true;Repaint();
        }
        void ExampleAction(string key,Rect rect)
        {
            if(!watching||!workshop||pinned||GUIUtility.hotControl!=0||Event.current.type!=EventType.Repaint)return;
            var point=Event.current.mousePosition;
            if(!rect.Contains(point)||!InsideInspector(point))return;
            switch(key)
            {
                case "Invert mask": case "Expand": case "Shrink": case "Draw stencil": case "Apply canvas":
                case "Mirror X": case "Mirror Y": case "Rotate": case "Cut painted pixels": case "Link canvas":
                case "Lock ink here": case "Lock on all": case "Invert motion mask": case "Draw motion mask":
                case "Coastal starter":case "Rare details": case "Reverse": case "Equal":case "Add adjustment":
                    SelectExample(key);break;
            }
        }
        void ProfileExample(int clicked,string[] names)
        {
            foreach(var name in names)TrackSetting(name,GUILayoutUtility.GetLastRect());
            if(pinned)return;
            if(clicked>=0) SelectExample(names[clicked]);
            if(Event.current.type!=EventType.Repaint || GUIUtility.hotControl!=0)return;
            var r=GUILayoutUtility.GetLastRect();var pos=Event.current.mousePosition;
            if(!r.Contains(pos)||!InsideInspector(pos))return;
            int k=(int)((pos.x-r.x)*3/r.width)+3*(int)((pos.y-r.y)*2/r.height);
            if(k<names.Length)SelectExample(names[k]);
        }
        bool InsideInspector(Vector2 point)
        {
            // Mouse coordinates inside BeginScrollView include the vertical offset.
            return point.y>=rightScroll.y && point.y<rightScroll.y+helpViewport.height &&
                point.x>=0 && point.x<helpViewport.width-17;
        }
        T Explain<T>(string key,T previous,T value,int index=0)
        {
            if(!watching||!workshop)return value;
            if(!EqualityComparer<T>.Default.Equals(previous,value))
            {
                RememberSetting(key);
                if(!pinned)SelectExample(key,index);
            }
            var r=GUILayoutUtility.GetLastRect();
            TrackSetting(key,r);
            if(index==0)GuideSetting(key,r,!EqualityComparer<T>.Default.Equals(previous,value));
            if(reveal&&targetSetting==key&&revealAt==r.y)SelectExample(key,index);
            var icon=new Rect(3,r.y+(r.height-21)*.5f,21,21);
            var e=Event.current;
            bool selected=hasExample&&key==helpKey&&index==helpIndex;
            bool wasChanged=GUI.changed;
            if(Activate(icon,"Pin or unpin "+key))
            {
                GUI.changed=wasChanged;
                pinned=!(selected&&pinned);
                hideExamples=false;SelectExample(key,index);Repaint();
            }
            if(e.type!=EventType.Repaint||r.yMax<rightScroll.y||r.y>rightScroll.y+helpViewport.height)return value;
            var row=Rect.MinMaxRect(2,r.y,r.xMax,r.yMax);
            if((!WorkshopTour||lessonDone)&&!reveal&&highlightUntil<EditorApplication.timeSinceStartup&&hasExample&&!pinned&&GUIUtility.hotControl==0&&row.Contains(e.mousePosition)&&InsideInspector(e.mousePosition))
                SelectExample(key,index);
            string id=workPage+"/"+key+(key=="Fill"?index.ToString():"");
            if(!examples.TryGetValue(id,out var thumb)||!thumb)
            {
                var sample=Illustrate(workPage,key,index,true);
                int[] pixels=sample.right;
                if(workPage==1&&sample.left.Length==pixels.Length&&sample.motion==null)
                {
                    // Color the affected pixels in the small icon so similar
                    // ledge silhouettes can be distinguished at a glance.
                    pixels=(int[])pixels.Clone();
                    for(int i=0;i<pixels.Length;i++)
                        if(pixels[i]!=sample.left[i])pixels[i]=pixels[i]<0?Pink:Lemon;
                        else if(pixels[i]>=0)pixels[i]=Palette.Mix(pixels[i],Deep,.45f);
                }
                thumb=examples[id]=Texture(pixels,sample.Side);
            }
            EditorGUIUtility.AddCursorRect(icon,MouseCursor.Link);
            PaintBox(icon,Back,selected?(pinned?Honey:Aqua):Rule);
            GUI.DrawTexture(new Rect(icon.x+1,icon.y+1,19,19),thumb);
            if(selected)EditorGUI.DrawRect(new Rect(icon.x-3,icon.y,2,21),pinned?Honey:Aqua);
            if(icon.Contains(e.mousePosition))hoverMessage=selected&&pinned?"Click to follow the pointer":"Click to pin this example";

            return value;
        }
        // Reuse the two zoomed textures. Motion is drawn on a small pixel grid
        // and never causes a second sheet or scene preview to be regenerated.
        static void WriteExample(ref Texture2D texture,int[] pixels)
        {
            int n=(int)Math.Sqrt(pixels.Length);
            if(!texture||texture.width!=n)
            {
                if(texture)DestroyImmediate(texture);
                texture=Texture(pixels,n);return;
            }
            var data=new Color32[pixels.Length];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)data[(n-1-y)*n+x]=ColorOf(pixels[y*n+x]);
            texture.SetPixels32(data);texture.Apply(false);
        }
        void DrawExample(Rect r)
        {
            bool small=r.height<80;
            var pin=new Rect(r.xMax-58,r.y+4,51,24);
            EditorGUI.DrawRect(r,Back);
            if(KeyButton(pin,pinned?"Unpin":"Pin",pinned,"Keep this preview while you adjust other settings",null,11))
            {pinned=!pinned;Repaint();}
            if(Activate(new Rect(r.x,r.y,small?116:142,r.height),"Compare setting examples"))NavigateDesk(WorkshopDesk);
            if(Event.current.type!=EventType.Repaint)return;
            double now=EditorApplication.timeSinceStartup;
            if(exampleDirty||example==null||!beforeExample||!afterExample)
            {
                example=Illustrate(workPage,helpKey,helpIndex,false);
                exampleDirty=false;exampleStart=now;
                WriteExample(ref beforeExample,example.left);
                WriteExample(ref afterExample,example.right);
            }
            if(example.motion!=null&&!paused&&!reduceMotion)
            {
                WriteExample(ref afterExample,example.motion(now-exampleStart));
                if(example.reference!=null)WriteExample(ref beforeExample,example.reference(now-exampleStart));
            }
            float n=small?40:r.width<397?52:62;
            void Tile(float x,Texture2D tex,string caption,Color tint)
            {
                var slot=new Rect(x,r.y+6,n,n);
                PaintBox(slot,Panel,tint);GUI.DrawTexture(new Rect(x+1,slot.y+1,n-2,n-2),tex);
                Label(new Rect(x-5,slot.yMax,n+10,17),caption,10,tint,true,TextAnchor.MiddleCenter);
            }
            Tile(r.x+8,beforeExample,example.a,Faint);
            Tile(r.x+n+24,afterExample,example.b,Aqua);
            Label(new Rect(r.x+n+8,r.y+6,16,n),"›",16,Honey,true,TextAnchor.MiddleCenter);
            float left=r.x+2*n+42,w=r.xMax-left-8;
            string title=helpKey+(helpKey=="Fill"||helpKey=="Grade"?" "+(helpIndex+1):"");
            Label(new Rect(left,r.y+5,w-53,21),title,small?11:13,pinned?Honey:Aqua,true);
            var style=Font(small?11:12,Chalk,false,TextAnchor.UpperLeft);style.wordWrap=true;
            var hint=new GUIContent(ExampleTip(workPage,helpKey));
            if(style.CalcHeight(hint,w)>r.height-30)style.fontSize=small?10:11;
            GUI.Label(new Rect(left,r.y+29,w,r.height-30),hint,style);
            if(!small&&r.width>=397&&style.CalcHeight(new GUIContent(ExampleTip(workPage,helpKey)),w)<=r.height-50)
                Label(new Rect(left,r.yMax-23,w,18),pinned?"Pinned   •   Click Unpin to follow settings":"Hover a setting   •   Click its tile to pin",10,Faint);
        }
    }
}
