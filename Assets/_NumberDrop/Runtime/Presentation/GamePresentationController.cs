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
        [Header("Audio")]
        [SerializeField] private AudioService audioService;
        [SerializeField] private GameplaySfxController gameplaySfx;
        [SerializeField] private UiSfxController uiSfx;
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
        private bool _undoInProgress;
        private System.Numerics.BigInteger _displayedScore;

        public PresentationState State { get { return _state; } }
        public GameRuntimeContext Context { get { return _context; } }
        public int SelectedColumn { get { return _selectedColumn; } }
        public bool IsReady { get { return _context != null; } }
        public float LastReleaseY { get; private set; }
        public float LastDropStartY { get; private set; }
        public float LastDropStartDifference { get { return Mathf.Abs(LastReleaseY - LastDropStartY); } }
        public string LastNextTransition { get; private set; }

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

        public void ConfigureAudio(
            AudioService service,
            GameplaySfxController gameplay,
            UiSfxController ui)
        {
            audioService = service;
            gameplaySfx = gameplay;
            uiSfx = ui;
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
            animationCoordinator.LandingReached -= HandleLandingReached;
            animationCoordinator.LandingReached += HandleLandingReached;
            animationCoordinator.LandingImpacted -= HandleLandingImpacted;
            animationCoordinator.LandingImpacted += HandleLandingImpacted;
            animationCoordinator.MergeImpacted -= HandleMergeImpacted;
            animationCoordinator.MergeImpacted += HandleMergeImpacted;
            feedbackController.Configure(
                feedbackController.GetComponent<ScreenShakeController>(),
                context.Config.Animation,
                context.Settings);
            if (audioService != null) audioService.BindSettings(context.Settings);
            _state.ResetForSession(context.Sessions.Session.IsGameOver);
            _displayedScore = context.Sessions.Session.Score;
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
            _selectedColumn = _pointerColumn;
            if (gameplayHint != null) gameplayHint.NotifyInteraction();
            ShowDropPreview(_pointerColumn, true);
            return true;
        }

        public void UpdatePointer(Vector2 screenPoint, Camera eventCamera)
        {
            if (_pointerConsumed || !CanSubmitInput()) { CancelPointer(); return; }
            int column = boardView.GetColumnAtScreenPoint(screenPoint, eventCamera);
            if (column < 0) return;
            _pointerColumn = column;
            _selectedColumn = column;
            ShowDropPreview(_pointerColumn, true);
        }

        public void EndPointer(Vector2 screenPoint, Camera eventCamera)
        {
            if (_pointerConsumed) return;
            _pointerConsumed = true;
            int column = boardView.GetColumnAtScreenPoint(screenPoint, eventCamera);
            _pointerColumn = -1;
            if (column >= 0) SubmitDrop(column);
            else ShowDropPreview(_selectedColumn, false);
        }

        public void CancelPointer()
        {
            _pointerConsumed = true;
            _pointerColumn = -1;
            if (dropPreviewView == null) return;
            if (CanShowActiveTile()) ShowDropPreview(_selectedColumn, false);
            else dropPreviewView.Hide();
        }

        public void MoveKeyboardSelection(int delta)
        {
            if (!CanSubmitInput()) return;
            int columns = _context.Sessions.Session.Board.Columns;
            _selectedColumn = (_selectedColumn + delta + columns) % columns;
            ShowDropPreview(_selectedColumn, true);
        }

        public void ConfirmKeyboardDrop()
        {
            if (!CanSubmitInput()) return;
            SubmitDrop(_selectedColumn);
        }

        public bool SubmitDrop(int column)
        {
            if (!CanSubmitInput()) return false;
            if (dropPreviewView == null || !dropPreviewView.IsVisible)
                ShowDropPreview(column, true);
            Vector2 dropStart = boardView.ConvertCenterToAnimatedLayer(dropPreviewView.RectTransform);
            float dropStartScale = boardView.ConvertScaleToAnimatedLayer(dropPreviewView.RectTransform);
            TileValue previousNext = _context.Sessions.Session.Next;
            LastReleaseY = dropStart.y;
            TurnResult result;
            if (!_context.Sessions.TryDrop(column, out result))
            {
                ShowDropPreview(column, true);
                dropPreviewView.PlayInvalidFeedback();
                if (gameplaySfx != null) gameplaySfx.PlayInvalid();
                return false;
            }

            LastNextTransition = TileValueFormatter.Format(previousNext.Number) + " -> " +
                TileValueFormatter.Format(_context.Sessions.Session.Next.Number);
            _state.SetAnimating(true);
            _context.Sessions.SetInteractionEnabled(false);
            hudView.Show(_context.Sessions.Session);
            _displayedScore = _context.Sessions.Session.Score - result.ScoreGained;
            hudView.CancelScoreAnimation(_displayedScore);
            nextTileView.Show(_context.Sessions.Session.Current, _context.Sessions.Session.Next);
            if (gameplaySfx != null) gameplaySfx.PlayDropStart();
            bool started = animationCoordinator.Play(
                result,
                dropStart,
                dropStartScale,
                () => CompleteTurn(result));
            LastDropStartY = animationCoordinator.LastDropStartY;
            dropPreviewView.Hide();
            if (!started)
            {
                animationCoordinator.CancelAndSynchronize(_context.Sessions.Session.Board);
                CompleteTurn(result);
            }
            return true;
        }

        public void RequestUndo()
        {
            if (!CanRequestUndo() || _undoInProgress) return;
            StartCoroutine(UndoRoutine());
        }

        private IEnumerator UndoRoutine()
        {
            _undoInProgress = true;
            CancelPointer();
            animationCoordinator.CancelAndSynchronize(_context.Sessions.Session.Board);
            if (feedbackController != null) feedbackController.CancelEffects();
            if (_context.Sessions.TryUndo())
            {
                if (gameOverView != null) gameOverView.Hide();
                boardView.Synchronize(_context.Sessions.Session.Board);
                _state.ResetForSession(_context.Sessions.Session.IsGameOver);
                RefreshStableViews();
                if (gameplaySfx != null) gameplaySfx.PlayUndo();
                RestoreInteractionIfPossible();
            }
            yield return null;
            _undoInProgress = false;
        }

        public void OpenRestartConfirmation()
        {
            if (!IsReady || _state.IsAnimating || _state.IsGameOver) return;
            CancelPointer();
            _state.SetRestartConfirmation(true);
            _context.Sessions.SetInteractionEnabled(false);
            restartView.Show();
            if (uiSfx != null) uiSfx.PlayOpen();
        }

        public void CloseRestartConfirmation()
        {
            if (!_state.IsRestartConfirmationOpen) return;
            restartView.Hide();
            _state.SetRestartConfirmation(false);
            if (uiSfx != null) uiSfx.PlayCancel();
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
            if (gameplaySfx != null) gameplaySfx.PlayRestart();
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
            if (uiSfx != null) uiSfx.PlayOpen();
        }

        public void Resume()
        {
            if (!IsReady || !_state.IsPaused) return;
            pauseView.Hide();
            _state.SetPaused(false);
            if (uiSfx != null) uiSfx.PlayClose();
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
            if (uiSfx != null) uiSfx.PlayOpen();
        }

        public void CloseSettings()
        {
            if (!_state.IsSettingsOpen) return;
            settingsView.Hide();
            _state.SetSettings(false);
            if (uiSfx != null) uiSfx.PlayClose();
            if (_pausedBeforeSettings) pauseView.Show();
            if (_gameOverBeforeSettings) gameOverView.Show(_context.Sessions.Session);
            RestoreInteractionIfPossible();
        }

        public void ToggleFrameRate()
        {
            if (!IsReady) return;
            int target = _context.Settings.Current.TargetFrameRate == 60 ? 30 : 60;
            if (_context.Settings.Update(settings => settings.TargetFrameRate = target)) _context.FrameRate.Apply(target);
            if (uiSfx != null) uiSfx.PlayOptionChanged();
            RefreshSettingsView();
        }

        public void ToggleScreenShake() { UpdateSettings(s => s.Feedback.ScreenShake = !s.Feedback.ScreenShake, true); }
        public void ToggleHaptics() { UpdateSettings(s => s.Feedback.Haptics = !s.Feedback.Haptics, true); }
        public void ToggleMusic() { UpdateSettings(s => s.MusicEnabled = !s.MusicEnabled, true); }
        public void ToggleEffects()
        {
            if (!IsReady) return;
            bool enabling = !_context.Settings.Current.EffectsEnabled;
            if (!enabling && uiSfx != null) uiSfx.PlayOptionChanged();
            _context.Settings.Update(s => s.EffectsEnabled = !s.EffectsEnabled);
            if (enabling && uiSfx != null) uiSfx.PlayOptionChanged();
            RefreshSettingsView();
        }
        public void IncreaseMusicVolume() { UpdateSettings(s => s.MusicVolume = Mathf.Clamp01(s.MusicVolume + 0.1f), true); }
        public void DecreaseMusicVolume() { UpdateSettings(s => s.MusicVolume = Mathf.Clamp01(s.MusicVolume - 0.1f), true); }
        public void IncreaseEffectsVolume() { UpdateSettings(s => s.EffectsVolume = Mathf.Clamp01(s.EffectsVolume + 0.1f), true); }
        public void DecreaseEffectsVolume() { UpdateSettings(s => s.EffectsVolume = Mathf.Clamp01(s.EffectsVolume - 0.1f), true); }

        public void ToggleNextDifficulty()
        {
            if (!IsReady) return;
            GameDifficulty current = _context.Difficulty.SelectedForNextGame;
            _context.Difficulty.SelectForNextGame(current == GameDifficulty.Normal ? GameDifficulty.Hard : GameDifficulty.Normal);
            if (uiSfx != null) uiSfx.PlayOptionChanged();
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
            if (uiSfx != null) uiSfx.PlayConfirm();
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
            _displayedScore = _context.Sessions.Session.Score;
            boardView.Synchronize(_context.Sessions.Session.Board);
            RefreshStableViews();
            if (!result.GameOver && dropPreviewView != null && nextTileView != null && nextTileView.TileRect != null)
                dropPreviewView.PlayFlightFrom(nextTileView.TileRect);
            if (gameplayHint != null) gameplayHint.NotifyTurnCompleted();
            if (result.GameOver) ShowGameOver();
            else RestoreInteractionIfPossible();
        }

        private void ShowGameOver()
        {
            _state.SetGameOver(true);
            CancelPointer();
            _context.Sessions.SetInteractionEnabled(false);
            gameOverView.Show(_context.Sessions.Session);
            if (gameplaySfx != null)
            {
                gameplaySfx.PlayGameOver();
                if (_context.Sessions.Session.Score > System.Numerics.BigInteger.Zero &&
                    (_context.Sessions.Session.Score == _context.Sessions.Session.Records.GlobalScore ||
                     _context.Sessions.Session.Score == _context.Sessions.Session.Records.WeeklyScore))
                    gameplaySfx.PlayNewRecord();
            }
        }

        private void HandleLandingReached()
        {
            if (gameplaySfx != null) gameplaySfx.PlayLanding();
        }

        private void HandleLandingImpacted(BoardPosition position, Color color)
        {
            if (feedbackController != null) feedbackController.OnLanding(position, color, boardView);
        }

        private void HandleMergeImpacted(MergeWave wave)
        {
            if (wave == null) return;
            System.Numerics.BigInteger scoreBefore = _displayedScore;
            _displayedScore += wave.Score;
            hudView.AnimateScore(scoreBefore, _displayedScore, 0.12f);
            feedbackController.OnMergeWave(wave, boardView);
            if (gameplaySfx != null) gameplaySfx.PlayMergeImpact(wave);
        }

        private void OnDestroy()
        {
            if (animationCoordinator == null) return;
            animationCoordinator.LandingReached -= HandleLandingReached;
            animationCoordinator.LandingImpacted -= HandleLandingImpacted;
            animationCoordinator.MergeImpacted -= HandleMergeImpacted;
        }

        private void ShowDropPreview(int column, bool showLandingGuide)
        {
            if (!IsReady || column < 0 || column >= _context.Sessions.Session.Board.Columns) return;
            BoardPosition landing;
            bool isOverflow;
            bool valid = _context.Sessions.Session.Board.TryGetDropTarget(
                column,
                _context.Sessions.Session.Current,
                out landing,
                out isOverflow);
            if (!valid) landing = new BoardPosition(0, column);
            dropPreviewView.Show(
                boardView.Layout,
                landing,
                valid,
                _context.Sessions.Session.Current,
                showLandingGuide);
        }

        private bool CanSubmitInput()
        {
            return IsReady && _state.CanAcceptBoardInput && _context.Sessions.InteractionEnabled;
        }

        private bool CanRequestUndo()
        {
            return IsReady &&
                !_state.IsAnimating &&
                !_state.IsPaused &&
                !_state.IsSettingsOpen &&
                !_state.IsRestartConfirmationOpen &&
                _context.Sessions.Session.CanUndo;
        }

        private bool CanShowActiveTile()
        {
            return IsReady && !_state.IsAnimating && !_state.IsGameOver;
        }

        private void RefreshStableViews()
        {
            if (!IsReady) return;
            _displayedScore = _context.Sessions.Session.Score;
            hudView.Show(_context.Sessions.Session);
            nextTileView.Show(_context.Sessions.Session.Current, _context.Sessions.Session.Next);
            if (gameOverView != null)
                gameOverView.SetUndoAvailable(_context.Sessions.Session.CanUndo);
            if (CanShowActiveTile()) ShowDropPreview(_selectedColumn, false);
            else if (dropPreviewView != null) dropPreviewView.Hide();
        }

        private void RefreshSettingsView()
        {
            if (!IsReady || settingsView == null) return;
            settingsView.SetFrameRate(_context.Settings.Current.TargetFrameRate);
            settingsView.SetDifficulty(_context.Difficulty.SelectedForNextGame);
            settingsView.SetStatus(_context.Settings.Current);
        }

        private void UpdateSettings(System.Action<UserSettings> mutation, bool playSound)
        {
            if (!IsReady) return;
            _context.Settings.Update(mutation);
            if (playSound && uiSfx != null) uiSfx.PlayOptionChanged();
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
            _context.Saves.FlushPending();
            CancelAndResynchronize();
            Pause();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!IsReady || focused) return;
            _context.Saves.FlushPending();
            CancelAndResynchronize();
            Pause();
        }
    }
}
