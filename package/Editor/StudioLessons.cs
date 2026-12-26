using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        const int Basics=0,DrawingLesson=1,AnimationLesson=2,RulesLesson=3;
        const int FillSource=10,ChooseInk=11,DrawSourcePixels=12,ChooseRim=13,PaintSource=14;
        const int EnableMotion=20,FindMotion=21,LoopFPS=22,FrameHold=23,RandomPhase=24,SpeedSpread=25,WatchLoop=26;
        const int EnableRules=30,TestNeighbor=31,CapturePattern=32,ChangePiece=33,TestPattern=34,PaintRules=35;

        sealed class Tutorial
        {
            public readonly string title,summary,project;
            public readonly int icon,group,page=-1,art;
            public readonly string[] keys;
            public Tutorial(int group,int page,int first,int art,int icon,string title,string summary,
                params (string key,string name,string hint,string result)[] actions)
                :this(title,summary,UsesDraft(first)?"Current draft":"Practice set",icon,
                    actions.Select((a,i)=>(first+i,a.name,a.hint,a.result)).ToArray())
            {
                this.group=group;this.page=page;this.art=art;
                keys=actions.Select(a=>a.key).ToArray();
            }
            public readonly (int id,string name,string hint,string result)[] steps;
            public Tutorial(string title,string summary,string project,int icon,
                params (int id,string name,string hint,string result)[] steps)
            {
                this.title=title;this.summary=summary;this.project=project;this.icon=icon;this.steps=steps;
            }
        }

        static readonly Tutorial[] Lessons=new[]{
            new Tutorial("Your first tileset","Choose terrain, paint a map and preview a Unity palette.","Current draft",Sprout,
                (0,"Choose a starting set","Click a terrain thumbnail to replace this set. Skip keeps yours.","Terrain selected. Next, try painting its edges."),
                (1,"Paint the map","Click empty space to paint. Right-click a tile to erase it.","Map updated. Tilekin connects the edges for you."),
                (2,"Recolor a layer","Pick a different swatch to change the layer color.","Color applied. The other shades have changed to match."),
                (3,"Protect one tile","Click Lock frames to keep this tile as the terrain changes.","Tile protected. Use Unlock to edit its frames again."),
                (4,"Preview your palette","Click Tile Palette to see the layout without creating files.","Palette preview ready. Finish leaves Export open.")),
            new Tutorial("Draw your own tile","Draw a fill and let Tilekin generate the edges and corners.","Blank tile",Pen,
                (FillSource,"Fill the canvas","Click Fill tile to cover the square with the current ink.","Base filled. Tilekin repeats this material across the map."),
                (ChooseInk,"Pick a detail color","Choose a contrasting swatch from the ink strip.","Pen ready. Add a few small marks inside the tile."),
                (DrawSourcePixels,"Draw a texture","Drag on the square to add flecks or cracks. Leave the edges to Tilekin.","The map now uses your drawing. Add more detail or choose Next."),
                (ChooseRim,"Shape the edges","Pick a different edge style. Try Grass or Stone.","Tilekin rebuilt the sides and corners from your drawing."),
                (PaintSource,"Join your tiles","Paint on empty space or right-click to cut a hole in the map.","Keep editing in Guided. Save keeps your source tile and edges.")),
            new Tutorial("Animate water","Set frame timing and vary the motion across painted tiles.","Water sample",6,
                (EnableMotion,"Enable animation","Check Animate to turn on the four water frames.","Each frame is a different moment in the loop."),
                (FindMotion,"Find moving pixels","Click Find a moving tile to inspect a changing piece.","The timeline shows the frames for this piece."),
                (LoopFPS,"Set the pace","Change Export FPS. Try 8 frames per second.","FPS sets the playback rate of painted tiles."),
                (FrameHold,"Hold one frame","Raise Hold in ticks above 1 to linger on this frame.","The extra ticks lengthen this frame without copying pixels."),
                (RandomPhase,"Offset the starts","Check Random starts so adjacent tiles begin on different frames.","Each position gets a repeatable starting frame."),
                (SpeedSpread,"Vary the speed","Increase Speed variation. Try 5 to 10 percent.","Painted tiles now play at slightly different rates."),
                (WatchLoop,"Watch the loop","Click Play to compare the tiles in the timing preview.","Use Add to Tile Palette to paint moving tiles in Unity.")),
            new Tutorial("Build a Rule Tile","Test neighbors, override a tile and paint with the new rule.","Grass sample",4,
                (EnableRules,"Enable Rule Tiles","Click Rule Tiles off to include a connected tile in the palette.","The center tile responds to eight surrounding cells."),
                (TestNeighbor,"Connect a neighbor","Click the outlined neighbor. Watch the center tile change.","The mask records which neighboring cells are filled."),
                (CapturePattern,"Capture the pattern","Click Add rule from test to save this exact arrangement.","Your custom rule takes priority over automatic matches."),
                (ChangePiece,"Choose the result","Click the arrow for another piece, or pick one from the list.","Matching cells now use your chosen artwork."),
                (TestPattern,"Test your rule","Click Test this rule to load its required neighbors.","The center preview shows the first matching rule."),
                (PaintRules,"Paint with rules","Paint on the test map or right-click a tile to erase it.","The test map stays separate. Use palette slot 3 for rules."))
        }.Concat(FeatureLessons()).ToArray();

        int course,lessonIndex,lessonProgress;
        bool choosingLesson;
        int pendingPractice=-1;
        Vector2 lessonScroll;
        string returnCheckpoint;
        Tutorial CurrentLesson=>Lessons[course];
        bool DrawingTour=>lesson>=0&&course==DrawingLesson;
        bool TimelineTour=>lesson>=0&&course==AnimationLesson&&desk==AnimationDesk;
        bool RuleTour=>lesson>=0&&course==RulesLesson&&desk==RuleDesk;
        string CompletedKey(int id)=>Pref("tutorial."+id+".completed");

        [MenuItem("Tools/Tilekin/Tutorials",false,2)]
        static void ShowTutorials()
        {
            var studio=GetWindow<StudioWindow>("Tilekin Studio");
            studio.Show();studio.BeginLesson();
        }
        void BeginLesson()
        {
            pendingPractice=-1;lessonQuery="";practiceChallenge=false;choosingLesson=true;lessonScroll=Vector2.zero;Repaint();
        }
        // Preview real generated pixels. Keep this separate from the active draft and its caches.
        Texture2D LessonTile(int id,int frame=0)
        {
            int key=74000+id*4+frame;
            if(tiles.TryGetValue(key,out var image)&&image)return image;
            var demo=Library.Preset(0);
            return tiles[key]=TilesetExport.Texture(new Loom(demo).Tile(id,frame),demo.size);
        }
        void LessonArt(int id,Rect area)
        {
            if(Event.current.type!=EventType.Repaint)return;
            EditorGUI.DrawRect(area,TilesetExport.ColorOf(0x14212e));
            float side=Mathf.Floor(Mathf.Min((area.width-40)/4,area.height-18));
            float x=area.center.x,y=area.center.y;
            if(Lessons[id].keys!=null)GUI.DrawTexture(area,TourCard(Lessons[id].art),ScaleMode.ScaleAndCrop);
            else if(id==Basics)
            {
                GUI.DrawTexture(area,TourCard(3),ScaleMode.ScaleAndCrop);
            }
            else if(id==DrawingLesson)
            {
                float left=x-side*.75f;
                var source=new Rect(left,y-side/2,side,side);
                GUI.DrawTexture(source,LessonTile(46));Lines(source,16,16);
                for(int k=0;k<6;k++)
                {
                    int ink=new[]{0x283931,0x34553c,0x45783e,0x599547,0x80b95c,0xc5e078}[k];
                    EditorGUI.DrawRect(new Rect(left-23,y-side/2+k*side/6,16,side/6-1),TilesetExport.ColorOf(ink));
                }
                GUI.DrawTexture(new Rect(x-7,y-22,34,34),Glyph(Pen));
                GUI.DrawTexture(new Rect(x+side*.53f,y-side*.36f,side*.72f,side*.72f),LessonTile(Connections.Index(28,0,0,0)));
            }
            else if(id==AnimationLesson)
            {
                for(int f=0;f<4;f++)
                {
                    var slot=new Rect(x+(f-2)*(side+6)+3,y-side/2,side,side);
                    GUI.DrawTexture(slot,LessonTile(59,f));
                    Border(slot,f==1?Aqua:Rule,f==1?2:1);
                    var num=new Rect(slot.x+2,slot.y+2,18,17);
                    EditorGUI.DrawRect(num,Back);Label(num,(f+1).ToString(),11,Chalk,true,TextAnchor.MiddleCenter);
                }
            }
            else
            {
                int mask=124;
                float n=Mathf.Floor((area.height-8)/3);
                for(int i=0;i<8;i++)
                {
                    var piece=new Rect(x+(Connections.Dx[i]-.5f)*n,y-(Connections.Dy[i]+.5f)*n,n-2,n-2);
                    if((mask&(1<<i))!=0)GUI.DrawTexture(piece,LessonTile(46));
                    else Border(piece,Rule);
                }
                var middle=new Rect(x-n/2,y-n/2,n-2,n-2);
                GUI.DrawTexture(middle,LessonTile(Connections.Index(mask,0,0,0)));
                Border(middle,Honey,2);
            }
        }
        void LessonPicker()
        {
            float w=position.width/DisplayScale,h=position.height/DisplayScale;
            bool narrow=w<716;
            if(Event.current.type==EventType.MouseMove)Repaint();
            if(Event.current.type==EventType.KeyDown&&Event.current.keyCode==KeyCode.Escape)
            {choosingLesson=false;Event.current.Use();Repaint();return;}
            EditorGUI.DrawRect(new Rect(0,0,w,h),Back);
            float width=Mathf.Min(948,w-26),left=(w-width)/2;
            GUI.DrawTexture(new Rect(left,17,26,26),Glyph(Book));
            Label(new Rect(left+35,10,width-121,40),"Tutorials",21,Chalk,true);
            if(KeyButton(new Rect(left+width-83,14,83,30),lesson>=0?"Resume":"Close"))
            {choosingLesson=false;Repaint();GUIUtility.ExitGUI();}
            if(pendingPractice>=0)
            {
                float cw=Mathf.Min(width,470),x=(w-cw)/2,y=Mathf.Max(54,(h-166)/2);
                PaintBox(new Rect(x,y,cw,166),Panel,Rule);
                Label(new Rect(x+14,y+8,cw-28,29),Lessons[pendingPractice].title,16,Chalk,true);
                var note=Font(12,Faint);note.wordWrap=true;
                GUI.Label(new Rect(x+14,y+36,cw-28,82),"Open a new "+Lessons[pendingPractice].project.ToLowerInvariant()+" in Advanced? Tilekin will save your current set in Projects → History. Classic stays separate.",note);
                if(KeyButton(new Rect(x+12,y+120,cw*.4f-17,33),"Back"))pendingPractice=-1;
                else if(KeyButton(new Rect(x+cw*.4f,y+120,cw*.6f-12,33),"Start practice",true))
                {Run(()=>StartLesson(pendingPractice));GUIUtility.ExitGUI();}
                return;
            }
            bool restore=File.Exists(returnCheckpoint);
            float groupWidth=(width+5)/LessonGroups.Length;
            int count=0,finished=0,recommend=-1;
            for(int i=0;i<LessonGroups.Length;i++)
            {
                if(KeyButton(new Rect(left+i*groupWidth,54,groupWidth-5,30),LessonGroups[i],lessonGroup==i,"",null,narrow?11:13))
                {lessonQuery="";lessonGroup=i;lessonScroll=Vector2.zero;Repaint();}
            }
            float top=LessonSearch(left,width,91,narrow);
            for(int i=0;i<Lessons.Length;i++)
            {
                bool completed=EditorPrefs.GetBool(CompletedKey(i));
                if(completed)finished++;
                if(MatchesLesson(i)){count++;if(!completed&&recommend<0)recommend=i;}
            }
            Label(new Rect(left+144,16,width-231,30),finished+" / "+Lessons.Length+(width<325?"":" complete"),12,Faint);
            float footer=restore?54:0;
            h=Mathf.Max(h,top+footer+65);
            if(count==0)Label(new Rect(left,top,width,34),"No lessons found. Try water, edges or palette.",12,Faint);
            float artHeight=narrow||h-footer<495?0:Mathf.Clamp((h-top-footer)/2-164,68,144);
            float stride=narrow?150:164+artHeight;
            int columns=narrow?1:width>=920?3:2;
            float total=stride*((count+columns-1)/columns);
            float restoreY=Mathf.Min(h-48,top+total+4);
            float usable=width-(total>h-top-footer?17:0);
            float cardWidth=(usable-10*(columns-1))/columns;
            lessonScroll=GUI.BeginScrollView(new Rect(left,top,width,h-top-footer),lessonScroll,new Rect(0,0,usable,total));
            int choice=-1,slot=0;
            for(int i=0;i<Lessons.Length;i++)
            {
                var info=Lessons[i];
                if(!MatchesLesson(i))continue;
                var r=new Rect((slot%columns)*(cardWidth+10),(slot/columns)*stride,cardWidth,stride-10);
                slot++;
                bool onScreen=r.yMax>=lessonScroll.y&&r.y<=lessonScroll.y+h-top-footer;
                bool hover=r.Contains(Event.current.mousePosition);
                if(Activate(r))choice=i;
                PaintBox(r,hover?Selected:Panel,hover?Aqua:Rule);
                EditorGUIUtility.AddCursorRect(r,MouseCursor.Link);
                if(onScreen&&artHeight>0)LessonArt(i,new Rect(r.x+1,r.y+1,r.width-2,artHeight-1));
                r.yMin+=artHeight;
                GUI.DrawTexture(new Rect(r.x+12,r.y+12,24,24),Glyph(info.icon));
                Label(new Rect(r.x+44,r.y+8,r.width-50,30),info.title,cardWidth<320?14:16,Chalk,true);
                var note=Font(12,Faint);note.wordWrap=true;
                GUI.Label(new Rect(r.x+13,r.y+36,r.width-24,narrow?50:49),info.summary,note);
                float y=r.yMax-33;
                bool done=EditorPrefs.GetBool(CompletedKey(i));
                string label=done?"Replay  ›":recommend==i?"Next up  ›":"Start  ›";
                string level=Level(i);
                int minutes=info.steps.Length+(level=="Advanced"?2:0);
                Label(new Rect(r.x+13,y-22,r.width-25,20),level+"    ·    About "+minutes+" min",11,Faint);
                if(EditorPrefs.GetBool(CompletedKey(i)+".challenge"))
                    Label(new Rect(r.xMax-118,y-22,105,20),"Challenge ✓",11,Aqua,true,TextAnchor.MiddleRight);
                Label(new Rect(r.x+13,y,r.width-90,24),info.steps.Length+" steps   ·   "+info.project,11,Honey,true);
                Label(new Rect(r.xMax-80,y,66,24),label,12,Aqua,true,TextAnchor.MiddleRight);
            }
            GUI.EndScrollView();
            if(restore&&KeyButton(new Rect(left,restoreY,width,34),"Restore pre-tutorial draft",false,"Save a checkpoint of this practice set and restore your design"))
            {
                Run(()=>{OpenRecord(returnCheckpoint,false);returnCheckpoint=null;lesson=-1;choosingLesson=false;});
                GUIUtility.ExitGUI();
            }
            if(choice>=0)
            {
                GUI.FocusControl(null);EditorGUIUtility.editingTextField=false;
                if(hasDraft&&PracticeSet(choice)){pendingPractice=choice;Repaint();}
                else Run(()=>StartLesson(choice));
                GUIUtility.ExitGUI();
            }
        }

        static bool PracticeSet(int id)=>id!=Basics&&!UsesDraft(Lessons[id].steps[0].id);
        void StartLesson(int id)
        {
            if(PracticeSet(id)&&!ConfirmCanvas())return;
            SaveLessonResume();challengeMode=practiceChallenge;
            practicePalette=null;
            lessonGroup=Lessons[id].group;
            lessonCheckpoint=hasDraft;
            if(hasDraft)
            {
                string path=Checkpoint("Before tutorial");
                if(!File.Exists(returnCheckpoint))returnCheckpoint=path;
            }
            choosingLesson=false;DismissWelcome();BackToDesign();ResumeAdvanced();
            course=id;lessonProgress=0;
            if(PracticeSet(id))
            {
                var next=id==DrawingLesson?SingleTile.Create(PixelTools.Blank(D.size),D.size,0,BorderStyle.Soft):Library.Preset(0);
                next.title=Lessons[id].title;
                next.animate=false;next.syncStart=true;next.rules.omit=id==RulesLesson;
                Undo.RegisterCompleteObjectUndo(draft,"Start tutorial");
                draft.design=next;draft.map=new Patch();draft.map.Reset(0);
                draft.physicsMaterial=null;draft.stepSound=null;draft.particles=null;draft.prop=null;
                ResetPanels();cell=46;view=0;paused=true;QueueSave();
                PreparePractice(CurrentLesson.steps[0].id);
                if(id==DrawingLesson){sourceTool=0;sourceBrush=1;sourceColor=0x599547;sourceGrid=true;sourceRevision++;}
                if(id==AnimationLesson){cell=56;motionPatch=true;playRate=1;}
                if(id==RulesLesson){studioRules.test=124;studioRules.row=0;paintTool=0;mapCompare=false;}
            }
            VisitLesson(0);
        }
    }
}
