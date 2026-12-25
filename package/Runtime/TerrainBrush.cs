using System;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Tilekin
{
    /// <summary>One paintable Tile for an entire terrain. Frames are baked at export time.</summary>
    public sealed class TerrainBrush : Tile
    {
        [Serializable] public sealed class Cell { public Sprite[] frames; }
        [HideInInspector] public Cell[] cells;
        // Logical cells with visible movement, in paint shortcut order.
        [HideInInspector] public int[] movingCells;
        [HideInInspector] public int seed;
        [HideInInspector] public bool background;
        [Tooltip("Use the same animation start for every cell instead of staggering them by position.")]
        public bool syncStart;
        [Tooltip("Maximum speed change per cell, in percent. Zero keeps all cells at the same speed.")]
        [Range(0, MotionCells.MaxVariation)] public int speedVariation;
        [HideInInspector] public StudioDesign profile;
        [NonSerialized] public Workshop settings;
        public Workshop Options => profile ? profile.design.tools : settings;
        public bool randomFill = true;
        public string footstep = "Ground";
        public float movement = 1;
        public int level;
        public PhysicsMaterial2D physicsMaterial;
        [Range(0, 60)] public float framesPerSecond = 5;

        int Resolve(Vector3Int p, ITilemap map)
        {
            int mask = 0;
            if (!background)
                for (int i = 0; i < 8; i++)
                    if (map.GetTile(p + new Vector3Int(Connections.Dx[i], Connections.Dy[i], 0)) == this)
                        mask |= 1 << i;
            int index = Connections.Index(mask, p.x, p.y, seed, background);
            var distribution=Options?.variants;
            if(index>=46 && index<56 && distribution?.weighted==true) return distribution.Fill(p.x,p.y,seed);
            return randomFill || index < 46 ? index : background ? 56 : 46;
        }

        public override void RefreshTile(Vector3Int position, ITilemap tilemap)
        {
            // ITilemap.RefreshTile queues a redraw without recursing into neighbour RefreshTile calls.
            tilemap.RefreshTile(position);
            if (background) return;
            for (int i = 0; i < 8; ++i)
                tilemap.RefreshTile(position + new Vector3Int(Connections.Dx[i], Connections.Dy[i], 0));
        }

        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData data)
        {
            base.GetTileData(position, tilemap, ref data);
            if (cells == null || cells.Length != Connections.Cells) return;
            int index=Resolve(position,tilemap);
            var options=Options;
            if(options!=null)
            {
                data.colliderType=ColliderAt(index);
                var v=options.variants;
                if((v.hue|v.saturation|v.brightness)!=0)
                {
                    int c=v.Tint(0xe5eed2,position.x,position.y,seed);
                    data.color=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
                }
            }
            var frames = cells[index]?.frames;
            if (frames != null && frames.Length > 0) data.sprite = frames[0];
        }

        public float SpeedAt(Vector3Int position, float fps) =>
            MotionCells.Rate(fps, speedVariation, position.x, position.y, position.z, seed);

        public Tile.ColliderType ColliderAt(int index)
        {
            if(index>=56) return Tile.ColliderType.None;
            var p=Options?.platform;
            if(p==null)return colliderType;
            switch(p.shapes[index])
            {
                case ShapeCollision.Box:return Tile.ColliderType.Grid;
                case ShapeCollision.None:return Tile.ColliderType.None;
                case ShapeCollision.Silhouette:return Tile.ColliderType.Sprite;
            }
            return p.autoCollider ? Tile.ColliderType.Sprite : colliderType;
        }

        public int StartFrame(Vector3Int position,int count)
        {
            if(Options!=null)return Options.Start(position.x,position.y,position.z,seed,count,syncStart);
            return syncStart?0:MotionCells.Offset(position.x,position.y,position.z,seed,count);
        }

        [NonSerialized] System.Collections.Generic.Dictionary<(Sprite[],int),Sprite[]> rests;
        public Sprite[] Timing(Vector3Int p,Sprite[] frames)
        {
            if(Options==null || frames==null || frames.Length<2)return frames;
            int extra=Options.Pause(p.x,p.y,seed,frames.Length);
            if(extra==0)return frames;
            rests??=new System.Collections.Generic.Dictionary<(Sprite[],int),Sprite[]>();
            if(rests.TryGetValue((frames,extra),out var row))return row;
            var result=new Sprite[frames.Length+extra];
            Array.Copy(frames,result,frames.Length);
            for(int i=frames.Length;i<result.Length;i++)result[i]=frames[0];
            return rests[(frames,extra)]=result;
        }

        public bool Plays(Vector3Int p,ITilemap map)
        {
            var options=Options;
            if(options==null)return true;
            if(options.chance<100 && Connections.Hash(p.x,p.y,seed^411)%100>=options.chance)return false;
            if(options.trigger==TriggerMode.Contact && Application.isPlaying)
            {
                var world=map?.GetComponent<WorldEffects>();
                return world && world.Active(p);
            }
            return true;
        }

        public float StartTime(Vector3Int position, ITilemap tilemap, int count)
        {
            int offset = StartFrame(position, count);
            if (offset == 0) return 0;
            // Unity applies the Tilemap's rate to the starting offset too.
            var map = tilemap?.GetComponent<Tilemap>();
            float rate = map ? map.animationFrameRate : 1;
            return rate > 0 ? offset / rate : 0;
        }

        public override bool GetTileAnimationData(Vector3Int position, ITilemap tilemap, ref TileAnimationData data)
        {
            if (!Plays(position,tilemap) || framesPerSecond <= 0 || cells == null || cells.Length != Connections.Cells) return false;
            var frames = cells[Resolve(position, tilemap)]?.frames;
            if (frames == null || frames.Length < 2) return false;
            frames=Timing(position,frames);
            data.animatedSprites = frames;
            data.animationSpeed = SpeedAt(position, framesPerSecond);
            data.animationStartTime = StartTime(position, tilemap, frames.Length);
            return true;
        }
    }
}
