using UnityEngine;

namespace NumberDrop.Presentation
{
    public abstract class OverlayView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        public bool IsOpen { get { return gameObject.activeSelf; } }
        public void ConfigureOverlay(CanvasGroup group) { canvasGroup = group; }
        public virtual void Show()
        {
            gameObject.SetActive(true);
            if (canvasGroup != null) { canvasGroup.alpha = 1f; canvasGroup.blocksRaycasts = true; canvasGroup.interactable = true; }
        }
        public virtual void Hide()
        {
            if (canvasGroup != null) { canvasGroup.alpha = 0f; canvasGroup.blocksRaycasts = false; canvasGroup.interactable = false; }
            gameObject.SetActive(false);
        }
    }
}
