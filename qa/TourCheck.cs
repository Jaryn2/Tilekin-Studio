#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Tilekin;
using Tilekin.Editor;

public static class TourCheck
{
    // Isolated project only. Build a separate examples archive with the
    // native scene serialization of the Unity version that runs the check.
    public static void Run()
    {
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),AssetDatabase.GenerateUniqueAssetPath("Assets/Scratch.unity"));
        var root=TilesetExport.Folder("Assets","Tilekin Worlds");
        for(int i=0;i<10;i++)
        {
            var prefix=StudioWindow.CreateTourScene(i,root);
            var scene=EditorSceneManager.OpenScene(prefix+".unity",OpenSceneMode.Single);
            if(!scene.GetRootGameObjects().Any(o=>o.GetComponent<Camera>())||
               !scene.GetRootGameObjects().Any(o=>o.GetComponent<Grid>())||
               !AssetDatabase.LoadAssetAtPath<GameObject>(prefix+" Palette.prefab")||
               !AssetDatabase.LoadAssetAtPath<StudioDesign>(prefix+" Design.asset"))
                throw new InvalidDataException(prefix);
            Debug.Log("WORLD8 "+i+" "+prefix);
        }
#if UNITY_6000_7_OR_NEWER
        UnityEditor.AssetPackage.Package.Export(new UnityEditor.AssetPackage.ExportPackageParameters(
            root,"Worlds.unitypackage",null,ExportPackageOptions.Recurse));
#else
        AssetDatabase.ExportPackage(root,"Worlds.unitypackage",ExportPackageOptions.Recurse);
#endif
        Debug.Log("WORLD8 passed");
    }
}
#endif
