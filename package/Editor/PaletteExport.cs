using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UIElements;

namespace Tilekin.Editor
{
    public static partial class TilesetExport
    {
        static AnimatedTile PaintAnimation(string prefix,TerrainBrush brush,int[] changes)
        {
            brush.movingCells=MotionCells.Moving(changes)
                .Where(k=>brush.cells[k].frames.Length>1).ToArray();
            EditorUtility.SetDirty(brush);
            if(brush.movingCells.Length==0) return null;
            int id=brush.movingCells[0];
            var tile=ScriptableObject.CreateInstance<TilekinAnimatedTile>();
            tile.source=brush;
            tile.m_AnimatedSprites=brush.cells[id].frames;
            tile.m_MinSpeed=tile.m_MaxSpeed=brush.framesPerSecond;
            tile.m_TileColliderType=brush.ColliderAt(id);
            AssetDatabase.CreateAsset(tile,prefix+" Animation.asset");
            return tile;
        }

        internal static string[] ProjectPalettes() => AssetDatabase.FindAssets("t:GridPalette",new[]{"Assets"})
            .Select(AssetDatabase.GUIDToAssetPath).Where(path=>path.EndsWith(".prefab",StringComparison.OrdinalIgnoreCase))
            .Distinct().OrderBy(path=>path).ToArray();

        internal static void CheckTarget(string path,bool iso)
        {
            if(string.IsNullOrEmpty(path) || !path.StartsWith("Assets/",StringComparison.Ordinal) ||
                !AssetDatabase.LoadAllAssetsAtPath(path).OfType<GridPalette>().Any())
                throw new ArgumentException("Choose a Tile Palette prefab in Assets.");
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var grid=prefab ? prefab.GetComponent<Grid>() : null;
            if(!grid || !prefab.GetComponentInChildren<Tilemap>(true) || !AssetDatabase.IsOpenForEdit(path) ||
                PrefabUtility.IsPartOfImmutablePrefab(prefab))
                throw new InvalidOperationException("Choose a writable palette with a Grid and Tilemap.");
            if(grid.cellLayout!=(iso ? GridLayout.CellLayout.Isometric : GridLayout.CellLayout.Rectangle))
                throw new InvalidOperationException("Choose a "+(iso?"matching isometric":"rectangular")+" palette or create a new one.");
            if(UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage()?.assetPath==path)
                throw new InvalidOperationException("Finish editing this palette in Prefab Mode first.");
        }

