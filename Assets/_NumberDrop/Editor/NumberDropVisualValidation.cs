using System;
using System.IO;
using NumberDrop.Domain;
using NumberDrop.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NumberDrop.Editor
{
    public static class NumberDropVisualValidation
    {
        private const string OutputFolder =
            "Assets/_NumberDrop/Documentation/Screenshots/ReferenceRedesignV4";
        private static readonly Vector2Int[] Resolutions =
        {
            new Vector2Int(432, 960),
            new Vector2Int(720, 1600),
            new Vector2Int(1080, 2400),
            new Vector2Int(1080, 2340),
            new Vector2Int(1440, 3200)
        };

        [MenuItem("Tools/Number Drop/Capture Visual Validation")]
        public static void CaptureScreenshots()
        {
            Scene scene = EditorSceneManager.OpenScene(NumberDropProjectSetup.GameScenePath, OpenSceneMode.Single);
            Canvas canvas = FindSingle<Canvas>(scene);
            Camera camera = FindSingle<Camera>(scene);
            BoardView board = FindSingle<BoardView>(scene);
            NextTileView nextTile = FindSingle<NextTileView>(scene);
            DropPreviewView preview = FindSingle<DropPreviewView>(scene);
            PauseView pause = FindSingle<PauseView>(scene);
            RestartConfirmationView restart = FindSingle<RestartConfirmationView>(scene);
            SettingsView settings = FindSingle<SettingsView>(scene);
            GameOverView gameOver = FindSingle<GameOverView>(scene);
            if (canvas == null || camera == null || board == null || nextTile == null || pause == null || restart == null ||
                settings == null || gameOver == null)
                throw new InvalidOperationException("The generated Game scene is incomplete; run Build or Repair Project first.");

            Directory.CreateDirectory(Path.GetFullPath(OutputFolder));
            RenderMode originalMode = canvas.renderMode;
            Camera originalCamera = canvas.worldCamera;
            RenderTexture originalTarget = camera.targetTexture;
            Color originalBackground = camera.backgroundColor;
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                nextTile.Show(new TileValue(8), new TileValue(4));
                pause.Hide();
                restart.Hide();
                settings.Hide();
                gameOver.Hide();
                board.Synchronize(new BoardState());
                CaptureState(canvas, camera, board, "Empty");

                PopulateSampleBoard(board);
                CaptureState(canvas, camera, board, "Populated");

                preview.Show(board.Layout, new BoardPosition(6, 2), true, new TileValue(16));
                CaptureState(canvas, camera, board, "ActiveSelection");
                preview.Hide();

                PopulateMergeBoard(board, false);
                CaptureState(canvas, camera, board, "Fusion");

                PopulateMergeBoard(board, true);
                CaptureState(canvas, camera, board, "Cascade");

                PopulateSampleBoard(board);
                pause.Show();
                CaptureState(canvas, camera, board, "Pause");
                pause.Hide();

                settings.Show();
                CaptureState(canvas, camera, board, "Settings");
                settings.Hide();

                restart.Show();
                CaptureState(canvas, camera, board, "Restart");
                restart.Hide();

                gameOver.Show(System.Numerics.BigInteger.Parse("245760"));
                CaptureState(canvas, camera, board, "GameOver");
                gameOver.Hide();
            }
            finally
            {
                camera.targetTexture = originalTarget;
                camera.backgroundColor = originalBackground;
                canvas.worldCamera = originalCamera;
                canvas.renderMode = originalMode;
                RenderTexture.active = null;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("Number Drop visual validation screenshots captured at five portrait resolutions, including all overlays.");
        }

        private static void CaptureState(Canvas canvas, Camera camera, BoardView board, string state)
        {
            for (int i = 0; i < Resolutions.Length; i++)
            {
                Vector2Int resolution = Resolutions[i];
                string name = resolution.x + "x" + resolution.y + "_" + state + ".png";
                Capture(canvas, camera, board, resolution, OutputFolder + "/" + name);
            }
        }

        public static void CaptureScreenshotsBatch()
        {
            CaptureScreenshots();
        }

        public static void CaptureReferenceComparisonBatch()
        {
            Scene scene = EditorSceneManager.OpenScene(NumberDropProjectSetup.GameScenePath, OpenSceneMode.Single);
            Canvas canvas = FindSingle<Canvas>(scene);
            Camera camera = FindSingle<Camera>(scene);
            BoardView board = FindSingle<BoardView>(scene);
            NextTileView nextTile = FindSingle<NextTileView>(scene);
            DropPreviewView preview = FindSingle<DropPreviewView>(scene);
            PauseView pause = FindSingle<PauseView>(scene);
            RestartConfirmationView restart = FindSingle<RestartConfirmationView>(scene);
            SettingsView settings = FindSingle<SettingsView>(scene);
            GameOverView gameOver = FindSingle<GameOverView>(scene);
            if (canvas == null || camera == null || board == null || nextTile == null || preview == null ||
                pause == null || restart == null || settings == null || gameOver == null)
                throw new InvalidOperationException("The generated Game scene is incomplete; run Build or Repair Project first.");

            Directory.CreateDirectory(Path.GetFullPath(OutputFolder));
            RenderMode originalMode = canvas.renderMode;
            Camera originalCamera = canvas.worldCamera;
            RenderTexture originalTarget = camera.targetTexture;
            Color originalBackground = camera.backgroundColor;
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                pause.Hide();
                restart.Hide();
                settings.Hide();
                gameOver.Hide();
                nextTile.Show(new TileValue(8), new TileValue(16));
                PopulateReferenceBoard(board);
                Capture(canvas, camera, board, new Vector2Int(720, 1600),
                    OutputFolder + "/720x1600_ReferenceComparison.png",
                    delegate
                    {
                        preview.Show(board.Layout, new BoardPosition(6, 2), true, new TileValue(4));
                    });
            }
            finally
            {
                camera.targetTexture = originalTarget;
                camera.backgroundColor = originalBackground;
                canvas.worldCamera = originalCamera;
                canvas.renderMode = originalMode;
                RenderTexture.active = null;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("Number Drop reference comparison screenshot captured at 720x1600.");
        }

        private static void Capture(
            Canvas canvas,
            Camera camera,
            BoardView board,
            Vector2Int size,
            string assetPath,
            Action afterLayout = null)
        {
            RenderTexture renderTexture = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGB32);
            renderTexture.name = "NumberDropValidation_" + size.x + "x" + size.y;
            renderTexture.Create();
            camera.targetTexture = renderTexture;
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null) scaler.referenceResolution = new Vector2(432f, 960f);
            Canvas.ForceUpdateCanvases();
            board.RefreshLayout(true);
            if (afterLayout != null) afterLayout();
            Canvas.ForceUpdateCanvases();
            camera.Render();

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = renderTexture;
            Texture2D image = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0f, 0f, size.x, size.y), 0, 0, false);
            File.WriteAllBytes(Path.GetFullPath(assetPath), image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
            RenderTexture.active = previous;
            camera.targetTexture = null;
            renderTexture.Release();
            UnityEngine.Object.DestroyImmediate(renderTexture);
        }

        private static void PopulateSampleBoard(BoardView board)
        {
            BoardState sample = new BoardState();
            long id = 1;
            for (int column = 0; column < 5; column++)
            {
                int height = column + 1;
                for (int offset = 0; offset < height; offset++)
                {
                    int exponent = (column * 3 + offset) % 14 + 1;
                    sample.PlaceTile(new TileState(id++, new TileValue(System.Numerics.BigInteger.One << exponent),
                        new BoardPosition(7 - offset, column)));
                }
            }
            board.Synchronize(sample);
        }

        private static void PopulateReferenceBoard(BoardView board)
        {
            BoardState sample = new BoardState();
            sample.PlaceTile(new TileState(200, new TileValue(16), new BoardPosition(7, 1)));
            sample.PlaceTile(new TileState(201, new TileValue(32), new BoardPosition(7, 2)));
            sample.PlaceTile(new TileState(202, new TileValue(8), new BoardPosition(7, 3)));
            sample.PlaceTile(new TileState(203, new TileValue(4), new BoardPosition(6, 3)));
            sample.PlaceTile(new TileState(204, new TileValue(2), new BoardPosition(5, 3)));
            sample.PlaceTile(new TileState(205, new TileValue(4), new BoardPosition(7, 4)));
            board.Synchronize(sample);
        }

        private static void PopulateMergeBoard(BoardView board, bool cascade)
        {
            BoardState sample = new BoardState();
            long id = 100;
            for (int column = 0; column < 5; column++)
            {
                sample.PlaceTile(new TileState(id++, new TileValue(8), new BoardPosition(7, column)));
                if (cascade || column == 2)
                    sample.PlaceTile(new TileState(id++, new TileValue(16), new BoardPosition(6, column)));
            }
            board.Synchronize(sample);
        }

        private static T FindSingle<T>(Scene scene) where T : Component
        {
            GameObject[] roots = scene.GetRootGameObjects();
            T found = null;
            for (int i = 0; i < roots.Length; i++)
            {
                T[] values = roots[i].GetComponentsInChildren<T>(true);
                for (int j = 0; j < values.Length; j++)
                {
                    if (found != null) throw new InvalidOperationException("Expected exactly one " + typeof(T).Name + ".");
                    found = values[j];
                }
            }
            return found;
        }
    }
}
