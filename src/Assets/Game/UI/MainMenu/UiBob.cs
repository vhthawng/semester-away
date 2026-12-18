using UnityEngine;

namespace HocKyDauTien.Game.UI
{
    /// <summary>Nhún nhẹ một RectTransform quanh vị trí ban đầu (nhân vật trên màn tiêu đề).</summary>
    public sealed class UiBob : MonoBehaviour
    {
        [SerializeField] float amplitude = 6f;
        [SerializeField] float speed = 3.2f;

        RectTransform rect;
        Vector2 origin;

        void Awake()
        {
            rect = (RectTransform)transform;
            origin = rect.anchoredPosition;
        }

        void Update()
            => rect.anchoredPosition = origin + Vector2.up * (Mathf.Sin(Time.unscaledTime * speed) * amplitude);
    }
}
