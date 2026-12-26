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
        string Rotations=>Path.Combine(DataRoot,"Recovery");
        double nextBackup;
        void RotateBackup(string json)
        {
            if(EditorApplication.timeSinceStartup<nextBackup)return;
            Directory.CreateDirectory(Rotations);
            var path=Path.Combine(Rotations,DateTime.UtcNow.Ticks+".json");
            File.WriteAllText(path+".tmp",json);
            File.Move(path+".tmp",path);
            foreach(var old in Directory.GetFiles(Rotations,"*.json").OrderByDescending(f=>f).Skip(8))
                File.Delete(old);
            nextBackup=EditorApplication.timeSinceStartup+120;
        }
        IEnumerable<string> RecoveryPaths()
        {
            yield return DraftPath;
            yield return DraftPath+".tmp";
            yield return DraftPath+".bak";
            if(Directory.Exists(Rotations))
                foreach(var file in Directory.GetFiles(Rotations,"*.json").OrderByDescending(f=>f))yield return file;
        }

        static readonly string[] AssetSlots={"physicsMaterial","stepSound","particles","prop"};
        static string[] References(StudioDesign s)=>new UnityEngine.Object[]{s.physicsMaterial,s.stepSound,s.particles,s.prop}
            .Select(o=>o?AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(o)):"").ToArray();
        static void Relink(StudioDesign s,string[] guids)
        {
            if(guids?.Length!=4)return;
            var data=new SerializedObject(s);
            for(int i=0;i<4;i++)
            {
                if(string.IsNullOrEmpty(guids[i]))continue;
                var p=data.FindProperty(AssetSlots[i]);
                if(!p.objectReferenceValue)p.objectReferenceValue=AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guids[i]));
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        string Diagnostics()
        {
            var info=UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages();
            string Package(string name)=>info.FirstOrDefault(p=>p.name==name)?.version??"missing";
            string validation="Valid design";
            try{CopyOf(D).Accept();}catch(Exception){validation="Check design settings";}
            return string.Join("\n",new[]{
                 "Tilekin Studio "+VersionManager.AssetVersion+"   /   "+Application.unityVersion+"   /   "+Application.platform,
                "Tilemap Extras   "+Package("com.unity.2d.tilemap.extras")+"   ·   tested "+(VersionManager.TestedExtras(Application.unityVersion)??"unknown"),
                "Sprite   "+Package("com.unity.2d.sprite")+"   ·   Tilemap   "+Package("com.unity.2d.tilemap"),
                "Renderer   "+(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?.GetType().Name??"Built-in"),
                "Editor managed memory   "+(GC.GetTotalMemory(false)/1048576)+" MiB",
                "Preview cache   "+thumbs.Count+" thumbnails   ·   "+(rawFrames?.Count(a=>a!=null)??0)+" frames",
                D.size+" px   ·   "+D.Frames+" frames   ·   "+D.parts.Count+" layers   ·   "+D.view,
                validation+"   ·   "+(saveNotice??"Autosave ready")
            });
        }
        bool showHealth;
        void Health()
        {
            showHealth=EditorGUILayout.Foldout(showHealth,"Diagnostics and linked assets",true);
            if(!showHealth)return;
            string report=Diagnostics();
            EditorGUILayout.HelpBox(report,MessageType.Info);
            Row();
            if(Btn("Copy report")){EditorGUIUtility.systemCopyBuffer=report;ShowNotification(new GUIContent("Report copied"));}
            if(Btn("Version manager"))VersionManager.Open();
            End();
            if(Directory.Exists(Rotations)&&Btn("Show recovery folder"))EditorUtility.RevealInFinder(Rotations);
            var data=new SerializedObject(draft);
            foreach(string key in AssetSlots)
            {
                var p=data.FindProperty(key);
#if UNITY_6000_7_OR_NEWER
                bool absent=!p.objectReferenceEntityIdValue.Equals(default(EntityId));
#else
                bool absent=p.objectReferenceInstanceIDValue!=0;
#endif
                if(!p.objectReferenceValue&&absent)Note("Missing "+p.displayName+". Choose a replacement below.");
                EditorGUILayout.PropertyField(p);
            }
            if(data.ApplyModifiedProperties()){QueueSave();Invalidate();}
        }
    }
}
