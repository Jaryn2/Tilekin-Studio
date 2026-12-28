using System;
using UnityEditor;
using UnityEngine;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        // Original pixel glyphs, at integer scales. Use the window's thumbnail
        // cache so closing the editor releases every generated texture.
        const int Sprout=12,Pen=13,FolderGlyph=14,Lens=15,Book=16,ClockGlyph=17,
            StackGlyph=18,LayoutGlyph=19,GridGlyph=20;
        Texture2D Glyph(int id)
        {
            int key=63000+id;
            if(tiles.TryGetValue(key,out var tex)&&tex)return tex;
            var art=new int[144];Array.Fill(art,-1);
            const int leaf=0x88dc76,light=0xc8ef86,soil=0xb4744b,sand=0xf8bd76,
                shade=0x73455a,sea=0x47b7cb,ice=0x9bece1,lilac=0xb8a2ff,violet=0x785da3,
                gold=0xffc967,rose=0xf68787,paper=0xf1efdb,navy=0x203346;
            void Box(int x,int y,int w,int h,int c)
            {
                for(int j=y;j<y+h;j++)for(int i=x;i<x+w;i++)art[j*12+i]=c;
            }
            void Dot(int x,int y,int c)=>art[y*12+x]=c;
            void Block(int x,int y,int w,int h)
            {
                Box(x,y,w,h,shade);Box(x,y,w-1,h-1,soil);
                Box(x,y,w,2,leaf);Box(x,y,w,1,light);
                Dot(x+1,y+2,leaf);Dot(x+w-2,y+3,sand);
            }
            switch(id)
            {
                case 31:
                    Block(0,1,5,5); Block(7,6,5,5);
                    Box(3,7,2,2,ice); Box(5,7,2,2,sea);
                    Box(5,3,2,2,gold);Box(7,3,2,2,sand);break;
                case 0: Block(1,2,10,9);Box(4,4,3,1,leaf);Dot(3,8,sand);Dot(5,6,shade);break;
                case 1: Block(1,7,4,4);Block(5,4,3,7);Block(8,1,3,10);break;
                case 2: Box(5,5,1,6,leaf);Box(3,8,2,1,leaf);Box(6,7,3,1,light);
                    Box(4,1,3,6,rose);Box(2,3,7,2,rose);Box(4,3,3,2,gold);break;
                case 3: Box(2,1,7,2,rose);Box(2,4,9,2,gold);Box(2,7,7,2,ice);Box(2,10,5,1,lilac);break;
                case 4: case GridGlyph:
                    for(int i=0;i<4;i++)Box(1+i%2*5,1+i/2*5,4,4,id==4?new[]{ice,gold,lilac,rose}[i]:ice);
                    break;
                case 5: Block(0,2,6,9);Box(5,2,7,9,sea);Box(5,2,7,2,ice);Box(4,5,2,2,paper);Box(7,7,3,1,ice);break;
                case 6: for(int i=0;i<5;i++)Box(3+i,1+i,1,10-2*i,ice);Box(8,5,2,2,ice);break;
                case 7: Box(4,1,4,5,paper);Box(2,3,8,4,paper);Box(1,4,10,3,ice);
                    for(int i=0;i<3;i++)Box(2+i*3,8+i%2,1,2,sea);break;
                case 8: case Pen:
                    for(int i=0;i<8;i++){Box(1+i,8-i,3,3,i>=6?rose:gold);Dot(i+1,8-i,paper);}
                    Dot(1,10,navy);Dot(2,9,sand);break;
                case 9: Box(3,1,6,5,lilac);Box(4,2,3,2,paper);Box(1,8,10,2,violet);Box(1,8,10,1,lilac);break;
                case 10: Box(5,1,2,7,ice);for(int i=0;i<3;i++)Box(3+i,5+i,6-i*2,1,ice);
                    Box(1,10,10,1,sea);Box(1,8,1,2,sea);Box(10,8,1,2,sea);break;
                case 11:case FolderGlyph:Box(1,2,4,2,gold);Box(1,4,10,7,soil);Box(1,5,10,5,gold);Box(1,5,10,1,paper);break;
                case Sprout: Block(1,6,10,6);Box(5,3,2,3,leaf);Box(2,1,3,2,light);Box(3,3,2,1,leaf);
                    Box(7,1,3,2,leaf);Box(8,0,3,2,light);Box(7,3,2,1,leaf);Dot(4,10,sand);break;
                case 24: Box(1,2,4,8,sea);Box(7,2,4,8,leaf);Box(5,0,2,12,gold);Box(4,5,4,2,paper);break;
                case 25: for(int i=0;i<3;i++){Box(1,2+i*3,10,1,ice);Box(i==1?7:3,1+i*3,2,3,gold);}break;
                case 26: Box(2,2,8,6,lilac);Box(3,3,6,3,navy);Box(4,4,4,1,ice);Box(3,8,6,2,violet);Box(2,10,3,2,navy);Box(7,10,3,2,navy);Box(5,0,2,2,gold);break;
                case 27: Box(1,1,2,4,soil);Box(9,1,2,4,soil);Box(1,3,10,6,sand);Box(3,6,6,3,paper);Dot(3,5,navy);Dot(8,5,navy);Box(5,6,2,1,navy);Box(3,9,6,2,soil);Box(2,11,3,1,navy);Box(7,11,3,1,navy);break;
                case 23: Box(1,0,10,8,navy);Box(2,1,8,5,gold);Box(3,2,6,3,paper);Box(4,3,1,2,navy);Box(7,3,1,2,navy);Box(2,6,8,4,rose);Box(1,7,2,2,soil);Box(9,7,2,2,soil);Box(2,10,3,2,navy);Box(7,10,3,2,navy);break;
                case 21: Box(1,4,10,5,lilac);Box(0,6,3,4,violet);Box(9,6,3,4,violet);Box(2,5,3,1,navy);Box(3,4,1,3,navy);Dot(7,6,gold);Dot(9,5,rose);break;
                case 22: Box(1,2,10,8,sand);Box(2,3,8,6,sea);Box(7,4,2,2,gold);Block(2,6,5,3);break;
                case Lens: Box(2,1,5,1,ice);Box(2,7,5,1,ice);Box(1,2,1,5,ice);Box(7,2,1,5,ice);
                    for(int i=0;i<4;i++)Box(6+i,6+i,2,2,ice);break;
                case Book:Box(1,1,9,10,violet);Box(3,1,7,8,lilac);Box(3,9,7,1,paper);Box(5,3,4,1,paper);break;
                case ClockGlyph: Box(1,3,10,6,ice);Box(3,1,6,10,ice);Box(5,3,1,4,navy);Box(6,6,2,1,navy);break;
                case StackGlyph:for(int i=0;i<3;i++)Box(1,2+i*3,10,2,i==0?ice:i==1?sea:violet);break;
                case LayoutGlyph:Box(1,2,10,8,ice);Box(2,3,3,6,navy);Box(6,3,4,6,navy);break;
                default:Box(2,2,8,8,ice);break;
            }
            return tiles[key]=Texture(art,12);
        }

        // Square corners on one-pixel strokes keep the artwork and its tools aligned.
        internal static void ControlFace(Rect r,bool selected,bool hover,bool pressed,Color? tint=null)
        {
            if(Event.current.type!=EventType.Repaint)return;
            Color fill=selected?Selected:tint??Card;
            if(!GUI.enabled)fill=Panel;
            else if(pressed)fill=Color.Lerp(fill,Back,.34f);
            else if(hover)fill=Color.Lerp(fill,Color.white,.075f);
            PaintBox(r,fill,!GUI.enabled?Rule:selected?Aqua:hover?Faint:Rule);
            if(selected)EditorGUI.DrawRect(new Rect(r.x+1,r.yMax-3,r.width-2,2),Aqua);
        }

        // Keyboard focus is distinct from selection. Keep native text fields,
        // sliders and popups in Unity's tab order.
        internal static bool Activate(Rect r,string hint="")
        {
            int id=GUIUtility.GetControlID(0x74696c,FocusType.Keyboard,r);
            var e=Event.current;
            if(GUI.enabled&&e.type==EventType.Repaint&&GUIUtility.keyboardControl==id)
            {
                EditorGUI.DrawRect(new Rect(r.x-1,r.y-1,r.width+2,1),Honey);
                EditorGUI.DrawRect(new Rect(r.x-1,r.yMax,r.width+2,1),Honey);
                EditorGUI.DrawRect(new Rect(r.x-1,r.y,1,r.height),Honey);
                EditorGUI.DrawRect(new Rect(r.xMax,r.y,1,r.height),Honey);
            }
            if(!GUI.enabled)return GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(e.type==EventType.MouseDown&&e.button==0&&r.Contains(e.mousePosition))
            {GUIUtility.keyboardControl=id;EditorGUIUtility.editingTextField=false;}
            if(e.type==EventType.KeyDown&&GUIUtility.keyboardControl==id&&
               (e.keyCode==KeyCode.Space||e.keyCode==KeyCode.Return||e.keyCode==KeyCode.KeypadEnter))
            {e.Use();return true;}
            return GUI.Button(r,new GUIContent("",hint),GUIStyle.none);
        }
        bool NavButton(Rect r,string text,int glyph,bool selected=false,string hint="",bool plain=false)
        {
            bool hover=GUI.enabled&&r.Contains(Event.current.mousePosition);
            bool hit=Activate(r,hint);
            if(hover)
            {
                EditorGUIUtility.AddCursorRect(r,MouseCursor.Link);
                if(!string.IsNullOrEmpty(hint))hoverMessage=hint;
            }
            if(plain)
            {
                if(selected||hover)EditorGUI.DrawRect(r,selected?Selected:Card);
                if(selected)EditorGUI.DrawRect(new Rect(r.x,r.y+4,3,r.height-8),Aqua);
            }
            else StudioFace(r,selected,hover,hover&&GUIUtility.hotControl!=0);
            var icon=new Rect(r.x+9,r.center.y-9,18,18);
            if(text=="")icon.x=r.center.x-9;
            GUI.DrawTexture(icon,Glyph(glyph));
            if(text!="")Label(new Rect(r.x+34,r.y,r.width-36,r.height),text,12,selected?Aqua:Chalk,selected||!plain);
            return hit;
        }
        internal void Brand(float x,float y,string workspace)
        {
            GUI.DrawTexture(new Rect(x,y,36,36),Glyph(Sprout));
            Label(new Rect(x+44,y-1,90,22),"Tilekin",18,Chalk,true);
            Label(new Rect(x+45,y+19,90,18),workspace,11,Aqua,true);
        }
    }
}
