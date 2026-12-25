using UnityEngine;
using UnityEngine.Tilemaps;

namespace Tilekin
{
    public sealed class TilekinAnimatedTile : AnimatedTile
    {
        [HideInInspector] public TerrainBrush source;

        public override bool GetTileAnimationData(Vector3Int position, ITilemap tilemap, ref TileAnimationData data)
        {
            if (source && !source.Plays(position,tilemap)) return false;
            if (!base.GetTileAnimationData(position, tilemap, ref data)) return false;
            if (source && data.animatedSprites != null)
            {
                data.animatedSprites=source.Timing(position,data.animatedSprites);
                data.animationSpeed = source.SpeedAt(position, data.animationSpeed);
                data.animationStartTime = source.StartTime(position, tilemap, data.animatedSprites.Length);
            }
            return true;
        }
    }
}
