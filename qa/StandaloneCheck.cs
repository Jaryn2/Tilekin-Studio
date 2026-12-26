#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
public static class StandaloneCheck
{
    public static void Run()
    {
        if(AppDomain.CurrentDomain.GetAssemblies().Any(a=>a.GetName().Name.StartsWith("Tilekin")))
            throw new Exception("Use a project without Tilekin installed.");
        var prefabs=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets"}).Select(AssetDatabase.GUIDToAssetPath).ToArray();
        if(prefabs.Length!=4)throw new Exception("Expected a palette and sample per export.");
        bool animated=false;
        foreach(string path in prefabs)
        {
            var root=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var map=root.GetComponentInChildren<Tilemap>();
            var tiles=new TileBase[map.GetUsedTilesCount()];
            map.GetUsedTilesNonAlloc(tiles);
            if(tiles.Length==0||tiles.Any(t=>!t))throw new Exception(path);
            if(path.EndsWith("Palette.prefab")&&tiles.Length<56)throw new Exception("Incomplete palette");
            foreach(var piece in tiles)
            {
                if(piece is Tile t&&t.sprite)continue;
                if(piece is AnimatedTile motion&&motion.m_AnimatedSprites.Length>1&&motion.m_AnimatedSprites.All(s=>s)){animated=true;continue;}
                throw new Exception("Missing sprite or unexpected tile class");
            }
            Debug.Log("Standalone OK "+path+" "+tiles.Length);
        }
        if(!animated)throw new Exception("Expected moving water.");
        Debug.Log("STANDALONE PASS");
    }
}
#endif
