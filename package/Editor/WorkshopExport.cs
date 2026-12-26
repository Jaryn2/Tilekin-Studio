using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using Object=UnityEngine.Object;

namespace Tilekin.Editor
{
    public static partial class TilesetExport
    {
        static void PhysicsPaths(Blueprint d,ISpriteEditorDataProvider provider,List<SpriteRect> rects,int count)
        {
            var p=d.tools.platform;
            if(!p.autoCollider && d.collision!=Collision.Polygon && !p.shapes.Contains(ShapeCollision.Silhouette))return;
            var shapes=provider.GetDataProvider<ISpritePhysicsOutlineDataProvider>();
            var loom=new Loom(d);
            for(int i=0;i<rects.Count;i++)
            {
                int k=i%count;
                if(k>=56)continue;
                if(p.shapes[k]==ShapeCollision.Silhouette || p.autoCollider && p.shapes[k]==ShapeCollision.Inherit)
                    shapes.SetOutlines(rects[i].spriteID,SeasonPlayer.Trace(loom.Tile(k,i/count),d.size));
                else if(d.collision==Collision.Polygon)shapes.SetOutlines(rects[i].spriteID,new List<Vector2[]>{SeasonPlayer.Shape(d,d.size)});
            }
        }
        static void ConfigureMap(GameObject layer,Tilemap map,StudioDesign source,TerrainBrush brush,TerrainBrush ground)
        {
            var d=source.design;var s=d.tools;var p=s.platform;
            var parent=layer.transform.parent;
            if(s.split)
            {
                var bg=new GameObject("Background");bg.transform.SetParent(parent,false);
                var baseMap=bg.AddComponent<Tilemap>();bg.AddComponent<TilemapRenderer>().sortingOrder=-1;
                var front=new GameObject("Details");front.transform.SetParent(parent,false);
                front.AddComponent<Tilemap>();front.AddComponent<TilemapRenderer>().sortingOrder=1;
                if(ground)
                {
                    for(int i=0;i<108;i++)
                    {
                        var pos=new Vector3Int(i%12,8-i/12);
                        if(map.GetTile(pos)==ground)map.SetTile(pos,null);
                        baseMap.SetTile(pos,ground);
                    }
                    var seasons=bg.AddComponent<SeasonPlayer>();seasons.source=source;seasons.terrain=brush;seasons.ground=ground;
                }
            }
            if(p.oneWay || p.autoCollider || p.shapes.Any(t=>t==ShapeCollision.Box||t==ShapeCollision.Silhouette))
            {
                if(!layer.TryGetComponent<TilemapCollider2D>(out var collider))collider=layer.AddComponent<TilemapCollider2D>();
                collider.sharedMaterial=brush.physicsMaterial;
                if(p.oneWay)
                {
                    collider.usedByEffector=true;
                    var one=layer.AddComponent<PlatformEffector2D>();one.useOneWay=true;one.surfaceArc=160;
                }
            }
            if(s.weather.enabled||p.destructible||s.trigger==TriggerMode.Contact||s.variants.stamp.Valid||source.stepSound||source.particles||s.damage>0||p.ladder)
                layer.AddComponent<WorldEffects>().source=source;
            if(!source.prop)return;
            var root=new GameObject("Placed props");root.transform.SetParent(parent,false);
            var taken=new List<Vector3Int>();
            for(int i=0;i<108;i++)
            {
                var pos=new Vector3Int(i%12,8-i/12);
                int h=Connections.Hash(pos.x,pos.y,d.seed);
                if(map.GetTile(pos)!=brush || h%100>=source.propChance || (s.propTop && map.GetTile(pos+Vector3Int.up)==brush) ||
                    taken.Any(at=>(at-pos).sqrMagnitude<source.propSpacing*source.propSpacing))continue;
                var item=(GameObject)PrefabUtility.InstantiatePrefab(source.prop,root.transform);
                item.transform.position=map.GetCellCenterWorld(pos);
                if(s.propFlip && h%2==1)item.transform.localScale=Vector3.Scale(item.transform.localScale,new Vector3(-1,1,1));
                taken.Add(pos);
            }
        }
        internal static void Maps(Blueprint d,SheetLayout layout,string prefix,Action<float,string> progress=null)
        {
            var s=d.tools;int n=d.size;
            var loom=new Loom(d);
            int[] Map(int frame,int mode)
            {
                int[] rgb=loom.Sheet(frame),result=new int[rgb.Length];
                int L(int c)=>c<0?0:((c>>16)*3+(c>>8&255)*6+(c&255))/10;
                int Byte(float v)=>Mathf.Clamp(Mathf.RoundToInt(128+127*v),0,255);
                for(int i=0;i<rgb.Length;i++)
                {
                    int c=rgb[i],x=i%(8*n),y=i/(8*n),height=L(c);
                    if(c<0){result[i]=-1;continue;}
                    int dx=L(rgb[i-(x%n>0?1:0)])-L(rgb[i+(x%n<n-1?1:0)]);
                    int dy=L(rgb[i+(y%n<n-1?n*8:0)])-L(rgb[i-(y%n>0?n*8:0)]);
                    var normal=new Vector3(dx,dy,120).normalized;
                    switch(mode)
                    {
                        case 0: result[i]=Byte(normal.x)<<16|Byte(normal.y)<<8|Byte(normal.z);break;
                        case 1: result[i]=height>=s.threshold || c==s.weather.glowInk ? c:0;break;
                        case 2: result[i]=height*65793;break;
                        case 3: result[i]=Math.Max(0,255-(Math.Abs(dx)+Math.Abs(dy))/2)*65793;break;
                        default: result[i]=0xffffff;break;
                    }
                }
                return result;
            }
            string[] names={"Normal","Emission","Height","Occlusion","Alpha"};
            for(int i=0;i<names.Length;i++)
            {
                progress?.Invoke(.7f+.24f*i/names.Length,"Rendering "+names[i]);
                var path=prefix+" "+names[i]+".png";
                File.WriteAllBytes(path,EncodeFrames(f=>Map(f,i),n,1,d.Frames,layout,null));
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.maxTextureSize=8192;
                importer.npotScale=TextureImporterNPOTScale.None;importer.textureCompression=TextureImporterCompression.Uncompressed;
                if(i==0)importer.textureType=TextureImporterType.NormalMap;
                if(i>=2)importer.sRGBTexture=false;
                importer.SaveAndReimport();
            }
        }

