using UnityEngine;
using UnityEngine.Tilemaps;

namespace HocKyDauTien.Prototype
{
    public sealed class CampusTile : TileBase
    {
        public Sprite sprite;
        public Color color = Color.white;

        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
        {
            tileData.sprite = sprite;
            tileData.color = color;
            tileData.transform = Matrix4x4.identity;
            tileData.flags = TileFlags.LockTransform;
        }
    }
}
