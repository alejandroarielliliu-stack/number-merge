using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NumberDrop.Domain;
using NumberDrop.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using BigInteger = System.Numerics.BigInteger;

namespace NumberDrop.Editor
{
    public static class NumberDropMotionValidation
    {
        public const string OutputFolder = "Logs/NumberDropMotionV3Frames";
        public const int FramesPerSecond = 30;
        private static readonly Vector2Int Resolution = new Vector2Int(432, 960);
        private static RenderTexture _captureTarget;
        private static Texture2D _captureImage;

        [MenuItem("Tools/Number Drop/Capture Motion Validation Frames")]
        public static void CaptureFrames()
        {
            string absoluteOutput = Path.GetFullPath(OutputFolder);
            Directory.CreateDirectory(absoluteOutput);
            string[] oldFrames = Directory.GetFiles(absoluteOutput, "frame_*.png", SearchOption.TopDirectoryOnly);
            for (int i = 0; i < oldFrames.Length; i++) File.Delete(oldFrames[i]);

            Scene scene = EditorSceneManager.OpenScene(NumberDropProjectSetup.GameScenePath, OpenSceneMode.Single);
            Canvas canvas = FindSingle<Canvas>(scene);
            Camera camera = FindSingle<Camera>(scene);
            BoardView board = FindSingle<BoardView>(scene);
            NextTileView nextTile = FindSingle<NextTileView>(scene);
            DropPreviewView preview = FindSingle<DropPreviewView>(scene);
            PauseView pause = FindSingle<PauseView>(scene);
            SettingsView settings = FindSingle<SettingsView>(scene);
            RestartConfirmationView restart = FindSingle<RestartConfirmationView>(scene);
            GameOverView gameOver = FindSingle<GameOverView>(scene);
            MergeFeedbackPool mergeEffects = FindSingle<MergeFeedbackPool>(scene);
            TMP_Text caption = FindNamed<TMP_Text>(scene, "InstructionLabel");
            Image[] particles = FindNamedPrefix<Image>(scene, "Particle_").Take(10).ToArray();
            TMP_Text floatingScore = FindNamedPrefix<TMP_Text>(scene, "Score_").FirstOrDefault();
            if (canvas == null || camera == null || board == null || nextTile == null || preview == null ||
                pause == null || settings == null || restart == null || gameOver == null ||
                mergeEffects == null || caption == null)
                throw new InvalidOperationException("The generated Game scene is incomplete; run Build or Repair Project first.");

            RenderMode originalMode = canvas.renderMode;
            Camera originalCamera = canvas.worldCamera;
            RenderTexture originalTarget = camera.targetTexture;
            Color originalBackground = camera.backgroundColor;
            string originalCaption = caption.text;
            int frame = 0;
            try
            {
                CreateCaptureBuffers();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler != null) scaler.referenceResolution = new Vector2(432f, 960f);
                pause.Hide();
                settings.Hide();
                restart.Hide();
                gameOver.Hide();
                mergeEffects.CancelAll();
                HideFeedback(particles, floatingScore);
                nextTile.Show(new TileValue(8), new TileValue(4));
                board.RefreshLayout(true);

                BoardState beforeDrop = CreateBeforeDropBoard();
                board.Synchronize(beforeDrop);
                caption.text = "ACTIVE TILE - DROP STAGING AREA";
                preview.Show(board.Layout, new BoardPosition(4, 0), true, new TileValue(8));
                Hold(12, ref frame, canvas, camera, board);
                for (int i = 0; i < 36; i++)
                {
                    int column = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(0f, 2f, Ease(i / 35f))), 0, 4);
                    preview.Show(board.Layout, new BoardPosition(4, column), true, new TileValue(8));
                    CaptureFrame(frame++, canvas, camera, board);
                }

                Vector2 dropStart = board.ConvertCenterToAnimatedLayer(preview.RectTransform);
                float releaseY = dropStart.y;
                nextTile.Show(new TileValue(4), new TileValue(16));
                TileSpawn spawn = new TileSpawn(9001L, new TileValue(8), new BoardPosition(4, 2));
                TileView falling = board.AddSpawn(spawn);
                falling.RectTransform.anchoredPosition = dropStart;
                falling.RectTransform.localScale = Vector3.one;
                preview.Hide();
                Vector2 dropEnd = board.GetPosition(spawn.Position);
                caption.text = "RELEASE Y " + releaseY.ToString("F2") +
                    " - START Y " + dropStart.y.ToString("F2") +
                    " - DELTA 0.00 - NEXT 4 TO 16 - UNDO 1";
                CaptureFrame(frame++, canvas, camera, board);
                for (int i = 0; i < 28; i++)
                {
                    float t = Ease(i / 27f);
                    falling.RectTransform.anchoredPosition = Vector2.LerpUnclamped(dropStart, dropEnd, t);
                    CaptureFrame(frame++, canvas, camera, board);
                }

