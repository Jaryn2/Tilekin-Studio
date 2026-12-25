using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace Tilekin.Editor
{
    public static partial class TilesetExport
    {
        // A kitchen-sink palette and a playable-size example built with exactly the same assets.
        public static void AssembleBiome(string directory, int biome, List<TerrainBrush> brushes)
        {
            if (brushes.Count != 37) return;
            for (int i = 0; i < 2; i++)
            {
                bool palette = i == 0;
                string name = Library.Biomes[biome] + (palette ? " Kit Palette" : " World");
                var root = new GameObject(name, typeof(Grid));
                try
                {
                    for (int z = 0; z < (palette ? 1 : BiomeLayout.Names.Length); z++)
                    {
                        var go = new GameObject(palette ? "Kit" : BiomeLayout.Names[z]); go.transform.SetParent(root.transform, false);
                        var map = go.AddComponent<Tilemap>(); map.animationFrameRate = 1;
                        go.AddComponent<TilemapRenderer>().sortingOrder = z;
                        if (palette)
                        {
                            for (int k = 0; k < brushes.Count; k++) map.SetTile(new Vector3Int(k % 8, -k / 8, 0), brushes[k]);
                        }
                        else
                        {
                            for (int y = 0; y < BiomeLayout.Height; y++) for (int x = 0; x < BiomeLayout.Width; x++)
                                {
                                    int k = BiomeLayout.At(z, x, y, biome);
                                    if (k >= 0) map.SetTile(new Vector3Int(x, y, 0), brushes[k]);
                                }
                            if (z == 2) { go.transform.localPosition = Vector3.up * .25f; go.AddComponent<TilemapCollider2D>().sharedMaterial = brushes[28].physicsMaterial; }
                        }
                        map.RefreshAllTiles(); map.CompressBounds();
                    }
                    string path = directory + "/" + name + ".prefab";
                    var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                    if (!prefab) throw new System.IO.IOException("Could not save " + path);
                    if (palette)
                    {
                        var settings = ScriptableObject.CreateInstance<GridPalette>(); settings.cellSizing = GridPalette.CellSizing.Manual;
                        settings.name = "Palette Settings"; settings.transparencySortAxis = Vector3.forward;
                        AssetDatabase.AddObjectToAsset(settings, prefab); AssetDatabase.SaveAssets(); AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                    }
                }
                finally { Object.DestroyImmediate(root); }
            }
        }
    }
}
