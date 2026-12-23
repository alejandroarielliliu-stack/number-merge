using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using NumberDrop.Application;
using NumberDrop.Config;
using NumberDrop.Domain;
using NumberDrop.Infrastructure;
using UnityEngine;

namespace NumberDrop.Tests.Infrastructure
{
    public sealed class InfrastructureTests
    {
        private string _root;
        private UnityJsonSerializer _serializer;
        private FixedClock _clock;
        private FixedWeekProvider _week;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "NumberDropTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            _serializer = new UnityJsonSerializer();
            _clock = new FixedClock(new DateTime(2026, 7, 22, 12, 0, 0, DateTimeKind.Utc));
            _week = new FixedWeekProvider("2026-W30");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        [Test]
        public void JsonWriteAndRead_RoundTripsCompleteState()
        {
            GameSession source = CreateSession();
            GameSaveRepository repository = CreateRepository();

            Assert.That(repository.Save(source), Is.True);
            GameLoadResult loaded = repository.TryLoad();

            Assert.That(loaded.Success, Is.True);
            AssertStatesEqual(Capture(source), Capture(loaded.Session));
        }

        [Test]
        public void AtomicWriter_ReplacesMainAndRetainsPreviousBackup()
        {
            JsonSaveStorage storage = CreateStorage();
            storage.WriteAllTextAtomic("main.json", "first", "backup.json");
            storage.WriteAllTextAtomic("main.json", "second", "backup.json");

            Assert.That(storage.ReadAllText("main.json"), Is.EqualTo("second"));
            Assert.That(storage.ReadAllText("backup.json"), Is.EqualTo("first"));
            Assert.That(File.Exists(storage.GetFullPath("main.json.tmp")), Is.False);
        }

        [Test]
        public void Repository_RecoversFromBackup()
        {
            GameSaveRepository repository = CreateRepository();
            GameSession session = CreateSession();
            Assert.That(repository.Save(session), Is.True);
            SerializableGameState backupState = Capture(session);
            TurnResult turn = session.Drop(0);
            Assert.That(turn.Accepted, Is.True);
            Assert.That(repository.Save(session), Is.True);
            File.WriteAllText(Path.Combine(_root, GameSaveRepository.MainFileName), "corrupt");

            GameLoadResult result = repository.TryLoad();

            Assert.That(result.Success, Is.True);
            Assert.That(result.Source, Is.EqualTo(GameLoadSource.BackupFile));
            AssertStatesEqual(backupState, Capture(result.Session));
        }

        [Test]
        public void Repository_CorruptMainIsPreservedAndNewGameIsRequested()
        {
            File.WriteAllText(Path.Combine(_root, GameSaveRepository.MainFileName), "corrupt evidence");
            GameLoadResult result = CreateRepository().TryLoad();

            Assert.That(result.Success, Is.False);
            Assert.That(Directory.GetFiles(_root, "*.corrupt.*.json").Length, Is.EqualTo(1));
        }

        [Test]
        public void Repository_BothCorruptFilesDoNotThrow()
        {
            File.WriteAllText(Path.Combine(_root, GameSaveRepository.MainFileName), "bad main");
            File.WriteAllText(Path.Combine(_root, GameSaveRepository.BackupFileName), "bad backup");

            GameLoadResult result = CreateRepository().TryLoad();

            Assert.That(result.Success, Is.False);
            Assert.That(Directory.GetFiles(_root, "*.corrupt.*.json").Length, Is.EqualTo(2));
        }

        [Test]
        public void Validator_RejectsUnknownVersion()
        {
            SaveFileEnvelope envelope;
            string normalized;
            string error;
            bool valid = CreateValidator().TryValidate(
                "{\"FormatVersion\":99}", out envelope, out normalized, out error);

            Assert.That(valid, Is.False);
            StringAssert.Contains("Unknown", error);
        }

