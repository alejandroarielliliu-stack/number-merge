using System;
using System.Collections.Generic;
using NumberDrop.Config;
using NumberDrop.Domain;
using Unity.Profiling;
using UnityEngine;

namespace NumberDrop.Presentation
{
    [DisallowMultipleComponent]
    public sealed class BoardView : MonoBehaviour
    {
        private static readonly ProfilerMarker SynchronizeMarker =
            new ProfilerMarker("NumberDrop.BoardSynchronization");
        [SerializeField] private RectTransform boardRect;
        [SerializeField] private RectTransform boardVisualRoot;
        [SerializeField] private RectTransform gridLayer;
        [SerializeField] private RectTransform staticTileLayer;
        [SerializeField] private RectTransform animatedTileLayer;
        [SerializeField] private RectTransform previewLayer;
        [SerializeField] private RectTransform effectsLayer;
        [SerializeField] private TileViewPool pool;
        [SerializeField] private TileVisualCatalog catalog;
        [SerializeField] private BoardConfig config;
        [SerializeField] private RectTransform[] gridCells;

        private readonly Dictionary<long, TileView> _tiles = new Dictionary<long, TileView>(48);
        private readonly HashSet<long> _expected = new HashSet<long>();
        private readonly List<long> _removeBuffer = new List<long>(48);
        private readonly BoardLayout _layout = new BoardLayout();
        private Vector2 _lastSize;

        public RectTransform BoardRect { get { return boardRect; } }
        public RectTransform BoardVisualRoot { get { return boardVisualRoot; } }
        public RectTransform StaticTileLayer { get { return staticTileLayer; } }
        public RectTransform AnimatedTileLayer { get { return animatedTileLayer; } }
        public RectTransform PreviewLayer { get { return previewLayer; } }
        public RectTransform EffectsLayer { get { return effectsLayer; } }
        public BoardLayout Layout { get { return _layout; } }
        public int VisibleTileCount { get { return _tiles.Count; } }
        public int GridCellCount { get { return gridCells == null ? 0 : gridCells.Length; } }

        public void Configure(
            RectTransform rect,
            RectTransform visual,
            RectTransform grid,
            RectTransform staticLayer,
            RectTransform animatedLayer,
            RectTransform preview,
            RectTransform effects,
            TileViewPool tilePool,
            TileVisualCatalog visualCatalog,
            BoardConfig boardConfig,
            RectTransform[] cells)
        {
            boardRect = rect;
            boardVisualRoot = visual;
            gridLayer = grid;
            staticTileLayer = staticLayer;
            animatedTileLayer = animatedLayer;
            previewLayer = preview;
            effectsLayer = effects;
            pool = tilePool;
            catalog = visualCatalog;
            config = boardConfig;
            gridCells = cells;
        }

        private void Awake()
        {
            if (boardRect == null) boardRect = transform as RectTransform;
            RefreshLayout(true);
            if (pool != null) pool.Initialize();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled) RefreshLayout(false);
        }

        public bool RefreshLayout(bool force)
        {
            if (boardRect == null || config == null) return false;
            Vector2 size = boardRect.rect.size;
            if (size.x <= 1f || size.y <= 1f) return false;
            if (!force && (size - _lastSize).sqrMagnitude < 0.01f) return false;
            _lastSize = size;
            _layout.Calculate(size, config);
            LayoutGrid();
            foreach (KeyValuePair<long, TileView> entry in _tiles)
            {
                TileView tile = entry.Value;
                SizeAndPlace(tile, tile.Position, staticTileLayer);
            }
            return true;
        }

        public bool TryGetTile(long tileId, out TileView view)
        {
            return _tiles.TryGetValue(tileId, out view);
        }

        public Vector2 GetPosition(BoardPosition position)
        {
            return _layout.GetLocalPosition(position);
        }

        public TileVisualStyle GetVisualStyle(TileValue value)
        {
            return catalog == null ? default(TileVisualStyle) : catalog.GetStyle(value);
        }

