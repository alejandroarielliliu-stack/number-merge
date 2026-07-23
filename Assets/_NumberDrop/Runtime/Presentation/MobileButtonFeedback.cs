using UnityEngine;
using UnityEngine.EventSystems;

namespace NumberDrop.Presentation
{
    [DisallowMultipleComponent]
    public sealed class MobileButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private RectTransform target;
        [SerializeField, Range(0.8f, 1f)] private float pressedScale = 0.96f;

        public void Configure(RectTransform scaleTarget, float scale)
        {
            target = scaleTarget;
            pressedScale = Mathf.Clamp(scale, 0.8f, 1f);
            Restore();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (target != null) target.localScale = Vector3.one * pressedScale;
        }

        public void OnPointerUp(PointerEventData eventData) { Restore(); }
        public void OnPointerExit(PointerEventData eventData) { Restore(); }
        private void OnDisable() { Restore(); }

        private void Restore()
        {
            if (target != null) target.localScale = Vector3.one;
        }
    }
}
