using UnityEngine;

namespace NumberDrop.Presentation
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaController : MonoBehaviour
    {
        [SerializeField] private bool applySafeArea = true;

        private RectTransform _rectTransform;
        private Rect _lastSafeArea = new Rect(-1f, -1f, -1f, -1f);
        private Vector2Int _lastScreenSize = new Vector2Int(-1, -1);
        private ScreenOrientation _lastOrientation = (ScreenOrientation)(-1);

        public int ApplyCount { get; private set; }
        public Rect LastAppliedSafeArea { get { return _lastSafeArea; } }

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            RefreshIfChanged();
        }

        private void Update()
        {
            RefreshIfChanged();
        }

        public bool RefreshIfChanged()
        {
            if (!applySafeArea) return false;
            Rect safeArea = Screen.safeArea;
            Vector2Int size = new Vector2Int(Screen.width, Screen.height);
            ScreenOrientation orientation = Screen.orientation;
            if (safeArea == _lastSafeArea && size == _lastScreenSize && orientation == _lastOrientation)
            {
                return false;
            }

            _lastOrientation = orientation;
            return ApplySafeArea(safeArea, size);
        }

        public bool ApplySafeArea(Rect safeArea, Vector2Int screenSize)
        {
            if (_rectTransform == null) _rectTransform = GetComponent<RectTransform>();
            if (screenSize.x <= 0 || screenSize.y <= 0)
            {
                Debug.LogWarning("Safe area was not applied because the screen dimensions are invalid.", this);
                return false;
            }

            Rect screenRect = new Rect(0f, 0f, screenSize.x, screenSize.y);
            float xMin = Mathf.Clamp(safeArea.xMin, screenRect.xMin, screenRect.xMax);
            float yMin = Mathf.Clamp(safeArea.yMin, screenRect.yMin, screenRect.yMax);
            float xMax = Mathf.Clamp(safeArea.xMax, xMin, screenRect.xMax);
            float yMax = Mathf.Clamp(safeArea.yMax, yMin, screenRect.yMax);
            Rect clamped = Rect.MinMaxRect(xMin, yMin, xMax, yMax);

            Vector2 anchorMin = clamped.position;
            Vector2 anchorMax = clamped.position + clamped.size;
            anchorMin.x /= screenSize.x;
            anchorMin.y /= screenSize.y;
            anchorMax.x /= screenSize.x;
            anchorMax.y /= screenSize.y;

            _rectTransform.anchorMin = anchorMin;
            _rectTransform.anchorMax = anchorMax;
            _rectTransform.offsetMin = Vector2.zero;
            _rectTransform.offsetMax = Vector2.zero;
            _lastSafeArea = safeArea;
            _lastScreenSize = screenSize;
            ApplyCount++;
            return true;
        }
    }
}
