using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        // Only the test map, foldout and selected row are local UI state.
        // The actual rules are part of the design, including in Classic.
        sealed class RuleView
        {
            public bool open;
            public int test=124, row;
            public float Height(RuleSettings s) => !open||s.omit?56:s.custom.Count==0?318:509;
        }
        bool NeedsPattern=>(lesson==ChangePiece||lesson==TestPattern)&&D.rules.custom.Count==0;
        readonly RuleView studioRules=new RuleView(),classicRules=new RuleView();
        static readonly int[] RuleOffsets={7,56,81,129,159,286};
        static readonly string[] RulePieces=Enumerable.Range(0,56).Select(PieceName).ToArray();
        static readonly string[] RuleLayouts={"8 neighbors   •   47 shapes","4 sides   •   16 shapes","Custom only"};
        static readonly string[] RuleFills={"Follow design","Choose one fill","Random fills (still)"};
        static readonly string[] RuleColliders={"Follow piece","None","Grid"};
        static readonly string[] RuleSamples={"Isolated","Top edge","Outer corner","Inner corner","Path","Filled","Custom pattern"};
        static readonly int[] SampleMasks={0,124,28,253,68,255};

        internal float ClassicRuleHeight(RuleSettings s)=>classicRules.Height(s);
        void StudioRulePanel()
        {
            var s=D.rules??=new RuleSettings();
            var r=GUILayoutUtility.GetRect(1,studioRules.Height(s),GUILayout.ExpandWidth(true));
            int ruleIndex=Array.IndexOf(RuleHelp,targetSetting);
            if(watching&&ruleIndex>=0)
            {
                int y=studioRules.open&&!s.omit?RuleOffsets[ruleIndex]:7;
                TrackSetting(targetSetting,new Rect(r.x+8,r.y+y,r.width-16,24));
            }
            if(!reveal&&highlightUntil<EditorApplication.timeSinceStartup&&watching&&hasExample&&!pinned&&Event.current.type==EventType.Repaint&&
                r.Contains(Event.current.mousePosition)&&InsideInspector(Event.current.mousePosition))
            {
                float y=Event.current.mousePosition.y-r.y;
                SelectExample(y<55?"Rule Tile":y<81?"Connections":y<129?"Interior fills":
                    y<155?"Rule animation":y<316?"Test neighbors":"Custom rules",studioRules.test);
            }
            DrawRules(r,s,studioRules,D.Frames,D.randomFill,null);
        }
        internal void ClassicRulePanel(Rect r,RuleSettings s,int frames,Texture2D[] classicAtlas)
            =>DrawRules(r,s,classicRules,frames,true,classicAtlas);

        void RuleSprite(Rect rect,int id,Texture2D[] classicAtlas,bool still)
        {
            if(Event.current.type!=EventType.Repaint)return;
            Texture2D atlas;
            if(classicAtlas!=null)atlas=classicAtlas[still?0:classic.CurrentFrame%classicAtlas.Length];
            else
            {
                Cache();
                int shown=still?times[0]:frame;
                if(!sheets[shown])
                {
                    rawFrames[shown]??=loom.Sheet(shown);
                    sheets[shown]=Texture(Layout.Arrange(rawFrames[shown],D.size),D.size*Layout.Columns);
                }
                atlas=sheets[shown];
            }
            PaintBox(rect,Panel,Rule);
            GUI.DrawTextureWithTexCoords(new Rect(rect.x+2,rect.y+2,rect.width-4,rect.height-4),atlas,SheetUV(id));
        }

        void DrawRules(Rect box,RuleSettings s,RuleView ui,int frames,bool vary,Texture2D[] classicAtlas)
        {
            PaintBox(box,Back,Rule);
            GUI.BeginGroup(box);
            try
            {
                float w=Mathf.Max(260,box.width-16);
                void Help(Rect rect,string text)
                {
                    var style=Font(11,Faint,false,TextAnchor.MiddleLeft);
                    style.wordWrap=true;
                    GUI.Label(rect,text,style);
                }
                Rect Line(float y,float h=21)=>new Rect(8,y,w,h);
                Rect Field(float y,string label)
                {
                    Label(new Rect(8,y,99,20),label,11,Chalk);
                    return new Rect(109,y,w-101,20);
                }
                bool Press(Rect r,string name,bool active=false,string hint="")=>
                    KeyButton(r,name,active,hint,null,11);
                float half=(w-6)/2;
                var toggle=new Rect(8,7,half,25);
                if(RuleTour&&(s.omit||lesson==EnableRules))Spotlight(lesson,toggle);
                if(Press(toggle,s.omit?"Rule Tiles off":"Rule Tiles on",!s.omit,"Include the Unity Rule Tile"))
                {
                    s.omit=!s.omit;
                    if(RuleTour&&!s.omit){ui.open=true;LessonAction(EnableRules);if(lesson==PaintRules)deskControls=false;}
                    GUI.changed=true;
                }
                int count=(s.layout==RuleLayout.EightNeighbors?47:s.layout==RuleLayout.FourSides?16:0)+s.custom.Count(c=>!c.muted);
                using(new EditorGUI.DisabledScope(s.omit))
                    if(Press(new Rect(14+half,7,half,25),s.omit?"Rule settings":ui.open?"Close settings":"Rule settings  ·  "+count,ui.open&&!s.omit))
                    {ui.open=!ui.open;Repaint();}
                Label(Line(33),s.omit?"Brush and fixed pieces stay in the palette.":
                    "Paint with the third slot in the palette’s top row.",11,Faint);
                if(!ui.open||s.omit)return;

                s.layout=(RuleLayout)EditorGUI.Popup(Field(56,"Connections"),(int)s.layout,RuleLayouts);
                bool manual=s.layout==RuleLayout.CustomOnly;
                if(manual)
                {
                    s.fallback=EditorGUI.Popup(Field(81,"Fallback"),s.fallback,RulePieces);
                    Label(Line(104),"Unmatched cells use this still piece.",11,Faint);
                }
                else
                {
                    s.interior=(RuleInterior)EditorGUI.Popup(Field(81,"Interior"),(int)s.interior,RuleFills);
                    if(s.interior==RuleInterior.FixedFill)
                        s.fill=EditorGUI.IntSlider(Field(105,"Fill number"),s.fill+1,1,10)-1;
                    else if(s.Randomize(vary,frames))
                        s.noise=EditorGUI.IntSlider(Field(105,"Noise scale %"),s.noise==0?44:s.noise,1,100);
                    else Label(Line(104),"Uses Fill 1 when surrounded on all sides.",11,Faint);
                }
                using(new EditorGUI.DisabledScope(frames<=1))
                {
                    bool play=EditorGUI.Toggle(new Rect(8,131,18,18),frames>1&&!s.freeze);
                    if(frames>1)s.freeze=!play;
                }
                Label(new Rect(28,129,w-20,21),frames>1?"Animate Rule Tiles at the design speed":"Enable design animation for moving pieces.",11,Chalk);
                EditorGUI.DrawRect(Line(155,1),Rule);
                Label(Line(159),"TEST NEIGHBORS",11,Honey,true);
                float x=115,span=w-107;
                int selected=Array.IndexOf(SampleMasks,ui.test);
                int preset=EditorGUI.Popup(new Rect(x,161,span,19),selected<0?SampleMasks.Length:selected,RuleSamples);
                if((uint)preset<SampleMasks.Length)ui.test=SampleMasks[preset];

                int result=s.Resolve(ui.test,out int match);
                bool random=match<0&&!manual&&result==46&&s.Randomize(vary,frames);
                bool Still(int index)=>s.freeze || (index>=0?s.custom[index].still:manual||random);
                Grid(8,186,ui.test,0,false,j=>ui.test^=1<<j);
                RuleSprite(new Rect(x,187,55,55),result,classicAtlas,Still(match));
                Label(new Rect(x+62,186,span-62,21),match>=0?"Rule "+(match+1):manual?"Fallback":"Auto",11,Aqua,true);
                Help(new Rect(x+62,207,span-62,34),random?"Fills 1–10":RulePieces[result]);
                Help(new Rect(x,244,span,38),"Click squares to toggle neighbors.");
                if(RuleTour&&(lesson==CapturePattern||NeedsPattern))Spotlight(lesson,Line(284,25));
                using(new EditorGUI.DisabledScope(s.custom.Count>=RuleSettings.Limit))
                    if(Press(Line(284,25),"Add rule from test",false,"Custom rules take priority"))
                    {
                        ui.row=s.custom.Count;
                        if(RuleTour)LessonAction(CapturePattern);
                        s.custom.Add(new TileCondition{required=ui.test,excluded=255^ui.test,piece=result});
                        GUI.changed=true;
                    }
                if(s.custom.Count==0)return;
                ui.row=Mathf.Clamp(ui.row,0,s.custom.Count-1);
                var names=s.custom.Select((c,i)=>(i+1)+"   "+(c.muted?"Off  ·  ":"")+RulePieces[c.piece]).ToArray();
                ui.row=EditorGUI.Popup(Field(317,"First match wins"),ui.row,names);
                var row=s.custom[ui.row];
                Grid(8,346,row.required,row.excluded,true,j=>{
                    int bit=1<<j;
                    if((row.required&bit)!=0){row.required^=bit;row.excluded|=bit;}
                    else if((row.excluded&bit)!=0)row.excluded^=bit;
                    else row.required|=bit;
                    GUI.changed=true;
                });
                int previousPiece=row.piece;
                var nextPiece=new Rect(x+span-28,345,28,23);
                row.piece=EditorGUI.Popup(new Rect(x,347,span-33,19),row.piece,RulePieces);
                if(Press(nextPiece,"›",false,"Preview the next output piece")){row.piece=(row.piece+1)%RulePieces.Length;GUI.changed=true;}
                if(RuleTour)
                {
                    Spotlight(ChangePiece,nextPiece);
                    if(previousPiece!=row.piece)LessonAction(ChangePiece);
                }
                float col=Mathf.Min(65,span*.39f);
                Label(new Rect(x,372,col,20),"Collider",11,Faint);
                row.collision=(RuleCollision)EditorGUI.Popup(new Rect(x+col,372,span-col,19),(int)row.collision,RuleColliders);
                bool on=EditorGUI.Toggle(new Rect(x,397,18,18),!row.muted);
                row.muted=!on;
                Label(new Rect(x+19,395,52,21),"Active",11,Chalk);
                using(new EditorGUI.DisabledScope(frames==1||s.freeze))
                    row.still=EditorGUI.Toggle(new Rect(x+75,397,18,18),row.still);
                Label(new Rect(x+94,395,span-94,21),"Still",11,Chalk);
                var testRule=new Rect(x,418,span,22);
                if(RuleTour)Spotlight(TestPattern,testRule);
                if(Press(testRule,"Test this rule")){ui.test=row.required;if(RuleTour)LessonAction(TestPattern);}
                string legend="+  Same tile     −  Other or empty     ·  Any";
                bool shadowed=s.custom.Take(ui.row).Any(c=>!c.muted &&
                    (c.required&row.required)==c.required && (c.excluded&row.excluded)==c.excluded);
                Label(Line(445),shadowed?"An earlier rule always wins. Move this one up.":legend,11,shadowed?Honey:Faint);
                float third=(w-8)/3;
                int shift=0;
                using(new EditorGUI.DisabledScope(ui.row==0))
                    if(Press(new Rect(8,471,third,24),"Earlier"))shift=-1;
                using(new EditorGUI.DisabledScope(ui.row==s.custom.Count-1))
                    if(Press(new Rect(12+third,471,third,24),"Later"))shift=1;
                if(shift!=0)
                {
                    s.custom.RemoveAt(ui.row);ui.row+=shift;s.custom.Insert(ui.row,row);GUI.changed=true;
                }
                if(Press(new Rect(16+third*2,471,third,24),"Remove"))
                {s.custom.RemoveAt(ui.row);GUI.changed=true;}

                void Grid(float left,float top,int yes,int no,bool edit,Action<int> change)
                {
                    for(int j=0;j<8;j++)
                    {
                        var r=new Rect(left+(1+Connections.Dx[j])*32,top+(1-Connections.Dy[j])*32,30,30);
                        bool filled=(yes&(1<<j))!=0,blocked=(no&(1<<j))!=0;
                        if(KeyButton(r,filled?"+":blocked?"−":"·",filled,
                            edit?"Cycle same, different or any":"Toggle neighbor",blocked?Clay:Card,15))change(j);
                    }
                    int piece=edit?s.custom[ui.row].piece:s.Resolve(ui.test,out _);
                    RuleSprite(new Rect(left+32,top+32,30,30),piece,classicAtlas,Still(edit?ui.row:match));
                }
            }
            finally{GUI.EndGroup();}
        }
    }
}