        [Test]
        public void Validator_MigratesSupportedVersionZeroThroughCurrentVersion()
        {
            SerializableGameState state = Capture(CreateSession());
            state.Version = 1;
            LegacyEnvelope legacy = new LegacyEnvelope
            {
                FormatVersion = 0,
                WrittenAtUtc = _clock.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                GameState = state
            };
            SaveFileEnvelope envelope;
            string normalized;
            string error;

            bool valid = CreateValidator().TryValidate(
                _serializer.Serialize(legacy), out envelope, out normalized, out error);

            Assert.That(valid, Is.True, error);
            Assert.That(envelope.FormatVersion, Is.EqualTo(SaveFileEnvelope.CurrentFormatVersion));
            Assert.That(envelope.GameState.Version, Is.EqualTo(SerializableGameState.CurrentVersion));
            Assert.That(envelope.GameState.UndoHistory, Is.Empty);
            Assert.That(normalized, Does.Contain("Checksum"));
        }

        [Test]
        public void BigInteger_UsesInvariantDecimalWithoutLoss()
        {
            SerializableGameState state = Capture(CreateSession());
            state.Playable.Score = "9007199254740993";
            state.Records.GlobalScore = state.Playable.Score;
            SaveFileEnvelope envelope = SaveFileEnvelope.Create(state, _clock.UtcNow, _serializer);
            string json = _serializer.Serialize(envelope);
            SaveFileEnvelope restored = _serializer.Deserialize<SaveFileEnvelope>(json);

            Assert.That(restored.GameState.Playable.Score, Is.EqualTo("9007199254740993"));
            Assert.That(BigInteger.Parse(restored.GameState.Playable.Score, CultureInfo.InvariantCulture),
                Is.EqualTo(BigInteger.Parse("9007199254740993", CultureInfo.InvariantCulture)));
        }

        [Test]
        public void ExtremelyLargeBigInteger_IsPreservedExactly()
        {
            string huge = "1" + new string('0', 500);
            SerializableGameState state = Capture(CreateSession());
            state.Playable.Score = huge;
            state.Records.GlobalScore = huge;
            SaveFileEnvelope original = SaveFileEnvelope.Create(state, _clock.UtcNow, _serializer);
            SaveFileEnvelope restored = _serializer.Deserialize<SaveFileEnvelope>(_serializer.Serialize(original));

            Assert.That(restored.GameState.Playable.Score, Is.EqualTo(huge));
            Assert.That(restored.CalculateChecksum(_serializer), Is.EqualTo(original.Checksum));
        }

        [Test]
        public void Repository_RestoresRngState()
        {
            GameSession session = CreateSession();
            session.Drop(1);
            GeneratorState expected = session.RandomState;
            GameSaveRepository repository = CreateRepository();
            repository.Save(session);

            GeneratorState actual = repository.TryLoad().Session.RandomState;

            Assert.That(actual, Is.EqualTo(expected));
        }

        [Test]
        public void Repository_RestoresBoundedUndoHistory()
        {
            GameSession session = CreateSession();
            for (int i = 0; i < GameSession.MaximumUndoHistory + 3; i++)
                Assert.That(DropAnyValid(session).Accepted, Is.True);
            Assert.That(session.CanUndo, Is.True);
            Assert.That(
                session.UndoCount,
                Is.EqualTo(GameSession.MaximumUndoHistory));
            GameSaveRepository repository = CreateRepository();
            repository.Save(session);

            GameSession restored = repository.TryLoad().Session;
            Assert.That(restored.CanUndo, Is.True);
            Assert.That(
                restored.UndoCount,
                Is.EqualTo(GameSession.MaximumUndoHistory));
            Assert.That(restored.UndoUsesRemaining, Is.EqualTo(GameSession.DefaultUndoUsesPerGame));
        }

        [Test]
        public void Repository_PersistsExhaustedUndoUseAcrossSaveLoad()
        {
            GameSession session = CreateSession();
            for (int i = 0; i < GameSession.DefaultUndoUsesPerGame; i++)
            {
                Assert.That(DropAnyValid(session).Accepted, Is.True);
                Assert.That(session.Undo(), Is.True);
            }
            Assert.That(session.UndoUsesRemaining, Is.Zero);
            Assert.That(session.Drop(1).Accepted, Is.True);
            Assert.That(session.CanUndo, Is.False);

            GameSaveRepository repository = CreateRepository();
            Assert.That(repository.Save(session), Is.True);

            GameSession restored = repository.TryLoad().Session;
            Assert.That(restored.UndoUsesRemaining, Is.Zero);
            Assert.That(restored.UndoCount, Is.Zero);
            Assert.That(restored.CanUndo, Is.False);
            Assert.That(restored.Drop(2).Accepted, Is.True);
            Assert.That(restored.CanUndo, Is.False);
        }

