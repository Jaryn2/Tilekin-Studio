using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Tilekin.Editor
{
    public static partial class TilesetExport
    {
        public static string StandardBuild(StudioDesign source,string parent,SheetLayout layout,bool still,Action<float,string> progress=null)
        {
            var d=source.design;
            d.Accept();
            string dir=Folder(parent,d.title),prefix=dir+"/"+Path.GetFileName(dir);
            try
            {
                var changes=new int[64];
                File.WriteAllBytes(prefix+".png",StudioFrames(d,layout,changes,progress));
                progress?.Invoke(.45f,"Preparing standard tiles");
                var raw=Slice(prefix+".png",d.size,d.Frames,d.HasBackground,d.Ppu,d,layout);
                var cells=SeasonPlayer.Order(d,raw.Select(c=>c.frames).ToArray());
                var pieces=new TileBase[64];
                int animations=0;
                var moving=MotionCells.Moving(changes).ToArray();
                string tiles=Folder(dir,"Tiles");
                for(int k=0;k<64;k++)
                {
                    if(raw[k].frames.Length==0)continue;
                    if(k%8==0)progress?.Invoke(.5f+k/180f,"Creating piece "+(k+1));
                    var collider=k>=56?Tile.ColliderType.None:SeasonPlayer.Collider(d);
                    if(!still&&moving.Contains(k)&&cells[k].frames.Length>1)
                    {
                        var tile=ScriptableObject.CreateInstance<AnimatedTile>();
                        tile.m_AnimatedSprites=cells[k].frames;tile.m_MinSpeed=tile.m_MaxSpeed=d.fps;
                        tile.m_TileColliderType=collider;pieces[k]=tile;animations++;
                    }
                    else
                    {
                        var tile=ScriptableObject.CreateInstance<Tile>();
                        tile.sprite=cells[k].frames[0];tile.colliderType=collider;pieces[k]=tile;
                    }
                    AssetDatabase.CreateAsset(pieces[k],tiles+"/"+k.ToString("00")+" "+SafeName(PieceName(k))+".asset");
                }
                progress?.Invoke(.92f,"Checking Unity references");
                var paths=new[]{prefix+" Palette.prefab",prefix+" Sample.prefab"};
                for(int i=0;i<2;i++)MakePrefab(paths[i],source.map,null,null,i==0,source,null,null,layout,pieces);
                AssetDatabase.SaveAssets();
                foreach(string path in AssetDatabase.GetDependencies(paths,true))
                {
                    if(path.EndsWith(".cs",StringComparison.OrdinalIgnoreCase)&&
                        AssetDatabase.LoadAssetAtPath<MonoScript>(path)?.GetClass()?.Assembly==typeof(TerrainBrush).Assembly)
                        throw new InvalidDataException("Unexpected Tilekin script dependency in "+path);
                }
                File.WriteAllText(dir+"/Dependencies.txt","Unity Standard\nKeep the PNG, tiles and prefabs together with their meta files.\n"+
                    "Requires Unity 2D Tilemap. No Tilekin runtime scripts.\n"+
                    (animations>0?animations+" moving tiles require com.unity.2d.tilemap.extras.\n":"Static tiles only.\n")+
                    "Fixed pieces use the design-wide collider. No smart rules, per-shape overrides, seasonal effects or variable timing.\n");
                AssetDatabase.ImportAsset(dir+"/Dependencies.txt");return dir;
            }
            catch{AssetDatabase.DeleteAsset(dir);throw;}
        }
    }
}
