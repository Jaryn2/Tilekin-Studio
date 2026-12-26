using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        [Serializable] sealed class LessonState
        {
            public int course,step,progress,neighbor,rule,tool,ink;
            public string name,checkpoint;
            public WorkspaceState workspace;
            public TestMap map;
            public bool challenge;
        }
        string LessonPath=>Path.Combine(DataRoot,"Lesson.json");
        string lessonQuery="";
        bool practiceChallenge,challengeMode,hintRequested;
        bool HideHint=>challengeMode&&!hintRequested&&!lessonDone;
        static string Level(int id)=>id==3||id==9||id==13||id==14?"Advanced":
            id<=2||id==4||id==7||id==18||id==20||id==22||id==23?"Beginner":"Intermediate";
        bool MatchesLesson(int i)
        {
            if(string.IsNullOrWhiteSpace(lessonQuery))return Lessons[i].group==lessonGroup;
            var info=Lessons[i];
            var keywords=info.title+" "+info.summary+" "+LessonGroups[info.group]+" "+Level(i)+" "+string.Join(" ",info.steps.Select(s=>s.name));
            return lessonQuery.Trim().Split(' ').All(term=>keywords.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0);
        }
        void LessonForPage()
        {
            int target=Array.FindIndex(Lessons,l=>l.page==workPage);
            if(workPage==5&&helpKey!=null&&Lessons[10].keys.Contains(helpKey))target=10;
            if(target<0)target=0;
            BeginLesson();lessonGroup=Lessons[target].group;
            lessonQuery=Lessons[target].title;Repaint();
        }
        void SaveLessonResume()
        {
            if(lesson<0||!draft||!hasDraft||lessonProgress==(1<<CurrentLesson.steps.Length)-1)return;
            try
            {
                var state=new LessonState{course=course,step=lessonIndex,progress=lessonProgress,name=CurrentLesson.title,
                    workspace=AdvancedSnapshot(),map=testMap,neighbor=studioRules.test,rule=studioRules.row,
                    tool=paintTool,ink=sourceColor,checkpoint=returnCheckpoint,challenge=challengeMode};
                Directory.CreateDirectory(DataRoot);
                File.WriteAllText(LessonPath+".tmp",JsonUtility.ToJson(state));
                if(File.Exists(LessonPath))File.Replace(LessonPath+".tmp",LessonPath,null);
                else File.Move(LessonPath+".tmp",LessonPath);
                EditorPrefs.SetString(Pref("resume"),state.name+"   ·   "+(state.step+1)+"/"+CurrentLesson.steps.Length);
            }
            catch(Exception e){Debug.LogWarning("Could not save the tutorial position. "+e.Message);}
        }
        void ResumeLesson()
        {
            var state=JsonUtility.FromJson<LessonState>(File.ReadAllText(LessonPath));
            if(state==null||(uint)state.course>=Lessons.Length||Lessons[state.course].title!=state.name||
                (uint)state.step>=Lessons[state.course].steps.Length||state.workspace==null)
                throw new InvalidDataException("The saved lesson changed. Start a new practice set.");
            if(!ConfirmCanvas())return;
            var old=AdvancedSnapshot();
            string backup=Checkpoint("Before resuming tutorial");
            try{ApplySnapshot(state.workspace);}
            catch{ApplySnapshot(old);throw;}
            returnCheckpoint=File.Exists(state.checkpoint)?state.checkpoint:backup;
            choosingLesson=false;BackToDesign();ResumeAdvanced();paintDirty=true;
            course=state.course;lessonGroup=CurrentLesson.group;lessonProgress=state.progress;
            challengeMode=state.challenge;sourceColor=state.ink;sourceRevision++;
            if(state.map?.Valid==true)LoadTest(state.map);
            studioRules.test=state.neighbor;studioRules.row=state.rule;paintTool=state.tool;
            originals.Clear();options.Clear();VisitLesson(state.step);QueueSave();
        }
        void StopLesson(bool finished)
        {
            if(!finished||lessonProgress!=(1<<CurrentLesson.steps.Length)-1)SaveLessonResume();
            else if(EditorPrefs.GetString(Pref("resume")).StartsWith(CurrentLesson.title+"   ·",StringComparison.Ordinal))
                EditorPrefs.DeleteKey(Pref("resume"));
            lesson=-1;challengeMode=false;
        }
        float LessonSearch(float left,float width,float top,bool narrow)
        {
            float actions=narrow?94:135;
            float length=width-actions-8;
            var box=new Rect(left,top,length,28);
            var search=new GUIStyle(EditorStyles.toolbarSearchField){fixedHeight=28,alignment=TextAnchor.MiddleLeft,fontSize=12};
            GUI.SetNextControlName("SearchLessons");
            string next=EditorGUI.TextField(box,lessonQuery,search);
            if(next!=lessonQuery){lessonQuery=next;lessonScroll=Vector2.zero;}
            if(lessonQuery==""&&GUI.GetNameOfFocusedControl()!="SearchLessons")
                Label(new Rect(left+22,top,length-26,28),"Search all lessons",11,EditorGUIUtility.isProSkin?Color.white:Color.black);
            if(lessonQuery!=""&&KeyButton(new Rect(left+length-26,top+2,24,24),"×",false,"Clear lesson search"))
            {lessonQuery="";lessonScroll=Vector2.zero;GUI.FocusControl(null);}
            if(KeyButton(new Rect(left+length+8,top,actions,28),practiceChallenge?"Challenge on":"Challenge",practiceChallenge,"Repeat a lesson with hints hidden until you ask"))
                practiceChallenge=!practiceChallenge;
            top+=34;
            string resume=EditorPrefs.GetString(Pref("resume"));
            if(lesson<0&&resume!=""&&File.Exists(LessonPath))
            {
                if(KeyButton(new Rect(left,top,width,28),"Resume   /   "+resume,false,"Checkpoint this draft and reopen your last unfinished lesson",Jade))
                {Run(ResumeLesson);GUIUtility.ExitGUI();}
                top+=34;
            }
            return top;
        }
    }
}