        [Test]
        public void Validator_RejectsUndoHistoryWhenNoUndoUsesRemain()
        {
            GameSession session = CreateSession();
            Assert.That(session.Drop(1).Accepted, Is.True);
            SerializableGameState state = Capture(session);
            state.UndoUsesRemaining = 0;
            SaveFileEnvelope invalid = SaveFileEnvelope.Create(state, _clock.UtcNow, _serializer);
            SaveFileEnvelope ignored;
            string normalized;
            string error;

            Assert.That(CreateValidator().TryValidate(
                _serializer.Serialize(invalid), out ignored, out normalized, out error), Is.False);
            StringAssert.Contains("Undo history", error);
        }

        [Test]
        public void Repository_RoundTripsFullBoardWithOverflowMoveAvailable()
        {
            GameSession session = CreateSession();
            SerializableGameState state = Capture(session);
            int totalCells = GameRules.DefaultRows * GameRules.DefaultColumns;
            SerializableTileState[] fullBoard = new SerializableTileState[totalCells];
            int index = 0;
            for (int row = 0; row < GameRules.DefaultRows; row++)
            {
                for (int column = 0; column < GameRules.DefaultColumns; column++)
                {
                    fullBoard[index] = new SerializableTileState
                    {
                        Id = index + 1,
                        Value = ((row + column) % 2 == 0 ? 2 : 4).ToString(CultureInfo.InvariantCulture),
                        Row = row,
                        Column = column
                    };
                    index++;
                }
            }
            state.Playable.Tiles = fullBoard;
            state.Playable.NextTileId = totalCells + 1L;
            state.Playable.CurrentValue = "2";
            state.Playable.GameOver = false;

            GameSession playableFull = new LoadGameCommand(_week).Execute(state);
            GameSaveRepository repository = CreateRepository();
            Assert.That(repository.Save(playableFull), Is.True);

            GameLoadResult loaded = repository.TryLoad();
            Assert.That(loaded.Success, Is.True);
            Assert.That(loaded.Session.Board.IsFull, Is.True);
            Assert.That(loaded.Session.IsGameOver, Is.False);
            Assert.That(loaded.Session.Drop(0).Accepted, Is.True);
        }

        [Test]
        public void Validator_RejectsCorruptUndoHistoryEntry()
        {
            GameSession session = CreateSession();
            Assert.That(session.Drop(1).Accepted, Is.True);
            SerializableGameState state = Capture(session);
            state.UndoHistory[0].RandomIncrement = "2";
            SaveFileEnvelope invalid = SaveFileEnvelope.Create(state, _clock.UtcNow, _serializer);
            SaveFileEnvelope ignored;
            string normalized;
            string error;

            Assert.That(CreateValidator().TryValidate(
                _serializer.Serialize(invalid), out ignored, out normalized, out error), Is.False);
            StringAssert.Contains("Undo history entry 0", error);
        }

        [Test]
        public void Repository_CorruptHistoryInMain_RecoversValidHistoryFromBackup()
        {
            GameSaveRepository repository = CreateRepository();
            GameSession session = CreateSession();
            Assert.That(session.Drop(1).Accepted, Is.True);
            Assert.That(repository.Save(session), Is.True);
            Assert.That(session.Drop(2).Accepted, Is.True);
            Assert.That(repository.Save(session), Is.True);

            string mainPath = Path.Combine(_root, GameSaveRepository.MainFileName);
            SaveFileEnvelope main = _serializer.Deserialize<SaveFileEnvelope>(File.ReadAllText(mainPath));
            main.GameState.UndoHistory[0].CurrentValue = "3";
            main.Checksum = main.CalculateChecksum(_serializer);
            File.WriteAllText(mainPath, _serializer.Serialize(main, true));

            GameLoadResult loaded = repository.TryLoad();

            Assert.That(loaded.Success, Is.True);
            Assert.That(loaded.Source, Is.EqualTo(GameLoadSource.BackupFile));
            Assert.That(loaded.Session.UndoCount, Is.EqualTo(1));
        }