        static string Prefix(TerrainBrush brush)
        {
            string file=AssetDatabase.GetAssetPath(brush);
            if(!file.StartsWith("Assets/",StringComparison.Ordinal)||!file.EndsWith(" Brush.asset",StringComparison.Ordinal)||brush.background)
                throw new ArgumentException("Choose a generated foreground Brush in Assets.");
            return file.Substring(0,file.Length-" Brush.asset".Length);
        }
        public static string UpdateSet(StudioDesign draft,TerrainBrush brush,bool write)
        {
            string prefix=Prefix(brush);
            var design=AssetDatabase.LoadAssetAtPath<StudioDesign>(prefix+" Design.asset");
            var bg=AssetDatabase.LoadAssetAtPath<TerrainBrush>(prefix+" Base.asset");
            var rule=AssetDatabase.LoadAssetAtPath<TilekinRuleTile>(prefix+" Rules.asset");
            var animation=AssetDatabase.LoadAssetAtPath<TilekinAnimatedTile>(prefix+" Animation.asset");
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(prefix+".png");
            var d=draft.design;d.Accept();
            if(!design||!texture||!brush.cells[0].frames[0])throw new InvalidOperationException("Choose an intact Studio set built with version 4.10 or later.");
            var old=design.design;
            if((old.rules?.omit??false)!=d.rules.omit || (bool)rule==d.rules.omit)
                throw new InvalidOperationException("Rule Tile presence must match the original set. Build a new set to add or remove its palette slot.");
            var layout=texture.width==d.size*8?SheetLayout.Compact:SheetLayout.Hollow;
            if(old.size!=d.size || old.Ppu!=d.Ppu || old.view!=d.view || old.Frames!=d.Frames || d.HasBackground!=(bool)bg ||
                texture.width!=layout.Columns*d.size || texture.height!=8*d.size*d.Frames)
                throw new InvalidOperationException("Size, projection, PPU, frame count and Base presence must match. Build a new set for a different layout.");
            var changes=new int[64];var bytes=StudioFrames(d,layout,changes);
            var moving=MotionCells.Moving(changes).Where(k=>k<56||bg).ToArray();
            var pieces=AssetDatabase.LoadAllAssetsAtPath(prefix+" Brush.asset").OfType<TileBase>().Where(t=>t!=brush).ToArray();
            if(!moving.OrderBy(k=>k).SequenceEqual((brush.movingCells??Array.Empty<int>()).OrderBy(k=>k)) || (moving.Length>0)!=(bool)animation)
                throw new InvalidOperationException("A fixed piece would change between static and animated. Build a fresh set to keep the old palette intact.");
            var sprites=AssetDatabase.LoadAllAssetsAtPath(prefix+".png").OfType<Sprite>().ToDictionary(t=>t.name);
            Sprite[][] raw=Enumerable.Range(0,64).Select(k=>Enumerable.Range(0,k>=56&&!bg?0:d.Frames).Select(f=>sprites[Label(k,f,layout)]).ToArray()).ToArray();
            if(!write)return "Compatible • "+sprites.Count+" sprites, "+pieces.Length+" palette pieces";
            string backup=Path.GetFullPath(Path.Combine(Application.dataPath,"../UserSettings/Tilekin/Backups",Guid.NewGuid().ToString("N")));
            string[] files=new[]{".png",".png.meta"," Design.asset"," Brush.asset"," Rules.asset"," Base.asset"," Animation.asset"}.Select(s=>prefix+s).Where(File.Exists).ToArray();
            Directory.CreateDirectory(backup);
            foreach(var file in files)File.Copy(file,Path.Combine(backup,Path.GetFileName(file)));
            File.WriteAllLines(Path.Combine(backup,"ids.txt"),files.Where(f=>!f.EndsWith(".meta")).Select(f=>AssetDatabase.AssetPathToGUID(f)));
            File.WriteAllText(Path.Combine(backup,"target.txt"),prefix);
            try
            {
                File.WriteAllBytes(prefix+".png",bytes);
                AssetDatabase.ImportAsset(prefix+".png",ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
                EditorUtility.CopySerialized(draft,design);design.hideFlags=HideFlags.None;
                var cells=SeasonPlayer.Order(d,raw);
                void Assign(TerrainBrush target,bool background)
                {
                    var fresh=SeasonPlayer.Create(d,background,cells,target.physicsMaterial);
                    fresh.name=target.name;fresh.profile=design;fresh.movingCells=moving;
                    EditorUtility.CopySerialized(fresh,target);Object.DestroyImmediate(fresh);EditorUtility.SetDirty(target);
                }
                Assign(brush,false);if(bg)Assign(bg,true);
                if(rule)
                {
                    var freshRule=Rules(d,brush);
                    freshRule.name=rule.name;
                    EditorUtility.CopySerialized(freshRule,rule);
                    Object.DestroyImmediate(freshRule);
                    rule.UpdateNeighborPositions();
                    EditorUtility.SetDirty(rule);
                }
                void UpdateAnimation(TilekinAnimatedTile t,int k)
                {
                    t.source=brush;t.m_AnimatedSprites=cells[k].frames;t.m_MinSpeed=t.m_MaxSpeed=d.fps;
                    t.m_TileColliderType=brush.ColliderAt(k);EditorUtility.SetDirty(t);
                }
                if(animation)UpdateAnimation(animation,moving[0]);
                foreach(var tile in pieces)
                {
                    int k=Array.FindIndex(cells,c=>c.frames.Length>0 && c.frames[0]==(tile is TilekinAnimatedTile a?a.m_AnimatedSprites[0]:((Tile)tile).sprite));
                    if(k<0)throw new InvalidDataException("Missing fixed piece "+tile.name);
                    if(tile is TilekinAnimatedTile animated)UpdateAnimation(animated,k);
                    else {((Tile)tile).colliderType=brush.ColliderAt(k);EditorUtility.SetDirty(tile);}
                }
                EditorUtility.SetDirty(design);
                AssetDatabase.SaveAssets();
                foreach(var map in Resources.FindObjectsOfTypeAll<Tilemap>())
                    if(map && map.gameObject.scene.isLoaded && !EditorUtility.IsPersistent(map))map.RefreshAllTiles();
                SceneView.RepaintAll();return backup;
            }
            catch
            {
                foreach(string file in files)File.Copy(Path.Combine(backup,Path.GetFileName(file)),file,true);
                AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);throw;
            }
        }
    }
}