        public int GetColumnAtScreenPoint(Vector2 screenPoint, Camera eventCamera)
        {
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(boardRect, screenPoint, eventCamera, out local)) return -1;
            return _layout.ContainsLocal(local) ? _layout.GetColumnAtLocal(local) : -1;
        }

        public TileView AddSpawn(TileSpawn spawn)
        {
            TileView existing;
            if (_tiles.TryGetValue(spawn.TileId, out existing)) return existing;
            TileView view = pool.Rent(animatedTileLayer);
            view.name = "Tile_" + spawn.TileId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            view.Bind(spawn.TileId, spawn.Value, spawn.Position, catalog);
            RectTransform rect = view.RectTransform;
            rect.sizeDelta = _layout.CellSize;
            rect.anchoredPosition = GetSpawnEntryPosition(spawn.Position.Column);
            rect.localScale = Vector3.one;
            _tiles.Add(spawn.TileId, view);
            return view;
        }

        public Vector2 GetSpawnEntryPosition(int column)
        {
            Vector2 cell = _layout.GetLocalPosition(new BoardPosition(0, Mathf.Clamp(column, 0, _layout.Columns - 1)));
            cell.y = _layout.ContentSize.y * 0.5f + _layout.CellSize.y;
            return cell;
        }

        public void SetTileValueAndPosition(long tileId, TileState state)
        {
            TileView view;
            if (!_tiles.TryGetValue(tileId, out view)) return;
            view.Bind(state, catalog);
        }

        public void Release(long tileId)
        {
            TileView view;
            if (!_tiles.TryGetValue(tileId, out view)) return;
            _tiles.Remove(tileId);
            pool.Return(view);
        }

        public void MoveToAnimatedLayer(TileView view)
        {
            if (view != null) view.transform.SetParent(animatedTileLayer, true);
        }

        public void MoveToStaticLayer(TileView view)
        {
            if (view != null) view.transform.SetParent(staticTileLayer, true);
        }

        public void PlaceAt(TileView view, BoardPosition position, bool staticLayer = true)
        {
            if (view == null) return;
            SizeAndPlace(view, position, staticLayer ? staticTileLayer : animatedTileLayer);
        }

        public void Synchronize(BoardState board)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            Synchronize(board.CreateSnapshot());
        }

        public void Synchronize(BoardSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            using (SynchronizeMarker.Auto())
            {
                RefreshLayout(false);
                _expected.Clear();
                TileState[] states = snapshot.GetTiles();
                for (int i = 0; i < states.Length; i++)
                {
                    TileState state = states[i];
                    _expected.Add(state.Id);
                    TileView view;
                    if (!_tiles.TryGetValue(state.Id, out view))
                    {
                        view = pool.Rent(staticTileLayer);
                        view.name = "Tile_" + state.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
                        _tiles.Add(state.Id, view);
                    }
                    view.Bind(state, catalog);
                    view.ResetVisualState();
                    SizeAndPlace(view, state.Position, staticTileLayer);
                }

                _removeBuffer.Clear();
                foreach (KeyValuePair<long, TileView> entry in _tiles)
                    if (!_expected.Contains(entry.Key)) _removeBuffer.Add(entry.Key);
                for (int i = 0; i < _removeBuffer.Count; i++) Release(_removeBuffer[i]);
            }
        }

        private void LayoutGrid()
        {
            if (gridCells == null) return;
            int expected = _layout.Rows * _layout.Columns;
            int count = Mathf.Min(expected, gridCells.Length);
            for (int i = 0; i < count; i++)
            {
                RectTransform cell = gridCells[i];
                if (cell == null) continue;
                cell.anchorMin = cell.anchorMax = new Vector2(0.5f, 0.5f);
                cell.sizeDelta = _layout.CellSize;
                cell.anchoredPosition = _layout.GetLocalPosition(new BoardPosition(i / _layout.Columns, i % _layout.Columns));
            }
        }

        private void SizeAndPlace(TileView view, BoardPosition position, RectTransform parent)
        {
            RectTransform rect = view.RectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = _layout.CellSize;
            rect.anchoredPosition = _layout.GetLocalPosition(position);
            view.SetPosition(position);
        }
    }
}
