using System.Collections;
using System.Collections.Generic;
using BigInteger = System.Numerics.BigInteger;
using NUnit.Framework;
using NumberDrop.Config;
using NumberDrop.Domain;
using NumberDrop.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace NumberDrop.Tests.PlayMode
{
    public sealed class PresentationPlayModeTests
    {
        private GameObject _root;
        private GameObject _prefabObject;
        private BoardConfig _boardConfig;
        private VisualTheme _theme;
        private TileViewPool _pool;
        private TileVisualCatalog _catalog;
        private BoardView _board;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("PresentationFixture", typeof(RectTransform));
            _boardConfig = ScriptableObject.CreateInstance<BoardConfig>(); _boardConfig.ApplyDefaults();
            _theme = ScriptableObject.CreateInstance<VisualTheme>(); _theme.ApplyDefaults();
            _catalog = _root.AddComponent<TileVisualCatalog>(); _catalog.Configure(_theme);
            _prefabObject = CreateTile("TilePrefab"); _prefabObject.SetActive(false);
            GameObject poolObject = CreateRect("Pool", _root.transform);
            _pool = poolObject.AddComponent<TileViewPool>();
            _pool.Configure(_prefabObject.GetComponent<TileView>(), poolObject.GetComponent<RectTransform>(), 40);

            GameObject boardObject = CreateRect("Board", _root.transform);
            boardObject.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 540f);
            RectTransform visual = CreateRect("Visual", boardObject.transform).GetComponent<RectTransform>();
            Stretch(visual);
            RectTransform grid = CreateRect("Grid", visual).GetComponent<RectTransform>(); Stretch(grid);
            RectTransform staticLayer = CreateRect("Static", visual).GetComponent<RectTransform>(); Stretch(staticLayer);
            RectTransform animated = CreateRect("Animated", visual).GetComponent<RectTransform>(); Stretch(animated);
            RectTransform preview = CreateRect("Preview", visual).GetComponent<RectTransform>(); Stretch(preview);
            RectTransform effects = CreateRect("Effects", visual).GetComponent<RectTransform>(); Stretch(effects);
            RectTransform[] cells = new RectTransform[40];
            for (int i = 0; i < cells.Length; i++) cells[i] = CreateRect("Cell" + i, grid).GetComponent<RectTransform>();
            _board = boardObject.AddComponent<BoardView>();
            _board.Configure(visual, visual, grid, staticLayer, animated, preview, effects,
                _pool, _catalog, _boardConfig, cells);
            _board.RefreshLayout(true);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_prefabObject);
            Object.DestroyImmediate(_boardConfig);
            Object.DestroyImmediate(_theme);
        }

        [Test] public void Pool_PrewarmCreatesFortyViews() { _pool.Initialize(); Assert.AreEqual(40, _pool.TotalCount); Assert.AreEqual(40, _pool.AvailableCount); }
        [Test] public void Pool_RentActivatesAView() { TileView view = _pool.Rent(_board.StaticTileLayer); Assert.IsTrue(view.gameObject.activeSelf); Assert.AreEqual(39, _pool.AvailableCount); }
        [Test] public void Pool_ReturnRecoversAView() { TileView view = _pool.Rent(_board.StaticTileLayer); _pool.Return(view); Assert.AreEqual(40, _pool.AvailableCount); Assert.IsFalse(view.gameObject.activeSelf); }

        [Test]
        public void BoardSynchronize_CreatesExpectedTile()
        {
            _board.Synchronize(BoardWith(new TileState(7, 2, new BoardPosition(7, 2))));
            Assert.AreEqual(1, _board.VisibleTileCount); Assert.IsTrue(_board.TryGetTile(7, out _));
        }

        [Test]
        public void BoardSynchronize_PreservesViewIdentityByTileId()
        {
            _board.Synchronize(BoardWith(new TileState(7, 2, new BoardPosition(7, 2))));
            _board.TryGetTile(7, out TileView before);
            _board.Synchronize(BoardWith(new TileState(7, 4, new BoardPosition(6, 2))));
            _board.TryGetTile(7, out TileView after);
            Assert.AreSame(before, after); Assert.AreEqual(new TileValue(4), after.Value);
        }

        [Test]
        public void BoardSynchronize_RemovesOrphanedTile()
        {
            _board.Synchronize(BoardWith(new TileState(7, 2, new BoardPosition(7, 2))));
            _board.Synchronize(new BoardState());
            Assert.AreEqual(0, _board.VisibleTileCount); Assert.AreEqual(40, _pool.AvailableCount);
        }

        [Test]
        public void BoardSynchronize_AcceptsSnapshotRecovery()
        {
            BoardSnapshot snapshot = new BoardSnapshot(8, 5, new[] { new TileState(11, 8, new BoardPosition(7, 4)) });
            _board.Synchronize(snapshot);
            Assert.IsTrue(_board.TryGetTile(11, out TileView view)); Assert.AreEqual(new BoardPosition(7, 4), view.Position);
        }

        [Test] public void BoardView_ReportsFortyGridCells() { Assert.AreEqual(40, _board.GridCellCount); }

        [Test]
        public void TileView_BindFormatsAndStylesValue()
        {
            TileView view = _pool.Rent(_board.StaticTileLayer);
            view.Bind(3, new TileValue(2048), new BoardPosition(7, 0), _catalog);
            Assert.AreEqual(3, view.TileId); Assert.AreNotEqual(Color.clear, view.Fill.color);
        }

        [Test]
        public void TileView_ResetRestoresScale()
        {
            TileView view = _pool.Rent(_board.StaticTileLayer); view.RectTransform.localScale = Vector3.zero; view.ResetVisualState();
            Assert.AreEqual(Vector3.one, view.RectTransform.localScale);
        }

        [Test]
        public void Catalog_KnownValueUsesConfiguredColor()
        {
            Color expected = _theme.TileColors[0].Color;
            Assert.AreEqual(expected, _catalog.GetStyle(2).Fill);
        }

        [Test]
        public void Catalog_HugeValueHasDeterministicFallback()
        {
            TileValue huge = new TileValue(BigInteger.One << 120);
            Assert.AreEqual(_catalog.GetStyle(huge).Fill, _catalog.GetStyle(huge).Fill);
        }

        [Test]
        public void NextTileView_ShowsFormattedValue()
        {
            GameObject go = CreateRect("Next", _root.transform); Image image = go.AddComponent<Image>();
            TMP_Text label = CreateRect("Label", go.transform).AddComponent<TextMeshProUGUI>();
            NextTileView next = go.AddComponent<NextTileView>(); next.Configure(label, null, image, _catalog); next.Show(new TileValue(1000000));
            Assert.AreEqual("1M", next.DisplayedValue);
        }

        [Test]
        public void DropPreview_ShowValidTracksValidity()
        {
            DropPreviewView preview = CreatePreview(); preview.Show(_board.Layout, new BoardPosition(7, 2), true);
            Assert.IsTrue(preview.IsVisible); Assert.IsTrue(preview.IsValid);
        }

        [Test]
        public void DropPreview_ShowInvalidTracksValidity()
        {
            DropPreviewView preview = CreatePreview(); preview.Show(_board.Layout, new BoardPosition(0, 2), false);
            Assert.IsFalse(preview.IsValid);
        }

        [Test]
        public void DropPreview_HideDeactivatesObject()
        {
            DropPreviewView preview = CreatePreview(); preview.Show(_board.Layout, new BoardPosition(7, 2), true); preview.Hide();
            Assert.IsFalse(preview.IsVisible);
        }

        [Test]
        public void Overlay_ShowEnablesRaycastBlocking()
        {
            GameObject go = CreateRect("Pause", _root.transform); CanvasGroup group = go.AddComponent<CanvasGroup>(); PauseView view = go.AddComponent<PauseView>(); view.ConfigureOverlay(group); view.Show();
            Assert.IsTrue(view.IsOpen); Assert.IsTrue(group.blocksRaycasts);
        }

        [Test]
        public void Overlay_HideDisablesObject()
        {
            GameObject go = CreateRect("Pause", _root.transform); CanvasGroup group = go.AddComponent<CanvasGroup>(); PauseView view = go.AddComponent<PauseView>(); view.ConfigureOverlay(group); view.Hide();
            Assert.IsFalse(view.IsOpen); Assert.IsFalse(group.blocksRaycasts);
        }

        [Test]
        public void GameOverView_ShowsBigIntegerScore()
        {
            GameObject go = CreateRect("GameOver", _root.transform); CanvasGroup group = go.AddComponent<CanvasGroup>();
            TMP_Text label = CreateRect("Label", go.transform).AddComponent<TextMeshProUGUI>();
            GameOverView view = go.AddComponent<GameOverView>(); view.ConfigureOverlay(group); view.ConfigureScore(label); view.Show(BigInteger.Parse("2500000"));
            StringAssert.Contains("2.5M", label.text);
        }

        [UnityTest]
        public IEnumerator ScreenShake_CancelRestoresExactRestPosition()
        {
            RectTransform rect = CreateRect("ShakeRoot", _root.transform).GetComponent<RectTransform>(); rect.anchoredPosition = new Vector2(13f, -9f);
            ScreenShakeController shake = _root.AddComponent<ScreenShakeController>(); shake.Configure(rect); shake.Play(5f, 0.1f); yield return null; shake.Cancel();
            Assert.AreEqual(new Vector2(13f, -9f), rect.anchoredPosition);
        }

        [Test]
        public void AnimationCoordinator_RejectsNullTurn()
        {
            AnimationCoordinator coordinator = _root.AddComponent<AnimationCoordinator>(); coordinator.Configure(_board, null);
            Assert.IsFalse(coordinator.Play(null, null));
        }

        [Test]
        public void TouchInputController_StartsWithoutPointer()
        {
            TouchInputController touch = _root.AddComponent<TouchInputController>(); Assert.IsFalse(touch.HasActivePointer); touch.CancelPointer(); Assert.IsFalse(touch.HasActivePointer);
        }

        [Test]
        public void PresentationValidator_ReportsMissingReferences()
        {
            PresentationValidator validator = _root.AddComponent<PresentationValidator>(); List<string> errors = new List<string>(); validator.CollectErrors(errors);
            Assert.GreaterOrEqual(errors.Count, 5);
        }

        [Test]
        public void PresentationState_GameOverBlocksBoardInput()
        {
            PresentationState state = new PresentationState(); state.SetGameOver(true); Assert.IsFalse(state.CanAcceptBoardInput);
        }

        [Test]
        public void BoardLayout_RespondsToSizeChange()
        {
            Vector2 before = _board.Layout.CellSize;
            _board.BoardRect.anchorMin = _board.BoardRect.anchorMax = new Vector2(0.5f, 0.5f);
            _board.BoardRect.sizeDelta = new Vector2(300f, 420f); _board.RefreshLayout(true);
            Assert.Less(_board.Layout.CellSize.x, before.x);
        }

        private DropPreviewView CreatePreview()
        {
            GameObject go = CreateRect("PreviewView", _root.transform); Image image = go.AddComponent<Image>(); DropPreviewView preview = go.AddComponent<DropPreviewView>();
            preview.Configure(go.GetComponent<RectTransform>(), image); return preview;
        }

        private static BoardState BoardWith(params TileState[] tiles)
        {
            BoardState board = new BoardState(); for (int i = 0; i < tiles.Length; i++) board.PlaceTile(tiles[i]); return board;
        }

        private static GameObject CreateTile(string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            GameObject labelObject = CreateRect("Label", go.transform); TMP_Text label = labelObject.AddComponent<TextMeshProUGUI>();
            TileView view = go.AddComponent<TileView>(); view.Configure(go.GetComponent<RectTransform>(), go.GetComponent<Image>(), label, go.GetComponent<CanvasGroup>());
            return go;
        }

        private static GameObject CreateRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false); return go;
        }

        private static void Stretch(RectTransform rect)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero; }
    }
}
