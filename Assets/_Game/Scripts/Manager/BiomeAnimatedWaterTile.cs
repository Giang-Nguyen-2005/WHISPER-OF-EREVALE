using UnityEngine;
using UnityEngine.Tilemaps;

public class BiomeAnimatedWaterTile : Tile
{
    public Sprite[] frames;
    public float fps = 4;
    public override bool GetTileAnimationData(Vector3Int position, ITilemap tilemap, ref TileAnimationData data)
    {
        if (frames == null || frames.Length < 2) return false;
        data.animatedSprites = frames; data.animationSpeed = fps; data.animationStartTime = 0; return true;
    }
}
