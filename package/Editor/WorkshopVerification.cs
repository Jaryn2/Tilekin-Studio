using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object=UnityEngine.Object;
using static Tilekin.Editor.TilesetExport;
namespace Tilekin.Editor
{
    public static class WorkshopVerification
    {
        static void Check(bool result,string label)
        {
            if(!result)throw new InvalidOperationException("Workshop verification failed • "+label);
            Debug.Log("Workshop passed • "+label);
        }

        [MenuItem("Tools/Tilekin/Diagnostics/Verify Workshop export",false,24)]
        public static void Verify()
        {
            string parent=Folder("Assets","Tilekin Workshop Checks");
            var design=ScriptableObject.CreateInstance<StudioDesign>();
            var host=new GameObject("Test grid",typeof(Grid));
            try
            {
                var d=design.design=Library.Preset(0);
                d.title="Water";d.tools.variants.weighted=true;d.tools.variants.separate=true;
                d.tools.rest=2;d.tools.delay=3;d.tools.manifest=true;d.tools.weather.enabled=true;
                d.tools.split=true;d.tools.lighting=true;
                string folder=StudioBuild(design,parent);
                var prefix=folder+"/"+Path.GetFileName(folder);
                Check(File.Exists(prefix+" Normal.png")&&File.Exists(prefix+" Emission.png")&&File.Exists(prefix+" Settings.json"),"lighting and metadata");
                var sample=AssetDatabase.LoadAssetAtPath<GameObject>(prefix+" Sample.prefab");
                Check(sample.GetComponentsInChildren<Tilemap>().Length==3 && sample.GetComponentInChildren<WorldEffects>(),"separate layers and effects");
                var brush=AssetDatabase.LoadAssetAtPath<TerrainBrush>(prefix+" Brush.asset");
                string Identity(Object o)
                {
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(o,out string guid,out long id);
                    return guid+" "+id;
                }
                var original=Identity(brush);var sprite=Identity(brush.cells[0].frames[0]);
                var child=new GameObject("Paint");child.transform.SetParent(host.transform,false);
                var map=child.AddComponent<Tilemap>();child.AddComponent<TilemapRenderer>();
                map.SetTile(Vector3Int.zero,brush);
                d.fps=9;UpdateSet(design,brush,true);
                Check(Identity(brush)==original && brush.framesPerSecond==9 && Identity(brush.cells[0].frames[0])==sprite && map.GetTile(Vector3Int.zero)==brush,"update preserves painted references");
                d.size*=2;bool refused=false;
                try{UpdateSet(design,brush,false);}catch(InvalidOperationException){refused=true;}
                Check(refused,"incompatible upgrade blocked");d.size/=2;
                var png=StudioPng(d);
                var image=new Texture2D(2,2);
                try
                {
                    image.LoadImage(png);
                    var art=StudioWindow.Unpack(image,d.size,true,false);
                    Check(art.Length==d.Frames*64 && art[46].pixels.SequenceEqual(new Loom(d).Tile(46,0)),"unpack Hollow sheet");
                }
                finally{Object.DestroyImmediate(image);}
                StudioWindow.CoastalSet(d);
                var palette=AssetDatabase.LoadAssetAtPath<GameObject>(StudioWindow.BuildTransitions(design,parent));
                var joins=palette.GetComponentInChildren<Tilemap>();
                var center=joins.GetTile<JunctionTile>(Vector3Int.zero);
                map.SetTile(Vector3Int.zero,center);
                var flat=map.GetSprite(Vector3Int.zero);
                map.SetTile(Vector3Int.right,joins.GetTile(new Vector3Int(8,0)));
                var edge=map.GetSprite(Vector3Int.zero);
                map.SetTile(Vector3Int.up,joins.GetTile(new Vector3Int(4,0)));
                Check(flat && edge && flat!=edge && map.GetSprite(Vector3Int.zero)!=edge && map.GetAnimationFrameCount(Vector3Int.zero)==4,"three terrain junction and foam");
                map.SetTile(Vector3Int.up,null);Check(map.GetSprite(Vector3Int.zero)==edge,"erase restores cached edge");
                d=design.design=SingleTile.Create(new Bitmap(16,Enumerable.Repeat(0x448844,256).ToArray()),16,2,BorderStyle.Soft);
                d.tools.platform.enabled=true;d.tools.platform.autoCollider=true;d.tools.platform.slope=50;d.tools.platform.oneWay=true;
                d.tools.customFriction=true;
                folder=StudioBuild(design,parent);prefix=folder+"/"+Path.GetFileName(folder);
                var slope=AssetDatabase.LoadAssetAtPath<TerrainBrush>(prefix+" Brush.asset");
                var platform=AssetDatabase.LoadAssetAtPath<GameObject>(prefix+" Sample.prefab");
#if UNITY_6000_7_OR_NEWER
                int paths=slope.cells[0].frames[0].GetPhysicsOutlineCount();
#else
                int paths=slope.cells[0].frames[0].GetPhysicsShapeCount();
#endif
                Check(paths>0&&platform.GetComponentInChildren<PlatformEffector2D>()&&slope.physicsMaterial,"traced slope and one-way platform");
                Debug.Log("Workshop export passed in "+parent);
            }
            finally{Object.DestroyImmediate(host);Object.DestroyImmediate(design);}
        }
    }
}
