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

        public static byte[] Png(Recipe r,SheetLayout layout=null) => ClassicFrames(r,layout,null);

        static byte[] ClassicFrames(Recipe r,SheetLayout layout,int[] changes)
        {
            var forge=new PixelForge(r);
            return EncodeFrames(forge.Sheet,16,r.scale,r.Frames,layout??SheetLayout.Hollow,changes);
        }

        static byte[] EncodeFrames(Func<int,int[]> render,int size,int scale,int count,SheetLayout layout,int[] changes)
        {
            int width=layout.Columns*size, stride=width*size*SheetLayout.Rows;
            var data=new int[stride*count];
            int[] first=null;
            for(int f=0;f<count;f++)
            {
                var pixels=render(f);
                if(changes!=null)
                {
                    if(f==0) first=pixels;
                    else MotionCells.Compare(first,pixels,size,changes);
                }
                Array.Copy(layout.Arrange(pixels,size),0,data,f*stride,stride);
            }
            var tex=Texture(data,width,scale);
            try { return tex.EncodeToPNG(); }
            finally { Object.DestroyImmediate(tex); }
        }

        static string Label(int k, int f, SheetLayout layout)
        {
            string kind = k < 46 ? "Mask_" + Connections.Mask(k).ToString("X2") :
                k < 56 ? "Fill_" + (k - 46) : "Base_" + (k - 56);
            if(layout==SheetLayout.Hollow && k<Connections.Filled)
                kind=PieceName(k).Replace(" · "," ").Replace(' ','_')+"_"+kind;
            return kind + "_F" + f;
        }

        static TerrainBrush.Cell[] Slice(string path, int size, int framesCount, bool backdrop, int ppu, Blueprint studio, SheetLayout layout)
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
                        name = Label(k, f, layout),
                        spriteID = GUID.Generate(),
                        pivot = new Vector2(.5f, .5f),
                        alignment = SpriteAlignment.Center,
                        rect = new Rect(layout.Column(k) * size, ((framesCount - f) * SheetLayout.Rows - 1 - layout.Row(k)) * size, size, size)
                    };
                    rects.Add(sr);
                    pairs.Add(new SpriteNameFileIdPair(sr.name, sr.spriteID));
                }
            provider.SetSpriteRects(rects.ToArray());
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(pairs);
            if (studio != null) PhysicsPaths(studio,provider,rects,count);
            provider.Apply();
            importer.SaveAndReimport();
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name);
            var cells = new TerrainBrush.Cell[64];
            for (int k = 0; k < 64; k++)
            {
                var frames = new Sprite[k < count ? framesCount : 0];
                for (int f = 0; f < frames.Length; f++)
                {
                    if (!sprites.TryGetValue(Label(k, f, layout), out frames[f]))
                        throw new InvalidDataException("Missing sprite " + Label(k, f, layout) + " in " + path);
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
            tile.syncStart = r.syncStart;
            tile.speedVariation = r.speedVariation;
            tile.background = background;
            tile.sprite = cells[background ? 56 : 0].frames[0];
            tile.framesPerSecond = r.speed;
            tile.colliderType = r.solid && !background ? Tile.ColliderType.Grid : Tile.ColliderType.None;
            tile.flags = TileFlags.LockTransform;
            AssetDatabase.CreateAsset(tile, path);
            return tile;
        }

        static void MakePrefab(string path, Patch patch, TerrainBrush terrain, TerrainBrush ground, bool palette, StudioDesign studio = null, TileBase rule = null, TileBase animated = null, SheetLayout layout = null, TileBase[] standardTiles = null)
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
                if (standardTiles!=null)
                {
                    if(palette)
                    {
                        for(int y=0;y<8;y++)for(int x=0;x<layout.Columns;x++)
                        {
                            int k=layout.Cell(x,y);
                            if(k>=0&&standardTiles[k])map.SetTile(new Vector3Int(x,-y,0),standardTiles[k]);
                        }
                    }
                    else
                    {
                        for(int i=0;i<patch.paint.Length;i++)
                        {
                            int x=i%Patch.Width,y=i/Patch.Width;
                            map.SetTile(new Vector3Int(x,Patch.Height-1-y,0),standardTiles[patch.Index(x,y,studio.design)]);
                        }
                        if(studio.design.collision!=Collision.None)layer.AddComponent<TilemapCollider2D>();
                    }
                }
                else if (palette)
                {
                    PlaceTiles(map,Vector3Int.zero,terrain,ground,rule,animated,layout);
                }
                else
                {
                    for (int i = 0; i < patch.paint.Length; i++)
                        map.SetTile(new Vector3Int(i % Patch.Width, Patch.Height - 1 - i / Patch.Width, 0),
                            patch.paint[i] ? terrain : ground);
                    if (terrain.colliderType != Tile.ColliderType.None) layer.AddComponent<TilemapCollider2D>().sharedMaterial = terrain.physicsMaterial;
                    if (studio) { ConfigureMap(layer,map,studio,terrain,ground); var runtime = layer.AddComponent<SeasonPlayer>(); runtime.source = studio; runtime.terrain = terrain; runtime.ground = ground; }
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
        public static string Build(TilesetDesign source, string parent = "Assets", SheetLayout layout=null, string palettePath=null)
        {
            if (!(parent == "Assets" || parent.StartsWith("Assets/", StringComparison.Ordinal)) ||
                !AssetDatabase.IsValidFolder(parent)) throw new ArgumentException("Choose a folder inside Assets.");
            layout ??= SheetLayout.Hollow;
            if(palettePath!=null)CheckTarget(palettePath,false);
            (source.recipe.rules ??= new RuleSettings()).Validate();
            string name = SafeName(source.title);
            string id = AssetDatabase.CreateFolder(parent, name);
            string dir = AssetDatabase.GUIDToAssetPath(id);
            if (string.IsNullOrEmpty(dir)) throw new IOException("Unable to create an output folder.");
            string prefix = dir + "/" + Path.GetFileName(dir);
            Snapshot(source, prefix + " Design.asset");
            string path = prefix + ".png";
            var r=source.recipe;
            var changes=new int[Connections.Cells];
            File.WriteAllBytes(path,ClassicFrames(r,layout,changes));
            var cells = Slice(path,r.Size,r.Frames,r.backdrop,r.Size,null,layout);
            var terrain = Brush(prefix + " Brush.asset", source.recipe, cells, false);
            var ground = source.recipe.backdrop ? Brush(prefix + " Base.asset", source.recipe, cells, true) : null;
            var rule=Rules(r.rules,terrain,r.Frames,r.speed,terrain.randomFill);
            if(rule)AssetDatabase.CreateAsset(rule,prefix+" Rules.asset");
            var motion=PaintAnimation(prefix,terrain,changes);
            MakePrefab(prefix + " Sample.prefab", source.patch, terrain, ground, false);
            WritePalette(prefix,palettePath,layout,terrain,ground,null,rule,motion);
            AssetDatabase.SaveAssets();
            return dir;
        }
    }
}
