using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Net.Http;
using UnityEngine;
using UnityEditor;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        readonly List<(string topic,string body)> helpArticles=new List<(string,string)>();
        string manualQuery="",updateMessage="Checks public releases on GitHub only when requested.";
        int manualChoice;
        bool checkingUpdate;
        string reviewDiagnostics;
        int installMask=1;
        void LoadHelp()
        {
            helpArticles.Clear();manualChoice=0;manualQuery="";
            string dir=Path.GetDirectoryName(GuidePath());
            if(Directory.Exists(dir))
            {
                foreach(var file in Directory.GetFiles(dir,"*.md").OrderBy(s=>s).Concat(new[]{Path.Combine(dir,"../CHANGELOG.md")}))
                {
                    if(!File.Exists(file))continue;
                    string title=Path.GetFileNameWithoutExtension(file);
                    foreach(string section in Regex.Split(File.ReadAllText(file),@"(?m)^#{1,4} "))
                    {
                        int split=section.IndexOf('\n');
                        if(split<0||section.Substring(split).Trim().Length==0)continue;
                        string body=Regex.Replace(section.Substring(split).Trim(),@"!?\[([^\]]+)\]\([^)]+\)","$1").Replace("**","").Replace("`","");
                        helpArticles.Add((title+"   /   "+section.Substring(0,split).Trim(),body));
                    }
                }
            }
            foreach(var item in Glossary){var t=item.Split('|');helpArticles.Add(("Glossary   /   "+t[0],t[1]));}
        }
        void HelpStage(Rect a)
        {
            Label(new Rect(a.x,a.y,a.width-109,30),"Tilekin Studio help",17,Chalk,true);
            if(KeyButton(new Rect(a.xMax-102,a.y,102,30),"Changelog"))
            {manualQuery="CHANGELOG";deskScroll=Vector2.zero;manualChoice=0;}
            Label(new Rect(a.x,a.y+39,62,25),"Search",12,Faint,true);
            string q=EditorGUI.TextField(new Rect(a.x+64,a.y+39,a.width-64,25),manualQuery);
            if(q!=manualQuery){manualQuery=q;deskScroll=Vector2.zero;manualChoice=0;}
            var results=helpArticles.Where(h=>h.topic.IndexOf(manualQuery,StringComparison.OrdinalIgnoreCase)>=0||
                h.body.IndexOf(manualQuery,StringComparison.OrdinalIgnoreCase)>=0).ToArray();
            if(results.Length==0){Label(new Rect(a.x,a.y+75,a.width,34),"No matches. Try brush, slope or frames.",12,Faint);return;}
            manualChoice=Mathf.Clamp(manualChoice,0,results.Length-1);
            var article=results[manualChoice];
            float width=a.width-19;
            var style=Font(13,Chalk,false,TextAnchor.UpperLeft);style.wordWrap=true;
            var content=new GUIContent(article.body);
            float h=style.CalcHeight(content,width-20)+20;
            var box=new Rect(a.x,a.y+74,a.width,a.height-74);
            deskScroll=GUI.BeginScrollView(box,deskScroll,new Rect(0,0,width,h+38*results.Length));
            float y=0;
            for(int i=0;i<results.Length;i++)
            {
                if(NavButton(new Rect(0,y,width,34),results[i].topic,Book,i==manualChoice,results[i].topic))
                {manualChoice=i;deskScroll.y=i*38;Repaint();}
                y+=38;
                if(i==manualChoice)
                {
                    GUI.Label(new Rect(10,y+3,width-20,h-6),content,style);y+=h;
                }
            }
            GUI.EndScrollView();
        }
        void HelpOptions()
        {
            Title("Tilekin Studio   /   "+VersionManager.AssetVersion);
            Note("Search the installed handbook and change history. Open the illustrated guide for screenshots.");
            if(Btn("Open illustrated guide"))OpenGuide();
            if(Btn("Choose a tutorial"))BeginLesson();
            if(Btn("Install example designs")){if(home)ResumeAdvanced();ShowDesk(Showcase);deskControls=true;GUIUtility.ExitGUI();}
            Title("Updates");
            bool beta=EditorPrefs.GetBool(Pref("allowBeta"));
            if(Toggle("Include previews",beta)!=beta)
            {EditorPrefs.SetBool(Pref("allowBeta"),!beta);updateMessage="Check the selected channel for updates.";}
            Note("This filter applies to release checks. Git installs follow main, which may include beta or release candidate builds.");
            Note(updateMessage);
            using(new EditorGUI.DisabledScope(checkingUpdate))if(Btn("Check for updates"))CheckUpdates();
            if(Btn("Open Version Manager"))VersionManager.Open();
            Title("Troubleshooting");
            if(Btn("Review diagnostics"))reviewDiagnostics=Diagnostics();
            if(reviewDiagnostics!=null)reviewDiagnostics=EditorGUILayout.TextArea(reviewDiagnostics,Height(122));
            if(reviewDiagnostics!=null&&Btn("Copy reviewed text")){EditorGUIUtility.systemCopyBuffer=reviewDiagnostics;ShowNotification(new GUIContent("Diagnostics copied"));}
            Note("Copies version, dependencies, renderer, cache and design statistics. No files are uploaded.");
            Health();
        }
        [Serializable] sealed class ReleaseEntry { public string tag_name="";public bool draft=false,prerelease=false; }
        [Serializable] sealed class ReleaseFeed { public ReleaseEntry[] entries=null; }
        internal static bool ReleaseAllowed(string tag,bool prerelease,bool includeBeta) =>
            !string.IsNullOrEmpty(tag)&&(includeBeta||!prerelease&&!tag.Contains("-"));
        internal static bool LaterVersion(string tag,string installed)
        {
            if(string.IsNullOrWhiteSpace(tag)||string.IsNullOrWhiteSpace(installed))return false;
            string[] Parts(string s)=>s.TrimStart('v').Split('+')[0].Split(new[]{'-'},2);
            var a=Parts(tag);var b=Parts(installed);
            if(!Version.TryParse(a[0],out var left)||!Version.TryParse(b[0],out var right))return false;
            if(left!=right)return left>right;
            if(b.Length==1)return false;
            if(a.Length==1)return true;
            var x=a[1].Split('.');var y=b[1].Split('.');
            for(int i=0;i<Math.Min(x.Length,y.Length);i++)
            {
                if(x[i]==y[i])continue;
                bool nx=int.TryParse(x[i],out int n),ny=int.TryParse(y[i],out int m);
                if(nx!=ny)return !nx;
                return nx?n>m:string.CompareOrdinal(x[i],y[i])>0;
            }
            return x.Length>y.Length;
        }
        async void CheckUpdates()
        {
            if(checkingUpdate)return;
            bool allowBeta=EditorPrefs.GetBool(Pref("allowBeta"));checkingUpdate=true;updateMessage="Checking GitHub…";
            try
            {
                using var client=new HttpClient{Timeout=TimeSpan.FromSeconds(12)};
                client.DefaultRequestHeaders.UserAgent.ParseAdd("Tilekin-Studio/8");
                string body=await client.GetStringAsync("https://api.github.com/repos/Jaryn2/Tilekin-Studio/releases?per_page=20");
                var feed=JsonUtility.FromJson<ReleaseFeed>("{\"entries\":"+body+"}");
                string latest=VersionManager.AssetVersion;
                foreach(var item in feed.entries)if(!item.draft&&ReleaseAllowed(item.tag_name,item.prerelease,allowBeta)&&LaterVersion(item.tag_name,latest))latest=item.tag_name;
                updateMessage=latest==VersionManager.AssetVersion?"No newer version in this channel.":"Update available   ·   "+latest;
            }
            catch(Exception){updateMessage="Could not check GitHub. Check your connection or open Releases in Version Manager.";}
            finally{checkingUpdate=false;if(this)Repaint();}
        }
        void InstallExamples(string parent,int mask)
        {
            if((mask&1023)==0)return;
            string path=Folder(parent,"Tilekin Examples");
            int count=0;
            try
            {
                for(int i=0;i<10;i++)if((mask&(1<<i))!=0)
                {
                    if(!Application.isBatchMode&&EditorUtility.DisplayCancelableProgressBar("Installing examples",TourNames[i],i/10f))break;
                    var sample=CreateInstance<StudioDesign>();
                    try{Tour(sample,i);AssetDatabase.CreateAsset(sample,path+"/"+TourNames[i]+".asset");count++;}
                    finally{if(!AssetDatabase.Contains(sample))DestroyImmediate(sample);}
                }
                if(count>0){AssetDatabase.SaveAssets();EditorGUIUtility.PingObject(AssetDatabase.LoadMainAssetAtPath(path));}
                else AssetDatabase.DeleteAsset(path);
                ShowNotification(new GUIContent(count+" designs installed"));
            }
            finally{EditorUtility.ClearProgressBar();}
        }
    }
}
