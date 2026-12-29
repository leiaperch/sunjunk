using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Coop.UI
{
    /// <summary>Enfoncement de 2 unités à l'appui et cadre de focus sans écran tactile.</summary>
    internal sealed class ButtonFeedback : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerDownHandler, IPointerUpHandler
    {
        private const float Press = 2;

        public GameObject Ring;
        private bool down;

        public void OnSelect(BaseEventData data)
        {
            if (Ring != null) Ring.SetActive(Touchscreen.current == null);
        }

        public void OnDeselect(BaseEventData data)
        {
            if (Ring != null) Ring.SetActive(false);
        }

        public void OnPointerDown(PointerEventData data) => Set(true);

        public void OnPointerUp(PointerEventData data) => Set(false);

        private void OnDisable() => Set(false);

        private void Set(bool value)
        {
            if (down == value) return;
            down = value;
            ((RectTransform)transform).anchoredPosition += new Vector2(0, value ? -Press : Press);
        }
    }
}
