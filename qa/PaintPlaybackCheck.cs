#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using Tilekin;
using Tilekin.Editor;

#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
public static class PaintPlaybackCheck
{
    static bool old;
    static string prefix;
    static int[] initial;
    static Tilemap map;
    static double deadline;
    static bool moved;
    static RenderTexture target;
    static Vector3Int At(int i)=>new Vector3Int(i%24*2,i/24*2,0);
    static int[] Read()=>Enumerable.Range(0,72).Select(i=>map.GetAnimationFrame(At(i))).ToArray();

    public static void Run()
    {
        if(!File.Exists("AllowTilekinQA"))throw new Exception("Use a disposable project");
        var draft=ScriptableObject.CreateInstance<StudioDesign>();
        draft.design=Library.Preset(0);
        draft.design.title="Playback";
        draft.design.animate=true;draft.design.frames=4;draft.design.fps=6;
        draft.design.syncStart=false;draft.design.speedVariation=10;
        var path=TilesetExport.StudioBuild(draft,"Assets");
        prefix=path+"/"+Path.GetFileName(path);
        UnityEngine.Object.DestroyImmediate(draft);
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,NewSceneMode.Single);
        old=EditorSettings.enterPlayModeOptionsEnabled;
        EditorSettings.enterPlayModeOptionsEnabled=true;
        prior=EditorSettings.enterPlayModeOptions;
        EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        EditorApplication.playModeStateChanged+=State;
        EditorApplication.delayCall+=EditorApplication.EnterPlaymode;
    }
    static EnterPlayModeOptions prior;
    static void State(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredEditMode)
        {
            EditorSettings.enterPlayModeOptions=prior;
            EditorSettings.enterPlayModeOptionsEnabled=old;
            EditorApplication.playModeStateChanged-=State;
            EditorApplication.Exit(moved?0:1);
        }
        if(state!=PlayModeStateChange.EnteredPlayMode)return;
        try
        {
            var palette=AssetDatabase.LoadAssetAtPath<GameObject>(prefix+" Palette.prefab").GetComponentInChildren<Tilemap>();
            var brush=(TerrainBrush)palette.GetTile(Vector3Int.zero);
            var rule=(TilekinRuleTile)palette.GetTile(new Vector3Int(2,0,0));
            var tile=palette.GetTilesBlock(palette.cellBounds).OfType<TilekinAnimatedTile>().First();
            var grid=new GameObject("Paint test",typeof(Grid));
            map=new GameObject("Terrain",typeof(Tilemap),typeof(TilemapRenderer)).GetComponent<Tilemap>();
            map.transform.SetParent(grid.transform,false);
            map.animationFrameRate=1;
            target=new RenderTexture(512,512,16);
            Camera.main.targetTexture=target;
            Camera.main.orthographic=true;Camera.main.orthographicSize=32;
            Camera.main.transform.position=new Vector3(23,2,-10);
            TileBase[] brushes={brush,rule,tile};
            for(int i=0;i<72;i++)map.SetTile(At(i),brushes[i/24]);
            map.RefreshAllTiles();
            for(int r=0;r<3;r++)
            {
                var cells=Enumerable.Range(r*24,24).ToArray();
                if(cells.Any(i=>map.GetAnimationFrameCount(At(i))!=4)||cells.Select(i=>brush.StartFrame(At(i),4)).Distinct().Count()<2)
                    throw new Exception("Expected four frames with varied starts on "+brushes[r].GetType().Name);
                if(cells.Select(i=>brush.SpeedAt(At(i),6)).Distinct().Count()<2)throw new Exception("Expected speed variation");
            }
            deadline=EditorApplication.timeSinceStartup+5;
            EditorApplication.update+=Observe;
        }
        catch(Exception e){Debug.LogException(e);EditorApplication.ExitPlaymode();}
    }
    static void Observe()
    {
        Camera.main.Render();
        var current=Read();
        // GetAnimationFrame is not populated until Unity's first animation update.
        if(initial==null&&current.All(i=>i>=0)&&Enumerable.Range(0,3).All(row=>current.Skip(row*24).Take(24).Distinct().Count()>1))
            initial=current;
        moved=initial!=null&&Enumerable.Range(0,3).All(row=>Enumerable.Range(row*24,24).Any(i=>current[i]!=initial[i]));
        if(!moved&&EditorApplication.timeSinceStartup<deadline)return;
        EditorApplication.update-=Observe;
        Camera.main.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);
        if(moved)Debug.Log("Playback passed for terrain, rules and animated pieces with randomized starts");
        else Debug.LogError("No frame change. Initial "+(initial==null?"pending":string.Join(",",initial))+" last "+string.Join(",",current)+" time "+Time.time+" frames "+Time.frameCount);
        EditorApplication.ExitPlaymode();
    }
}
#endif
