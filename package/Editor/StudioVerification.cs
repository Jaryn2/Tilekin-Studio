using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace Tilekin.Editor
{
    public static class StudioVerification
    {
        static void Require(bool result, string msg)
        {
            if (!result) throw new InvalidOperationException("Studio verification failed. " + msg);
        }

        [MenuItem("Tools/Tilekin/Diagnostics/Verify Studio export", false, 2)]
        public static void Verify()
        {
            var studio = ScriptableObject.CreateInstance<StudioDesign>();
            try
            {
                Require(VersionManager.TestedExtras("6000.3.31f1") == "6.0.3" &&
                    VersionManager.TestedExtras("6000.7.1f1") == "10.0.2" &&
                    VersionManager.TestedExtras("6000.30.0f1") == null, "Editor version detection.");
                var classic = Recipe.Preset(3);
                classic.speedVariation = 8; classic.scale = 2; classic.ink[0].custom[3] = 0xe68a94; classic.solid = true;
                var transferred = ClassicTransfer.Create(classic,"Rosewater");
                var roundTrip = JsonUtility.FromJson<Blueprint>(JsonUtility.ToJson(transferred));
                Require(roundTrip.speedVariation == 8, "Classic speed variation transfer.");
                Require(TilesetExport.Png(classic).SequenceEqual(TilesetExport.StudioPng(roundTrip)),
                    "Classic transfer changed the exported PNG.");
                var source = new Bitmap(16, new Loom(Library.Preset(0)).Tile(46, 0));
                var connected = SingleTile.Create(source, 16, 0, BorderStyle.Tufted);
                var generated = new Loom(connected);
                Require(generated.Tile(46,0).SequenceEqual(source.pixels), "Single tile source changed.");
                var shapes = Enumerable.Range(0,47).Select(k => string.Join(",",generated.Tile(k,0))).Distinct().Count();
                Require(shapes == 47, "Single tile connections.");
                var d = studio.design;
                d.title = "Tilekin Studio Check"; d.size = 24; d.ppu = 32; d.pingPong = true; d.holds[1] = 2;
                d.speedVariation = 10; d.look = ArtDirection.Example(2);
                var restored = JsonUtility.FromJson<Blueprint>(JsonUtility.ToJson(d));
                restored.Accept();
                Require(new Loom(restored).Sheet(0).SequenceEqual(new Loom(d).Sheet(0)), "Style serialization.");
                d.collision = Collision.Polygon; d.polygon = new float[] { 0, 0, 1, 0, 1, .7f, 0, 1 };
                var dir = TilesetExport.StudioBuild(studio, "Assets");
                string prefix = dir + "/" + Path.GetFileName(dir);
                var sprites = AssetDatabase.LoadAllAssetsAtPath(prefix + ".png").OfType<Sprite>().ToArray();
                Require(sprites.Length == 256, "Expected 64 unique sprites per frame.");
                var first = sprites.Single(s => s.name == "Isolated_Mask_00_F0");
                Require(first.rect == new Rect(72, 672, 24, 24) && first.pixelsPerUnit == 32, "Sheet orientation or PPU.");
#if UNITY_6000_7_OR_NEWER
                Require(first.GetPhysicsOutlineCount() > 0, "Missing physics polygon.");
#else
                Require(first.GetPhysicsShapeCount() > 0, "Missing physics polygon.");
#endif
                var brush = AssetDatabase.LoadAssetAtPath<TerrainBrush>(prefix + " Brush.asset");
                var rule = AssetDatabase.LoadAssetAtPath<RuleTile>(prefix + " Rules.asset");
                var animated = AssetDatabase.LoadAssetAtPath<AnimatedTile>(prefix + " Animation.asset");
                Require(brush && brush.colliderType == Tile.ColliderType.Sprite && brush.cells.Length == 64, "Brush settings.");
                Require(brush.speedVariation==10 && restored.speedVariation==10 &&
                    brush.SpeedAt(Vector3Int.left,5)!=brush.SpeedAt(Vector3Int.right,5), "Speed variation export.");
                Require(rule is TilekinRuleTile rt && rt.source==brush && animated is TilekinAnimatedTile at && at.source==brush,
                    "Palette animation settings.");
                Require(brush.movingCells.Length>0 && animated && animated.m_AnimatedSprites.Length==8 &&
                    animated.m_AnimatedSprites.SequenceEqual(brush.cells[brush.movingCells[0]].frames), "Motion shortcut or timing.");
                Require(rule && rule.m_TilingRules.Count == 47, "Missing rules.");
                for (int m = 0; m < 256; m++)
                {
                    bool Fits(RuleTile.TilingRule candidate)
                    {
                        for (int j = 0; j < candidate.m_Neighbors.Count; j++)
                        {
                            var v = candidate.m_NeighborPositions[j];
                            int bit = Enumerable.Range(0, 8).First(index => Connections.Dx[index] == v.x && Connections.Dy[index] == v.y);
                            if (((m & (1 << bit)) != 0) != (candidate.m_Neighbors[j] == RuleTile.TilingRuleOutput.Neighbor.This)) return false;
                        }
                        return true;
                    }
                    var matched = rule.m_TilingRules.Single(Fits);
                    Require(Connections.Mask(matched.m_Id) == Connections.Canonical(m), "Rule for mask " + m);
                }
                var sample = AssetDatabase.LoadAssetAtPath<GameObject>(prefix + " Sample.prefab");
                Require(sample && sample.GetComponentInChildren<SeasonPlayer>() && sample.GetComponentInChildren<TilemapCollider2D>(), "Sample components.");
                Require(AssetDatabase.LoadAllAssetsAtPath(prefix + " Palette.prefab").OfType<GridPalette>().Any(), "Palette settings.");
                var palette=AssetDatabase.LoadAssetAtPath<GameObject>(prefix+" Palette.prefab").GetComponentInChildren<Tilemap>();
                Require(palette.GetTile(Vector3Int.zero)==brush && palette.GetTile(new Vector3Int(2,0))==rule,"Automatic brushes.");
                var layout=SheetLayout.Hollow;
                for(int k=0;k<Connections.Cells;k++)
                {
                    var fixedTile=palette.GetTile(new Vector3Int(layout.Column(k),-2-layout.Row(k)));
                    if(brush.movingCells.Contains(k))
                        Require(fixedTile is TilekinAnimatedTile moving && moving.source==brush && moving.m_AnimatedSprites.SequenceEqual(brush.cells[k].frames),"Animated piece "+k);
                    else Require(fixedTile is Tile still && still.sprite==brush.cells[k].frames[0],"Static piece "+k);
                    for(int f=0;f<d.Frames;f++)
                    {
                        var rect=new Rect(layout.Column(k)*d.size,((d.Frames-f)*8-1-layout.Row(k))*d.size,d.size,d.size);
                        Require(sprites.Any(s=>s.rect==rect && s.name.EndsWith("_F"+f,StringComparison.Ordinal)),"Wrong slice "+k);
                    }
                }
                var root = new GameObject("Studio verification", typeof(Grid));
                try
                {
                    var go = new GameObject("Verification map"); go.transform.SetParent(root.transform, false);
                    var map = go.AddComponent<Tilemap>();
                    map.SetTile(Vector3Int.zero, brush); map.SetTile(Vector3Int.right, brush);
                    Require(brush.cells[Connections.Index(4, 0, 0, d.seed)].frames.Contains(map.GetSprite(Vector3Int.zero)), "Live adjacency.");
                    map.SetTile(Vector3Int.right, null);
                    Require(brush.cells[0].frames.Contains(map.GetSprite(Vector3Int.zero)), "Live erasure.");
                }
                finally { Object.DestroyImmediate(root); }
                Selection.activeObject = sample;
                Debug.Log("Studio export passed. Check Play mode and seasonal palettes in " + dir, sample);
                if (!Application.isBatchMode) EditorUtility.DisplayDialog("Tilekin Studio", "Checked 256 sprites, 47 rules, frame timing, brush, polygon and prefabs. The sample remains in " + dir, "OK");
            }
            finally { Object.DestroyImmediate(studio); }
        }
    }
}
