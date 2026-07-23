using System.Collections;
using NumberDrop.Domain;
using NumberDrop.Infrastructure;
using UnityEngine;

namespace NumberDrop.Presentation
{
    [DisallowMultipleComponent]
    public sealed class GamePresentationController : MonoBehaviour
    {
        [Header("Board")]
        [SerializeField] private BoardView boardView;
        [SerializeField] private AnimationCoordinator animationCoordinator;
        [SerializeField] private NextTileView nextTileView;
        [SerializeField] private DropPreviewView dropPreviewView;
        [SerializeField] private HudView hudView;
        [SerializeField] private FeedbackController feedbackController;
        [SerializeField] private GameplayHintView gameplayHint;
        [Header("Input")]
        [SerializeField] private TouchInputController touchInput;
        [SerializeField] private KeyboardInputController keyboardInput;
        [Header("Overlays")]
        [SerializeField] private PauseView pauseView;
        [SerializeField] private RestartConfirmationView restartView;
        [SerializeField] private GameOverView gameOverView;
        [SerializeField] private SettingsView settingsView;

        private GameRuntimeContext _context;
        private readonly PresentationState _state = new PresentationState();
        private int _selectedColumn = 2;
        private int _pointerColumn = -1;
        private bool _pointerConsumed;
        private bool _pausedBeforeSettings;
        private bool _gameOverBeforeSettings;

        public PresentationState State { get { return _state; } }
        public GameRuntimeContext Context { get { return _context; } }
        public int SelectedColumn { get { return _selectedColumn; } }
        public bool IsReady { get { return _context != null; } }

        public void Configure(
            BoardView board,
            AnimationCoordinator animations,
            NextTileView next,
            DropPreviewView preview,
            HudView hud,
            FeedbackController feedback,
            TouchInputController touch,
            KeyboardInputController keyboard,
            PauseView pause,
            RestartConfirmationView restart,
            GameOverView gameOver,
            SettingsView settings)
        {
            boardView = board;
            animationCoordinator = animations;
            nextTileView = next;
            dropPreviewView = preview;
            hudView = hud;
            feedbackController = feedback;
            touchInput = touch;
            keyboardInput = keyboard;
            pauseView = pause;
            restartView = restart;
            gameOverView = gameOver;
            settingsView = settings;
        }

        public void ConfigureHint(GameplayHintView hint)
        {
            gameplayHint = hint;
        }

        private IEnumerator Start()
        {
            HideAllOverlays();
            while (GameBootstrapper.Instance == null || GameBootstrapper.Instance.Context == null) yield return null;
            Initialize(GameBootstrapper.Instance.Context);
        }

        public void Initialize(GameRuntimeContext context)
        {
            if (context == null) throw new System.ArgumentNullException(nameof(context));
            _context = context;
            boardView.RefreshLayout(true);
            boardView.Synchronize(context.Sessions.Session.Board);
            animationCoordinator.Configure(boardView, context.Config.Animation);
            animationCoordinator.WaveStarted -= HandleWaveStarted;
            animationCoordinator.WaveStarted += HandleWaveStarted;
            feedbackController.Configure(
                feedbackController.GetComponent<ScreenShakeController>(),
                context.Config.Animation,
                context.Settings);
            _state.ResetForSession(context.Sessions.Session.IsGameOver);
            _selectedColumn = Mathf.Clamp(_selectedColumn, 0, context.Sessions.Session.Board.Columns - 1);
            RefreshStableViews();
            if (gameplayHint != null) gameplayHint.ShowInitial();
            context.Sessions.SetInteractionEnabled(!_state.IsGameOver);
            if (_state.IsGameOver) ShowGameOver();
        }

        public bool BeginPointer(Vector2 screenPoint, Camera eventCamera)
        {
            if (!CanSubmitInput()) return false;
            _pointerConsumed = false;
            _pointerColumn = boardView.GetColumnAtScreenPoint(screenPoint, eventCamera);
            if (_pointerColumn < 0) return false;
            if (gameplayHint != null) gameplayHint.NotifyInteraction();
            ShowDropPreview(_pointerColumn);
            return true;
        }

        public void UpdatePointer(Vector2 screenPoint, Camera eventCamera)
        {
            if (_pointerConsumed || !CanSubmitInput()) { CancelPointer(); return; }
            _pointerColumn = boardView.GetColumnAtScreenPoint(screenPoint, eventCamera);
            if (_pointerColumn < 0) dropPreviewView.Hide();
            else ShowDropPreview(_pointerColumn);
        }

        public void EndPointer(Vector2 screenPoint, Camera eventCamera)
        {
            if (_pointerConsumed) return;
            _pointerConsumed = true;
            int column = boardView.GetColumnAtScreenPoint(screenPoint, eventCamera);
            dropPreviewView.Hide();
            _pointerColumn = -1;
            if (column >= 0) SubmitDrop(column);
        }

        public void CancelPointer()
        {
            _pointerConsumed = true;
            _pointerColumn = -1;
            if (dropPreviewView != null) dropPreviewView.Hide();
        }

