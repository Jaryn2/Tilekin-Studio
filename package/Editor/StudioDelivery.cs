using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        TerrainBrush updateTarget;
        Tilemap sceneMap;
        bool showLive;
        double sceneAt;
        float liveWidth=280;
        string report;
        void SceneCard(SceneView scene)
        {
            if(!showLive || !advanced || home || classicMode || !draft || maps==null || frame<0 || frame>=maps.Length)return;
            var texture=varied!=null?varied.Draw():maps[frame];
            if(!texture)return;
            Handles.BeginGUI();
            try
            {
                float w=Mathf.Min(liveWidth,scene.position.width-42);
                if(w<=0)return;
                float h=w*texture.height/texture.width;
                EditorGUI.DrawRect(new Rect(13,35,w+12,h+32),Back);
                GUI.Label(new Rect(20,38,w,18),"Tilekin  /  "+D.title,EditorStyles.whiteMiniLabel);
                GUI.DrawTexture(new Rect(19,59,w,h),texture,ScaleMode.ScaleToFit);
            }
            finally{Handles.EndGUI();}
        }
        void DeliveryPanel()
        {
            if(Section("Build a Unity set"))
            {
                StudioRulePanel();
                W.split = Explain("Separate maps", W.split, Toggle("Separate maps",W.split));
                W.lighting = Explain("Lighting PNGs", W.lighting, Toggle("Lighting PNGs",W.lighting));
                if(W.lighting)
                {
                    W.threshold = Explain("Emission min", W.threshold, Slide("Emission min",W.threshold,0,255));
                    Note("Normal, emission, height, occlusion and alpha sheets use the same layout. Assign these to a compatible material.");
                }
                W.manifest = Explain("Settings JSON", W.manifest, Toggle("Settings JSON",W.manifest));
                Row();if(Btn("Build Unity set",Height(28)))Run(Build);
                if(Btn("Tile Palette",Height(28)))PaletteMenu(false);End();
            }
            if(Section("Scene view",false))
            {
                showLive = Explain("Live preview", showLive, Toggle("Live preview",showLive));
                if(showLive)liveWidth = Explain("Width", liveWidth, EditorGUILayout.Slider("Width",liveWidth,150,560));
                Note("Shows the Studio map over Scene view. No preview objects are saved.");
            }
            if(Section("Refresh painted artwork",false))
            {
                var oldBrush=updateTarget;
                updateTarget = Explain("Existing brush", updateTarget, (TerrainBrush)EditorGUILayout.ObjectField("Existing brush",updateTarget,typeof(TerrainBrush),false));
                if(oldBrush!=updateTarget)report=null;
                Note("Choose a Studio Brush. Keep the original size, animation structure, Base, PPU and projection. For physics, lighting maps or prefab changes, build a new set.");
                using(new EditorGUI.DisabledScope(!updateTarget))
                {
                    Row();if(Btn("Check match"))Run(()=>report=UpdateSet(draft,updateTarget,false));
                    if(Btn("Select folder"))EditorUtility.RevealInFinder(AssetDatabase.GetAssetPath(updateTarget));
                    End();
                    if(Btn("Update existing artwork…",Height(30)))Run(()=>{
                        report=UpdateSet(draft,updateTarget,false);
                        if(!EditorUtility.DisplayDialog("Update "+updateTarget.name+"?",report+"\nReplace the generated PNG, design and tile settings? All references will use the new artwork. A backup is saved under UserSettings/Tilekin/Backups.","Update","Cancel"))return;
                        report="Backup saved in "+UpdateSet(draft,updateTarget,true);
                    });
                    sceneMap = Explain("Painted map", sceneMap, (Tilemap)EditorGUILayout.ObjectField("Painted map",sceneMap,typeof(Tilemap),true));
                    using(new EditorGUI.DisabledScope(!sceneMap || !updateTarget || !updateTarget.profile))
                        if(Btn("Connect World Effects to map"))Run(()=>{
                            var existing=sceneMap.GetComponent<WorldEffects>();
                            if(existing && existing.source!=updateTarget.profile)throw new InvalidOperationException("This Tilemap already uses another design.");
                            if(!existing)existing=Undo.AddComponent<WorldEffects>(sceneMap.gameObject);
                            existing.source=updateTarget.profile;EditorUtility.SetDirty(existing);
                        });
                }
                if(!string.IsNullOrEmpty(report))Note(report);
                var backups=Path.Combine(Path.GetDirectoryName(DraftPath),"Backups");
                if(Directory.Exists(backups)&&Btn("Restore previous export"))NavigateDesk(SafetyDesk);
                if(Directory.Exists(backups)&&Btn("Show backups"))EditorUtility.RevealInFinder(backups);
            }
        }
    }
}
