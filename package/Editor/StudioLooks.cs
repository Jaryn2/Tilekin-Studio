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
        [Serializable] sealed class CollectionLook
        {
            public string name;
            public ArtDirection art;
            public int[] palette;
            public int block,outline,levels,ink,detail,contrast,warmth,light;
            public static CollectionLook From(Blueprint b,string name)
            {
                var palette=b.customPalette.Length>0?b.customPalette:b.Find(PartType.Surface)?.colors??Library.Scheme(0);
                return new CollectionLook{name=name,art=JsonUtility.FromJson<ArtDirection>(JsonUtility.ToJson(b.look)),
                    palette=palette.ToArray(),block=b.tools.block,outline=b.tools.outline,ink=b.tools.ink,
                    levels=b.tools.levels,detail=b.tools.detail,contrast=b.contrast,warmth=b.temperature,light=b.brightness};
            }
        }
        [Serializable] sealed class StyleBundle
        {
            public int format=1;
            public List<CollectionLook> entries=new List<CollectionLook>();
        }
        string LooksFile=>Path.Combine(DataRoot,"Looks.json");
        StyleBundle styles;
        int selectedLook,lookPage;
        bool usePattern=true,useColors=true,useFinish=true;
        string lookTitle="My terrain";
        void LoadLooks()
        {
            styles=new StyleBundle();
            for(int i=0;i<6;i++)
            {
                var b=Library.Preset(i*4);b.look=ArtDirection.Example(i);b.tools.outline=i%2;
                styles.entries.Add(CollectionLook.From(b,ArtDirection.Names[i]));
            }
            if(File.Exists(LooksFile))Run(()=>ReadStyles(LooksFile,false));
            selectedLook=lookPage=0;ClearThumbs();
        }
        void ReadStyles(string path,bool persist)
        {
            if(new FileInfo(path).Length>8*1024*1024)throw new InvalidDataException("Choose a style pack smaller than 8 MB.");
            var incoming=JsonUtility.FromJson<StyleBundle>(File.ReadAllText(path));
            if(incoming?.format!=1||incoming.entries==null||styles.entries.Count+incoming.entries.Count>102)
                throw new InvalidDataException("Choose a Tilekin style pack. Your library holds 96 custom styles.");
            foreach(var s in incoming.entries)
            {
                if(s?.art==null||string.IsNullOrWhiteSpace(s.name)||s.palette==null||s.palette.Length<1||s.palette.Length>256||
                    s.palette.Any(c=>c<0||c>0xffffff))
                    throw new InvalidDataException("The pack contains an incomplete look.");
                s.art.Validate();var test=Library.Preset(0);TransferLook(test,s,true,true,true);
            }
            SaveLooks(styles.entries.Concat(incoming.entries).ToList(),persist);
        }
        void SaveLooks(List<CollectionLook> next,bool persist=true)
        {
            if(next.Count>102)throw new InvalidOperationException("Remove a saved look to make space.");
            if(persist)
            {
                Directory.CreateDirectory(DataRoot);
                string json=JsonUtility.ToJson(new StyleBundle{entries=next.Skip(6).ToList()});
                if(System.Text.Encoding.UTF8.GetByteCount(json)>8388608)throw new InvalidOperationException("The library is full. Export a backup and remove a look.");
                File.WriteAllText(LooksFile+".tmp",json);
                if(File.Exists(LooksFile))File.Replace(LooksFile+".tmp",LooksFile,null);else File.Move(LooksFile+".tmp",LooksFile);
            }
            styles.entries=next;selectedLook=next.Count-1;lookPage=selectedLook/6;ClearThumbs();
        }
        static void TransferLook(Blueprint b,CollectionLook s,bool art,bool colors,bool finish)
        {
            if(art)b.look=JsonUtility.FromJson<ArtDirection>(JsonUtility.ToJson(s.art));
            if(colors)
            {
                b.customPalette=s.palette.ToArray();
                foreach(var layer in b.parts.Where(l=>!l.locked&&!l.lockColor))
                    layer.colors=Pigment.Spread(s.palette,6);
            }
            if(finish)
            {
                b.tools.block=s.block;b.tools.outline=s.outline;b.tools.ink=s.ink;b.tools.levels=s.levels;
                b.tools.detail=s.detail;b.brightness=s.light;b.temperature=s.warmth;b.contrast=s.contrast;
            }
            b.Accept();
        }
        Blueprint Styled(Blueprint source,int i)
        {
            var b=CopyOf(source);
            TransferLook(b,styles.entries[i],usePattern,useColors,useFinish);return b;
        }
        void BatchStyle(StudioDesign[] targets)
        {
            var plans=targets.Select(t=>Styled(t.design,selectedLook)).ToArray();
            var dir=Folder("Assets","Styled terrains");
            try
            {
                for(int i=0;i<targets.Length;i++)
                {
                    var asset=Instantiate(targets[i]);asset.design=plans[i];asset.hideFlags=HideFlags.None;
                    AssetDatabase.CreateAsset(asset,AssetDatabase.GenerateUniqueAssetPath(dir+"/"+SafeName(plans[i].title)+".asset"));
                }
                AssetDatabase.SaveAssets();EditorGUIUtility.PingObject(AssetDatabase.LoadMainAssetAtPath(dir));
            }
            catch{AssetDatabase.DeleteAsset(dir);throw;}
        }
        void LooksStage(Rect a)
        {
            StageCaption(a,"Style library","Preview each look on your terrain before applying it.");
            float w=(a.width-6)/2,h=(a.height-105)/3;
            for(int k=0;k<6&&6*lookPage+k<styles.entries.Count;k++)
            {
                int i=lookPage*6+k;
                var r=new Rect(a.x+k%2*(w+6),a.y+52+k/2*(h+5),w,h);
                if(KeyButton(r,"",selectedLook==i,styles.entries[i].name))selectedLook=i;
                GUI.DrawTexture(new Rect(r.x+5,r.y+5,r.width-10,Math.Max(1,r.height-35)),Thumb(85000+i,()=>MapCard(Styled(D,i),draft.map)),ScaleMode.ScaleToFit);
                Label(new Rect(r.x+8,r.yMax-28,r.width-16,25),styles.entries[i].name,12,i==selectedLook?Aqua:Chalk,true,TextAnchor.MiddleCenter);
            }
            int pages=(styles.entries.Count+5)/6;
            using(new EditorGUI.DisabledScope(lookPage==0))
                if(KeyButton(new Rect(a.x,a.yMax-32,85,30),"Previous"))lookPage--;
            Label(new Rect(a.x+89,a.yMax-32,a.width-178,30),(lookPage+1)+" / "+pages,12,Faint,false,TextAnchor.MiddleCenter);
            using(new EditorGUI.DisabledScope(lookPage==pages-1))
                if(KeyButton(new Rect(a.xMax-85,a.yMax-32,85,30),"Next"))lookPage++;
        }
        void LooksOptions()
        {
            var entry=styles.entries[selectedLook];Title(entry.name);
            Row();foreach(int c in entry.palette.Take(16))EditorGUI.DrawRect(GUILayoutUtility.GetRect(1,23,GUILayout.ExpandWidth(true)),ColorOf(c));End();
            EditorGUI.BeginChangeCheck();
            usePattern=Toggle("Pattern stack",usePattern);useColors=Toggle("Layer colors",useColors);useFinish=Toggle("Workshop finish",useFinish);
            if(EditorGUI.EndChangeCheck())ClearThumbs();
            Note("Finish transfers pixel blocks, outline, detail, levels and grading. Geometry and map stay in place.");
            using(new EditorGUI.DisabledScope(!usePattern&&!useColors&&!useFinish))
            {
                if(Primary("Apply to current design"))Run(()=>{
                    var b=Styled(D,selectedLook);Checkpoint("Before style");Undo.RegisterCompleteObjectUndo(draft,"Apply look");
                    draft.design=b;patternIndex=0;Invalidate();QueueSave();ShowNotification(new GUIContent("Style applied"));
                });
                var targets=Selection.objects.OfType<StudioDesign>().Where(AssetDatabase.Contains).ToArray();
                using(new EditorGUI.DisabledScope(targets.Length==0))
                    if(Btn("Style copies of selected designs ("+targets.Length+")",Height(29)))Run(()=>BatchStyle(targets));
            }
            Note("Select Studio Design assets in Unity’s Project window to create styled copies.");
            Title("My collection");
            lookTitle=EditorGUILayout.TextField("Name",lookTitle);
            if(Btn("Save current look",Height(28)))Run(()=>SaveLooks(styles.entries.Append(CollectionLook.From(D,SafeName(lookTitle))).ToList()));
            if(selectedLook>=6&&Btn("Remove selected look")&&EditorUtility.DisplayDialog("Remove this look?",entry.name,"Remove","Cancel"))
                Run(()=>SaveLooks(styles.entries.Where((v,i)=>i!=selectedLook).ToList()));
            Row();
            if(Btn("Import pack"))Run(()=>{
                string f=EditorUtility.OpenFilePanel("Load styles","","tilekinstyles");if(f!="")ReadStyles(f,true);
            });
            using(new EditorGUI.DisabledScope(styles.entries.Count==6))
                if(Btn("Export saved looks"))Run(()=>{
                    string f=EditorUtility.SaveFilePanel("Share saved looks","","Collection","tilekinstyles");
                    if(f!="")File.WriteAllText(f,JsonUtility.ToJson(new StyleBundle{entries=styles.entries.Skip(6).ToList()}));
                });
            End();
        }
    }
}