        public void MoveKeyboardSelection(int delta)
        {
            if (!CanSubmitInput()) return;
            int columns = _context.Sessions.Session.Board.Columns;
            _selectedColumn = (_selectedColumn + delta + columns) % columns;
            ShowDropPreview(_selectedColumn);
        }

        public void ConfirmKeyboardDrop()
        {
            if (!CanSubmitInput()) return;
            dropPreviewView.Hide();
            SubmitDrop(_selectedColumn);
        }

        public bool SubmitDrop(int column)
        {
            if (!CanSubmitInput()) return false;
            TurnResult result;
            if (!_context.Sessions.TryDrop(column, out result))
            {
                ShowDropPreview(column);
                dropPreviewView.PlayInvalidFeedback();
                return false;
            }

            CancelPointer();
            _state.SetAnimating(true);
            _context.Sessions.SetInteractionEnabled(false);
            hudView.AnimateScore(
                _context.Sessions.Session.Score - result.ScoreGained,
                _context.Sessions.Session.Score,
                Mathf.Max(0.12f, _context.Config.Animation.DropDuration +
                    result.WaveCount * _context.Config.Animation.MergeDuration));
            bool started = animationCoordinator.Play(result, () => CompleteTurn(result));
            if (!started)
            {
                animationCoordinator.CancelAndSynchronize(_context.Sessions.Session.Board);
                CompleteTurn(result);
            }
            return true;
        }

        public void RequestUndo()
        {
            if (!CanSubmitInput()) return;
            CancelPointer();
            animationCoordinator.CancelAndSynchronize(_context.Sessions.Session.Board);
            if (_context.Sessions.TryUndo())
            {
                boardView.Synchronize(_context.Sessions.Session.Board);
                _state.ResetForSession(_context.Sessions.Session.IsGameOver);
                RefreshStableViews();
            }
        }

        public void OpenRestartConfirmation()
        {
            if (!IsReady || _state.IsAnimating || _state.IsGameOver) return;
            CancelPointer();
            _state.SetRestartConfirmation(true);
            _context.Sessions.SetInteractionEnabled(false);
            restartView.Show();
        }

        public void CloseRestartConfirmation()
        {
            if (!_state.IsRestartConfirmationOpen) return;
            restartView.Hide();
            _state.SetRestartConfirmation(false);
            RestoreInteractionIfPossible();
        }

        public void ConfirmRestart()
        {
            if (!IsReady || !_state.IsRestartConfirmationOpen) return;
            animationCoordinator.CancelAndSynchronize(_context.Sessions.Session.Board);
            _context.Sessions.SetInteractionEnabled(true);
            _context.Sessions.TryRestart();
            restartView.Hide();
            _state.ResetForSession(false);
            boardView.Synchronize(_context.Sessions.Session.Board);
            RefreshStableViews();
            RestoreInteractionIfPossible();
        }

        public void TogglePause()
        {
            if (!IsReady || _state.IsAnimating || _state.IsSettingsOpen) return;
            if (_state.IsPaused) Resume(); else Pause();
        }

        public void Pause()
        {
            if (!IsReady || _state.IsPaused) return;
            CancelAndResynchronize();
            _state.SetPaused(true);
            _context.Sessions.SetInteractionEnabled(false);
            pauseView.Show();
        }

        public void Resume()
        {
            if (!IsReady || !_state.IsPaused) return;
            pauseView.Hide();
            _state.SetPaused(false);
            RestoreInteractionIfPossible();
        }

        public void OpenSettings()
        {
            if (!IsReady || _state.IsAnimating || _state.IsGameOver || _state.IsSettingsOpen) return;
            CancelPointer();
            _pausedBeforeSettings = _state.IsPaused;
            _gameOverBeforeSettings = _state.IsGameOver;
            if (_pausedBeforeSettings) pauseView.Hide();
            if (_gameOverBeforeSettings) gameOverView.Hide();
            _state.SetSettings(true);
            _context.Sessions.SetInteractionEnabled(false);
            RefreshSettingsView();
            settingsView.Show();
        }

        public void CloseSettings()
        {
            if (!_state.IsSettingsOpen) return;
            settingsView.Hide();
            _state.SetSettings(false);
            if (_pausedBeforeSettings) pauseView.Show();
            if (_gameOverBeforeSettings) gameOverView.Show(_context.Sessions.Session);
            RestoreInteractionIfPossible();
        }

        public void ToggleFrameRate()
        {
            if (!IsReady) return;
            int target = _context.Settings.Current.TargetFrameRate == 60 ? 30 : 60;
            if (_context.Settings.Update(settings => settings.TargetFrameRate = target)) _context.FrameRate.Apply(target);
            RefreshSettingsView();
        }

