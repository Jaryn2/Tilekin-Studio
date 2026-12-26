using UnityEditor;
using UnityEngine;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        static readonly string[] LessonNames = {
            "Choose a starting set", "Paint the map", "Recolor a layer", "Protect one tile", "Preview your palette"
        };
        static readonly string[] LessonHints = {
            "Click a terrain thumbnail to replace this set. Skip keeps yours.",
            "Click empty space to paint. Right-click a tile to erase it.",
            "Pick a different swatch to change the layer color.",
            "Click Lock frames to keep this tile as the terrain changes.",
            "Click Tile Palette to see the layout without creating files."
        };
        static readonly string[] LessonResults = {
            "Terrain selected. Next, try painting its edges.",
            "Map updated. Tilekin connects the edges for you.",
            "Color applied. The other shades have changed to match.",
            "Tile protected. Use Unlock to edit its frames again.",
            "Palette preview ready. Finish leaves Export open."
        };
        int lesson=-1;
        bool lessonDone,lessonVisible,lessonCheckpoint;
        // Settle inner scroll, outer scroll and the final clipped bounds on successive repaints.
        const int RevealPassCount=3;
        int revealPasses;
        bool lessonReveal=>revealPasses>0;
        Rect lessonTarget,lessonClip,lessonSpot;
        Vector2 lessonSize,lessonOrigin;
        float LessonWidth=>position.width/uiScale;
        bool CompactLesson=>LessonWidth<680;
        float LessonHeight=>lesson<0?0:CompactLesson?102:66;

        void BeginLesson()
        {
            DismissWelcome();
            lessonCheckpoint=hasDraft;
            if(hasDraft)Checkpoint("Before tutorial");
            BackToDesign();ResumeAdvanced();
            VisitLesson(0);
        }

        void VisitLesson(int index)
        {
            lesson=index;lessonDone=false;
            if(index==0)shelfPage=0;
            if(index==3&&(Frozen(cell)||cell>=56&&!D.HasBackground))
                for(int i=0;i<56;i++)if(!Frozen(i)){cell=i;break;}
            if(index==4)exportView=0;
            RevealLesson();
        }

        void RevealLesson()
        {
            mainScroll=Vector2.zero;
            if(lesson<=2)
            {
                BackToDesign();GoTab(0);view=0;advancedControls=lesson==2;
                previewScroll=Vector2.zero;
                if(lesson==0){shelf=0;foldShelf=false;showStartingSets=true;}
                if(lesson==1){foldShelf=true;showStartingSets=false;}
                if(lesson==2)
                {
                    int layer=D.parts.FindIndex(p=>p.visible&&!p.locked&&p.type==PartType.Surface);
                    if(layer<0)layer=D.parts.FindIndex(p=>p.visible&&!p.locked);
                    if(layer>=0)FocusLayer(layer);
                }
            }
            else
            {
                int destination=lesson==3?Gallery:Publish;
                if(desk!=destination)ShowDesk(destination);
                focusCanvas=false;deskControls=lesson==3;panelScroll=Vector2.zero;
            }
            lessonVisible=false;revealPasses=RevealPassCount;Repaint();
        }

        void LessonAction(int step)
        {
            if(lesson!=step||lessonDone)return;
            lessonDone=true;revealPasses=0;Repaint();
        }

        void LessonBar()
        {
            float w=LessonWidth,h=LessonHeight;
            bool compact=CompactLesson;
            var size=new Vector2(w,position.height/uiScale);
            if(size!=lessonSize){revealPasses=RevealPassCount;lessonSize=size;}
            var accent=lessonDone?Aqua:Honey;
            EditorGUI.DrawRect(new Rect(0,0,w,h),Panel);
            float segment=(w-8)/LessonNames.Length;
            for(int i=0;i<LessonNames.Length;i++)
                EditorGUI.DrawRect(new Rect(i*(segment+2),h-4,segment,3),i==lesson?accent:Rule);
            float end=compact?w-42:w-276;
            Label(new Rect(12,5,42,24),(lesson+1)+" / 5",12,accent,true);
            Label(new Rect(56,5,end-56,24),lessonDone?"Step complete":LessonNames[lesson],14,Chalk,true);
            string text=lessonDone?LessonResults[lesson]:LessonHints[lesson];
            if(!lessonDone)
            {
                if(lesson==0&&lessonCheckpoint&&w>=845)text+=" A checkpoint is saved.";
                if(!lessonVisible&&!lessonReveal)text="Click Show me to return to the highlighted control.";
                if(lesson==2&&desk<0&&tab==0&&!workshop&&(P.locked||!P.visible))text="Choose a visible, unlocked layer in Layers or skip this step.";
                if(lesson==3&&desk==Gallery&&Frozen(cell))text="Use Inspect tile to select an unlocked tile, or skip this step.";
            }
            var style=Font(12,Faint);style.wordWrap=true;
            GUI.Label(new Rect(12,compact?27:25,(compact?w:end)-16,compact?34:33),text,style);
            float y=compact?63:16;
            float unit=compact?Mathf.Min(105,(w-32)/3):70;
            float x=compact?w-24-3*unit:w-266;
            if(lesson>0&&KeyButton(new Rect(x,y,unit,30),"Back",false,"Repeat the previous step without undoing changes"))
            {VisitLesson(lesson-1);GUIUtility.ExitGUI();}
            if(!lessonDone&&KeyButton(new Rect(x+unit+6,y,unit,30),"Show me",!lessonVisible,"Find the control for this step",null,11))
            {RevealLesson();GUIUtility.ExitGUI();}
            string action=lessonDone?(lesson==4?"Finish":"Next"):"Skip";
            if(KeyButton(new Rect(x+2*unit+12,y,unit,30),action,lessonDone,lessonDone?"Continue the tutorial":"Continue without doing this step"))
            {
                if(lesson==4)lesson=-1;else VisitLesson(lesson+1);
                Repaint();GUIUtility.ExitGUI();
            }
            if(KeyButton(new Rect(w-37,compact?3:16,29,30),"×",false,"End tutorial and keep editing"))
            {lesson=-1;Repaint();GUIUtility.ExitGUI();}
            if(Event.current.type==EventType.Repaint){lessonClip=lessonTarget=default;lessonOrigin=GUIUtility.GUIToScreenPoint(Vector2.zero);}
        }

        // Unity scales the control inside its group but reports group offsets in points.
        // Measure those offsets from the window origin before drawing the overlay.
        Rect LessonBounds(Rect r)
        {
            r.position+=GUIUtility.GUIToScreenPoint(Vector2.zero)-lessonOrigin;
            return r;
        }

        void LessonViewport(Rect r)
        {
            if(lesson>=0&&!lessonDone&&Event.current.type==EventType.Repaint)lessonClip=LessonBounds(r);
        }

        void Spotlight(int step,Rect r)
        {
            if(lesson!=step||lessonDone||Event.current.type!=EventType.Repaint||!GUI.enabled)return;
            lessonTarget=LessonBounds(r);
        }

        void LessonOverlay(Rect area)
        {
            if(lesson<0||lessonDone||Event.current.type!=EventType.Repaint)return;
            bool previous=lessonVisible;
            lessonVisible=false;lessonSpot=default;
            if(lessonTarget.width>0)
            {
                var r=lessonTarget;
                if(lessonClip.width>0)
                {
                    var clip=lessonClip;
                    if(lessonReveal)
                    {
                        float delta=0;
                        if(r.y<clip.y+5||r.yMax>clip.yMax-5)delta=r.center.y-clip.center.y;
                        if(lesson<2)previewScroll.y=Mathf.Max(0,previewScroll.y+delta);
                        if(lesson==2)rightScroll.y=Mathf.Max(0,rightScroll.y+delta);
                        if(lesson==3)panelScroll.y=Mathf.Max(0,panelScroll.y+delta);

                    }
                    r=VisibleLessonPart(r,clip);
                }
                if(lessonReveal&&r.height>0)
                {
                    if(r.yMax>area.yMax-16||r.y<area.y)
                        mainScroll.y=Mathf.Max(0,mainScroll.y+r.center.y-area.center.y);
                    if(r.xMax>area.xMax-16||r.x<0)
                        mainScroll.x=Mathf.Max(0,mainScroll.x+r.center.x-area.center.x);
                }
                r=VisibleLessonPart(r,area);
                if(r.width>12&&r.height>8)
                {
                    lessonVisible=true;lessonSpot=r;
                    DrawLessonFocus(area,lessonSpot);
                }
            }
            if(previous!=lessonVisible||lessonReveal)Repaint();
            if(lessonReveal)revealPasses--;
        }
        static Rect VisibleLessonPart(Rect a,Rect b)=>Rect.MinMaxRect(Mathf.Max(a.x,b.x),Mathf.Max(a.y,b.y),
            Mathf.Min(a.xMax,b.xMax),Mathf.Min(a.yMax,b.yMax));

        static void DrawLessonFocus(Rect area,Rect target)
        {
            var r=Rect.MinMaxRect(target.x-3,target.y-3,target.xMax+3,target.yMax+3);
            var shade=new Color(.015f,.03f,.055f,.43f);
            void Dim(float x,float y,float w,float h){if(w>0&&h>0)EditorGUI.DrawRect(new Rect(x,y,w,h),shade);}
            Dim(0,area.y,area.width,r.y-area.y);
            Dim(0,r.yMax,area.width,area.yMax-r.yMax);
            Dim(0,r.y,r.x,r.height);
            Dim(r.xMax,r.y,area.width-r.xMax,r.height);
            Border(new Rect(r.x-1,r.y-1,r.width+2,r.height+2),Back,5);
            Border(r,Honey,3);
            // Static pixel pointer. Drawing only on repaint leaves all input with the real control.
            bool above=r.y-area.y>=15;
            for(int i=0;i<5;i++)
                EditorGUI.DrawRect(new Rect(r.center.x-1-i*2,above?r.y-3-i*2:r.yMax+1+i*2,2+i*4,2),Honey);
        }
    }
}
