using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using NumberDrop.Application;
using NumberDrop.Presentation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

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
            Assert.That(FindAll<SafeAreaController>().Length, Is.EqualTo(1));
            Assert.That(FindAll<ApplicationLifecycleController>().Length, Is.EqualTo(1));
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
    }
}
