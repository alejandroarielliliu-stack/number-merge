using System;
using NumberDrop.Domain;
using UnityEngine;

namespace NumberDrop.Infrastructure
{
    public sealed class UserSettingsService
    {
        private readonly SettingsRepository _repository;
        public event Action<UserSettings> Changed;

        public UserSettingsService(SettingsRepository repository)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        }

        public UserSettings Current { get; private set; }

        public UserSettings Load()
        {
            Current = _repository.LoadOrDefault();
            return Current;
        }

        public bool Update(Action<UserSettings> mutation)
        {
            if (mutation == null) throw new ArgumentNullException(nameof(mutation));
            if (Current == null) Load();
            UserSettings candidate = Current.Clone();
            mutation(candidate);
            string error;
            if (!candidate.TryValidate(out error)) throw new ArgumentException(error, nameof(mutation));
            if (!_repository.Save(candidate)) return false;
            Current = candidate;
            Action<UserSettings> changed = Changed;
            if (changed != null) changed(Current);
            return true;
        }

        public bool Save()
        {
            if (Current == null) Load();
            return _repository.Save(Current);
        }
    }

    public interface IFrameRateApplier
    {
        void Apply(int targetFrameRate);
    }

    public sealed class UnityFrameRateApplier : IFrameRateApplier
    {
        public void Apply(int targetFrameRate)
        {
            QualitySettings.vSyncCount = 0;
            UnityEngine.Application.targetFrameRate = targetFrameRate;
        }
    }

    public sealed class FrameRateController
    {
        private readonly IFrameRateApplier _applier;

        public FrameRateController(IFrameRateApplier applier)
        {
            _applier = applier ?? throw new ArgumentNullException(nameof(applier));
        }

        public int CurrentTarget { get; private set; } = 60;

        public void Apply(int targetFrameRate)
        {
            if (targetFrameRate != 30 && targetFrameRate != 60)
            {
                throw new ArgumentOutOfRangeException(nameof(targetFrameRate), "Frame rate must be 30 or 60.");
            }

            CurrentTarget = targetFrameRate;
            _applier.Apply(targetFrameRate);
        }

        public void Reapply()
        {
            _applier.Apply(CurrentTarget);
        }
    }

    public sealed class DifficultySelectionService
    {
        private readonly UserSettingsService _settings;

        public DifficultySelectionService(UserSettingsService settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public GameDifficulty SelectedForNextGame
        {
            get
            {
                if (_settings.Current == null) _settings.Load();
                GameDifficulty difficulty;
                return _settings.Current.TryGetDifficulty(out difficulty) ? difficulty : GameDifficulty.Normal;
            }
        }

        public bool SelectForNextGame(GameDifficulty difficulty)
        {
            if (!Enum.IsDefined(typeof(GameDifficulty), difficulty))
            {
                throw new ArgumentOutOfRangeException(nameof(difficulty));
            }

            return _settings.Update(settings => settings.DefaultDifficulty = difficulty.ToString());
        }
    }

    public static class PersistentPathProvider
    {
        public static string GetPath()
        {
            return UnityEngine.Application.persistentDataPath;
        }
    }
}
