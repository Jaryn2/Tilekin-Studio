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
        sealed class Finding
        {
            public string label,detail;
            public int id,frame,fix;
        }
        readonly List<Finding> findings=new List<Finding>();
        int findingIndex,scanRevision,qualityGap;
        bool externalSheet,qualityReturn;
        void ScanDesign()
        {
            try{AnalyzeTiles();}
            catch(OperationCanceledException){findings.Clear();scanRevision=-1;}
            finally{if(!Application.isBatchMode)EditorUtility.ClearProgressBar();}
        }
        void AnalyzeTiles()
        {
            findings.Clear();findingIndex=0;scanRevision=revision;
            void Add(string title,string detail,int id=-1,int frame=0,int fix=0)
            {
                findings.Add(new Finding{label=title,detail=detail,id=id,frame=frame,fix=fix});
            }
            var b=CopyOf(D);b.Accept();
            int n=b.size;
            var renderer=new Loom(b);
            var cells=Enumerable.Range(0,64).Select(i=>renderer.Tile(i,0)).ToArray();
            var fill=cells[46];
            if(b.view!=View.Isometric)
            {
                int worst=0;
                for(int axis=0;axis<2;axis++)
                {
                    int count=0;
                    for(int i=0;i<n;i++)
                    {
                        int l=fill[axis==0?i*n:i],r=fill[axis==0?i*n+n-1:i+n*(n-1)];
                        if((l<0)!=(r<0)||l>=0&&r>=0&&Enumerable.Range(0,3).Any(j=>Math.Abs((l>>(8*j)&255)-(r>>(8*j)&255))>75))count++;
                    }
                    worst=Math.Max(worst,count);
                }
                if(worst>n/4)Add("Possible fill seam",worst+" of "+n+" opposing pixels differ sharply. Check a repeated patch in Pixels with Wrap enabled.",46);
                if(fill.Any(x=>x<0))Add("Transparent fill",fill.Count(x=>x<0)+" clear pixels in the full tile. Check for accidental holes.",46);
            }
            int missingCell=Array.FindIndex(cells,0,47,t=>t.All(p=>p<0));
            if(missingCell>=0)Add("Empty connection",PieceName(missingCell)+" is completely clear. Inspect hidden layers or pixel overrides.",missingCell);
            if(!b.rules.omit&&b.rules.layout==RuleLayout.CustomOnly)
            {
                int missingCount=0,first=0;
                for(int mask=0;mask<256;mask++)if(!b.rules.custom.Any(c=>c.Matches(mask)))
                {if(missingCount++==0)first=Connections.Index(mask,0,0,0);}
                if(missingCount>0)Add("Rules use fallback",missingCount+" of 256 neighborhoods are uncovered. Add automatic rules behind your custom ones if this is unintended.",first,0,1);
            }
            if(b.randomFill&&cells.Skip(47).Take(9).All(t=>t.SequenceEqual(fill)))
                Add("Repeated fill","All ten fill variants are identical on frame one. Try increasing surface noise.",46);
            int different=0,blank=-1,blankFrame=0;
            for(int f=1;f<b.Frames;f++)
            {
            if(n>=32)Progress((float)f/b.Frames,"Inspecting frame "+(f+1)+" of "+b.Frames);
            for(int k=0;k<(b.HasBackground?64:56);k++)
            {
                var image=renderer.Tile(k,f);
                if(image.SequenceEqual(cells[k]))continue;
                different++;
                if(blank<0&&image.All(v=>v<0)&&cells[k].Any(v=>v>=0)){blank=k;blankFrame=f;}
            }
            }
            if(blank>=0)Add("Frame disappears","Frame "+(blankFrame+1)+" is empty. Inspect the timeline for a missing cel.",blank,blankFrame);
            if(b.animate&&(b.Frames<2||different==0))Add("No visible motion","The rendered pieces stay still. Adjust an effect or disable animation.",46,0,2);
            if(b.collision==Collision.Polygon)
            {
                float area=0;var v=b.polygon;
                for(int i=0;i+1<v.Length;i+=2)area+=v[i]*v[(i+3)%v.Length]-v[i+1]*v[(i+2)%v.Length];
                if(v.Length<6||Math.Abs(area)<.001f)Add("Flat polygon","The collision shape has no usable area. Use a grid collider.",46,0,3);
            }
            if(b.collision==Collision.None&&b.tools.platform.oneWay)Add("One-way override","Platform settings force collisions even though the default is None. Review Platform in Workshop.");
            int gap=externalSheet?qualityGap:0;
            int limit=Math.Min(8192,SystemInfo.maxTextureSize>0?SystemInfo.maxTextureSize:8192);
            if(8*b.Frames*(n+gap)-gap>limit)Add("Atlas height","Reduce frame count, tile size or spacing to stay under "+limit+" px.");
            if(externalSheet&&gap==0)Add("Bleeding risk","Filtering can sample neighboring pixels. Add spacing for external atlases and use point filtering.",-1,0,4);
            if(unsavedCanvas)Add("Unapplied drawing","Apply your scratch canvas in Pixels before exporting.");
            if(!b.parts.Any(p=>p.visible))Add("Hidden terrain","Turn on a terrain layer before export.");
            string dep=Dependencies();if(dep!="")Add("Unity packages",dep);
            var data=new SerializedObject(draft);
            foreach(string key in AssetSlots)
            {
                var p=data.FindProperty(key);
#if UNITY_6000_7_OR_NEWER
                bool absent=!p.objectReferenceEntityIdValue.Equals(default(EntityId));
#else
                bool absent=p.objectReferenceInstanceIDValue!=0;
#endif
                if(!p.objectReferenceValue&&absent)Add("Missing "+p.displayName,"Relink this asset in Diagnostics and linked assets.");
            }
            ClearThumbs();Repaint();
        }
        void QualityStage(Rect r)
        {
            int id=findings.Count>0?findings[findingIndex].id:-1;
            StageCaption(r,"Connection sheet",id<0?"Select a tile to inspect its pixels.":PieceName(id)+"   ·   "+(id+1)+" of 64");
            float unit=Mathf.Min(r.width/8,(r.height-60)/8);
            var area=new Rect(r.center.x-4*unit,r.y+52,8*unit,8*unit);
            EditorGUI.DrawRect(area,Back);
            GUI.DrawTexture(area,Thumb(84000,()=>Texture(new Loom(CopyOf(D)).Sheet(0),8*D.size)));
            Lines(area,8,8);
            for(int k=0;k<64;k++)
            {
                var tile=new Rect(area.x+k%8*unit,area.y+k/8*unit,unit,unit);
                if(k==id)Border(tile,Honey,3);
                if(Event.current.type==EventType.MouseDown&&tile.Contains(Event.current.mousePosition)){Event.current.Use();EditCel(k,0);}
            }
        }
        void FixFinding(int fix)
        {
            if(fix==4){qualityGap=spacing=2;EditorPrefs.SetInt(Pref("gap"),2);}
            else
            {
                Checkpoint("Before quality fix");Undo.RegisterCompleteObjectUndo(draft,"Apply quality suggestion");
                if(fix==1)D.rules.layout=RuleLayout.EightNeighbors;
                if(fix==2)D.animate=false;
                if(fix==3)D.collision=Collision.Grid;
                Invalidate();QueueSave();
            }
            ScanDesign();
        }
        void QualityOptions()
        {
            Title("Review before export");
            Note("Art checks are suggestions. Transparency, still frames and repeats can be intentional.");
            EditorGUI.BeginChangeCheck();
            externalSheet=Toggle("External atlas",externalSheet);
            if(externalSheet)qualityGap=EditorGUILayout.IntSlider("Test spacing",qualityGap,0,8);
            if(EditorGUI.EndChangeCheck())scanRevision=-1;
            if(Primary("Check my tileset"))Run(ScanDesign);
            if(scanRevision!=revision){Note("Run the checks again for this design.");QualityExit();return;}
            Title(findings.Count==0?"No issues detected":findings.Count+" to review");
            for(int i=0;i<findings.Count;i++)
            {
                var f=findings[i];
                if(KeyButton(GUILayoutUtility.GetRect(1,30,GUILayout.ExpandWidth(true)),f.label,i==findingIndex))findingIndex=i;
                if(i!=findingIndex)continue;
                Note(f.detail);
                if(f.fix>0&&Btn(new[]{"","Use automatic coverage","Disable animation","Use grid collider","Use 2 px atlas spacing"}[f.fix]))
                {Run(()=>FixFinding(f.fix));GUIUtility.ExitGUI();}
                if(f.id>=0&&Btn("Inspect in Pixels"))EditCel(f.id,f.frame);
                GUILayout.Space(8);
            }
            Health();
            QualityExit();
        }
        void QualityExit()
        {
            if(qualityReturn)
            {
                if(Primary("Back to export checks"))
                {
                    desk=Publish;deskControls=true;GoAssistant(3);GUIUtility.ExitGUI();
                }
            }
            else if(Btn("Open export assistant",Height(30))){StartAssistant();GUIUtility.ExitGUI();}
        }
    }
}
