using UnityEngine;

namespace HocKyDauTien.Game.Exploration
{
    /// <summary>
    /// Zero-dependency 2D camera pixel-grid snapper. Runs after follow cameras in LateUpdate
    /// to round XY world coordinates to the character Hi-Bit pixel grid (1 / referencePpu) without
    /// altering orthographicSize or camera framing.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(500)]
    public sealed class PixelSnapCamera2D : MonoBehaviour
    {
        [SerializeField] float referencePpu = 96f;

        void LateUpdate()
        {
            if (referencePpu <= 0f) return;
            Vector3 p = transform.position;
            float step = 1f / referencePpu;
            float sx = Mathf.Round(p.x / step) * step;
            float sy = Mathf.Round(p.y / step) * step;
            if (!Mathf.Approximately(p.x, sx) || !Mathf.Approximately(p.y, sy))
                transform.position = new Vector3(sx, sy, p.z);
        }
    }
}
