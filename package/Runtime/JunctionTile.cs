using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Tilekin
{
    /// <summary>All members of one transition palette share a design asset.</summary>
    public sealed class JunctionTile : Tile
    {
        public StudioDesign source;
        public int material;
        [NonSerialized] Dictionary<ulong,Sprite[]> cache;
        [NonSerialized] Bitmap[] surfaces;
        [NonSerialized] PairRule[] rules;

        public override void RefreshTile(Vector3Int p, ITilemap map)
        {
            map.RefreshTile(p);
            for(int i=0;i<8;i++)map.RefreshTile(p+new Vector3Int(Connections.Dx[i],Connections.Dy[i]));
        }
        Sprite[] Resolve(Vector3Int p, ITilemap map)
        {
            if(!source) return null;
            var d=source.design;
            var s=d.tools;
            if(s==null || material<0 || material>=s.surfaces.Count) return null;
            cache??=new Dictionary<ulong,Sprite[]>();
            ulong key=0;
            for(int i=0;i<8;i++)
            {
                var other=map.GetTile(p+new Vector3Int(Connections.Dx[i],Connections.Dy[i])) as JunctionTile;
                int id=other && other.source==source && (s.diagonals || (i&1)==0)?other.material:material;
                key|=(ulong)(uint)id<<(i*4);
            }
            if(cache.TryGetValue(key,out var found)) return found;
            surfaces??=s.surfaces.ToArray();
            rules??=s.joins.ToArray();
            var around=new int[8]; bool foam=false;
            for(int i=0;i<8;i++)
            {
                int id=around[i]=(int)(key>>(i*4)&15);
                if(id>=surfaces.Length)return null;
                foreach(var r in rules) if(r.edge==BorderJoin.Foam &&
                    (r.a==material && r.b==id || r.b==material && r.a==id))foam=true;
            }
            int n=d.size,count=foam?4:1;
            var texture=new Texture2D(n,n*count,TextureFormat.RGBA32,false)
                {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
            var colors=new Color32[n*n*count];
            for(int f=0;f<count;f++)
            {
                var rgb=Workshop.Join(surfaces,rules,material,around,n,f);
                for(int j=0;j<n*n;j++)
                {
                    int c=rgb[j];
                    colors[f*n*n+(n-1-j/n)*n+j%n]=c<0?default:new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
                }
            }
            texture.SetPixels32(colors);texture.Apply(false,true);
            var frames=new Sprite[count];
            for(int i=0;i<count;i++)
            {
                frames[i]=Sprite.Create(texture,new Rect(0,n*i,n,n),Vector2.one*.5f,d.Ppu,0,SpriteMeshType.FullRect);
                frames[i].hideFlags=HideFlags.HideAndDontSave;
            }
            return cache[key]=frames;
        }
        public override void GetTileData(Vector3Int p,ITilemap map,ref TileData data)
        {
            base.GetTileData(p,map,ref data);
            var sequence=Resolve(p,map);
            if(sequence!=null) data.sprite=sequence[0];
        }
        public override bool GetTileAnimationData(Vector3Int p,ITilemap map,ref TileAnimationData data)
        {
            var sequence=Resolve(p,map);
            if(sequence==null || sequence.Length<2) return false;
            data.animatedSprites=sequence;data.animationSpeed=source.design.tools.foamSpeed;
            return true;
        }
#if UNITY_6000_7_OR_NEWER
        public override void OnDisable()
        {
            base.OnDisable();
#else
        void OnDisable()
        {
#endif
            if(cache==null)return;
            foreach(var row in cache.Values)
            {
                var tex=row[0]?row[0].texture:null;
                foreach(var s in row) Free(s);
                Free(tex);
            }
            cache=null; surfaces=null;rules=null;
        }
        static void Free(UnityEngine.Object o)
        {
            if(!o)return;
            if(Application.isPlaying) Destroy(o);else DestroyImmediate(o);
        }
    }
}
