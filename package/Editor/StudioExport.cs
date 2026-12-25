using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace Tilekin.Editor
{
    public static partial class TilesetExport
    {
        public static byte[] StudioPng(Blueprint d)
        {
            d.Accept(); var loom = new Loom(d); int w = d.size * 8;
            var data = new int[w * w * d.Frames];
            for (int f = 0; f < d.Frames; f++) Array.Copy(loom.Sheet(f), 0, data, f * w * w, w * w);
            var tex = Texture(data, w);
            try { return tex.EncodeToPNG(); } finally { Object.DestroyImmediate(tex); }
        }
        public static string Folder(string parent, string name)
        {
            if ((parent != "Assets" && !parent.StartsWith("Assets/", StringComparison.Ordinal)) || !AssetDatabase.IsValidFolder(parent))
                throw new ArgumentException("Select a folder inside Assets.");
            string dir = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(parent, SafeName(name)));
            if (string.IsNullOrEmpty(dir)) throw new IOException("Could not create the output directory.");
            return dir;
        }
        public static RuleTile Rules(Blueprint d, TerrainBrush tile)
        {
            var asset = ScriptableObject.CreateInstance<RuleTile>();
            asset.m_DefaultSprite = tile.sprite; asset.m_DefaultColliderType = tile.colliderType;
            for (int k = 0; k <= 46; k++)
            {
                int mask = Connections.Mask(k);
                var rule = new RuleTile.TilingRule
                {
                    m_Id = k,
                    m_ColliderType = tile.colliderType,
                    m_Sprites = tile.cells[k].frames,
                    m_MinAnimationSpeed = d.fps,
                    m_MaxAnimationSpeed = d.fps
                };
                rule.m_Neighbors.Clear(); rule.m_NeighborPositions.Clear();
                for (int j = 0; j < 8; j++)
                {
                    // Ignore a diagonal when either adjacent cardinal is missing.
                    if ((j & 1) == 1 && ((mask & (1 << (j - 1))) == 0 || (mask & (1 << ((j + 1) & 7))) == 0)) continue;
                    rule.m_NeighborPositions.Add(new Vector3Int(Connections.Dx[j], Connections.Dy[j], 0));
                    rule.m_Neighbors.Add((mask & (1 << j)) == 0 ? RuleTile.TilingRuleOutput.Neighbor.NotThis : RuleTile.TilingRuleOutput.Neighbor.This);
                }
                if (d.Frames > 1) rule.m_Output = RuleTile.TilingRuleOutput.OutputSprite.Animation;
                else if (k == 46 && d.randomFill)
                {
                    rule.m_Output = RuleTile.TilingRuleOutput.OutputSprite.Random;
                    rule.m_Sprites = tile.cells.Skip(46).Take(10).Select(c => c.frames[0]).ToArray();
                    rule.m_PerlinScale = .44f;
                }
                asset.m_TilingRules.Add(rule);
            }
            asset.UpdateNeighborPositions(); return asset;
        }
        public static string StudioBuild(StudioDesign source, string parent)
        {
            var d = source.design; d.Accept();
            string dir = Folder(parent, d.title), prefix = dir + "/" + Path.GetFileName(dir);
            var copy = Object.Instantiate(source); copy.hideFlags = HideFlags.None;
            AssetDatabase.CreateAsset(copy, prefix + " Design.asset");
            File.WriteAllBytes(prefix + ".png", StudioPng(d));
            bool hasBase = d.parts.Any(p => p.visible && p.type == PartType.Base);
            var raw = Slice(prefix + ".png", d.size, d.Frames, hasBase, d.Ppu, d);
            var cells = SeasonPlayer.Order(d, raw.Select(c => c.frames).ToArray());
            var tile = SeasonPlayer.Create(d, false, cells, source.physicsMaterial);
            AssetDatabase.CreateAsset(tile, prefix + " Brush.asset");
            var bg = hasBase ? SeasonPlayer.Create(d, true, cells) : null;
            if (bg) AssetDatabase.CreateAsset(bg, prefix + " Base.asset");
            var rule = Rules(d, tile); AssetDatabase.CreateAsset(rule, prefix + " Rules.asset");
            AnimatedTile motion = null;
            if (d.Frames > 1)
            {
                motion = ScriptableObject.CreateInstance<AnimatedTile>();
                motion.m_AnimatedSprites = cells[46].frames; motion.m_MaxSpeed = motion.m_MinSpeed = d.fps;
                motion.m_TileColliderType = tile.colliderType;
                AssetDatabase.CreateAsset(motion, prefix + " Animation.asset");
            }
            MakePrefab(prefix + " Sample.prefab", source.map, tile, bg, false, copy);
            MakePrefab(prefix + " Palette.prefab", source.map, tile, bg, true, copy, rule, motion);
            AssetDatabase.SaveAssets(); return dir;
        }
    }
}
