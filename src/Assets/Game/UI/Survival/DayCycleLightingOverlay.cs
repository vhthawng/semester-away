using HocKyDauTien.Game.Core.Survival;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.UI.Survival
{
    /// <summary>
    /// Full-screen non-raycast ambient tint overlay synced smoothly with DayCycleManager
    /// (crisp morning -> warm golden afternoon -> deep indigo night).
    /// </summary>
    public sealed class DayCycleLightingOverlay : MonoBehaviour
    {
        [SerializeField] Image overlayImage;

        public void Wire(Image img) => overlayImage = img;

        void Update()
        {
            if (overlayImage == null) return;
            var cycle = DayCycleManager.Instance;
            if (cycle == null) return;

            Color target = cycle.EvaluateAmbientOverlayColor();
            overlayImage.color = Color.Lerp(overlayImage.color, target, Time.unscaledDeltaTime * 3.5f);
        }
    }
}