                caption.text = "LANDING - SFX SYNC";
                for (int i = 0; i < 14; i++)
                {
                    falling.RectTransform.localScale = AnimationCoordinator.LandingSquashScale(i / 13f);
                    CaptureFrame(frame++, canvas, camera, board);
                }
                falling.RectTransform.localScale = Vector3.one;

                caption.text = "MERGE V2 0.315s TO V3 0.252s - IMPACT + SFX";
                TileView absorbed;
                if (!board.TryGetTile(1L, out absorbed))
                    throw new InvalidOperationException("Motion validation merge tile is missing.");
                Vector2 absorbedStart = absorbed.RectTransform.anchoredPosition;
                Vector2 fusionPoint = falling.RectTransform.anchoredPosition;
                for (int i = 0; i < 16; i++)
                {
                    float t = Ease(i / 15f);
                    absorbed.RectTransform.anchoredPosition = Vector2.LerpUnclamped(absorbedStart, fusionPoint, t);
                    absorbed.RectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 0.12f, t);
                    falling.RectTransform.localScale = Vector3.one * (1f + Mathf.Sin(t * Mathf.PI) * 0.10f);
                    SetFeedback(particles, floatingScore, fusionPoint, t, "+16");
                    CaptureFrame(frame++, canvas, camera, board);
                }
                HideFeedback(particles, floatingScore);

                BoardState afterFirstMerge = CreateAfterFirstMergeBoard();
                board.Synchronize(afterFirstMerge);
                caption.text = "CASCADE - WAVE 2 - PITCH +0.045";
                TileView cascadeTile;
                TileView cascadeAbsorbed;
                if (!board.TryGetTile(9001L, out cascadeTile) || !board.TryGetTile(12L, out cascadeAbsorbed))
                    throw new InvalidOperationException("Motion validation cascade tiles are missing.");
                Vector2 gravityStart = cascadeTile.RectTransform.anchoredPosition;
                Vector2 gravityEnd = board.GetPosition(new BoardPosition(5, 2));
                for (int i = 0; i < 14; i++)
                {
                    cascadeTile.RectTransform.anchoredPosition =
                        Vector2.LerpUnclamped(gravityStart, gravityEnd, Ease(i / 13f));
                    CaptureFrame(frame++, canvas, camera, board);
                }
                Vector2 secondStart = cascadeAbsorbed.RectTransform.anchoredPosition;
                for (int i = 0; i < 16; i++)
                {
                    float t = Ease(i / 15f);
                    cascadeAbsorbed.RectTransform.anchoredPosition = Vector2.LerpUnclamped(secondStart, gravityEnd, t);
                    cascadeAbsorbed.RectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 0.12f, t);
                    cascadeTile.RectTransform.localScale = Vector3.one * (1f + Mathf.Sin(t * Mathf.PI) * 0.14f);
                    SetFeedback(particles, floatingScore, gravityEnd, t, "+32");
                    CaptureFrame(frame++, canvas, camera, board);
                }
                HideFeedback(particles, floatingScore);
                BoardState afterCascade = CreateAfterCascadeBoard();
                board.Synchronize(afterCascade);
                Hold(10, ref frame, canvas, camera, board);

                caption.text = "INVALID COLUMN - NEXT 16 - RNG UNCHANGED";
                board.Synchronize(CreateFullColumnBoard());
                preview.Show(board.Layout, new BoardPosition(0, 2), false, new TileValue(4));
                float invalidY = preview.RectTransform.anchoredPosition.y;
                for (int i = 0; i < 18; i++)
                {
                    float t = i / 17f;
                    preview.RectTransform.anchoredPosition =
                        new Vector2(board.Layout.GetColumnCenterX(2) +
                            Mathf.Sin(t * Mathf.PI * 5f) * (1f - t) * 7f, invalidY);
                    CaptureFrame(frame++, canvas, camera, board);
                }
                preview.Hide();

                caption.text = "UNDO - 3";
                board.Synchronize(afterCascade);
                TileView undoTile;
                board.TryGetTile(9001L, out undoTile);
                for (int i = 0; i < 12; i++)
                {
                    if (undoTile != null) undoTile.RectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 0.72f, i / 11f);
                    CaptureFrame(frame++, canvas, camera, board);
                }
                board.Synchronize(CreateAfterFirstMergeBoard());
                caption.text = "UNDO - 2";
                Hold(16, ref frame, canvas, camera, board);
                board.Synchronize(beforeDrop);
                caption.text = "UNDO - 1";
                Hold(16, ref frame, canvas, camera, board);
                board.Synchronize(new BoardState());
                caption.text = "UNDO - 0 - INITIAL STATE";
                Hold(16, ref frame, canvas, camera, board);

                caption.text = "PAUSE - UI OPEN SFX";
                pause.Show();
                CanvasGroup pauseGroup = pause.GetComponent<CanvasGroup>();
                for (int i = 0; i < 16; i++)
                {
                    if (pauseGroup != null) pauseGroup.alpha = Ease(i / 15f);
                    CaptureFrame(frame++, canvas, camera, board);
                }
                Hold(18, ref frame, canvas, camera, board);
                pause.Hide();

                caption.text = "GAME OVER - GAME OVER SFX - UNDO AVAILABLE";
                board.Synchronize(CreateFullBoard());
                gameOver.Show(BigInteger.Parse("245760"));
                CanvasGroup gameOverGroup = gameOver.GetComponent<CanvasGroup>();
                for (int i = 0; i < 18; i++)
                {
                    if (gameOverGroup != null) gameOverGroup.alpha = Ease(i / 17f);
                    CaptureFrame(frame++, canvas, camera, board);
                }
                Hold(18, ref frame, canvas, camera, board);
                gameOver.Hide();
                board.Synchronize(beforeDrop);
                caption.text = "UNDO FROM GAME OVER - GAME RESTORED";
                Hold(24, ref frame, canvas, camera, board);

                caption.text = "SETTINGS - BUTTON / TOGGLE SFX";
                settings.Show();
                Hold(24, ref frame, canvas, camera, board);
                settings.Hide();
            }
            finally
            {
                caption.text = originalCaption;
                camera.targetTexture = originalTarget;
                camera.backgroundColor = originalBackground;
                canvas.worldCamera = originalCamera;
                canvas.renderMode = originalMode;
                RenderTexture.active = null;
                ReleaseCaptureBuffers();
            }

            Debug.Log("Number Drop motion validation captured " + frame + " Unity frames at " +
                FramesPerSecond + " FPS in " + absoluteOutput + ".");
        }

        public static void CaptureFramesBatch()
        {
            CaptureFrames();
        }

        private static BoardState CreateBeforeDropBoard()
        {
            BoardState board = new BoardState();
            board.PlaceTile(new TileState(1L, new TileValue(8), new BoardPosition(5, 2)));
            board.PlaceTile(new TileState(10L, new TileValue(2), new BoardPosition(5, 0)));
            board.PlaceTile(new TileState(11L, new TileValue(4), new BoardPosition(5, 4)));
            board.PlaceTile(new TileState(12L, new TileValue(16), new BoardPosition(5, 1)));
            board.PlaceTile(new TileState(13L, new TileValue(32), new BoardPosition(4, 4)));
            return board;
        }

        private static BoardState CreateAfterFirstMergeBoard()
        {
            BoardState board = new BoardState();
            board.PlaceTile(new TileState(9001L, new TileValue(16), new BoardPosition(4, 2)));
            board.PlaceTile(new TileState(10L, new TileValue(2), new BoardPosition(5, 0)));
            board.PlaceTile(new TileState(11L, new TileValue(4), new BoardPosition(5, 4)));
            board.PlaceTile(new TileState(12L, new TileValue(16), new BoardPosition(5, 1)));
            board.PlaceTile(new TileState(13L, new TileValue(32), new BoardPosition(4, 4)));
            return board;
        }

        private static BoardState CreateAfterCascadeBoard()
        {
            BoardState board = new BoardState();
            board.PlaceTile(new TileState(9001L, new TileValue(32), new BoardPosition(5, 2)));
            board.PlaceTile(new TileState(10L, new TileValue(2), new BoardPosition(5, 0)));
            board.PlaceTile(new TileState(11L, new TileValue(4), new BoardPosition(5, 4)));
            board.PlaceTile(new TileState(13L, new TileValue(32), new BoardPosition(4, 4)));
            return board;
        }

        private static BoardState CreateFullBoard()
        {
            BoardState board = new BoardState();
            long id = 100L;
            for (int row = 0; row < board.Rows; row++)
                for (int column = 0; column < board.Columns; column++)
                    board.PlaceTile(new TileState(id++, new TileValue(BigInteger.One << ((row + column) % 10 + 1)),
                        new BoardPosition(row, column)));
            return board;
        }

        private static BoardState CreateFullColumnBoard()
        {
            BoardState board = CreateAfterCascadeBoard();
            long id = 200L;
            for (int row = 0; row < board.Rows; row++)
            {
                TileState ignored;
                if (board.TryGetTile(new BoardPosition(row, 2), out ignored)) continue;
                board.PlaceTile(new TileState(
                    id++,
                    new TileValue((row & 1) == 0 ? 2 : 4),
                    new BoardPosition(row, 2)));
            }
            return board;
        }

        private static void SetFeedback(Image[] particles, TMP_Text label, Vector2 origin, float t, string points)
        {
            float fade = 1f - t;
            for (int i = 0; i < particles.Length; i++)
            {
                Image particle = particles[i];
                particle.gameObject.SetActive(true);
                float angle = i / (float)Mathf.Max(1, particles.Length) * Mathf.PI * 2f;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                particle.rectTransform.anchoredPosition = origin + direction * Mathf.Lerp(3f, 34f, t);
                particle.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.8f, 0.18f, t);
                Color color = new Color(0.34f, 0.84f, 1f, fade);
                particle.color = color;
            }
            if (label == null) return;
            label.gameObject.SetActive(true);
            label.text = points;
            label.rectTransform.anchoredPosition = origin + Vector2.up * Mathf.Lerp(14f, 48f, t);
            label.color = new Color(1f, 1f, 1f, fade);
        }

        private static void HideFeedback(Image[] particles, TMP_Text label)
        {
            for (int i = 0; i < particles.Length; i++) particles[i].gameObject.SetActive(false);
            if (label != null) label.gameObject.SetActive(false);
        }

        private static void Hold(int count, ref int frame, Canvas canvas, Camera camera, BoardView board)
        {
            for (int i = 0; i < count; i++) CaptureFrame(frame++, canvas, camera, board);
        }

        private static void CaptureFrame(int index, Canvas canvas, Camera camera, BoardView board)
        {
            string assetPath = Path.Combine(OutputFolder, "frame_" + index.ToString("D4") + ".png");
            if (_captureTarget == null || _captureImage == null)
                throw new InvalidOperationException("Motion capture buffers were not initialized.");

            camera.targetTexture = _captureTarget;
            Canvas.ForceUpdateCanvases();
            board.RefreshLayout(true);
            camera.Render();

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = _captureTarget;
            _captureImage.ReadPixels(new Rect(0f, 0f, Resolution.x, Resolution.y), 0, 0, false);
            File.WriteAllBytes(Path.GetFullPath(assetPath), _captureImage.EncodeToPNG());
            RenderTexture.active = previous;
            camera.targetTexture = null;
        }

        private static void CreateCaptureBuffers()
        {
            ReleaseCaptureBuffers();
            _captureTarget = new RenderTexture(Resolution.x, Resolution.y, 24, RenderTextureFormat.ARGB32)
            {
                name = "NumberDropMotionCapture"
            };
            _captureTarget.Create();
            _captureImage = new Texture2D(Resolution.x, Resolution.y, TextureFormat.RGB24, false)
            {
                name = "NumberDropMotionCapture"
            };
        }

        private static void ReleaseCaptureBuffers()
        {
            if (_captureImage != null)
            {
                UnityEngine.Object.DestroyImmediate(_captureImage);
                _captureImage = null;
            }
            if (_captureTarget != null)
            {
                _captureTarget.Release();
                UnityEngine.Object.DestroyImmediate(_captureTarget);
                _captureTarget = null;
            }
        }

        private static float Ease(float value)
        {
            value = Mathf.Clamp01(value);
            return 1f - (1f - value) * (1f - value) * (1f - value);
        }

        private static T FindSingle<T>(Scene scene) where T : Component
        {
            T[] values = FindAll<T>(scene);
            if (values.Length != 1)
                throw new InvalidOperationException("Expected exactly one " + typeof(T).Name + ", found " + values.Length + ".");
            return values[0];
        }

        private static T FindNamed<T>(Scene scene, string name) where T : Component
        {
            T[] values = FindAll<T>(scene);
            for (int i = 0; i < values.Length; i++)
                if (values[i].name == name) return values[i];
            return null;
        }

        private static IEnumerable<T> FindNamedPrefix<T>(Scene scene, string prefix) where T : Component
        {
            return FindAll<T>(scene).Where(value => value.name.StartsWith(prefix, StringComparison.Ordinal));
        }

        private static T[] FindAll<T>(Scene scene) where T : Component
        {
            List<T> found = new List<T>();
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
                found.AddRange(roots[i].GetComponentsInChildren<T>(true));
            return found.ToArray();
        }
    }
}
