using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        static readonly int[] Paints = { 0x303045,0x586077,0x98a1ab,0xeee8ce,0x9a5743,0xdd7040,0xffac42,0xffdf62,
            0xb5d74e,0x62b552,0x299969,0x37cebb,0x43a9dd,0x4155ad,0x8153b6,0xc364c0,0xf08097,0xd74756 };

        void ApplyVariant(Part part,int id)
        {
            if(part.locked || id<0 || id==part.choice) return;
            part.choice=id; part.visible=true;
            if(!part.lockColor) part.colors=ClassicTransfer.DefaultColors(part);
            if(part.type==PartType.Base || part.type==PartType.Surface) { part.art=new Bitmap(); part.flat=false; }
            Invalidate();
        }

        void DyeStrip(Part p)
        {
            var row=GUILayoutUtility.GetRect(1,22,GUILayout.ExpandWidth(true));
            bool tutorial=lesson==2&&tab==0&&!workshop&&p.visible;
            if(tutorial)Spotlight(2,row);
            float w=(row.width+3)/Paints.Length;
            for(int j=0;j<Paints.Length;j++)
            {
                var tile=new Rect(row.x+j*w,row.y,w-3,22);
                int c=Paints[j];
                bool hover=tile.Contains(Event.current.mousePosition);
                if(hover) hoverMessage="Shade "+p.type+" from #"+c.ToString("X6");
                PaintBox(tile,ColorOf(c),hover || p.colors[3]==c?Chalk:Back);
                if(GUI.Button(tile,"",GUIStyle.none))
                {
                    var ramp=Pigment.Ramp(c);
                    if(tutorial&&!p.colors.SequenceEqual(ramp))LessonAction(2);
                    p.colors=ramp;
                    if (p.art.Valid && p.type!=PartType.Corners && p.tint==0) p.tint=100;
                    Invalidate();
                }
            }
        }

        float LayerHeight => TabWidth<490||TabWidth>=SplitWidth&&(TabWidth-16)*(1-editorSplit)<545 ? 54 : 30;

        void LayerTable()
        {
            Row();
            if(Btn("Shuffle unlocked",Width(113))){D.Shuffle(Environment.TickCount);Invalidate();}
            GUILayout.FlexibleSpace();
            if(Btn("All colors",Width(80))) { gradeAll=true; GoTab(1); }
            if(Btn("Layer color",Width(90))) { gradeAll=false; GoTab(1); }
            End();
            float rows=Mathf.Min(D.parts.Count,position.height<650?4:position.height<850?5:7);
            float rowHeight=LayerHeight;
            bool stacked=rowHeight>30;
            var box=GUILayoutUtility.GetRect(1,rows*rowHeight,GUILayout.ExpandWidth(true));
            float inside=box.width-(D.parts.Count>rows?17:0);
            stackScroll=GUI.BeginScrollView(box,stackScroll,new Rect(0,0,Math.Max(1,inside),D.parts.Count*rowHeight));
            for(int i=0;i<D.parts.Count;i++)
            {
                var p=D.parts[i];
                float y=i*rowHeight;
                bool selected=i==active;
                PaintBox(new Rect(0,y,inside,rowHeight-2),selected?Selected:Back,selected?Aqua:Rule);
                using(new EditorGUI.DisabledScope(p.locked))
                {
                    bool visible=GUI.Toggle(new Rect(5,y+5,16,18),p.visible,new GUIContent("","Show "+p.type));
                    if(visible!=p.visible){p.visible=visible;Invalidate();}
                }
                float tag=inside<455?72:88;
                string name=p.classic && p.type==PartType.Decoration ? "Accent" : p.type.ToString();
                if(CurrentLayout==2 && p.type==PartType.Surface) name="Top";
                LayerHandle(p,i,new Rect(24,y,inside-24,27));
                var label=new Rect(50,y+1,tag-10,26);
                Label(label,name,inside<455?10:11,selected?Aqua:p.visible?Chalk:Faint,true);
                if(GUI.Button(label,new GUIContent("","Select "+p.type),GUIStyle.none))
                { active=i; gradeAll=false; browserLayer=-1; }
                float colorsWidth=stacked?inside-12:Mathf.Clamp(inside-280,88,Mathf.Min(204,inside*.31f));
                float start=stacked?inside-92:inside-colorsWidth-92;
                var selector=new Rect(tag+41,y+5,Math.Max(30,start-tag-47),19);
                var options=ClassicTransfer.Options(p);
                if(options.Length>0 && !p.flat && !p.art.Valid)
                {
                    using(new EditorGUI.DisabledScope(p.locked))
                    {
                        int id=EditorGUI.Popup(selector,p.choice,options);
                        if(id!=p.choice) { active=i; browserLayer=-1; ApplyVariant(p,id); }
                    }
                }
                else
                {
                    string detail=p.flat?"Flat color":p.art.Valid?"Custom pixels":"Settings";
                    if(KeyButton(selector,detail,false,"Edit "+p.type,Card,10)) { active=i;browserLayer=-1; }
                }
                using(new EditorGUI.DisabledScope(p.locked))
                {
                    for(int j=0;j<6;j++)
                    {
                        float chip=colorsWidth/6;
                        var r=new Rect((stacked?6:start)+j*chip,y+(stacked?28:4),chip-2,20);
                        if(r.Contains(Event.current.mousePosition)) hoverMessage=p.type+"   /   Shade "+(j+1)+"   #"+p.colors[j].ToString("X6");
                        Color32 c=EditorGUI.ColorField(r,GUIContent.none,ColorOf(p.colors[j]),false,false,false);
                        int rgb=(c.r<<16)|(c.g<<8)|c.b;
                        if(rgb!=p.colors[j])
                        {
                            Undo.RecordObject(draft,"Edit layer color");
                            p.colors[j]=rgb; active=i;
                            if (p.art.Valid && p.type!=PartType.Corners && p.tint==0) p.tint=100;
                            Invalidate();
                        }
                    }
                }
                if(KeyButton(new Rect(inside-90,y+3,43,22),"Lock",p.locked,"Protect this layer from edits and shuffling",null,10)) p.locked=!p.locked;
                using(new EditorGUI.DisabledScope(p.locked))
                    if(KeyButton(new Rect(inside-44,y+3,41,22),"Roll",false,"Randomize only "+p.type,null,10))
                    { p.Shuffle(new System.Random(Environment.TickCount));active=i;browserLayer=-1;Invalidate(); }
            }
            LayerDrop(inside,rowHeight);
            GUI.EndScrollView();
            Row();
            newType=(PartType)EditorGUILayout.EnumPopup(newType);
            if(Btn("+ Add",Width(58))) { D.parts.Add(Library.New(newType));FocusLayer(D.parts.Count-1);Invalidate(); }
            using(new EditorGUI.DisabledScope(P.locked || P.classic || D.parts.Count<=1))
                if(Btn("Remove",Width(73))) { D.parts.RemoveAt(active);FocusLayer(Math.Max(0,active-1)); Invalidate(); }
            End();
        }
    }
}
