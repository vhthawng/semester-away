using UnityEngine;

namespace HocKyDauTien.Prototype
{
    public sealed class CanopyFade : MonoBehaviour
    {
        public SpriteRenderer image;
        public Transform player;
        public float canopyHalfWidth;
        public float canopyHeight;

        void LateUpdate()
        {
            if (image == null || player == null) return;
            bool behind;
            if (canopyHalfWidth > 0.01f && canopyHeight > 0.01f)
            {
                float py = player.position.y + 0.7f;
                float dx = Mathf.Abs(player.position.x - transform.position.x);
                behind = player.position.y > transform.position.y + 0.15f
                    && py < transform.position.y + canopyHeight
                    && dx < canopyHalfWidth * 0.85f;
            }
            else
            {
                var point = new Vector3(player.position.x, player.position.y + 0.7f, image.bounds.center.z);
                behind = player.position.y > transform.position.y + 0.15f && image.bounds.Contains(point);
            }
            var color = image.color;
            color.a = Mathf.MoveTowards(color.a, behind ? 0.38f : 1, Time.deltaTime * 4);
            image.color = color;
        }
    }
}