        public void ToggleScreenShake() { UpdateSettings(s => s.Feedback.ScreenShake = !s.Feedback.ScreenShake); }
        public void ToggleHaptics() { UpdateSettings(s => s.Feedback.Haptics = !s.Feedback.Haptics); }
        public void ToggleMusic() { UpdateSettings(s => s.MusicEnabled = !s.MusicEnabled); }
        public void ToggleEffects() { UpdateSettings(s => s.EffectsEnabled = !s.EffectsEnabled); }
        public void IncreaseMusicVolume() { UpdateSettings(s => s.MusicVolume = Mathf.Clamp01(s.MusicVolume + 0.1f)); }
        public void DecreaseMusicVolume() { UpdateSettings(s => s.MusicVolume = Mathf.Clamp01(s.MusicVolume - 0.1f)); }
        public void IncreaseEffectsVolume() { UpdateSettings(s => s.EffectsVolume = Mathf.Clamp01(s.EffectsVolume + 0.1f)); }
        public void DecreaseEffectsVolume() { UpdateSettings(s => s.EffectsVolume = Mathf.Clamp01(s.EffectsVolume - 0.1f)); }

        public void ToggleNextDifficulty()
        {
            if (!IsReady) return;
            GameDifficulty current = _context.Difficulty.SelectedForNextGame;
            _context.Difficulty.SelectForNextGame(current == GameDifficulty.Normal ? GameDifficulty.Hard : GameDifficulty.Normal);
            RefreshSettingsView();
        }

        public void StartNewGame()
        {
            if (!IsReady) return;
            CancelAndResynchronize();
            _context.Sessions.StartNewGame(_context.Difficulty.SelectedForNextGame);
            HideAllOverlays();
            _state.ResetForSession(false);
            boardView.Synchronize(_context.Sessions.Session.Board);
            RefreshStableViews();
            RestoreInteractionIfPossible();
        }

        public void HandleBack()
        {
            if (_state.IsSettingsOpen) { CloseSettings(); return; }
            if (_state.IsRestartConfirmationOpen) { CloseRestartConfirmation(); return; }
            if (_state.IsGameOver) return;
            TogglePause();
        }

        private void CompleteTurn(TurnResult result)
        {
            _state.SetAnimating(false);
            boardView.Synchronize(_context.Sessions.Session.Board);
            RefreshStableViews();
            if (gameplayHint != null) gameplayHint.NotifyTurnCompleted();
            if (result.GameOver) ShowGameOver();
            else RestoreInteractionIfPossible();
        }

        private void ShowGameOver()
        {
            CancelPointer();
            _state.SetGameOver(true);
            _context.Sessions.SetInteractionEnabled(false);
            gameOverView.Show(_context.Sessions.Session);
        }

        private void HandleWaveStarted(MergeWave wave)
        {
            if (wave != null) feedbackController.OnMergeWave(wave, boardView);
        }

        private void OnDestroy()
        {
            if (animationCoordinator != null) animationCoordinator.WaveStarted -= HandleWaveStarted;
        }

        private void ShowDropPreview(int column)
        {
            if (!IsReady || column < 0 || column >= _context.Sessions.Session.Board.Columns) return;
            BoardPosition landing;
            bool valid = _context.Sessions.Session.Board.TryGetLandingPosition(column, out landing);
            if (!valid) landing = new BoardPosition(0, column);
            dropPreviewView.Show(boardView.Layout, landing, valid, _context.Sessions.Session.Current);
        }

        private bool CanSubmitInput()
        {
            return IsReady && _state.CanAcceptBoardInput && _context.Sessions.InteractionEnabled;
        }

        private void RefreshStableViews()
        {
            if (!IsReady) return;
            hudView.Show(_context.Sessions.Session);
            nextTileView.Show(_context.Sessions.Session.Current, _context.Sessions.Session.Next);
        }

        private void RefreshSettingsView()
        {
            if (!IsReady || settingsView == null) return;
            settingsView.SetFrameRate(_context.Settings.Current.TargetFrameRate);
            settingsView.SetDifficulty(_context.Difficulty.SelectedForNextGame);
            settingsView.SetStatus(_context.Settings.Current);
        }

        private void UpdateSettings(System.Action<UserSettings> mutation)
        {
            if (!IsReady) return;
            _context.Settings.Update(mutation);
            RefreshSettingsView();
        }

        private void RestoreInteractionIfPossible()
        {
            if (!IsReady) return;
            _context.Sessions.SetInteractionEnabled(_state.CanAcceptBoardInput && !_state.IsGameOver);
        }

        private void CancelAndResynchronize()
        {
            if (!IsReady) return;
            if (touchInput != null) touchInput.CancelPointer();
            animationCoordinator.CancelAndSynchronize(_context.Sessions.Session.Board);
            if (feedbackController != null) feedbackController.CancelEffects();
            hudView.CancelScoreAnimation(_context.Sessions.Session.Score);
            _state.SetAnimating(false);
            boardView.Synchronize(_context.Sessions.Session.Board);
            RefreshStableViews();
        }

        private void HideAllOverlays()
        {
            if (pauseView != null) pauseView.Hide();
            if (restartView != null) restartView.Hide();
            if (gameOverView != null) gameOverView.Hide();
            if (settingsView != null) settingsView.Hide();
        }

        private void OnApplicationPause(bool paused)
        {
            if (!IsReady || !paused) return;
            CancelAndResynchronize();
            Pause();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!IsReady || focused) return;
            CancelAndResynchronize();
            Pause();
        }
    }
}
