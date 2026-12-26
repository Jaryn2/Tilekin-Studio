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
        string BackupRoot=>Path.Combine(Path.GetDirectoryName(DraftPath),"Backups");
        string[] backups=Array.Empty<string>(),impact;
        int selectedBackup;
        string timingReport;
        static readonly string[] BackupParts={".png",".png.meta"," Design.asset"," Brush.asset"," Rules.asset"," Base.asset"," Animation.asset"};
        void ReadBackups()
        {
            selectedBackup=0;
            backups=Directory.Exists(BackupRoot)?Directory.GetDirectories(BackupRoot).Where(p=>File.Exists(Path.Combine(p,"target.txt")))
                .OrderByDescending(p=>File.GetLastWriteTimeUtc(Path.Combine(p,"target.txt"))).ToArray():Array.Empty<string>();
        }
        static string TargetPath(string dir)
        {
            var path=File.ReadAllText(Path.Combine(dir,"target.txt"));
            if(!path.StartsWith("Assets/",StringComparison.Ordinal)||path.Contains("\\")||path.Contains("..")||
                !Path.GetFullPath(path).StartsWith(Application.dataPath+"/",StringComparison.Ordinal))
                throw new IOException("The original export path is invalid.");
            return path;
        }
        string RestoreExport(string dir)
        {
            var prefix=TargetPath(dir);
            string Source(string file)=>Path.Combine(dir,Path.GetFileName(file));
            var files=BackupParts.Select(p=>prefix+p).Where(p=>File.Exists(Source(p))).ToArray();
            if(!BackupParts.Take(4).All(s=>files.Contains(prefix+s))||files.Any(p=>!File.Exists(p))||
                !AssetDatabase.LoadAssetAtPath<TerrainBrush>(prefix+" Brush.asset")||
                !AssetDatabase.LoadAssetAtPath<StudioDesign>(prefix+" Design.asset"))
                throw new IOException("Choose a complete backup with the original Unity set still in place.");
            string guid=AssetDatabase.AssetPathToGUID(prefix+".png");
            if(string.IsNullOrEmpty(guid)||!File.ReadLines(Source(prefix+".png.meta")).Contains("guid: "+guid))
                throw new IOException("The sprite sheet has changed identity. Restore its original folder first.");
            string manifest=Path.Combine(dir,"ids.txt");
            if(File.Exists(manifest)&&!File.ReadAllLines(manifest).SequenceEqual(files.Where(f=>!f.EndsWith(".meta")).Select(f=>AssetDatabase.AssetPathToGUID(f))))
                throw new IOException("A generated asset has been replaced. Restore its original identity before rolling back.");
            if(!File.Exists(manifest))throw new IOException("This older backup has no asset identity record. Inspect it manually with Show backups.");
            string safe=Path.Combine(BackupRoot,Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(safe);
            string Copy(string file)=>Path.Combine(safe,Path.GetFileName(file));
            AssetDatabase.SaveAssets();
            foreach(string file in files)File.Copy(file,Copy(file));
            File.Copy(manifest,Path.Combine(safe,"ids.txt"));
            File.WriteAllText(Path.Combine(safe,"target.txt"),prefix);
            try
            {
                foreach(string file in files)File.Copy(Source(file),file,true);
                AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
                if(!AssetDatabase.LoadAssetAtPath<TerrainBrush>(prefix+" Brush.asset"))throw new IOException("Brush failed to load.");
            }
            catch
            {
                foreach(string file in files)File.Copy(Copy(file),file,true);
                AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);throw;
            }
            foreach(var map in Resources.FindObjectsOfTypeAll<UnityEngine.Tilemaps.Tilemap>())
                if(map&&map.gameObject.scene.IsValid())map.RefreshAllTiles();
            SceneView.RepaintAll();ReadBackups();return safe;
        }
        void ScanImpact()
        {
            // Only project assets are candidates. Check serialized script references transitively.
            string[] paths=AssetDatabase.GetAllAssetPaths().Where(p=>p.StartsWith("Assets/")&&
                new[]{".prefab",".unity",".asset",".controller",".playable"}.Contains(Path.GetExtension(p))).ToArray();
            var hits=new List<string>();
            var known=new Dictionary<string,bool>();
            try
            {
                for(int i=0;i<paths.Length;i++)
                {
                    if(i%32==0)Progress((float)i/paths.Length,"Checking saved scenes and assets");
                    foreach(var path in AssetDatabase.GetDependencies(paths[i],true))
                    {
                        if(!path.EndsWith(".cs"))continue;
                        if(!known.TryGetValue(path,out bool needed))
                            known[path]=needed=AssetDatabase.LoadAssetAtPath<MonoScript>(path)?.GetClass()?.Assembly==typeof(TerrainBrush).Assembly;
                        if(needed){hits.Add(paths[i]);break;}
                    }
                }
                impact=hits.ToArray();deskScroll=Vector2.zero;
            }
            finally{EditorUtility.ClearProgressBar();}
        }
        void BenchmarkTiles()
        {
            var b=CopyOf(D);b.size=64;b.animate=true;b.frames=16;b.sourceFrames=0;b.order=Array.Empty<int>();
            var timer=System.Diagnostics.Stopwatch.StartNew();
            try
            {
                var l=new Loom(b);
                for(int f=0;f<16;f++){Progress(f/16f,"Rendering frame "+(f+1)+" of 16");l.Sheet(f);}
                timingReport="64 px   ·   16 sheets in "+timer.ElapsedMilliseconds+" ms. Raw frame data totals 16 MiB, excluding Unity textures.";
            }
            finally{EditorUtility.ClearProgressBar();}
        }
        void SafetyStage(Rect r)
        {
            StageCaption(r,"Before removing Tilekin","Scans saved content for references to runtime scripts.");
            if(impact==null)
            {
                Label(r,"Run a dependency scan to review project assets.",12,Faint,false,TextAnchor.MiddleCenter);
                return;
            }
            Label(new Rect(r.x,r.y+54,r.width,23),impact.Length+" affected assets",14,Honey,true);
            var view=new Rect(r.x,r.y+82,r.width,r.height-85);
            deskScroll=GUI.BeginScrollView(view,deskScroll,new Rect(0,0,r.width-19,impact.Length*32));
            for(int i=0;i<impact.Length;i++)
                if(KeyButton(new Rect(0,i*32,r.width-19,29),impact[i]))EditorGUIUtility.PingObject(AssetDatabase.LoadMainAssetAtPath(impact[i]));
            GUI.EndScrollView();
        }
        void SafetyOptions()
        {
            Title("Project dependencies");
            Note("Save scenes first. This checks Unity asset dependencies, not C# usage, bundles or unsaved changes. Keep a project backup.");
            if(Primary("Scan project dependencies")){Run(ScanImpact);deskControls=false;}
            if(impact!=null&&Btn("Copy affected paths"))EditorGUIUtility.systemCopyBuffer=string.Join("\n",impact);
            Title("Restore a native export");
            if(Btn("Refresh backups"))ReadBackups();
            if(backups.Length==0)Note("Re-export artwork with backup to create a restore point. Draft checkpoints are in Projects.");
            else
            {
                selectedBackup=Choose("Saved at",selectedBackup,backups.Select(b=>File.GetLastWriteTime(Path.Combine(b,"target.txt")).ToString("yyyy-MM-dd HH:mm:ss")).ToArray());
                string dir=backups[selectedBackup],target=File.ReadAllText(Path.Combine(dir,"target.txt"));
                Note(target);
                if(Btn("Restore previous export",Height(30))&&EditorUtility.DisplayDialog("Restore this set?",target+"\nSave open changes first. Tilekin will copy the current set before restoring its artwork and brush assets. The working draft stays unchanged.","Restore","Cancel"))
                    Run(()=>{RestoreExport(dir);ShowNotification(new GUIContent("Restored with a safety copy"));});
                if(Btn("Show backups"))EditorUtility.RevealInFinder(dir);
            }
            Title("Rendering speed");
            if(Btn("Benchmark a 64 px copy",Height(28)))Run(BenchmarkTiles);
            if(timingReport!=null)Note(timingReport);
            if(Btn("Review recovery copies")){ShowDesk(Projects);projectMode=1;RefreshProjects();GUIUtility.ExitGUI();}
        }
    }
}
