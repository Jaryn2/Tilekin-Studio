using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace Tilekin.Editor
{
    /// <summary>Real importer and Tilemap smoke test. Leaves a usable sample in a unique folder.</summary>
    public static class InstallationCheck
    {
        static void Expect(bool result, string message)
        {
            if (!result) throw new InvalidOperationException("Tilekin verification failed. " + message);
        }

        [MenuItem("Tools/Tilekin/Diagnostics/Build and verify sample")]
        public static void Run()
        {
            var source = ScriptableObject.CreateInstance<TilesetDesign>();
            source.title = "Tilekin Check";
            try
            {
                Expect(Enumerable.Range(0, 256).Select(Connections.Canonical).Distinct().Count() == 47,
                    "Expected 47 canonical masks.");
                string folder = TilesetExport.Build(source);
                string prefix = folder + "/" + Path.GetFileName(folder);
                string png = prefix + ".png";
                var importer = (TextureImporter)AssetImporter.GetAtPath(png);
                Expect(importer.filterMode == FilterMode.Point && !importer.mipmapEnabled &&
                    importer.spritePixelsPerUnit == 16, "Unexpected sprite settings.");
                var sprites = AssetDatabase.LoadAllAssetsAtPath(png).OfType<Sprite>().ToArray();
                Expect(sprites.Length == 256, "Expected 256 sliced sprites.");
                Expect(sprites.Single(s => s.name == "Isolated_Mask_00_F0").rect == new Rect(48, 448, 16, 16),
                    "Isolated sprite should be in the center of the hollow.");
                var brush = AssetDatabase.LoadAssetAtPath<TerrainBrush>(prefix + " Brush.asset");
                Expect(brush && brush.cells.Length == 64 && brush.cells.All(c => c.frames.Length == 4 &&
                    c.frames.All(s => s != null)), "Incomplete brush frames.");
                var palette = AssetDatabase.LoadAllAssetsAtPath(prefix + " Palette.prefab");
                Expect(palette.OfType<GridPalette>().Any(), "Palette settings missing.");
                var example = AssetDatabase.LoadAssetAtPath<GameObject>(prefix + " Sample.prefab");
                Expect(example && example.GetComponentInChildren<Tilemap>() != null, "Missing sample Tilemap.");

                // Check dynamic neighbour updates on a disposable grid.
                var root = new GameObject("Tilekin verification", typeof(Grid));
                try
                {
                    var child = new GameObject("Test");
                    child.transform.SetParent(root.transform, false);
                    var map = child.AddComponent<Tilemap>();
                    var p = Vector3Int.zero;
                    map.SetTile(p, brush);
                    Expect(brush.cells[0].frames.Contains(map.GetSprite(p)), "Isolated tile mismatch.");
                    map.SetTile(Vector3Int.right, brush);
                    int east = Connections.Index(Connections.E, 0, 0, brush.seed);
                    Expect(brush.cells[east].frames.Contains(map.GetSprite(p)), "Neighbour did not connect.");
                    map.SetTile(Vector3Int.right, null);
                    Expect(brush.cells[0].frames.Contains(map.GetSprite(p)), "Erased neighbour did not disconnect.");
                }
                finally { Object.DestroyImmediate(root); }
                Selection.activeObject = example;
                Debug.Log("Tilekin checks passed. Open the sample in " + folder, example);
                if (!Application.isBatchMode)
                    EditorUtility.DisplayDialog("Tilekin", "Verified 256 sprites, palette, sample and brush updates.\n" + folder, "OK");
            }
            finally { Object.DestroyImmediate(source); }
        }
    }
}
