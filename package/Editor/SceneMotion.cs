using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Tilekin.Editor
{
    // Unity advances TileAnimationData during play. In Edit mode the Scene
    // camera keeps drawing the same sprite, even when the view is repainted.
    [InitializeOnLoad]
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal static class SceneMotion
    {
        const string Menu="Tools/Tilekin/Preview animations in Scene";
        const string Preference="Tilekin.PreviewSceneMotion";
        static readonly Dictionary<Tilemap,Dictionary<Vector3Int,Cell>> maps=new Dictionary<Tilemap,Dictionary<Vector3Int,Cell>>();
        static readonly Dictionary<TileBase,float> rates=new Dictionary<TileBase,float>();
        static readonly Dictionary<Tilemap,HashSet<Vector3Int>> pending=new Dictionary<Tilemap,HashSet<Vector3Int>>();
        static readonly HashSet<Tilemap> rescan=new HashSet<Tilemap>();
        static bool enabled,applying,discover,playing;
        static double nextTick;

        sealed class Cell
        {
            public TileBase tile;
            public float fps;
            public int frames, offset, last=-1;
        }

        static SceneMotion()
        {
            enabled=EditorPrefs.GetBool(Preference,true);
            playing=EditorApplication.isPlayingOrWillChangePlaymode;
            Tilemap.tilemapTileChanged+=OnTiles;
            EditorApplication.update+=Update;
            EditorApplication.hierarchyChanged+=Rescan;
            EditorApplication.projectChanged+=Rescan;
            EditorApplication.playModeStateChanged+=Play;
            Undo.undoRedoPerformed+=Rescan;
            AssemblyReloadEvents.beforeAssemblyReload+=Clear;
            EditorApplication.quitting+=Clear;
            EditorSceneManager.sceneSaving+=BeforeSave;
            EditorSceneManager.sceneClosing+=BeforeClose;
            EditorApplication.delayCall+=()=>UnityEditor.Menu.SetChecked(Menu,enabled);
            Rescan();
        }

        [MenuItem(Menu,false,4)]
        static void Toggle()
        {
            enabled=!enabled;
            EditorPrefs.SetBool(Preference,enabled);
            UnityEditor.Menu.SetChecked(Menu,enabled);
            if(!enabled) Clear();
            Rescan();
            SceneView.RepaintAll();
        }

        static void Play(PlayModeStateChange change)
        {
            playing=change!=PlayModeStateChange.EnteredEditMode;
            if(change==PlayModeStateChange.ExitingEditMode) Clear();
            if(!playing) Rescan();
        }

        static void BeforeSave(Scene scene,string path) { Clear(); Rescan(); }
        static void BeforeClose(Scene scene,bool removing) { Clear(); Rescan(); }
        static void Rescan() { discover=true; }

        static bool Valid(Tilemap map) => map && map.isActiveAndEnabled &&
            map.gameObject.scene.isLoaded && !EditorSceneManager.IsPreviewSceneObject(map.gameObject) &&
            !EditorUtility.IsPersistent(map);

        // Only recognize Tilekin assets. This includes existing 4.9 palettes
        // whose fixed pieces are AnimatedTile subassets of the terrain brush.
        static float Rate(TileBase tile)
        {
            if(!tile) return 0;
            if(rates.TryGetValue(tile,out float cached)) return cached;
            float fps=0;
            if(tile is JunctionTile join && join.source) fps=join.source.design.tools.foamSpeed;
            else if(tile is TerrainBrush terrain)
                fps=terrain.framesPerSecond;
            else if(tile is TilekinAnimatedTile piece) fps=piece.m_MinSpeed;
            else if(tile is TilekinRuleTile ruleTile && ruleTile.source) fps=ruleTile.source.framesPerSecond;
            else if(tile is AnimatedTile || tile is RuleTile)
            {
                string path=AssetDatabase.GetAssetPath(tile);
                const string motion=" Animation.asset", rules=" Rules.asset";
                string suffix=tile is RuleTile ? rules : motion;
                if(path.EndsWith(suffix,StringComparison.Ordinal))
                    path=path.Substring(0,path.Length-suffix.Length)+" Brush.asset";
                if((AssetDatabase.IsSubAsset(tile) || path.EndsWith(" Brush.asset",StringComparison.Ordinal)) &&
                    AssetDatabase.LoadAssetAtPath<TerrainBrush>(path) is TerrainBrush owner)
                    fps=tile is AnimatedTile single ? single.m_MinSpeed : owner.framesPerSecond;
            }
            return rates[tile]=fps;
        }

        // Defer reads until Unity has finished refreshing all connected cells.
        static void OnTiles(Tilemap map,Tilemap.SyncTile[] tiles)
        {
            if(!enabled || applying || playing || !Valid(map)) return;
            if(!pending.TryGetValue(map,out var edits)) pending[map]=edits=new HashSet<Vector3Int>();
            foreach(var tile in tiles) edits.Add(tile.position);
        }

        static void Track(Tilemap map,Dictionary<Vector3Int,Cell> cells,Vector3Int position,TileBase tile)
        {
            float fps=Rate(tile);
            int frames=fps>0?map.GetAnimationFrameCount(position):0;
            if(frames>1)
            {
                TerrainBrush owner=tile as TerrainBrush;
                if(tile is TilekinAnimatedTile piece) owner=piece.source;
                else if(tile is TilekinRuleTile rule) owner=rule.source;
                if(owner) fps=owner.SpeedAt(position,fps);
                cells[position]=new Cell{tile=tile,frames=frames,fps=fps,offset=owner?owner.StartFrame(position,frames):0};
            }
            else cells.Remove(position);
        }

        static void Restore(Tilemap map,Dictionary<Vector3Int,Cell> cells)
        {
            if(!map) return;
            foreach(var item in cells)
                if(item.Value.last>=0 && map.GetTile(item.Key)==item.Value.tile)
                    map.RefreshTile(item.Key);
        }

        static void Index(Tilemap map)
        {
            if(!Valid(map))
            {
                if(maps.TryGetValue(map,out var old)) Restore(map,old);
                maps.Remove(map);
                return;
            }
            int count=map.GetUsedTilesCount();
            var used=new TileBase[count];
            map.GetUsedTilesNonAlloc(used);
            if(!Array.Exists(used,t=>Rate(t)>0)) { maps.Remove(map); return; }
            var bounds=map.cellBounds;
            var last=bounds.max-Vector3Int.one;
            int n=map.GetTilesRangeCount(bounds.min,last);
            var positions=new Vector3Int[n];
            var tiles=new TileBase[n];
            n=map.GetTilesRangeNonAlloc(bounds.min,last,positions,tiles);
            var cells=new Dictionary<Vector3Int,Cell>();
            for(int i=0;i<n;i++) Track(map,cells,positions[i],tiles[i]);
            if(cells.Count>0) maps[map]=cells;
            else maps.Remove(map);
        }

        static void Update()
        {
            if(!enabled || playing || EditorApplication.isPlayingOrWillChangePlaymode ||
                EditorApplication.isCompiling || EditorApplication.isUpdating || !SceneView.lastActiveSceneView) return;
            double now=EditorApplication.timeSinceStartup;
            if(now<nextTick && pending.Count==0 && !discover && rescan.Count==0) return;
            nextTick=now+.016;
            if(discover)
            {
                discover=false;
                rates.Clear();
                foreach(var map in maps.Keys) rescan.Add(map);
                foreach(var map in Resources.FindObjectsOfTypeAll<Tilemap>()) if(Valid(map)) rescan.Add(map);
            }
            if(rescan.Count>0)
            {
                applying=true;
                try { foreach(var map in rescan) Index(map); }
                finally { applying=false; rescan.Clear(); }
            }
            // A painted stroke only revisits the cells Unity refreshed.
            foreach(var edit in pending)
            {
                var map=edit.Key;
                if(!Valid(map)) continue;
                if(!maps.TryGetValue(map,out var cells)) cells=new Dictionary<Vector3Int,Cell>();
                foreach(var p in edit.Value) Track(map,cells,p,map.GetTile(p));
                if(cells.Count>0) maps[map]=cells;
                else maps.Remove(map);
            }
            pending.Clear();
            if(maps.Count==0) return;
            // Sleep until a timeline can change. Edits bypass the deadline.
            double nextFrame=now+.25;
            bool changed=false;
            applying=true;
            try
            {
                foreach(var pair in maps)
                {
                    var map=pair.Key;
                    if(!Valid(map)) { rescan.Add(map); continue; }
                    float scale=map.animationFrameRate;
                    if(scale<=0) continue;
                    foreach(var item in pair.Value)
                    {
                        var cell=item.Value;
                        double speed=cell.fps*scale;
                        double elapsed=now*speed;
                        nextFrame=Math.Min(nextFrame,(Math.Floor(elapsed)+1)/speed);
                        int f=((int)(elapsed%cell.frames)+cell.offset)%cell.frames;
                        if(f==cell.last) continue;
                        if(!cell.tile || map.GetTile(item.Key)!=cell.tile) { rescan.Add(map); continue; }
                        map.SetAnimationFrame(item.Key,f);
                        cell.last=f; changed=true;
                    }
                }
            }
            finally { applying=false; }
            nextTick=Math.Max(nextTick,nextFrame);
            if(changed) SceneView.RepaintAll();
        }

        // Refresh removes Unity's temporary manual-frame flag. Never save
        // that flag or let it pause the native animation in Play Mode.
        static void Clear()
        {
            applying=true;
            try
            {
                foreach(var pair in maps) Restore(pair.Key,pair.Value);
            }
            finally { maps.Clear(); rates.Clear(); pending.Clear(); rescan.Clear(); applying=false; }
        }
    }
}
