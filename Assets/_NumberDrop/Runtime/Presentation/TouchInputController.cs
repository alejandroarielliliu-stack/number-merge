using UnityEngine;
using UnityEngine.EventSystems;

namespace NumberDrop.Presentation
{
    [DisallowMultipleComponent]
    public sealed class TouchInputController : MonoBehaviour,
        IPointerDownHandler, IDragHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private GamePresentationController controller;
        private int _activePointerId = int.MinValue;

        public bool HasActivePointer { get { return _activePointerId != int.MinValue; } }
        public void Configure(GamePresentationController value) { controller = value; }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (HasActivePointer || controller == null || eventData == null) return;
            if (!controller.BeginPointer(eventData.position, eventData.pressEventCamera)) return;
            _activePointerId = eventData.pointerId;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData == null || eventData.pointerId != _activePointerId || controller == null) return;
            controller.UpdatePointer(eventData.position, eventData.pressEventCamera);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData == null || eventData.pointerId != _activePointerId || controller == null) return;
            _activePointerId = int.MinValue;
            controller.EndPointer(eventData.position, eventData.pressEventCamera);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (eventData != null && eventData.pointerId == _activePointerId && controller != null)
                controller.UpdatePointer(eventData.position, eventData.pressEventCamera);
        }

        public void CancelPointer()
        {
            if (!HasActivePointer) return;
            _activePointerId = int.MinValue;
            if (controller != null) controller.CancelPointer();
        }

        private void OnDisable() { CancelPointer(); }
        private void OnApplicationFocus(bool focused) { if (!focused) CancelPointer(); }
    }
}
