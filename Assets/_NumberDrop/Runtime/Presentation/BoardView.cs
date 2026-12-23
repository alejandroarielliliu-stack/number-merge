using System;
using System.Collections;
using System.Collections.Generic;
using NumberDrop.Config;
using NumberDrop.Domain;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.UI;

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
        [SerializeField] private RectTransform[] columnShades;
        [SerializeField] private RectTransform[] columnDividers;
        [SerializeField] private RectTransform dangerGlow;
        [SerializeField] private Image boardBorderImage;
        [SerializeField] private Color normalBorderColor = new Color(0.2157f, 0.2314f, 0.2431f, 1f);
        [SerializeField] private Color dangerBorderColor = new Color(0.56f, 0.235f, 0.205f, 1f);

        private readonly Dictionary<long, TileView> _tiles = new Dictionary<long, TileView>(48);
        private readonly HashSet<long> _expected = new HashSet<long>();
        private readonly List<long> _removeBuffer = new List<long>(48);
        private readonly BoardLayout _layout = new BoardLayout();
        private Vector2 _lastSize;
        private bool _inDanger;
        private float _desaturation;
        private Coroutine _borderRoutine;

        public RectTransform BoardRect { get { return boardRect; } }
        public RectTransform BoardVisualRoot { get { return boardVisualRoot; } }
        public RectTransform StaticTileLayer { get { return staticTileLayer; } }
        public RectTransform AnimatedTileLayer { get { return animatedTileLayer; } }
        public RectTransform PreviewLayer { get { return previewLayer; } }
        public RectTransform EffectsLayer { get { return effectsLayer; } }
        public BoardLayout Layout { get { return _layout; } }
        public int VisibleTileCount { get { return _tiles.Count; } }
        public int GridCellCount { get { return gridCells == null ? 0 : gridCells.Length; } }
        public int ColumnDividerCount { get { return columnDividers == null ? 0 : columnDividers.Length; } }
        public float Desaturation { get { return _desaturation; } }
        public float InnerTopY { get; private set; }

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

        public void ConfigureGridDecorations(
            RectTransform[] shades,
            RectTransform[] dividers,
            RectTransform topDangerGlow,
            Image borderImage = null)
        {
            columnShades = shades;
            columnDividers = dividers;
            dangerGlow = topDangerGlow;
            boardBorderImage = borderImage;
            if (boardBorderImage != null)
            {
                normalBorderColor = boardBorderImage.color;
            }
            RefreshLayout(true);
        }

        public void SetDangerState(bool danger, bool immediate = false)
        {
            _inDanger = danger;
            if (boardBorderImage == null) return;
            Color target = danger ? dangerBorderColor : normalBorderColor;
            if (immediate || !isActiveAndEnabled)
            {
                if (_borderRoutine != null) { StopCoroutine(_borderRoutine); _borderRoutine = null; }
                boardBorderImage.color = target;
                return;
            }
            if (_borderRoutine != null) StopCoroutine(_borderRoutine);
            _borderRoutine = StartCoroutine(AnimateBorderRoutine(target, 0.22f));
        }

        public void SetDesaturation(float amount)
        {
            _desaturation = Mathf.Clamp01(amount);
            foreach (KeyValuePair<long, TileView> entry in _tiles)
            {
                if (entry.Value != null) entry.Value.SetDesaturation(_desaturation);
            }

            if (boardBorderImage != null)
            {
                if (_borderRoutine != null) { StopCoroutine(_borderRoutine); _borderRoutine = null; }
                Color baseBorder = _inDanger ? dangerBorderColor : normalBorderColor;
                boardBorderImage.color = Color.Lerp(baseBorder, normalBorderColor, _desaturation);
            }
        }

        private IEnumerator AnimateBorderRoutine(Color target, float duration)
        {
            Color start = boardBorderImage.color;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                boardBorderImage.color = Color.Lerp(start, target, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            boardBorderImage.color = target;
            _borderRoutine = null;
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

        public Vector2 ConvertCenterToAnimatedLayer(RectTransform source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (animatedTileLayer == null)
                throw new InvalidOperationException("Animated tile layer is not configured.");
            Vector3 worldCenter = source.TransformPoint(source.rect.center);
            return animatedTileLayer.InverseTransformPoint(worldCenter);
        }

        public float ConvertScaleToAnimatedLayer(RectTransform source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (animatedTileLayer == null)
                throw new InvalidOperationException("Animated tile layer is not configured.");
            float destinationScale = Mathf.Abs(animatedTileLayer.lossyScale.x);
            return destinationScale <= 0.0001f
                ? 1f
                : Mathf.Abs(source.lossyScale.x) / destinationScale;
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

        public static bool ShouldHighlightTile(System.Numerics.BigInteger value, System.Numerics.BigInteger boardMaxValue)
        {
            return boardMaxValue >= 1024 && value == boardMaxValue;
        }

        public void RefreshHighestTileHighlight()
        {
            System.Numerics.BigInteger maxValue = System.Numerics.BigInteger.Zero;
            foreach (KeyValuePair<long, TileView> entry in _tiles)
            {
                if (entry.Value != null && entry.Value.Value.Number > maxValue)
                    maxValue = entry.Value.Value.Number;
            }
            foreach (KeyValuePair<long, TileView> entry in _tiles)
            {
                if (entry.Value == null) continue;
                bool highlighted = ShouldHighlightTile(entry.Value.Value.Number, maxValue);
                entry.Value.SetPrestigeHighlighted(highlighted);
                if (highlighted) entry.Value.transform.SetAsLastSibling();
            }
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
            RefreshHighestTileHighlight();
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
            RefreshHighestTileHighlight();
        }

        public void Release(long tileId)
        {
            TileView view;
            if (!_tiles.TryGetValue(tileId, out view)) return;
            _tiles.Remove(tileId);
            pool.Return(view);
            RefreshHighestTileHighlight();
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
                _desaturation = 0f;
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
                RefreshHighestTileHighlight();

                bool hasTopRowTile = false;
                for (int i = 0; i < states.Length; i++)
                {
                    if (states[i].Position.Row == 0)
                    {
                        hasTopRowTile = true;
                        break;
                    }
                }
                if (hasTopRowTile != _inDanger) SetDangerState(hasTopRowTile, false);
            }
        }

        private void LayoutGrid()
        {
            if (boardBorderImage != null && config != null)
            {
                RectTransform borderRect = boardBorderImage.rectTransform;
                borderRect.anchorMin = borderRect.anchorMax = new Vector2(0.5f, 0.5f);
                borderRect.sizeDelta = new Vector2(
                    _layout.ContentSize.x + config.BoardMargins.x + config.BoardMargins.z,
                    _layout.ContentSize.y + config.BoardMargins.y + config.BoardMargins.w);
                borderRect.anchoredPosition = Vector2.zero;
            }

            if (gridCells != null)
            {
                int expected = _layout.Rows * _layout.Columns;
                int count = Mathf.Min(expected, gridCells.Length);
                for (int i = 0; i < count; i++)
                {
                    RectTransform cell = gridCells[i];
                    if (cell == null) continue;
                    cell.anchorMin = cell.anchorMax = new Vector2(0.5f, 0.5f);
                    cell.sizeDelta = _layout.CellSize;
                    cell.anchoredPosition = _layout.GetLocalPosition(
                        new BoardPosition(i / _layout.Columns, i % _layout.Columns));
                }
            }

            float innerWidth = _layout.ContentSize.x + (config == null ? 0f : Mathf.Max(0f, config.BoardMargins.x + config.BoardMargins.z - 9.2f));
            float innerHeight = _layout.ContentSize.y + (config == null ? 0f : Mathf.Max(0f, config.BoardMargins.y + config.BoardMargins.w - 9.2f));
            InnerTopY = innerHeight * 0.5f;

            if (columnShades != null)
            {
                int count = Mathf.Min(_layout.Columns, columnShades.Length);
                float stripeWidth = _layout.CellSize.x + _layout.Spacing.x;
                for (int column = 0; column < count; column++)
                {
                    RectTransform shade = columnShades[column];
                    if (shade == null) continue;
                    shade.anchorMin = shade.anchorMax = new Vector2(0.5f, 0.5f);
                    shade.sizeDelta = new Vector2(stripeWidth, innerHeight);
                    shade.anchoredPosition = new Vector2(_layout.GetColumnCenterX(column), 0f);
                }
            }

            if (columnDividers != null)
            {
                int count = Mathf.Min(_layout.Columns - 1, columnDividers.Length);
                for (int dividerIndex = 0; dividerIndex < count; dividerIndex++)
                {
                    RectTransform divider = columnDividers[dividerIndex];
                    if (divider == null) continue;
                    divider.anchorMin = divider.anchorMax = new Vector2(0.5f, 0.5f);
                    divider.sizeDelta = new Vector2(1.25f, Mathf.Max(1f, innerHeight - 2f));
                    divider.anchoredPosition = new Vector2(
                        _layout.GetColumnBoundaryX(dividerIndex + 1),
                        0f);
                }
            }

            if (dangerGlow != null)
            {
                float height = Mathf.Max(28f, _layout.CellSize.y * 1.32f);
                dangerGlow.anchorMin = dangerGlow.anchorMax = new Vector2(0.5f, 0.5f);
                dangerGlow.sizeDelta = new Vector2(innerWidth, height);
                dangerGlow.anchoredPosition = new Vector2(
                    0f,
                    innerHeight * 0.5f - height * 0.5f);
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
