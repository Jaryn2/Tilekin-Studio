using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        readonly List<string> lastSettings=new List<string>();
        string notebookKey="0/Mix %",otherKey="0/Block size",renderKey,settingQuery="";
        int notebookFilter,recipeChoice;
        bool applicable=true,animateExample=true;
        readonly Texture2D[] panels=new Texture2D[4];
        readonly string[] captions=new string[4];
        static readonly string[] PairIdeas={"Block size|Mix %|Detail %|Outline","Thickness|Roots|Vines|Rise %","Width in tiles|Gap|Chance %",
            "Hue|Saturation|Warmth","Patch size|Avoid repeats|Use weights","Grass cover|Snow caps|Cliff depth|Sun strength",
            "Speed|Frames|Rest ticks|Reverse","Rain|Wetness|Wind|Moss","Shape|Feature","Trace alpha|Move factor|Step damage",
            "Lighting PNGs|Settings JSON|Separate maps","First layer|Last layer|Compare tile"};
        void RememberSetting(string key)
        {
            if(Event.current.type==EventType.Layout||Event.current.type==EventType.Repaint)return;
            string full=workPage+"/"+key;
            if(lastSettings.Count>0&&lastSettings[0]==full)return;
            lastSettings.Remove(full);lastSettings.Insert(0,full);
            if(lastSettings.Count>16)lastSettings.RemoveAt(16);
            EditorPrefs.SetString(Pref("lastSettings"),string.Join("|",lastSettings));
        }
        void ClearNotebook()
        {
            for(int i=0;i<4;i++)DisposeTexture(ref panels[i]);
            renderKey=null;
        }
        static int PageOf(string key)=>int.Parse(key.Substring(0,key.IndexOf('/')));
        static string ShortKey(string key)=>key.Substring(key.IndexOf('/')+1);
        void PickExample(string key)
        {
            int p=PageOf(key);
            notebookKey=key;otherKey=p+"/"+PairIdeas[p].Split('|').First(t=>t!=ShortKey(key));
        }
        void OpenNotebook()
        {
            if(workshop&&helpKey!=null)PickExample(workPage+"/"+helpKey);
            notebookFilter=0;settingQuery="";ClearNotebook();
        }
        bool Relevant(int p,string key)
        {
            if(!applicable)return true;
            if(p==1&&D.view!=View.Platformer)return key=="Switch to platformer";
            if(p==6&&!D.animate)return key=="Animate";
            if(p==7&&!W.weather.enabled)return key=="Enable";
            if(p==3&&W.adjustments.Count==0&&"Grade|Hue|Saturation|Lightness|Contrast|Warmth".Split('|').Contains(key))return false;
            if(key=="Friction")return W.customFriction;
            if(key=="Emission min")return W.lighting;
            if(key=="Switch to platformer")return false;
            if(key=="Outline ink")return W.outline>0;
            if(key=="Rung gap"||key=="Rail")return W.platform.ladder;
            if(key=="Hits to break")return W.platform.destructible;
            if(key=="Ticks right"||key=="Ticks up")return W.continuous;
            if(key=="Apply canvas"||key=="Link canvas")return HasCanvas;
            if(p==5&&W.surfaces.Count<2&&new[]{"Strength %","Depth","Quarter turns","Foam FPS","Swap view","Transition"}.Contains(key))return false;
            return true;
        }
        // Use a deterministic sample so changing a preview never mutates the design.
        Comparison RangeExample(string full)
        {
            int p=PageOf(full);string name=ShortKey(full);
            var d=Library.Preset(0);d.size=16;
            var w=d.tools;w.second=54;
            var ledge=w.platform;ledge.enabled=p==1;
            if(p==1){d.view=View.Platformer;ledge.thickness=8;}
            var grade=new Adjustment();w.adjustments.Add(grade);
            int cellId=Connections.Index(4,0,0,0);
            Comparison Range(int a,int b,Action<int> set)
            {
                int[] Render(int v){set(v);return new Loom(d).Tile(cellId,0);}
                return new Comparison(Render(a),Render(b),a.ToString(),b.ToString());
            }
            switch(name)
            {
                case "Mix %":return Range(0,100,v=>w.mix=v);
                case "Block size":return Range(1,16,v=>w.block=v);
                case "Outline":return Range(0,6,v=>w.outline=v);
                case "Detail %":return Range(0,100,v=>w.detail=v);
                case "Thickness":return Range(1,16,v=>ledge.thickness=v);
                case "Rise %":return Range(-100,100,v=>ledge.slope=v);
                case "Roots":return Range(0,16,v=>ledge.roots=v);
                case "Vines":return Range(0,16,v=>ledge.vines=v);
                case "Warmth":return Range(-80,80,v=>grade.warmth=v);
                case "Contrast":return Range(-100,100,v=>grade.contrast=v);
                case "Saturation":return Range(-100,100,v=>grade.saturation=v);
                case "Lightness":return Range(-80,80,v=>grade.light=v);
                case "Snow caps":d.relief.enabled=true;return Range(0,100,v=>d.relief.snow=v);
                case "Grass cover":d.relief.enabled=true;return Range(0,100,v=>d.relief.turf=v);
                default:return Illustrate(p,name,0,true);
            }
        }
        void NotebookStage(Rect a)
        {
            if(renderKey!=notebookKey+"|"+otherKey)
            {
                for(int row=0;row<2;row++)
                {
                    var pair=RangeExample(row==0?notebookKey:otherKey);
                    WriteExample(ref panels[row*2],pair.left);WriteExample(ref panels[row*2+1],pair.right);
                    captions[row*2]=pair.a;captions[row*2+1]=pair.b;
                }
                renderKey=notebookKey+"|"+otherKey;
            }
            Label(new Rect(a.x,a.y,a.width-110,30),"Setting examples",16,Chalk,true);
            if(KeyButton(new Rect(a.xMax-104,a.y,104,30),animateExample&&!reduceMotion?"Freeze":"Play preview"))
            {
                if(reduceMotion)ShowNotification(new GUIContent("Turn off Reduce motion in Settings"));
                else animateExample=!animateExample;
            }
            float h=(a.height-38)*.5f,n=Mathf.Min((a.width-24)/2,h-51);
            for(int j=0;j<2;j++)
            {
                string key=j==0?notebookKey:otherKey;
                float y=a.y+38+j*h;
                Label(new Rect(a.x,y,a.width,24),Pages[PageOf(key)]+"   /   "+ShortKey(key),13,Honey,true);
                for(int i=0;i<2;i++)
                {
                    var r=new Rect(a.center.x+(i==0?-n-8:8),y+24,n,n);
                    EditorGUI.DrawRect(r,Back);GUI.DrawTexture(r,panels[j*2+i]);
                    if(i==1&&animateExample&&!reduceMotion)
                    {
                        float t=.48f+.34f*Mathf.Cos((float)EditorApplication.timeSinceStartup*2);
                        GUI.BeginGroup(new Rect(r.x,r.y,n*t,n));EditorGUI.DrawRect(new Rect(0,0,n,n),Back);
                        GUI.DrawTexture(new Rect(0,0,n,n),panels[j*2]);GUI.EndGroup();
                        EditorGUI.DrawRect(new Rect(r.x+n*t,r.y,1,n),Aqua);
                    }
                    Label(new Rect(r.x,r.yMax,n,21),captions[2*j+i],11,Faint,true,TextAnchor.MiddleCenter);
                }
            }
        }
        void ApplyCombo(int choice)
        {
            Checkpoint("Before Workshop combination");
            Undo.RegisterCompleteObjectUndo(draft,"Apply Workshop combination");
            PinDesign(D,"Before combination");
            switch(choice)
            {
                case 0:W.block=2;W.levels=6;W.outline=1;W.detail=75;break;
                case 1:W.weather.enabled=true;W.weather.rain=65;W.weather.wet=80;W.weather.wind=24;break;
                case 2:ChangeLayout(2);ApplyProfile(W.platform,D.size,4);W.platform.floating=true;break;
                case 3:D.relief.enabled=true;D.relief.snow=82;D.relief.depth=Math.Min(D.size,4);D.relief.light=72;break;
            }
            QueueSave();Invalidate();ShowDesk(CompareDesk);
        }
        void NotebookOptions()
        {
            int p=PageOf(notebookKey);
            Title(ShortKey(notebookKey));
            Note(ExampleTip(p,ShortKey(notebookKey)));
            Row();
            if(Btn("Edit setting"))
            {
                switch(ShortKey(notebookKey))
                {
                    case "Timeline and GIF export":NavigateDesk(AnimationDesk);break;
                    case "Inspect all tiles":NavigateDesk(Gallery);break;
                    case "Test rules":NavigateDesk(RuleDesk);break;
                    case "Export preview":NavigateDesk(Publish);break;
                    case "Inspect collisions on map":NavigateDesk(Sandbox);break;
                    default:OpenStar(p,ShortKey(notebookKey));break;
                }
                GUIUtility.ExitGUI();
            }
            bool star=stars.Contains(notebookKey);
            if(Btn(star?"Unfavorite":"Favorite"))
            {
                if(!stars.Remove(notebookKey))stars.Add(notebookKey);
                EditorPrefs.SetString(Pref("stars"),string.Join("|",stars));
            }
            if(Btn("Tutorial")){int old=workPage;workPage=p;LessonForPage();workPage=old;GUIUtility.ExitGUI();}
            End();
            Title("Try together");
            Row();foreach(string k in PairIdeas[p].Split('|'))if(k!=ShortKey(notebookKey)&&Btn(k))otherKey=p+"/"+k;End();
            recipeChoice=Choose("Combination",recipeChoice,new[]{"Chunky pixels","Rain and wind","Hanging islands","Snowy cliffs"});
            if(Btn("Apply and compare")){Run(()=>ApplyCombo(recipeChoice));GUIUtility.ExitGUI();}
            Note("Saves a checkpoint first. Hanging islands switches to Platform.");
            Title("Browse settings");
            notebookFilter=GUILayout.Toolbar(notebookFilter,new[]{"All","Favorites","Recent"},Height(28));
            settingQuery=EditorGUILayout.TextField("Search",settingQuery);
            applicable=Toggle("Relevant only",applicable);
            var all=IndexText.SelectMany((s,i)=>s.Split('|').Select(k=>i+"/"+k));
            var list=notebookFilter==2?lastSettings.AsEnumerable():notebookFilter==1?stars.OrderBy(x=>x):all;
            int shown=0;
            foreach(string key in list)
            {
                int page=PageOf(key);string k=ShortKey(key);
                string name=Pages[page]+"   /   "+k;
                if(!Relevant(page,k)||name.IndexOf(settingQuery,StringComparison.OrdinalIgnoreCase)<0)continue;
                Row();if(Btn(name)){PickExample(key);deskControls=false;panelScroll=Vector2.zero;}
                if(Btn("Pair",Width(48))){otherKey=key;deskControls=false;}End();shown++;
            }
            if(shown==0)Note("No matching controls. Clear the search or turn off Relevant only. Use Favorite to save a setting.");
        }
    }
}
