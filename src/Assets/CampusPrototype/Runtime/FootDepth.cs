using UnityEngine;

namespace HocKyDauTien.Prototype
{
    [ExecuteAlways]
    public sealed class FootDepth : MonoBehaviour
    {
        public SpriteRenderer image;
        public int offset;
        void LateUpdate()
        {
            if (image != null) image.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100) + offset;
        }
    }
}