        [Test]
        public void Repository_RestoresGlobalRecord()
        {
            GameSession restored = RestoreWithRecords("123456789012345678901234567890", "123");
            Assert.That(restored.Records.GlobalScore.ToString(CultureInfo.InvariantCulture),
                Is.EqualTo("123456789012345678901234567890"));
        }

        [Test]
        public void Repository_RestoresWeeklyRecordAndIsoWeek()
        {
            GameSession restored = RestoreWithRecords("1000", "777");
            Assert.That(restored.Records.WeeklyScore, Is.EqualTo(new BigInteger(777)));
            Assert.That(restored.Records.WeekId, Is.EqualTo("2026-W30"));
        }

        [Test]
        public void FrameRateController_AppliesThirty()
        {
            RecordingFrameRateApplier applier = new RecordingFrameRateApplier();
            FrameRateController controller = new FrameRateController(applier);
            controller.Apply(30);
            Assert.That(applier.LastValue, Is.EqualTo(30));
        }

        [Test]
        public void FrameRateController_AppliesSixtyAndReapplies()
        {
            RecordingFrameRateApplier applier = new RecordingFrameRateApplier();
            FrameRateController controller = new FrameRateController(applier);
            controller.Apply(60);
            controller.Reapply();
            Assert.That(applier.Values, Is.EqualTo(new[] { 60, 60 }));
        }

