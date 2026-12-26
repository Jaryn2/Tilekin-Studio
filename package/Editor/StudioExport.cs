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
        public static byte[] StudioPng(Blueprint d, SheetLayout layout=null) => StudioFrames(d,layout,null);

        static byte[] StudioFrames(Blueprint d, SheetLayout layout,int[] changes,Action<float,string> progress=null)
        {
            d.Accept();
            var loom=new Loom(d);
            int[] Frame(int i)
            {
                progress?.Invoke(.05f+.35f*i/d.Frames,"Drawing frame "+(i+1)+" of "+d.Frames);
                return loom.Sheet(i);
            }
            return EncodeFrames(Frame,d.size,1,d.Frames,layout??SheetLayout.Hollow,changes);
        }
        public static string Folder(string parent, string name)
        {
            if ((parent != "Assets" && !parent.StartsWith("Assets/", StringComparison.Ordinal)) || !AssetDatabase.IsValidFolder(parent))
                throw new ArgumentException("Select a folder inside Assets.");
            string dir = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(parent, SafeName(name)));
            if (string.IsNullOrEmpty(dir)) throw new IOException("Could not create the output directory.");
            return dir;
        }
        public static RuleTile Rules(Blueprint d, TerrainBrush tile) =>
            Rules(d.rules ?? new RuleSettings(),tile,d.Frames,d.fps,d.randomFill);

        static RuleTile Rules(RuleSettings settings,TerrainBrush tile,int frames,int fps,bool vary)
        {
            if(settings.omit)return null;
            settings.Validate();
            var asset=ScriptableObject.CreateInstance<TilekinRuleTile>();
            asset.source=tile;
            asset.m_DefaultSprite=tile.cells[settings.fallback].frames[0];
            asset.m_DefaultColliderType=tile.ColliderAt(settings.fallback);

            void Add(TileCondition condition,int id,bool automatic)
            {
                int k=condition.piece;
                bool random=automatic && k==Connections.Filled && settings.Randomize(vary,frames);
                bool animate=!random && frames>1 && !settings.freeze && !condition.still;
                var sprites=tile.cells[k].frames;
                var rule=new RuleTile.TilingRule
                {
                    m_Id=id,
                    m_ColliderType=condition.collision==RuleCollision.None?Tile.ColliderType.None:
                        condition.collision==RuleCollision.Grid?Tile.ColliderType.Grid:tile.ColliderAt(k),
                    m_Sprites=animate?sprites:new[]{sprites[0]},
                    m_MinAnimationSpeed=fps,m_MaxAnimationSpeed=fps
                };
                rule.m_Neighbors.Clear();rule.m_NeighborPositions.Clear();
                for(int j=0;j<8;j++)
                {
                    int bit=1<<j;
                    if(((condition.required|condition.excluded)&bit)==0)continue;
                    rule.m_NeighborPositions.Add(new Vector3Int(Connections.Dx[j],Connections.Dy[j],0));
                    rule.m_Neighbors.Add((condition.required&bit)!=0?
                        RuleTile.TilingRuleOutput.Neighbor.This:RuleTile.TilingRuleOutput.Neighbor.NotThis);
                }
                if(animate)rule.m_Output=RuleTile.TilingRuleOutput.OutputSprite.Animation;
                if(random)
                {
                    rule.m_Output=RuleTile.TilingRuleOutput.OutputSprite.Random;
                    rule.m_Sprites=tile.cells.Skip(46).Take(10).Select(c=>c.frames[0]).ToArray();
                    rule.m_PerlinScale=(settings.noise==0?44:settings.noise)*.01f;
                }
                asset.m_TilingRules.Add(rule);
            }
            for(int i=0;i<settings.custom.Count;i++)
                if(!settings.custom[i].muted)Add(settings.custom[i],100+i,false);
            foreach(var condition in settings.Automatic())
                Add(condition,Math.Min(condition.piece,Connections.Filled),true);
            asset.UpdateNeighborPositions();
            return asset;
        }
        public static string StudioBuild(StudioDesign source, string parent, SheetLayout layout=null, string palettePath=null)
            =>BuildChecked(source,parent,layout,palettePath,null);

        internal static void Progress(float fraction,string task)
        {
            if(!Application.isBatchMode&&EditorUtility.DisplayCancelableProgressBar("Tilekin Studio",task,fraction))
                throw new OperationCanceledException();
        }
        internal static string BuildChecked(StudioDesign source,string parent,SheetLayout layout,string palettePath,Action<float,string> progress)
        {
            layout ??= SheetLayout.Hollow;
            var d = source.design; d.Accept();
            if(palettePath!=null)CheckTarget(palettePath,d.view==View.Isometric);
            string dir = Folder(parent, d.title), prefix = dir + "/" + Path.GetFileName(dir);
            try
            {
                return WriteChecked(source,layout,palettePath,progress,dir,prefix);
            }
            catch(OperationCanceledException)
            {
                // Checkpoints only run before the target palette is touched.
                AssetDatabase.DeleteAsset(dir);throw;
            }
        }
        static string WriteChecked(StudioDesign source,SheetLayout layout,string palettePath,Action<float,string> progress,string dir,string prefix)
        {
            var d=source.design;
            var copy = Object.Instantiate(source); copy.hideFlags = HideFlags.None;
            AssetDatabase.CreateAsset(copy, prefix + " Design.asset");
            var changes=new int[Connections.Cells];
            File.WriteAllBytes(prefix + ".png", StudioFrames(d,layout,changes,progress));
            progress?.Invoke(.43f,"Slicing the sprite sheet");
            bool hasBase = d.HasBackground;
            var raw = Slice(prefix + ".png", d.size, d.Frames, hasBase, d.Ppu, d, layout);
            progress?.Invoke(.6f,"Preparing connected brushes");
            var cells = SeasonPlayer.Order(d, raw.Select(c => c.frames).ToArray());
            if(d.tools.customFriction)
            {
                copy.physicsMaterial=new PhysicsMaterial2D(d.title+" Surface"){friction=d.tools.friction};
                AssetDatabase.CreateAsset(copy.physicsMaterial,prefix+" Surface.physicsMaterial2D");
            }
            var tile = SeasonPlayer.Create(d, false, cells, copy.physicsMaterial);
            if(d.tools.platform.autoCollider || d.tools.platform.oneWay)tile.colliderType=d.tools.platform.autoCollider?Tile.ColliderType.Sprite:Tile.ColliderType.Grid;
            tile.profile=copy;
            AssetDatabase.CreateAsset(tile, prefix + " Brush.asset");
            var bg = hasBase ? SeasonPlayer.Create(d, true, cells) : null;
            if (bg) {bg.profile=copy; AssetDatabase.CreateAsset(bg, prefix + " Base.asset");}
            var rule = Rules(d, tile); if(rule)AssetDatabase.CreateAsset(rule, prefix + " Rules.asset");
            var motion=PaintAnimation(prefix,tile,changes);
            MakePrefab(prefix + " Sample.prefab", source.map, tile, bg, false, copy);
            if(d.tools.lighting)Maps(d,layout,prefix,progress);
            if(d.tools.manifest)
            {
                File.WriteAllText(prefix+" Settings.json",JsonUtility.ToJson(d,true));
                AssetDatabase.ImportAsset(prefix+" Settings.json");
            }
            progress?.Invoke(.95f,"Ready to write the palette");
            WritePalette(prefix,palettePath,layout,tile,bg,copy,rule,motion);
            AssetDatabase.SaveAssets(); return dir;
        }
    }
}
