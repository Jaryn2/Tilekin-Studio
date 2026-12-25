using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace Tilekin.Editor
{
    public static partial class TilesetExport
    {
        public static Color32 ColorOf(int c) => c < 0 ? new Color32(0, 0, 0, 0) :
            new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);

        // Unity textures use the lower left as origin. Flip the whole sheet exactly once.
        public static Texture2D Texture(int[] rgb, int width, int scale = 1)
        {
            int w = width * scale, h = rgb.Length / width * scale;
            var data = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) data[(h - y - 1) * w + x] = ColorOf(rgb[y / scale * width + x / scale]);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixels32(data); tex.Apply();
            return tex;
        }

        public static byte[] Png(Recipe r)
        {
            var forge = new PixelForge(r);
            var data = new int[128 * 128 * r.Frames];
            for (int f = 0; f < r.Frames; f++) Array.Copy(forge.Sheet(f), 0, data, f * 128 * 128, 128 * 128);
            var tex = Texture(data, 128, r.scale);
            try { return tex.EncodeToPNG(); }
            finally { Object.DestroyImmediate(tex); }
        }

        static string Label(int k, int f)
        {
            string kind = k < 46 ? "Mask_" + Connections.Mask(k).ToString("X2") :
                k < 56 ? "Fill_" + (k - 46) : "Base_" + (k - 56);
            return kind + "_F" + f;
        }

        static TerrainBrush.Cell[] Slice(Recipe r, string path) => Slice(path, r.Size, r.Frames, r.backdrop, r.Size, null);
        static TerrainBrush.Cell[] Slice(string path, int size, int framesCount, bool backdrop, int ppu, Blueprint studio)
        {
            const ImportAssetOptions sync = ImportAssetOptions.ForceSynchronousImport;
            AssetDatabase.ImportAsset(path, sync);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = ppu;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 8192;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteExtrude = 0;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            importer = (TextureImporter)AssetImporter.GetAtPath(path);

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var rects = new List<SpriteRect>();
            var pairs = new List<SpriteNameFileIdPair>();

            int count = backdrop ? 64 : 56;
            for (int f = 0; f < framesCount; f++)
                for (int k = 0; k < count; k++)
                {
                    var sr = new SpriteRect
                    {
                        name = Label(k, f),
                        spriteID = GUID.Generate(),
                        pivot = new Vector2(.5f, .5f),
                        alignment = SpriteAlignment.Center,
                        rect = new Rect(k % 8 * size, ((framesCount - f) * 8 - 1 - k / 8) * size, size, size)
                    };
                    rects.Add(sr);
                    pairs.Add(new SpriteNameFileIdPair(sr.name, sr.spriteID));
                }
            provider.SetSpriteRects(rects.ToArray());
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(pairs);
            if (studio != null && studio.collision == Collision.Polygon)
            {
                var shapes = provider.GetDataProvider<ISpritePhysicsOutlineDataProvider>();
                foreach (var sr in rects) if (!sr.name.StartsWith("Base_", StringComparison.Ordinal))
                        shapes.SetOutlines(sr.spriteID, new List<Vector2[]> { SeasonPlayer.Shape(studio, size) });
            }
            provider.Apply();
            importer.SaveAndReimport();
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name);
            var cells = new TerrainBrush.Cell[64];
            for (int k = 0; k < 64; k++)
            {
                var frames = new Sprite[k < count ? framesCount : 0];
                for (int f = 0; f < frames.Length; f++)
                {
                    if (!sprites.TryGetValue(Label(k, f), out frames[f]))
                        throw new InvalidDataException("Missing sprite " + Label(k, f) + " in " + path);
                }
                cells[k] = new TerrainBrush.Cell { frames = frames };
            }
            return cells;
        }

        static TerrainBrush Brush(string path, Recipe r, TerrainBrush.Cell[] cells, bool background)
        {
            var tile = ScriptableObject.CreateInstance<TerrainBrush>();
            tile.cells = cells;
            tile.seed = r.seed;
            tile.background = background;
            tile.sprite = cells[background ? 56 : 0].frames[0];
            tile.framesPerSecond = r.speed;
            tile.colliderType = r.solid && !background ? Tile.ColliderType.Grid : Tile.ColliderType.None;
            tile.flags = TileFlags.LockTransform;
            AssetDatabase.CreateAsset(tile, path);
            return tile;
        }

        static void MakePrefab(string path, Patch patch, TerrainBrush terrain, TerrainBrush ground, bool palette, StudioDesign studio = null, TileBase rule = null, TileBase animated = null)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(path), typeof(Grid));
            try
            {
                if (studio)
                {
                    var grid = root.GetComponent<Grid>();
                    float unit = (float)studio.design.size / studio.design.Ppu;
                    if (studio.design.view == View.Isometric) { grid.cellLayout = GridLayout.CellLayout.Isometric; grid.cellSize = new Vector3(unit, unit * .5f, unit); }
                    else grid.cellSize = new Vector3(unit, unit, 0);
                }
                var layer = new GameObject("Terrain");
                layer.transform.SetParent(root.transform, false);
                var map = layer.AddComponent<Tilemap>();
                map.animationFrameRate = 1;
                layer.AddComponent<TilemapRenderer>();
                if (palette)
                {
                    map.SetTile(Vector3Int.zero, terrain);
                    if (ground != null) map.SetTile(Vector3Int.right, ground);
                    if (rule) map.SetTile(new Vector3Int(2, 0, 0), rule);
                    if (animated) map.SetTile(new Vector3Int(3, 0, 0), animated);
                }
                else
                {
                    for (int i = 0; i < patch.paint.Length; i++)
                        map.SetTile(new Vector3Int(i % Patch.Width, Patch.Height - 1 - i / Patch.Width, 0),
                            patch.paint[i] ? terrain : ground);
                    if (terrain.colliderType != Tile.ColliderType.None) layer.AddComponent<TilemapCollider2D>().sharedMaterial = terrain.physicsMaterial;
                    if (studio) { var runtime = layer.AddComponent<SeasonPlayer>(); runtime.source = studio; runtime.terrain = terrain; runtime.ground = ground; }
                }
                map.RefreshAllTiles();
                map.CompressBounds();
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                if (!prefab) throw new IOException("Could not create " + path);
                if (palette)
                {
                    var settings = ScriptableObject.CreateInstance<GridPalette>();
                    settings.cellSizing = studio ? GridPalette.CellSizing.Manual : GridPalette.CellSizing.Automatic;
                    settings.name = "Palette Settings";
                    settings.transparencySortAxis = Vector3.forward;
                    AssetDatabase.AddObjectToAsset(settings, prefab);
                    AssetDatabase.SaveAssets();
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        public static string SafeName(string name)
        {
            string safe = new string((name ?? "").Where(c => char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_').Take(48).ToArray()).Trim();
            return string.IsNullOrEmpty(safe) ? "Terrain" : safe;
        }

        public static TilesetDesign Snapshot(TilesetDesign source, string path)
        {
            var copy = Object.Instantiate(source);
            copy.hideFlags = HideFlags.None;
            AssetDatabase.CreateAsset(copy, path);
            return copy;
        }

        /// <summary>Creates a new folder. Existing exports and their references are never replaced.</summary>
        public static string Build(TilesetDesign source, string parent = "Assets")
        {
            if (!(parent == "Assets" || parent.StartsWith("Assets/", StringComparison.Ordinal)) ||
                !AssetDatabase.IsValidFolder(parent)) throw new ArgumentException("Choose a folder inside Assets.");
            string name = SafeName(source.title);
            string id = AssetDatabase.CreateFolder(parent, name);
            string dir = AssetDatabase.GUIDToAssetPath(id);
            if (string.IsNullOrEmpty(dir)) throw new IOException("Unable to create an output folder.");
            string prefix = dir + "/" + Path.GetFileName(dir);
            Snapshot(source, prefix + " Design.asset");
            string path = prefix + ".png";
            File.WriteAllBytes(path, Png(source.recipe));
            var cells = Slice(source.recipe, path);
            var terrain = Brush(prefix + " Brush.asset", source.recipe, cells, false);
            var ground = source.recipe.backdrop ? Brush(prefix + " Base.asset", source.recipe, cells, true) : null;
            MakePrefab(prefix + " Sample.prefab", source.patch, terrain, ground, false);
            MakePrefab(prefix + " Palette.prefab", source.patch, terrain, ground, true);
            AssetDatabase.SaveAssets();
            return dir;
        }
    }
}
