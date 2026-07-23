using System.Collections.Generic;
using UnityEngine;

namespace NumberDrop.Presentation
{
    [DisallowMultipleComponent]
    public sealed class TileViewPool : MonoBehaviour
    {
        [SerializeField] private TileView prefab;
        [SerializeField] private RectTransform poolRoot;
        [SerializeField, Min(0)] private int prewarmCount = 40;
        private readonly Stack<TileView> _available = new Stack<TileView>(48);
        private readonly List<TileView> _all = new List<TileView>(48);
        private bool _initialized;

        public int AvailableCount { get { return _available.Count; } }
        public int TotalCount { get { return _all.Count; } }
        public TileView Prefab { get { return prefab; } }

        public void Configure(TileView tilePrefab, RectTransform root, int prewarm = 40)
        {
            prefab = tilePrefab;
            poolRoot = root;
            prewarmCount = Mathf.Max(0, prewarm);
        }

        public void Initialize()
        {
            if (_initialized) return;
            if (prefab == null) throw new System.InvalidOperationException("TileViewPool prefab is missing.");
            if (poolRoot == null) poolRoot = transform as RectTransform;
            _initialized = true;
            for (int i = 0; i < prewarmCount; i++) _available.Push(Create());
        }

        public TileView Rent(RectTransform parent)
        {
            Initialize();
            TileView view = _available.Count > 0 ? _available.Pop() : Create();
            view.transform.SetParent(parent, false);
            view.gameObject.SetActive(true);
            view.ResetVisualState();
            return view;
        }

        public void Return(TileView view)
        {
            if (view == null || !view.gameObject.activeSelf) return;
            view.ClearForPool();
            view.gameObject.SetActive(false);
            view.transform.SetParent(poolRoot, false);
            _available.Push(view);
        }

        private TileView Create()
        {
            TileView view = Instantiate(prefab, poolRoot == null ? transform : poolRoot);
            view.name = "PooledTile";
            view.gameObject.SetActive(false);
            _all.Add(view);
            return view;
        }
    }
}