        static void WritePalette(string prefix,string destination,SheetLayout layout,TerrainBrush brush,
            TerrainBrush ground,StudioDesign design,TileBase rule,TileBase animation)
        {
            if(destination==null)
            {
                MakePrefab(prefix+" Palette.prefab",null,brush,ground,true,design,rule,animation,layout);
                return;
            }
            CheckTarget(destination,design && design.design.view==View.Isometric);
            var root=PrefabUtility.LoadPrefabContents(destination);
            try
            {
                var map=root.GetComponentInChildren<Tilemap>(true);
                // Add below every existing layer. Never clear or resize the original palette.
                int y=0;
                foreach(var layer in root.GetComponentsInChildren<Tilemap>(true))
                    if(layer.GetUsedTilesCount()>0) y=Math.Min(y,layer.cellBounds.yMin-2);
                var origin=new Vector3Int(map.cellBounds.xMin,y,0);
                PlaceTiles(map,origin,brush,ground,rule,animation,layout);
                map.RefreshAllTiles();
                PrefabUtility.SaveAsPrefabAsset(root,destination,out bool saved);
                if(!saved) throw new IOException("Could not save the Tile Palette.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void PlaceTiles(Tilemap map,Vector3Int origin,TerrainBrush brush,TerrainBrush ground,
            TileBase rule,TileBase animation,SheetLayout layout)
        {
            var pieces=new TileBase[Connections.Cells];
            for(int k=0;k<pieces.Length;k++)
            {
                var frames=brush.cells[k].frames;
                if(frames.Length==0) continue;
                var collider=brush.ColliderAt(k);
                if(frames.Length>1 && Array.IndexOf(brush.movingCells,k)>=0)
                {
                    var animated=ScriptableObject.CreateInstance<TilekinAnimatedTile>();
                    animated.source=brush;
                    animated.m_AnimatedSprites=frames;
                    animated.m_MinSpeed=animated.m_MaxSpeed=brush.framesPerSecond;
                    animated.m_TileColliderType=collider;
                    pieces[k]=animated;
                }
                else
                {
                    var single=ScriptableObject.CreateInstance<Tile>();
                    single.sprite=frames[0]; single.colliderType=collider;
                    pieces[k]=single;
                }
                pieces[k].name=PieceName(k);
                // Keep each fixed piece with its brush, including repeated edge tiles.
                AssetDatabase.AddObjectToAsset(pieces[k],brush);
            }
            AssetDatabase.SaveAssetIfDirty(brush);
            map.SetTile(origin,brush);
            if(ground) map.SetTile(origin+Vector3Int.right,ground);
            if(rule) map.SetTile(origin+new Vector3Int(2,0),rule);
            if(animation) map.SetTile(origin+new Vector3Int(3,0),animation);
            for(int y=0;y<SheetLayout.Rows;y++)
                for(int x=0;x<layout.Columns;x++)
                {
                    int k=layout.Cell(x,y);
                    if(k>=0 && pieces[k]) map.SetTile(origin+new Vector3Int(x,-2-y),pieces[k]);
                }
        }

        internal static string PieceName(int id)
        {
            if(id>=56) return "Base "+(id-55);
            if(id>=46) return "Fill "+(id-45);
            int mask=Connections.Mask(id);
            switch(mask)
            {
                case 0:return "Isolated";
                case 28:return "Top left";
                case 112:return "Top right";
                case 7:return "Bottom left";
                case 193:return "Bottom right";
                case 124:return "Top edge";
                case 199:return "Bottom edge";
                case 31:return "Left edge";
                case 241:return "Right edge";
                case 247:return "Inner corner · gap SE";
                case 223:return "Inner corner · gap SW";
                case 253:return "Inner corner · gap NE";
                case 127:return "Inner corner · gap NW";
                case 17:return "Vertical path";
                case 68:return "Horizontal path";
                default:return "Joins "+string.Join(" ",new[]{"N","NE","E","SE","S","SW","W","NW"}.Where((s,i)=>(mask&(1<<i))!=0));
            }
        }
    }

    public sealed partial class StudioWindow
    {
        [SerializeField] bool compactSheet;
        internal SheetLayout Layout => compactSheet?SheetLayout.Compact:SheetLayout.Hollow;
        static readonly string[] Formats={"Hollow   20 × 8","Compact   8 × 8"};

        internal void SheetPicker(Rect area)
        {
            Label(new Rect(area.x,area.y,96,area.height),"Sheet layout",11,Honey,true);
            int chosen=EditorGUI.Popup(new Rect(area.x+96,area.y+1,area.width-96,20),compactSheet?1:0,Formats);
            if(chosen==(compactSheet?1:0)) return;
            compactSheet=chosen==1;
            classic.Changed(); Invalidate();
        }

        Rect SheetUV(int id) => new Rect(Layout.Column(id)/(float)Layout.Columns,
            (7-Layout.Row(id))/8f,1f/Layout.Columns,.125f);

        internal void PaletteMenu(bool fromClassic)
        {
            var menu=new GenericMenu();
            menu.AddItem(new GUIContent("Create new palette"),false,()=>AddToPalette(fromClassic,null));
            var settings=fromClassic?classic.Draft.recipe.rules:D.rules;
            if(settings!=null)menu.AddItem(new GUIContent("Include Rule Tile"),!settings.omit,()=>
            {
                UnityEngine.Object owner=fromClassic?(UnityEngine.Object)classic.Draft:draft;
                Undo.RecordObject(owner,"Toggle Rule Tile");
                settings.omit=!settings.omit;
                QueueSave();Repaint();
            });
            var paths=TilesetExport.ProjectPalettes();
            if(paths.Length>0) menu.AddSeparator("");
            foreach(var path in paths)
            {
                string label=Path.ChangeExtension(path.Substring(7),null).Replace("/","  ›  ");
                menu.AddItem(new GUIContent("Append to "+label),false,()=>AddToPalette(fromClassic,path));
            }
            menu.ShowAsContext();
        }

        internal string ExportPalette(bool fromClassic,string target)
        {
            if(target!=null) TilesetExport.CheckTarget(target,!fromClassic && D.view==View.Isometric);
            const string parent="Assets/Tilekin Exports";
            if(!AssetDatabase.IsValidFolder(parent)) AssetDatabase.CreateFolder("Assets","Tilekin Exports");
            string dir=fromClassic ? TilesetExport.Build(classic.Draft,parent,Layout,target) :
                TilesetExport.StudioBuild(draft,parent,Layout,target);
            return target ?? dir+"/"+Path.GetFileName(dir)+" Palette.prefab";
        }

        void AddToPalette(bool fromClassic,string target)
        {
            Run(()=>
            {
                string result;
                try
                {
                    EditorUtility.DisplayProgressBar("Tilekin","Creating palette tiles…",.3f);
                    result=ExportPalette(fromClassic,target);
                }
                finally { EditorUtility.ClearProgressBar(); }
                EditorApplication.delayCall+=()=>OpenPalette(result);
            });
        }

        internal void OpenPalette(string path)
        {
            var palette=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(!palette) return;
            EditorGUIUtility.PingObject(palette);
            EditorApplication.ExecuteMenuItem("Window/2D/Tile Palette");
            // Selection is optional. Keep exporting available even when Unity's
            // Tile Palette window assembly isn't loaded.
            var state=Type.GetType("UnityEditor.Tilemaps.GridPaintingState, Unity.2D.Tilemap.Editor");
            try
            {
                var property=state?.GetProperty("palette");
                if(property?.CanWrite==true)
                {
                    property.SetValue(null,palette);
                    // An already open palette keeps its previous zoom after an
                    // append. Frame its clipboard once Unity has reloaded the prefab.
                    var window=Resources.FindObjectsOfTypeAll<EditorWindow>().FirstOrDefault(w=>
                        w.GetType().FullName=="UnityEditor.Tilemaps.GridPaintPaletteWindow");
                    if(window)
                    {
                        window.rootVisualElement.schedule.Execute(()=>
                        {
                            if(!window || property.GetValue(null) as GameObject!=palette) return;
                            var clipboard=window.rootVisualElement.Q(className:"unity-tilepalette-clipboard-element");
                            if(clipboard==null) return;
                            using(var command=ExecuteCommandEvent.GetPooled("FrameSelected"))
                            {
                                command.target=clipboard;
                                clipboard.SendEvent(command);
                            }
                            window.Repaint();
                        }).StartingIn(250);
                    }
                    if(this) ShowNotification(new GUIContent("Added to "+palette.name));
                    return;
                }
            }
            catch(System.Reflection.TargetInvocationException) { }
            if(this) ShowNotification(new GUIContent("Select "+palette.name+" in Tile Palette"));
        }
    }
}