        [Test]
        public void FrameRateController_RejectsInvalidValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new FrameRateController(new RecordingFrameRateApplier()).Apply(120));
        }

        [Test]
        public void SettingsRepository_PersistsDifficulty()
        {
            SettingsRepository repository = CreateSettingsRepository();
            UserSettings settings = UserSettings.CreateDefault();
            settings.DefaultDifficulty = GameDifficulty.Hard.ToString();
            repository.Save(settings);

            GameDifficulty difficulty;
            Assert.That(repository.LoadOrDefault().TryGetDifficulty(out difficulty), Is.True);
            Assert.That(difficulty, Is.EqualTo(GameDifficulty.Hard));
        }

        [Test]
        public void FeedbackSettings_KeepShakeAndHapticsIndependent()
        {
            SettingsRepository repository = CreateSettingsRepository();
            UserSettings settings = UserSettings.CreateDefault();
            settings.Feedback.ScreenShake = false;
            settings.Feedback.Haptics = true;
            repository.Save(settings);

            UserSettings restored = repository.LoadOrDefault();
            Assert.That(restored.Feedback.ScreenShake, Is.False);
            Assert.That(restored.Feedback.Haptics, Is.True);
        }

        [Test]
        public void InvalidConfig_IsDetectedClearly()
        {
            BoardConfig config = ScriptableObject.CreateInstance<BoardConfig>();
            try
            {
                config.ApplyDefaults();
                config.SetDimensions(4, 6);
                string[] errors;
                Assert.That(config.TryValidate(out errors), Is.False);
                Assert.That(errors.Any(value => value.Contains("5")), Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void Validator_RejectsInvalidStateStructure()
        {
            SerializableGameState state = Capture(CreateSession());
            state.Playable.RandomIncrement = "2";
            SaveFileEnvelope invalid = SaveFileEnvelope.Create(state, _clock.UtcNow, _serializer);
            SaveFileEnvelope ignored;
            string normalized;
            string error;

            Assert.That(CreateValidator().TryValidate(
                _serializer.Serialize(invalid), out ignored, out normalized, out error), Is.False);
            StringAssert.Contains("PCG32", error);
        }

        [Test]
        public void SettingsRepository_InvalidFileFallsBackToDefaultsAndPreservesEvidence()
        {
            File.WriteAllText(Path.Combine(_root, SettingsRepository.MainFileName), "broken settings");
            UserSettings settings = CreateSettingsRepository().LoadOrDefault();
            Assert.That(settings.TargetFrameRate, Is.EqualTo(60));
            Assert.That(Directory.GetFiles(_root, "*.corrupt.*.json").Length, Is.EqualTo(1));
        }

        [Test]
        public void Repository_IsolatesPerDifficultySlotsAndRecords()
        {
            GameSaveRepository repository = CreateRepository();

            GameSession easy = GameSession.CreateNew(
                new GameRules(difficulty: GameDifficulty.Easy),
                1111UL,
                GameSession.DefaultStream,
                _week,
                new FixedDayProvider("2026-07-22"));
            Assert.That(easy.Drop(0).Accepted, Is.True);
            Assert.That(easy.Undo(), Is.True);
            Assert.That(easy.Drop(1).Accepted, Is.True);
            Assert.That(repository.SaveForDifficulty(easy), Is.True);

            GameSession hard = GameSession.CreateNew(
                new GameRules(difficulty: GameDifficulty.Hard),
                2222UL,
                GameSession.DefaultStream,
                _week,
                new FixedDayProvider("2026-07-22"));
            Assert.That(hard.Drop(2).Accepted, Is.True);
            Assert.That(hard.Drop(3).Accepted, Is.True);
            Assert.That(repository.SaveForDifficulty(hard), Is.True);

            GameSession easyLoaded;
            GameSession hardLoaded;
            GameSession normalLoaded;
            Assert.That(repository.TryGetResumableSession(GameDifficulty.Easy, out easyLoaded), Is.True);
            Assert.That(repository.TryGetResumableSession(GameDifficulty.Hard, out hardLoaded), Is.True);
            Assert.That(repository.TryGetResumableSession(GameDifficulty.Normal, out normalLoaded), Is.False);

            Assert.That(easyLoaded.Rules.Difficulty, Is.EqualTo(GameDifficulty.Easy));
            Assert.That(easyLoaded.UndoUsesRemaining, Is.EqualTo(GameSession.DefaultUndoUsesPerGame - 1));
            Assert.That(easyLoaded.Board.Count, Is.EqualTo(easy.Board.Count));

            Assert.That(hardLoaded.Rules.Difficulty, Is.EqualTo(GameDifficulty.Hard));
            Assert.That(hardLoaded.UndoUsesRemaining, Is.EqualTo(GameSession.DefaultUndoUsesPerGame));
            Assert.That(hardLoaded.Board.Count, Is.EqualTo(hard.Board.Count));
        }

        [Test]
        public void Repository_FallsBackToLegacySingleSlotOnlyForMatchingDifficulty()
        {
            GameSaveRepository repository = CreateRepository();
            GameSession legacyNormal = CreateSession();
            Assert.That(legacyNormal.Drop(2).Accepted, Is.True);
            Assert.That(repository.Save(legacyNormal), Is.True);

            GameLoadResult normalResult = repository.TryLoadForDifficulty(GameDifficulty.Normal);
            GameLoadResult hardResult = repository.TryLoadForDifficulty(GameDifficulty.Hard);

            Assert.That(normalResult.Success, Is.True);
            Assert.That(normalResult.Session.Rules.Difficulty, Is.EqualTo(GameDifficulty.Normal));
            Assert.That(normalResult.Session.Board.Count, Is.EqualTo(1));
            Assert.That(hardResult.Success, Is.False);
        }

        [Test]
        public void Repository_LoadsLegacySaveMissingDailyScoreAndDayIdCleanly()
        {
            GameSaveRepository repository = CreateRepository();
            GameSession session = CreateSession();
            Assert.That(session.Drop(0).Accepted, Is.True);
            SerializableGameState state = Capture(session);
            state.Records.DailyScore = null;
            state.Records.DayId = null;

            SaveFileEnvelope envelope = SaveFileEnvelope.Create(state, _clock.UtcNow, _serializer);
            File.WriteAllText(
                Path.Combine(_root, GameSaveRepository.GetMainFileName(GameDifficulty.Normal)),
                _serializer.Serialize(envelope, true));

            GameLoadResult loaded = repository.TryLoadForDifficulty(GameDifficulty.Normal);
            Assert.That(loaded.Success, Is.True);
            Assert.That(loaded.Session.Records.DailyScore, Is.EqualTo(BigInteger.Zero));
            Assert.That(loaded.Session.Records.DayId, Is.Not.Null.And.Not.Empty);
        }

        [Test]
        public void SettingsRepository_PersistsAllThreeDifficulties()
        {
            SettingsRepository repository = CreateSettingsRepository();
            foreach (GameDifficulty expected in new[] { GameDifficulty.Easy, GameDifficulty.Normal, GameDifficulty.Hard })
            {
                UserSettings settings = UserSettings.CreateDefault();
                settings.DefaultDifficulty = expected.ToString();
                repository.Save(settings);

                GameDifficulty actual;
                Assert.That(repository.LoadOrDefault().TryGetDifficulty(out actual), Is.True);
                Assert.That(actual, Is.EqualTo(expected));
            }
        }

        private GameSession RestoreWithRecords(string global, string weekly)
        {
            SerializableGameState state = Capture(CreateSession());
            state.Records.GlobalScore = global;
            state.Records.WeeklyScore = weekly;
            state.Records.WeekId = _week.GetCurrentWeekId();
            return new LoadGameCommand(_week).Execute(state);
        }

        private GameSession CreateSession()
        {
            return GameSession.CreateNew(
                new GameRules(),
                123456789UL,
                GameSession.DefaultStream,
                _week);
        }

        private static TurnResult DropAnyValid(GameSession session)
        {
            for (int column = 0; column < session.Board.Columns; column++)
            {
                BoardPosition ignored;
                if (session.Board.TryGetLandingPosition(column, out ignored))
                    return session.Drop(column);
            }

            Assert.Fail("Expected at least one valid column.");
            return null;
        }

        private static SerializableGameState Capture(GameSession session)
        {
            return new SaveGameCommand().Execute(session);
        }

        private JsonSaveStorage CreateStorage()
        {
            return new JsonSaveStorage(_root, new AtomicFileWriter());
        }

        private SaveFileValidator CreateValidator()
        {
            return new SaveFileValidator(_serializer, SaveMigrationRegistry.CreateDefault());
        }

        private GameSaveRepository CreateRepository()
        {
            JsonSaveStorage storage = CreateStorage();
            Action<string> noLog = delegate { };
            CorruptSaveHandler corrupt = new CorruptSaveHandler(storage, noLog);
            return new GameSaveRepository(
                storage,
                _serializer,
                CreateValidator(),
                corrupt,
                new LoadGameCommand(_week),
                _clock,
                noLog);
        }

        private SettingsRepository CreateSettingsRepository()
        {
            JsonSaveStorage storage = CreateStorage();
            Action<string> noLog = delegate { };
            return new SettingsRepository(
                storage,
                _serializer,
                new CorruptSaveHandler(storage, noLog),
                _clock,
                noLog);
        }

        private static void AssertStatesEqual(SerializableGameState expected, SerializableGameState actual)
        {
            Assert.That(JsonUtility.ToJson(actual), Is.EqualTo(JsonUtility.ToJson(expected)));
        }

        [Serializable]
        private sealed class LegacyEnvelope
        {
            public int FormatVersion;
            public string WrittenAtUtc;
            public SerializableGameState GameState;
        }

        private sealed class FixedClock : IUtcClock
        {
            public FixedClock(DateTime utcNow) { UtcNow = utcNow; }
            public DateTime UtcNow { get; }
        }

        private sealed class FixedWeekProvider : IWeekProvider
        {
            private readonly string _weekId;
            public FixedWeekProvider(string weekId) { _weekId = weekId; }
            public string GetCurrentWeekId() { return _weekId; }
        }

        private sealed class FixedDayProvider : IDayProvider
        {
            private readonly string _dayId;
            public FixedDayProvider(string dayId) { _dayId = dayId; }
            public string GetCurrentDayId() { return _dayId; }
        }

        private sealed class RecordingFrameRateApplier : IFrameRateApplier
        {
            private readonly System.Collections.Generic.List<int> _values =
                new System.Collections.Generic.List<int>();
            public int LastValue { get { return _values.Count == 0 ? 0 : _values[_values.Count - 1]; } }
            public int[] Values { get { return _values.ToArray(); } }
            public void Apply(int targetFrameRate) { _values.Add(targetFrameRate); }
        }
    }
}
