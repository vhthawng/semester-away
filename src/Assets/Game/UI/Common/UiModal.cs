using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HocKyDauTien.Game.UI
{
    /// <summary>
    /// Shared modal behaviour: an opened modal is drawn above every HUD widget, and a click on its
    /// dimmed backdrop (not on its content) dismisses it.
    /// </summary>
    public sealed class UiModal : MonoBehaviour, IPointerClickHandler
    {
        Action dismiss;

        /// <summary>Call whenever a modal is shown so no HUD element can cover it.</summary>
        public static void BringToFront(GameObject modalRoot)
        {
            if (modalRoot != null) modalRoot.transform.SetAsLastSibling();
        }

        /// <summary>Makes a click on the backdrop of <paramref name="modalRoot"/> run <paramref name="onDismiss"/>.</summary>
        public static void CloseOnBackdrop(GameObject modalRoot, Action onDismiss)
        {
            if (modalRoot == null || onDismiss == null) return;
            var modal = modalRoot.GetComponent<UiModal>();
            if (modal == null) modal = modalRoot.AddComponent<UiModal>();
            modal.dismiss = onDismiss;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            // Clicks on the content bubble up here too: only the backdrop itself dismisses.
            if (eventData.button != PointerEventData.InputButton.Left) return;
            if (eventData.pointerPressRaycast.gameObject != gameObject) return;
            if (IsOverContent(eventData.position, eventData.pressEventCamera)) return;
            Dismiss();
        }

        /// <summary>True when the point lies on a content panel, even one that does not block raycasts.</summary>
        public bool IsOverContent(Vector2 screenPoint, Camera eventCamera = null)
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                if (transform.GetChild(i) is RectTransform child && child.gameObject.activeSelf
                    && RectTransformUtility.RectangleContainsScreenPoint(child, screenPoint, eventCamera))
                    return true;
            }
            return false;
        }

        public void Dismiss() => dismiss?.Invoke();
    }
}
