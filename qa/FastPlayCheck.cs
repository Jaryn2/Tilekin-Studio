#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Tilemaps;
#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
public static class FastPlayCheck
{
    static int count;
    static EnterPlayModeOptions old;
    static bool enabled;
    public static void Run()
    {
        string path=AssetDatabase.FindAssets("Tropical Islands t:Scene").Select(AssetDatabase.GUIDToAssetPath).First();
        EditorSceneManager.OpenScene(path);
        enabled=EditorSettings.enterPlayModeOptionsEnabled;
        old=EditorSettings.enterPlayModeOptions;
        EditorSettings.enterPlayModeOptionsEnabled=true;
        EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        EditorApplication.playModeStateChanged+=Watch;
        Schedule(true);
    }
    static double when;
    static bool enter;
    static void Schedule(bool play)
    {
        when=EditorApplication.timeSinceStartup+1.2;
        enter=play;
        EditorApplication.update+=Change;
    }
    static void Change()
    {
        if(EditorApplication.timeSinceStartup<when)return;
        EditorApplication.update-=Change;
        if(enter)EditorApplication.EnterPlaymode();else EditorApplication.ExitPlaymode();
    }
    static void Watch(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredPlayMode)
        {
            var map=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Tilemap>()).FirstOrDefault(t=>t.GetUsedTilesCount()>0);
            if(!map||Camera.main==null){Debug.LogError("Missing scene objects");EditorApplication.Exit(1);return;}
            Debug.Log("FAST8 "+(++count)+" "+map.name+" tiles "+map.GetUsedTilesCount());
            Schedule(false);
        }
        if(state==PlayModeStateChange.EnteredEditMode)
        {
            if(count<3){Schedule(true);return;}
            EditorSettings.enterPlayModeOptions=old;
            EditorSettings.enterPlayModeOptionsEnabled=enabled;
            EditorApplication.playModeStateChanged-=Watch;
            Debug.Log("FAST8 passed");EditorApplication.Exit(0);
        }
    }
}
#endif
