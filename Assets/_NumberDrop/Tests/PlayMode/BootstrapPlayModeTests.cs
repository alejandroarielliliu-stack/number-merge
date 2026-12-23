using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using NumberDrop.Application;
using NumberDrop.Config;
using NumberDrop.Presentation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace NumberDrop.Tests.PlayMode
{
    public sealed class BootstrapPlayModeTests
    {
        private string _storageRoot;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _storageRoot = Path.Combine(Path.GetTempPath(), "NumberDropPlayMode", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_storageRoot);
            GameBootstrapper.StorageRootOverrideForTests = _storageRoot;
            GamePresentationController.SuppressStartMenuForTests = true;
            SceneManager.LoadScene("Boot", LoadSceneMode.Single);

            int remainingFrames = 120;
            while ((SceneManager.GetActiveScene().name != "Game" ||
                    GameBootstrapper.Instance == null ||
                    GameBootstrapper.Instance.Context == null) && remainingFrames-- > 0)
            {
                yield return null;
            }

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Game"));
            Assert.That(GameBootstrapper.Instance, Is.Not.Null);
            Assert.That(GameBootstrapper.Instance.Context, Is.Not.Null);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameBootstrapper bootstrapper = GameBootstrapper.Instance;
            if (bootstrapper != null) UnityEngine.Object.Destroy(bootstrapper.gameObject);
            yield return null;
            GamePresentationController.SuppressStartMenuForTests = false;
            GameBootstrapper.StorageRootOverrideForTests = null;
            if (Directory.Exists(_storageRoot)) Directory.Delete(_storageRoot, true);
        }

        [UnityTest]
        public IEnumerator Boot_LoadsGameScene()
        {
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Game"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Bootstrap_HasExactlyOneAuthority()
        {
            Assert.That(FindAll<GameBootstrapper>().Length, Is.EqualTo(1));
            Assert.That(GameBootstrapper.Instance.IsAuthority, Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Runtime_HasExactlyOneGameSession()
        {
            GameRuntimeContext context = GameBootstrapper.Instance.Context;
            GameSession session = context.Sessions.Session;
            Assert.That(session, Is.Not.Null);
            Assert.That(context.Sessions.Session, Is.SameAs(session));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Game_HasExactlyOneEventSystem()
        {
            Assert.That(FindAll<EventSystem>().Length, Is.EqualTo(1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Game_HasExactlyOneAudioListener()
        {
            Assert.That(FindAll<AudioListener>().Length, Is.EqualTo(1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator PauseResume_DoesNotDuplicateServices()
        {
            ApplicationLifecycleController lifecycle = FindOne<ApplicationLifecycleController>();
            GameRuntimeContext context = GameBootstrapper.Instance.Context;
            lifecycle.HandlePause(true);
            lifecycle.HandlePause(false);

            Assert.That(GameBootstrapper.Instance.Context, Is.SameAs(context));
            Assert.That(FindAll<GameBootstrapper>().Length, Is.EqualTo(1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Pause_PreservesSessionIdentity()
        {
            ApplicationLifecycleController lifecycle = FindOne<ApplicationLifecycleController>();
            GameSession session = GameBootstrapper.Instance.Context.Sessions.Session;
            lifecycle.HandlePause(true);

            Assert.That(GameBootstrapper.Instance.Context.Sessions.Session, Is.SameAs(session));
            Assert.That(GameBootstrapper.Instance.Context.Sessions.InteractionEnabled, Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Resume_PerformsNoCatchUp()
        {
            ApplicationLifecycleController lifecycle = FindOne<ApplicationLifecycleController>();
            GameSession session = GameBootstrapper.Instance.Context.Sessions.Session;
            string before = JsonUtility.ToJson(new SaveGameCommand().Execute(session));
            lifecycle.HandlePause(true);
            lifecycle.HandlePause(false);
            string after = JsonUtility.ToJson(new SaveGameCommand().Execute(session));

            Assert.That(after, Is.EqualTo(before));
            Assert.That(lifecycle.ResumeCount, Is.EqualTo(1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Resume_ReappliesConfiguredFrameRate()
        {
            ApplicationLifecycleController lifecycle = FindOne<ApplicationLifecycleController>();
            int expected = GameBootstrapper.Instance.Context.FrameRate.CurrentTarget;
            UnityEngine.Application.targetFrameRate = expected == 60 ? 30 : 60;
            lifecycle.HandlePause(true);
            lifecycle.HandlePause(false);

            Assert.That(UnityEngine.Application.targetFrameRate, Is.EqualTo(expected));
            yield return null;
        }

        [UnityTest]
        public IEnumerator SafeAreaRoot_IsConfiguredAndSimulatable()
        {
            SafeAreaController controller = FindOne<SafeAreaController>();
            RectTransform transform = controller.GetComponent<RectTransform>();
            Assert.That(controller.ApplySafeArea(new Rect(0f, 100f, 1080f, 1720f), new Vector2Int(1080, 1920)), Is.True);
            Assert.That(transform.anchorMin.y, Is.EqualTo(100f / 1920f).Within(0.0001f));
            Assert.That(transform.anchorMax.y, Is.EqualTo(1820f / 1920f).Within(0.0001f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator SetupRunTwice_ResultContainsNoDuplicateStructuralObjects()
        {
            Assert.That(FindAll<EventSystem>().Length, Is.EqualTo(1));
            Assert.That(FindAll<AudioListener>().Length, Is.EqualTo(1));
            Assert.That(FindAll<AudioService>().Length, Is.EqualTo(1));
            Assert.That(FindAll<GameplaySfxController>().Length, Is.EqualTo(1));
            Assert.That(FindAll<UiSfxController>().Length, Is.EqualTo(1));
            Assert.That(FindAll<SafeAreaController>().Length, Is.EqualTo(1));
            Assert.That(FindAll<ApplicationLifecycleController>().Length, Is.EqualTo(1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator V3_AudioServiceHasConfiguredEightVoicePool()
        {
            AudioService service = FindOne<AudioService>();
            Assert.That(service.IsConfigured, Is.True);
            Assert.That(service.VoiceCount, Is.EqualTo(8));
            Assert.That(FindAll<AudioSource>().Length, Is.EqualTo(8));
            yield return null;
        }

        [UnityTest]
        public IEnumerator V3_AllSixteenSfxClipsAreAssigned()
        {
            AudioConfig config = GameBootstrapper.Instance.Context.Config.Audio;
            foreach (SfxCue cue in Enum.GetValues(typeof(SfxCue)))
                Assert.That(config.Clips.Get(cue), Is.Not.Null, "Missing " + cue + ".");
            yield return null;
        }

        [UnityTest]
        public IEnumerator V3_DropStagingAreaExistsOnceAndSitsAboveBoard()
        {
            RectTransform staging = FindNamedTransform("DropStagingArea") as RectTransform;
            RectTransform board = FindNamedTransform("BoardRoot") as RectTransform;
            Assert.That(staging, Is.Not.Null);
            Assert.That(board, Is.Not.Null);
            Assert.That(staging.anchorMin.y, Is.GreaterThan(board.anchorMax.y));
            Assert.That(staging.rect.height, Is.GreaterThan(FindOne<DropPreviewView>().RectTransform.rect.height));
            yield return null;
        }

        [UnityTest]
        public IEnumerator V3_NoTileHierarchyContainsWhiteDecorationObjects()
        {
            Transform[] transforms = FindAll<Transform>();
            for (int i = 0; i < transforms.Length; i++)
            {
                Assert.That(transforms[i].name, Is.Not.EqualTo("Highlight"));
                Assert.That(transforms[i].name, Is.Not.EqualTo("TopEdge"));
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator V3_ValidDropUpdatesNextBeforeAnimationCompletes()
        {
            GamePresentationController controller = FindOne<GamePresentationController>();
            AnimationCoordinator animations = FindOne<AnimationCoordinator>();
            NextTileView nextView = FindOne<NextTileView>();
            GameSession session = GameBootstrapper.Instance.Context.Sessions.Session;
            string previous = nextView.DisplayedValue;

            Assert.That(controller.SubmitDrop(2), Is.True);

            Assert.That(animations.IsAnimating, Is.True);
            // Reference parity: upcoming tile stays visible in Next during fall until it launches into staging.
            Assert.That(nextView.DisplayedValue, Is.EqualTo(previous));
            Assert.That(controller.LastNextTransition, Is.Not.Null.And.Not.Empty);
            Assert.That(controller.LastNextTransition, Does.StartWith(previous + " -> "));
            yield return null;
        }

        [UnityTest]
        public IEnumerator V3_DropStartsAtExactReleaseCoordinateAndBlocksSecondDrop()
        {
            GamePresentationController controller = FindOne<GamePresentationController>();
            Assert.That(controller.SubmitDrop(2), Is.True);
            Assert.That(controller.LastDropStartDifference, Is.LessThan(0.01f));
            Assert.That(controller.SubmitDrop(3), Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator V3_UndoButtonNeverUsesLegacyTimesOneLabel()
        {
            Transform button = FindNamedTransform("UndoButton");
            TMPro.TMP_Text label = button.GetComponentInChildren<TMPro.TMP_Text>(true);
            Assert.That(label, Is.Not.Null);
            Assert.That(label.text, Does.Not.Contain("×1"));
            Assert.That(label.text, Does.Not.Contain("x1"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator BuildSettings_ContainBootThenGame()
        {
            // The Test Runner appends its temporary scene while a PlayMode run is active.
            Assert.That(SceneManager.sceneCountInBuildSettings, Is.GreaterThanOrEqualTo(2));
            Assert.That(SceneUtility.GetScenePathByBuildIndex(0),
                Is.EqualTo("Assets/_NumberDrop/Scenes/Boot.unity"));
            Assert.That(SceneUtility.GetScenePathByBuildIndex(1),
                Is.EqualTo("Assets/_NumberDrop/Scenes/Game.unity"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator V2_BoardContainsNoVisibleCellMatrix()
        {
            Assert.That(FindOne<BoardView>().GridCellCount, Is.EqualTo(0));
            yield return null;
        }

        [UnityTest]
        public IEnumerator V2_TilePrefabIsSquare()
        {
            Assert.That(FindOne<TileViewPool>().Prefab.IsSquare, Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator V2_TilePrefabUsesNoCircularMask()
        {
            Assert.That(FindOne<TileViewPool>().Prefab.HasCircularMask, Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator V2_TilePrefabUsesSharedDefaultMaterial()
        {
            Assert.That(FindOne<TileViewPool>().Prefab.UsesCustomMaterial, Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator V2_ActiveTileIsSquareAfterSelection()
        {
            BoardView board = FindOne<BoardView>();
            DropPreviewView preview = FindOne<DropPreviewView>();
            preview.Show(board.Layout, new NumberDrop.Domain.BoardPosition(5, 2), true,
                GameBootstrapper.Instance.Context.Sessions.Session.Current);
            Canvas.ForceUpdateCanvases();
            Assert.That(preview.IsSquare, Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator V2_NextTileIsSquare()
        {
            Canvas.ForceUpdateCanvases();
            Assert.That(FindOne<NextTileView>().IsSquare, Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator V2_AllTileConceptsShareTheSameSprite()
        {
            TileView prefab = FindOne<TileViewPool>().Prefab;
            DropPreviewView preview = FindOne<DropPreviewView>();
            NextTileView next = FindOne<NextTileView>();
            Assert.That(preview.Fill.sprite, Is.SameAs(prefab.Fill.sprite));
            Assert.That(next.Fill.sprite, Is.SameAs(prefab.Fill.sprite));
            yield return null;
        }

        [UnityTest]
        public IEnumerator V2_TilePoolStillPrewarmsForty()
        {
            TileViewPool pool = FindOne<TileViewPool>();
            pool.Initialize();
            Assert.That(pool.TotalCount, Is.EqualTo(40));
            yield return null;
        }

        [UnityTest]
        public IEnumerator V2_ParticlePoolIsBounded()
        {
            MergeFeedbackPool pool = FindOne<MergeFeedbackPool>();
            Assert.That(pool.ParticleCapacity, Is.EqualTo(24));
            Assert.That(pool.MaxParticlesPerWave, Is.LessThanOrEqualTo(16));
            yield return null;
        }

        [UnityTest]
        public IEnumerator V2_FloatingTextPoolIsBounded()
        {
            Assert.That(FindOne<MergeFeedbackPool>().TextCapacity, Is.EqualTo(6));
            yield return null;
        }

        [UnityTest]
        public IEnumerator V2_GameplayHintExistsExactlyOnce()
        {
            Assert.That(FindAll<GameplayHintView>().Length, Is.EqualTo(1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator V2_ColumnSelectionDoesNotMutateDomain()
        {
            int before = GameBootstrapper.Instance.Context.Sessions.Session.Board.Count;
            FindOne<GamePresentationController>().MoveKeyboardSelection(1);
            int after = GameBootstrapper.Instance.Context.Sessions.Session.Board.Count;
            Assert.That(after, Is.EqualTo(before));
            yield return null;
        }

        [UnityTest]
        public IEnumerator V2_OverlayStillBlocksInput()
        {
            PauseView pause = FindOne<PauseView>();
            pause.Show();
            CanvasGroup group = pause.GetComponent<CanvasGroup>();
            Assert.That(group.blocksRaycasts, Is.True);
            Assert.That(group.interactable, Is.True);
            pause.Hide();
            yield return null;
        }

        [UnityTest]
        public IEnumerator V2_UsesOnlyFourStaticColumnDividers()
        {
            Transform grid = FindNamedTransform("GridLayer");
            int dividers = 0;
            for (int i = 0; i < grid.childCount; i++)
                if (grid.GetChild(i).name.StartsWith("ColumnDivider_", StringComparison.Ordinal)) dividers++;
            Assert.That(dividers, Is.EqualTo(4));
            yield return null;
        }

        [UnityTest]
        public IEnumerator V2_GameplayControlsLiveInCompactHeader()
        {
            Transform header = FindNamedTransform("HeaderRoot");
            Assert.That(FindNamedTransform("UndoButton").parent, Is.SameAs(header));
            Assert.That(FindNamedTransform("RestartButton").parent, Is.SameAs(header));
            Assert.That(FindNamedTransform("PauseButton").parent, Is.SameAs(header));
            yield return null;
        }

        [UnityTest]
        public IEnumerator V2_ActiveAndNextTilesAreIndependentObjects()
        {
            Assert.That(FindOne<DropPreviewView>().gameObject, Is.Not.SameAs(FindOne<NextTileView>().gameObject));
            yield return null;
        }

        [UnityTest]
        public IEnumerator V2_BoardUsesExpectedUsefulWidth()
        {
            RectTransform board = FindOne<BoardView>().BoardRect;
            RectTransform safeArea = FindOne<SafeAreaController>().GetComponent<RectTransform>();
            Canvas.ForceUpdateCanvases();
            float ratio = board.rect.width / safeArea.rect.width;
            Assert.That(ratio, Is.InRange(0.88f, 0.93f));
            yield return null;
        }

        private static T FindOne<T>() where T : Component
        {
            T[] values = FindAll<T>();
            Assert.That(values.Length, Is.EqualTo(1), "Expected exactly one " + typeof(T).Name + ".");
            return values[0];
        }

        private static T[] FindAll<T>() where T : Component
        {
            return UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include);
        }

        private static Transform FindNamedTransform(string name)
        {
            Transform[] values = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
            for (int i = 0; i < values.Length; i++)
                if (values[i].name == name) return values[i];
            Assert.Fail("Expected transform named " + name + ".");
            return null;
        }
    }
}
