using System;
using System.IO;
using NumberDrop.Application;
using NumberDrop.Config;
using NumberDrop.Domain;
using NumberDrop.Infrastructure;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NumberDrop.Presentation
{
    [DisallowMultipleComponent]
    public sealed class GameBootstrapper : MonoBehaviour
    {
        [SerializeField] private GameConfig gameConfig;
        [SerializeField] private string gameSceneName = "Game";
        [SerializeField] private bool loadGameScene = true;

        public static GameBootstrapper Instance { get; private set; }
        public static string StorageRootOverrideForTests { get; set; }

        public GameRuntimeContext Context { get; private set; }
        public bool IsAuthority { get { return Instance == this; } }

        public void Configure(GameConfig config)
        {
            if (Context != null) throw new InvalidOperationException("Bootstrapper is already initialized.");
            gameConfig = config;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("Number Drop rejected a duplicate GameBootstrapper.", this);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            try
            {
                Initialize();
            }
            catch (Exception exception)
            {
                Debug.LogError("Number Drop bootstrap failed: " + exception, this);
                enabled = false;
            }
        }

        private void Start()
        {
            if (!IsAuthority || Context == null || !loadGameScene) return;
            Scene active = SceneManager.GetActiveScene();
            if (!string.Equals(active.name, gameSceneName, StringComparison.Ordinal))
            {
                SceneManager.LoadSceneAsync(gameSceneName, LoadSceneMode.Single);
            }
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            if (Context != null) Context.Saves.Dispose();
            Context = null;
            Instance = null;
        }

        private void Initialize()
        {
            if (gameConfig == null) throw new InvalidOperationException("GameConfig is not assigned.");
            string[] configErrors;
            if (!gameConfig.TryValidate(out configErrors))
            {
                throw new InvalidOperationException("GameConfig is invalid: " + string.Join(" | ", configErrors));
            }

            string root = string.IsNullOrWhiteSpace(StorageRootOverrideForTests)
                ? PersistentPathProvider.GetPath()
                : Path.GetFullPath(StorageRootOverrideForTests);
            IJsonSerializer serializer = new UnityJsonSerializer();
            ISaveStorage storage = new JsonSaveStorage(root, new AtomicFileWriter());
            IUtcClock clock = new SystemUtcClock();
            Action<string> logError = message => Debug.LogError(message, this);
            CorruptSaveHandler corruptHandler = new CorruptSaveHandler(storage, logError);

            SettingsRepository settingsRepository = new SettingsRepository(
                storage,
                serializer,
                corruptHandler,
                clock,
                logError);
            UserSettingsService settingsService = new UserSettingsService(settingsRepository);
            UserSettings settings = settingsService.Load();
            FrameRateController frameRate = new FrameRateController(new UnityFrameRateApplier());
            frameRate.Apply(settings.TargetFrameRate);
            DifficultySelectionService difficulty = new DifficultySelectionService(settingsService);

            IWeekProvider weekProvider = new SystemWeekProvider();
            IDayProvider dayProvider = new SystemDayProvider();
            NewGameCommand newGameCommand = new NewGameCommand(new SystemSeedProvider(), weekProvider, dayProvider);
            SaveFileValidator validator = new SaveFileValidator(serializer, SaveMigrationRegistry.CreateDefault());
            GameSaveRepository gameRepository = new GameSaveRepository(
                storage,
                serializer,
                validator,
                corruptHandler,
                new LoadGameCommand(weekProvider, dayProvider),
                clock,
                logError);

            GameDifficulty selected;
            if (!settings.TryGetDifficulty(out selected)) selected = GameDifficulty.Normal;
            GameLoadResult loaded = gameRepository.TryLoadForDifficulty(selected);
            GameSession session = loaded.Success
                ? loaded.Session
                : newGameCommand.Execute(selected);

            SessionCoordinator sessions = new SessionCoordinator(session, newGameCommand, gameRepository);
            SaveCoordinator saves = new SaveCoordinator(gameRepository, sessions, TimeSpan.FromMilliseconds(500), true);
            Context = new GameRuntimeContext(
                gameConfig,
                settingsService,
                difficulty,
                frameRate,
                sessions,
                saves);
        }
    }
}
