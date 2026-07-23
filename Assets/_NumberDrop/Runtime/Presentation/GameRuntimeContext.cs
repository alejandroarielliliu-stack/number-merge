using System;
using NumberDrop.Config;
using NumberDrop.Infrastructure;

namespace NumberDrop.Presentation
{
    public sealed class GameRuntimeContext
    {
        public GameRuntimeContext(
            GameConfig config,
            UserSettingsService settings,
            DifficultySelectionService difficulty,
            FrameRateController frameRate,
            SessionCoordinator sessions,
            SaveCoordinator saves)
        {
            Config = config ?? throw new ArgumentNullException(nameof(config));
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Difficulty = difficulty ?? throw new ArgumentNullException(nameof(difficulty));
            FrameRate = frameRate ?? throw new ArgumentNullException(nameof(frameRate));
            Sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
            Saves = saves ?? throw new ArgumentNullException(nameof(saves));
        }

        public GameConfig Config { get; }
        public UserSettingsService Settings { get; }
        public DifficultySelectionService Difficulty { get; }
        public FrameRateController FrameRate { get; }
        public SessionCoordinator Sessions { get; }
        public SaveCoordinator Saves { get; }
    }
}
