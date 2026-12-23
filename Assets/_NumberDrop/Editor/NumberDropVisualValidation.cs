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
            HudView hud = FindSingle<HudView>(scene);
            NextTileView nextTile = FindSingle<NextTileView>(scene);
            DropPreviewView preview = FindSingle<DropPreviewView>(scene);
            StartMenuView startMenu = FindSingle<StartMenuView>(scene);
            ContinueGameView continueModal = FindSingle<ContinueGameView>(scene);
            QuickHelpView quickHelp = FindSingle<QuickHelpView>(scene);
            PauseView pause = FindSingle<PauseView>(scene);
            RestartConfirmationView restart = FindSingle<RestartConfirmationView>(scene);
            SettingsView settings = FindSingle<SettingsView>(scene);
            GameOverView gameOver = FindSingle<GameOverView>(scene);
            if (canvas == null || camera == null || board == null || nextTile == null ||
                startMenu == null || continueModal == null || quickHelp == null ||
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
                nextTile.Show(new TileValue(8), new TileValue(4));
                startMenu.Hide();
                continueModal.Hide();
                quickHelp.Hide();
                pause.Hide();
                restart.Hide();
                settings.Hide();
                gameOver.Hide();
                board.Synchronize(new BoardState());
                CaptureState(canvas, camera, board, "Empty");

                PopulateSampleBoard(board);
                if (hud != null)
                    hud.ShowPreview(GameDifficulty.Hard, 9918, 197018, 292396, 419613, 1);
                nextTile.Show(new TileValue(8), new TileValue(64));
                CaptureState(canvas, camera, board, "Populated",
                    delegate
                    {
                        preview.Show(board.Layout, new BoardPosition(0, 2), true, new TileValue(8), false);
                    });

                preview.Show(board.Layout, new BoardPosition(4, 2), true, new TileValue(16));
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

        private static void CaptureState(
            Canvas canvas,
            Camera camera,
            BoardView board,
            string state,
            Action afterLayout = null)
        {
            for (int i = 0; i < Resolutions.Length; i++)
            {
                Vector2Int resolution = Resolutions[i];
                string name = resolution.x + "x" + resolution.y + "_" + state + ".png";
                Capture(canvas, camera, board, resolution, OutputFolder + "/" + name, afterLayout);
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
            HudView hud = FindSingle<HudView>(scene);
            NextTileView nextTile = FindSingle<NextTileView>(scene);
            DropPreviewView preview = FindSingle<DropPreviewView>(scene);
            StartMenuView startMenu = FindSingle<StartMenuView>(scene);
            ContinueGameView continueModal = FindSingle<ContinueGameView>(scene);
            QuickHelpView quickHelp = FindSingle<QuickHelpView>(scene);
            PauseView pause = FindSingle<PauseView>(scene);
            RestartConfirmationView restart = FindSingle<RestartConfirmationView>(scene);
            SettingsView settings = FindSingle<SettingsView>(scene);
            GameOverView gameOver = FindSingle<GameOverView>(scene);
            if (canvas == null || camera == null || board == null || nextTile == null || preview == null ||
                startMenu == null || continueModal == null || quickHelp == null ||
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
                startMenu.Hide();
                continueModal.Hide();
                quickHelp.Hide();
                pause.Hide();
                restart.Hide();
                settings.Hide();
                gameOver.Hide();
                if (hud != null)
                    hud.ShowPreview(GameDifficulty.Hard, 9918, 197018, 292396, 419613, 1);
                nextTile.Show(new TileValue(8), new TileValue(64));
                PopulateReferenceBoard(board);
                Capture(canvas, camera, board, new Vector2Int(1080, 2340),
                    OutputFolder + "/1080x2340_ReferenceComparison.png",
                    delegate
                    {
                        preview.Show(board.Layout, new BoardPosition(0, 2), true, new TileValue(8), false);
                    });
                Capture(canvas, camera, board, new Vector2Int(720, 1600),
                    OutputFolder + "/720x1600_ReferenceComparison.png",
                    delegate
                    {
                        preview.Show(board.Layout, new BoardPosition(0, 2), true, new TileValue(8), false);
                    });

                // Exact second reference screenshot (512 mint, 2048 aqua, 4096 slate, 8192 pink with exclusive highest-tile white border)
                if (hud != null)
                    hud.ShowPreview(GameDifficulty.Hard, 77836, 197018, 292396, 419613, 1);
                nextTile.Show(new TileValue(128), new TileValue(64));
                PopulateReferenceBoard2(board);
                Capture(canvas, camera, board, new Vector2Int(1080, 2340),
                    OutputFolder + "/1080x2340_ReferenceComparison2.png",
                    delegate
                    {
                        preview.Show(board.Layout, new BoardPosition(5, 2), true, new TileValue(128), false);
                    });

                PopulateDangerBoard(board);
                Capture(canvas, camera, board, new Vector2Int(720, 1600),
                    OutputFolder + "/720x1600_DangerFullColumn.png",
                    delegate
                    {
                        preview.Show(board.Layout, new BoardPosition(0, 2), true, new TileValue(16));
                    });
                preview.Hide();

                // Capture Start Menu in all 3 difficulties + Quick Help + Continue Modal over saved high-value board
                PopulateContinueSampleBoard(board);
                board.SetDangerState(false, true);
                nextTile.Show(new TileValue(16), new TileValue(4));

                startMenu.ShowForDifficulty(GameDifficulty.Easy);
                Capture(canvas, camera, board, new Vector2Int(720, 1600), OutputFolder + "/720x1600_Menu_Easy.png");

                startMenu.SetPreviewNormalized(0.25f);
                Capture(canvas, camera, board, new Vector2Int(720, 1600), OutputFolder + "/720x1600_Menu_Morph_025.png");

                startMenu.ShowForDifficulty(GameDifficulty.Normal);
                Capture(canvas, camera, board, new Vector2Int(720, 1600), OutputFolder + "/720x1600_Menu_Medium.png");

                startMenu.SetPreviewNormalized(0.75f);
                Capture(canvas, camera, board, new Vector2Int(720, 1600), OutputFolder + "/720x1600_Menu_Morph_075.png");

                startMenu.ShowForDifficulty(GameDifficulty.Hard);
                Capture(canvas, camera, board, new Vector2Int(720, 1600), OutputFolder + "/720x1600_Menu_Hard.png");

                // Verify Settings opened from Start Menu keeps Start Menu underneath (never exposes gameplay board!)
                if (settings != null)
                {
                    settings.transform.SetAsLastSibling();
                    settings.Show();
                    Capture(canvas, camera, board, new Vector2Int(720, 1600), OutputFolder + "/720x1600_Menu_SettingsOpen.png");
                    settings.Hide();
                }

                quickHelp.Show();
                Capture(canvas, camera, board, new Vector2Int(720, 1600), OutputFolder + "/720x1600_QuickHelp.png");
                quickHelp.Hide();
                startMenu.Hide();

                continueModal.Show();
                Capture(canvas, camera, board, new Vector2Int(720, 1600), OutputFolder + "/720x1600_ContinueModal.png");
                continueModal.Hide();

                // Capture the 4 phases of the Game Over sequence over a full 5x6 board (matches strip_08_gameover_sequence.png)
                PopulateFullGameOverBoard(board);
                nextTile.Show(new TileValue(2), new TileValue(8));
                System.Numerics.BigInteger goScore = new System.Numerics.BigInteger(2738);
                System.Numerics.BigInteger goDay = new System.Numerics.BigInteger(197018);
                System.Numerics.BigInteger goWeek = new System.Numerics.BigInteger(292396);
                System.Numerics.BigInteger goBest = new System.Numerics.BigInteger(419613);

                gameOver.ApplySequencePreview(0.36f, board, GameDifficulty.Hard, goScore, goDay, goWeek, goBest, false);
                Capture(canvas, camera, board, new Vector2Int(720, 1600), OutputFolder + "/720x1600_GameOver_Phase1_DesaturateRain.png");

                gameOver.ApplySequencePreview(0.56f, board, GameDifficulty.Hard, goScore, goDay, goWeek, goBest, false);
                Capture(canvas, camera, board, new Vector2Int(720, 1600), OutputFolder + "/720x1600_GameOver_Phase2_CardFade.png");

                gameOver.ApplySequencePreview(0.81f, board, GameDifficulty.Hard, goScore, goDay, goWeek, goBest, false);
                Capture(canvas, camera, board, new Vector2Int(720, 1600), OutputFolder + "/720x1600_GameOver_Phase3_PillsStagger.png");

                gameOver.ApplySequencePreview(1.00f, board, GameDifficulty.Hard, goScore, goDay, goWeek, goBest, false);
                Capture(canvas, camera, board, new Vector2Int(720, 1600), OutputFolder + "/720x1600_GameOver_Phase4_Complete.png");

                gameOver.Hide();
                board.SetDesaturation(0f);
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
            int bottomRow = sample.Rows - 1;
            for (int column = 0; column < sample.Columns; column++)
            {
                int height = Math.Min(sample.Rows - 1, column + 1);
                for (int offset = 0; offset < height; offset++)
                {
                    int exponent = (column * 3 + offset) % 14 + 1;
                    sample.PlaceTile(new TileState(id++, new TileValue(System.Numerics.BigInteger.One << exponent),
                        new BoardPosition(bottomRow - offset, column)));
                }
            }
            board.Synchronize(sample);
        }

        private static void PopulateReferenceBoard(BoardView board)
        {
            // Exact board layout from the user's reference screenshot (5x6 with two 1024 prestige-bordered tiles!)
            BoardState sample = new BoardState();
            long id = 200;
            int[,] grid =
            {
                {  64,    0,   0,    0,    0 },
                {  16,    0,   0,    4,    0 },
                {  64,    0,  16,    2,    0 },
                { 128,   16,  32,   16,    0 },
                {   8,    4,  64,  128,    4 },
                {   4, 1024, 128,  256, 1024 }
            };
            for (int row = 0; row < sample.Rows; row++)
            {
                for (int column = 0; column < sample.Columns; column++)
                {
                    if (grid[row, column] > 0)
                        sample.PlaceTile(new TileState(id++, new TileValue(grid[row, column]), new BoardPosition(row, column)));
                }
            }
            board.Synchronize(sample);
            board.SetDangerState(false, true);
        }

        private static void PopulateReferenceBoard2(BoardView board)
        {
            // Exact board layout from the user's high-tier reference screenshot (8192 highest -> ONLY 8192 gets white border!)
            BoardState sample = new BoardState();
            long id = 250;
            int[,] grid =
            {
                {   0,    0,    0,    0,    0 },
                {   0,    0,    0,    0,    0 },
                {   0,    0,    0,    0,    0 },
                {   8,    0,    0,  128, 1024 },
                {  64,  256,    0,  256,  512 },
                { 128, 1024, 8192, 4096, 2048 }
            };
            for (int row = 0; row < sample.Rows; row++)
            {
                for (int column = 0; column < sample.Columns; column++)
                {
                    if (grid[row, column] > 0)
                        sample.PlaceTile(new TileState(id++, new TileValue(grid[row, column]), new BoardPosition(row, column)));
                }
            }
            board.Synchronize(sample);
            board.SetDangerState(false, true);
        }

        private static void PopulateDangerBoard(BoardView board)
        {
            BoardState sample = new BoardState();
            long id = 300;
            int[] col2Values = { 16, 8, 64, 32, 128, 256 };
            for (int row = 0; row < sample.Rows; row++)
                sample.PlaceTile(new TileState(id++, new TileValue(col2Values[row]), new BoardPosition(row, 2)));
            sample.PlaceTile(new TileState(id++, new TileValue(4), new BoardPosition(5, 0)));
            sample.PlaceTile(new TileState(id++, new TileValue(2), new BoardPosition(4, 0)));
            sample.PlaceTile(new TileState(id++, new TileValue(32), new BoardPosition(5, 1)));
            sample.PlaceTile(new TileState(id++, new TileValue(16), new BoardPosition(4, 1)));
            sample.PlaceTile(new TileState(id++, new TileValue(8), new BoardPosition(3, 1)));
            sample.PlaceTile(new TileState(id++, new TileValue(4), new BoardPosition(5, 3)));
            sample.PlaceTile(new TileState(id++, new TileValue(16), new BoardPosition(4, 3)));
            sample.PlaceTile(new TileState(id++, new TileValue(2), new BoardPosition(5, 4)));
            board.Synchronize(sample);
            board.SetDangerState(true, true);
        }

        private static void PopulateContinueSampleBoard(BoardView board)
        {
            BoardState sample = new BoardState();
            long id = 400;
            int[,] grid =
            {
                { 0, 0, 0, 0, 0 },
                { 0, 0, 8, 64, 0 },
                { 0, 32, 16, 512, 128 },
                { 2, 64, 32, 64, 1024 },
                { 128, 2048, 256, 4096, 2048 },
                { 64, 128, 512, 256, 16 }
            };
            for (int row = 0; row < sample.Rows; row++)
            {
                for (int column = 0; column < sample.Columns; column++)
                {
                    if (grid[row, column] > 0)
                    {
                        sample.PlaceTile(new TileState(id++, new TileValue(grid[row, column]), new BoardPosition(row, column)));
                    }
                }
            }
            board.Synchronize(sample);
        }

        private static void PopulateFullGameOverBoard(BoardView board)
        {
            BoardState sample = new BoardState();
            long id = 500;
            int[,] grid =
            {
                { 64, 16, 32, 2, 16 },
                { 32, 4, 128, 4, 2 },
                { 8, 64, 2, 16, 8 },
                { 32, 2, 8, 128, 2 },
                { 16, 128, 256, 2, 4 },
                { 128, 8, 4, 256, 2 }
            };
            for (int row = 0; row < sample.Rows; row++)
            {
                for (int column = 0; column < sample.Columns; column++)
                {
                    sample.PlaceTile(new TileState(id++, new TileValue(grid[row, column]), new BoardPosition(row, column)));
                }
            }
            board.Synchronize(sample);
        }

        private static void PopulateMergeBoard(BoardView board, bool cascade)
        {
            BoardState sample = new BoardState();
            long id = 100;
            int bottom = sample.Rows - 1;
            for (int column = 0; column < sample.Columns; column++)
            {
                sample.PlaceTile(new TileState(id++, new TileValue(8), new BoardPosition(bottom, column)));
                if (cascade || column == 2)
                    sample.PlaceTile(new TileState(id++, new TileValue(16), new BoardPosition(bottom - 1, column)));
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
