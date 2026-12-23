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
        [SerializeField] private StartMenuView startMenuView;
        [SerializeField] private ContinueGameView continueGameView;
        [SerializeField] private QuickHelpView quickHelpView;
        [SerializeField] private PauseView pauseView;
        [SerializeField] private RestartConfirmationView restartView;
        [SerializeField] private GameOverView gameOverView;
        [SerializeField] private SettingsView settingsView;

        public static bool SuppressStartMenuForTests { get; set; }

        private GameRuntimeContext _context;
        private readonly PresentationState _state = new PresentationState();
        private int _selectedColumn = 2;
        private int _pointerColumn = -1;
        private bool _pointerConsumed;
        private bool _pausedBeforeSettings;
        private bool _gameOverBeforeSettings;
        private bool _startMenuBeforeSettings;
        private bool _undoInProgress;
        private Application.GameSession _pendingResumableSession;
        private System.Numerics.BigInteger _displayedScore;
        private System.Numerics.BigInteger _liveRecordBaseline;
        private bool _announcedLiveNewRecord;
        private Coroutine _delayedRecordSfxRoutine;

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

        public void ConfigureMenuOverlays(
            StartMenuView startMenu,
            ContinueGameView continueModal,
            QuickHelpView quickHelp)
        {
            startMenuView = startMenu;
            continueGameView = continueModal;
            quickHelpView = quickHelp;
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
            if (startMenuView != null)
            {
                startMenuView.DifficultySelected -= HandleMenuDifficultySelected;
                startMenuView.DifficultySelected += HandleMenuDifficultySelected;
                startMenuView.DifficultyZoneTicked -= HandleMenuDifficultyZoneTicked;
                startMenuView.DifficultyZoneTicked += HandleMenuDifficultyZoneTicked;
            }
            _state.ResetForSession(context.Sessions.Session.IsGameOver);
            _displayedScore = context.Sessions.Session.Score;
            ResetLiveRecordTracking(context.Sessions.Session);
            _selectedColumn = Mathf.Clamp(_selectedColumn, 0, context.Sessions.Session.Board.Columns - 1);
            RefreshStableViews();
            if (gameplayHint != null) gameplayHint.ShowInitial();
            if (startMenuView != null && !SuppressStartMenuForTests)
            {
                OpenStartMenu(false);
                return;
            }
            context.Sessions.SetInteractionEnabled(!_state.IsGameOver);
            if (_state.IsGameOver) ShowGameOver();
        }

        public bool BeginPointer(Vector2 screenPoint, Camera eventCamera)
        {
            if (!CanSubmitInput()) return false;
            _pointerConsumed = false;
            _pointerColumn = boardView.GetColumnAtScreenPoint(screenPoint, eventCamera);
            if (_pointerColumn < 0) return false;
            bool columnChanged = _pointerColumn != _selectedColumn;
            _selectedColumn = _pointerColumn;
            if (columnChanged && gameplaySfx != null) gameplaySfx.PlayColumnSelect();
            if (gameplayHint != null) gameplayHint.NotifyInteraction();
            ShowDropPreview(_pointerColumn, true);
            return true;
        }

        public void UpdatePointer(Vector2 screenPoint, Camera eventCamera)
        {
            if (_pointerConsumed || !CanSubmitInput()) { CancelPointer(); return; }
            int column = boardView.GetColumnAtScreenPoint(screenPoint, eventCamera);
            if (column < 0) return;
            bool columnChanged = column != _selectedColumn;
            _pointerColumn = column;
            _selectedColumn = column;
            if (columnChanged && gameplaySfx != null) gameplaySfx.PlayColumnSelect();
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
            int nextColumn = (_selectedColumn + delta + columns) % columns;
            if (nextColumn != _selectedColumn && gameplaySfx != null) gameplaySfx.PlayColumnSelect();
            _selectedColumn = nextColumn;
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
            // Reference parity: keep the upcoming tile visible in Next until it physically launches on CompleteTurn.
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
            CancelDelayedRecordSfx();
            CancelPointer();
            animationCoordinator.CancelAndSynchronize(_context.Sessions.Session.Board);
            boardView.SetDesaturation(0f);
            if (feedbackController != null) feedbackController.CancelEffects();
            if (_context.Sessions.TryUndo())
            {
                if (gameOverView != null) gameOverView.Hide();
                boardView.SetDesaturation(0f);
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
            CancelDelayedRecordSfx();
            animationCoordinator.CancelAndSynchronize(_context.Sessions.Session.Board);
            _context.Sessions.SetInteractionEnabled(true);
            _context.Sessions.TryRestart();
            restartView.Hide();
            _state.ResetForSession(false);
            ResetLiveRecordTracking(_context.Sessions.Session);
            boardView.Synchronize(_context.Sessions.Session.Board);
            RefreshStableViews();
            if (gameplaySfx != null) gameplaySfx.PlayRestart();
            RestoreInteractionIfPossible();
        }

        public void TogglePause()
        {
            if (!IsReady || _state.IsAnimating || _state.IsSettingsOpen) return;
            ReturnToMenuFromGameplay();
        }

        public void Pause()
        {
            // Pause menu removed by design: keep gameplay seamless and return directly to Start Menu via Back/<.
            if (pauseView != null) pauseView.Hide();
            _state.SetPaused(false);
        }

        public void Resume()
        {
            if (!IsReady || !_state.IsPaused) return;
            pauseView.Hide();
            _state.SetPaused(false);
            if (uiSfx != null) uiSfx.PlayClose();
            RestoreInteractionIfPossible();
        }

        public void OpenStartMenu(bool saveCurrentImmediately = true)
        {
            if (!IsReady || startMenuView == null) return;
            CancelDelayedRecordSfx();
            CancelPointer();
            animationCoordinator.CancelAndSynchronize(_context.Sessions.Session.Board);
            boardView.SetDesaturation(0f);
            if (feedbackController != null) feedbackController.CancelEffects();
            if (saveCurrentImmediately)
            {
                _context.Saves.SaveNow();
            }

            _pendingResumableSession = null;
            HideAllOverlays();
            _state.ResetForSession(false);
            _state.SetStartMenu(true);
            _context.Sessions.SetInteractionEnabled(false);
            if (dropPreviewView != null) dropPreviewView.Hide();

            GameDifficulty selected = _context.Difficulty.SelectedForNextGame;
            PreviewDifficultyBoardOnMenu(selected);
            startMenuView.ShowForDifficulty(selected);
        }

        public void ReturnToMenuFromGameplay()
        {
            if (!IsReady) return;
            if (startMenuView == null)
            {
                TogglePause();
                return;
            }

            if (uiSfx != null) uiSfx.PlayClose();
            OpenStartMenu(true);
        }

        public void SelectMenuDifficulty(GameDifficulty difficulty)
        {
            if (!IsReady) return;
            _context.Difficulty.SelectForNextGame(difficulty);
            PreviewDifficultyBoardOnMenu(difficulty);
            if (startMenuView != null && startMenuView.IsOpen && startMenuView.SelectedDifficulty != difficulty)
                startMenuView.SetDifficultyImmediate(difficulty);
            if (uiSfx != null) uiSfx.PlayOptionChanged();
        }

        public void RequestPlayFromMenu()
        {
            if (!IsReady) return;
            GameDifficulty selected = _context.Difficulty.SelectedForNextGame;
            Application.GameSession resumable;
            if (continueGameView != null && _context.Sessions.HasResumableGame(selected, out resumable))
            {
                _pendingResumableSession = resumable;
                if (startMenuView != null) startMenuView.Hide();
                _state.SetStartMenu(false);
                _state.SetContinuePrompt(true);
                _context.Sessions.SetInteractionEnabled(false);
                boardView.Synchronize(resumable.Board);
                hudView.Show(resumable);
                nextTileView.Show(resumable.Current, resumable.Next);
                if (dropPreviewView != null) dropPreviewView.Hide();
                continueGameView.Show();
                if (uiSfx != null) uiSfx.PlayOpen();
                return;
            }

            if (startMenuView != null) startMenuView.Hide();
            _context.Sessions.StartNewGame(selected);
            _context.Saves.SaveNow();
            EnterGameplayFromMenu();
            if (uiSfx != null) uiSfx.PlayConfirm();
        }

        public void ConfirmContinueSavedGame()
        {
            if (!IsReady || !_state.IsContinuePromptOpen) return;
            Application.GameSession resumable = _pendingResumableSession;
            _pendingResumableSession = null;
            if (continueGameView != null) continueGameView.Hide();
            if (resumable != null)
            {
                _context.Sessions.AdoptSession(resumable);
            }
            EnterGameplayFromMenu();
            if (uiSfx != null) uiSfx.PlayConfirm();
        }

        public void ConfirmRestartFromContinueModal()
        {
            if (!IsReady || !_state.IsContinuePromptOpen) return;
            GameDifficulty selected = _context.Difficulty.SelectedForNextGame;
            _pendingResumableSession = null;
            if (continueGameView != null) continueGameView.Hide();
            _context.Sessions.StartNewGame(selected);
            _context.Saves.SaveNow();
            EnterGameplayFromMenu();
            if (gameplaySfx != null) gameplaySfx.PlayRestart();
        }

        public void OpenQuickHelp()
        {
            if (!IsReady || quickHelpView == null || _state.IsQuickHelpOpen) return;
            _state.SetQuickHelp(true);
            quickHelpView.Show();
            if (uiSfx != null) uiSfx.PlayOpen();
        }

        public void CloseQuickHelp()
        {
            if (!_state.IsQuickHelpOpen || quickHelpView == null) return;
            quickHelpView.Hide();
            _state.SetQuickHelp(false);
            if (uiSfx != null) uiSfx.PlayClose();
        }

        public void OpenSettings()
        {
            if (!IsReady || _state.IsAnimating || _state.IsGameOver || _state.IsSettingsOpen) return;
            CancelPointer();
            _pausedBeforeSettings = _state.IsPaused;
            _gameOverBeforeSettings = _state.IsGameOver;
            _startMenuBeforeSettings = _state.IsStartMenuOpen;
            if (_pausedBeforeSettings && pauseView != null) pauseView.Hide();
            if (_gameOverBeforeSettings && gameOverView != null) gameOverView.Hide();
            // Keep startMenuView visible underneath SettingsOverlay so the gameplay board never leaks through.
            _state.SetSettings(true);
            _context.Sessions.SetInteractionEnabled(false);
            RefreshSettingsView();
            if (settingsView != null)
            {
                settingsView.transform.SetAsLastSibling();
                settingsView.Show();
            }
            if (uiSfx != null) uiSfx.PlayOpen();
        }

        public void CloseSettings()
        {
            if (!_state.IsSettingsOpen) return;
            settingsView.Hide();
            _state.SetSettings(false);
            if (uiSfx != null) uiSfx.PlayClose();
            if (_startMenuBeforeSettings && startMenuView != null)
            {
                _startMenuBeforeSettings = false;
                _state.SetStartMenu(true);
                if (!startMenuView.IsOpen)
                    startMenuView.ShowForDifficulty(_context.Difficulty.SelectedForNextGame);
                else
                    startMenuView.SetDifficultyImmediate(_context.Difficulty.SelectedForNextGame);
                _context.Sessions.SetInteractionEnabled(false);
                return;
            }
            if (_pausedBeforeSettings && pauseView != null) pauseView.Show();
            if (_gameOverBeforeSettings && gameOverView != null) gameOverView.Show(_context.Sessions.Session);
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
        public void ToggleHaptics()
        {
            UpdateSettings(s => s.Feedback.Haptics = !s.Feedback.Haptics, true);
            if (IsReady && _context.Settings.Current.Feedback.Haptics && feedbackController != null)
                feedbackController.PlayHapticSelection();
        }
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
        public void IncreaseMusicVolume() { UpdateSettings(s => s.MusicVolume = StepVolume(s.MusicVolume, 0.1f), true); }
        public void DecreaseMusicVolume() { UpdateSettings(s => s.MusicVolume = StepVolume(s.MusicVolume, -0.1f), true); }
        public void IncreaseEffectsVolume() { UpdateSettings(s => s.EffectsVolume = StepVolume(s.EffectsVolume, 0.1f), true); }
        public void DecreaseEffectsVolume() { UpdateSettings(s => s.EffectsVolume = StepVolume(s.EffectsVolume, -0.1f), true); }

        public void ToggleNextDifficulty()
        {
            if (!IsReady) return;
            GameDifficulty current = _context.Difficulty.SelectedForNextGame;
            GameDifficulty next = current == GameDifficulty.Easy
                ? GameDifficulty.Normal
                : (current == GameDifficulty.Normal ? GameDifficulty.Hard : GameDifficulty.Easy);
            _context.Difficulty.SelectForNextGame(next);
            if (_startMenuBeforeSettings && startMenuView != null)
            {
                startMenuView.SetDifficultyImmediate(next);
                PreviewDifficultyBoardOnMenu(next);
            }
            if (uiSfx != null) uiSfx.PlayOptionChanged();
            RefreshSettingsView();
        }

        public void StartNewGame()
        {
            if (!IsReady) return;
            CancelDelayedRecordSfx();
            CancelAndResynchronize();
            GameDifficulty activeDifficulty = _context.Sessions.Session != null
                ? _context.Sessions.Session.Rules.Difficulty
                : _context.Difficulty.SelectedForNextGame;
            _context.Sessions.StartNewGame(activeDifficulty);
            _context.Saves.SaveNow();
            HideAllOverlays();
            _state.ResetForSession(false);
            ResetLiveRecordTracking(_context.Sessions.Session);
            boardView.Synchronize(_context.Sessions.Session.Board);
            RefreshStableViews();
            if (uiSfx != null) uiSfx.PlayConfirm();
            RestoreInteractionIfPossible();
        }

        public void HandleBack()
        {
            if (_state.IsQuickHelpOpen) { CloseQuickHelp(); return; }
            if (_state.IsSettingsOpen) { CloseSettings(); return; }
            if (_state.IsContinuePromptOpen) { OpenStartMenu(false); return; }
            if (_state.IsRestartConfirmationOpen) { CloseRestartConfirmation(); return; }
            if (_state.IsStartMenuOpen) return;
            if (_state.IsGameOver) { ReturnToMenuFromGameplay(); return; }
            if (startMenuView != null) { ReturnToMenuFromGameplay(); return; }
            TogglePause();
        }

        private void CompleteTurn(TurnResult result)
        {
            _state.SetAnimating(false);
            _displayedScore = _context.Sessions.Session.Score;
            boardView.Synchronize(_context.Sessions.Session.Board);
            hudView.Show(_context.Sessions.Session);
            if (!result.GameOver && dropPreviewView != null && nextTileView != null && nextTileView.TileRect != null)
            {
                ShowDropPreview(_selectedColumn, false);
                dropPreviewView.PlayFlightFrom(nextTileView.TileRect);
                nextTileView.ShowAfterDeparture(_context.Sessions.Session.Current, _context.Sessions.Session.Next);
            }
            else
            {
                RefreshStableViews();
            }
            if (gameplayHint != null) gameplayHint.NotifyTurnCompleted();
            if (result.GameOver) ShowGameOver();
            else RestoreInteractionIfPossible();
        }

        private void ShowGameOver()
        {
            CancelDelayedRecordSfx();
            _state.SetGameOver(true);
            CancelPointer();
            _context.Sessions.SetInteractionEnabled(false);
            bool animateSequence = UnityEngine.Application.isPlaying && !SuppressStartMenuForTests;
            if (animateSequence)
                gameOverView.PlaySequence(_context.Sessions.Session, boardView);
            else
                gameOverView.Show(_context.Sessions.Session);
            if (gameplaySfx != null)
            {
                gameplaySfx.PlayGameOver();
                bool isNewRecord =
                    _context.Sessions.Session.Score > System.Numerics.BigInteger.Zero &&
                    (_context.Sessions.Session.Score == _context.Sessions.Session.Records.GlobalScore ||
                     _context.Sessions.Session.Score == _context.Sessions.Session.Records.WeeklyScore ||
                     _context.Sessions.Session.Score == _context.Sessions.Session.Records.DailyScore);
                if (isNewRecord)
                {
                    if (animateSequence)
                    {
                        float crownDelay = GameOverView.Phase1DesaturateDuration +
                            GameOverView.Phase2CardFadeDuration +
                            GameOverView.Phase3PillStaggerStep * 2.5f;
                        _delayedRecordSfxRoutine = StartCoroutine(PlayDelayedNewRecordSfx(crownDelay));
                    }
                    else
                    {
                        gameplaySfx.PlayNewRecord();
                    }
                }
            }
        }

        private IEnumerator PlayDelayedNewRecordSfx(float delaySeconds)
        {
            float elapsed = 0f;
            while (elapsed < delaySeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            _delayedRecordSfxRoutine = null;
            if (_state.IsGameOver && gameplaySfx != null)
                gameplaySfx.PlayNewRecord();
        }

        private void CancelDelayedRecordSfx()
        {
            if (_delayedRecordSfxRoutine != null)
            {
                StopCoroutine(_delayedRecordSfxRoutine);
                _delayedRecordSfxRoutine = null;
            }
        }

        private void ResetLiveRecordTracking(Application.GameSession session)
        {
            _announcedLiveNewRecord = false;
            if (session == null || session.Records == null)
            {
                _liveRecordBaseline = System.Numerics.BigInteger.Zero;
                return;
            }
            _liveRecordBaseline = session.Records.GlobalScore;
            if (_liveRecordBaseline > System.Numerics.BigInteger.Zero && session.Score >= _liveRecordBaseline)
                _announcedLiveNewRecord = true;
        }

        private static float StepVolume(float current, float delta)
        {
            return Mathf.Round(Mathf.Clamp01(current + delta) * 10f) * 0.1f;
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
            if (gameplaySfx != null)
            {
                gameplaySfx.PlayMergeImpact(wave);
                if (!_announcedLiveNewRecord &&
                    _liveRecordBaseline > System.Numerics.BigInteger.Zero &&
                    _displayedScore > _liveRecordBaseline)
                {
                    _announcedLiveNewRecord = true;
                    gameplaySfx.PlayNewRecord();
                }
            }
        }

        private void OnDestroy()
        {
            CancelDelayedRecordSfx();
            if (startMenuView != null)
            {
                startMenuView.DifficultySelected -= HandleMenuDifficultySelected;
                startMenuView.DifficultyZoneTicked -= HandleMenuDifficultyZoneTicked;
            }
            if (animationCoordinator == null) return;
            animationCoordinator.LandingReached -= HandleLandingReached;
            animationCoordinator.LandingImpacted -= HandleLandingImpacted;
            animationCoordinator.MergeImpacted -= HandleMergeImpacted;
        }

        private void HandleMenuDifficultySelected(GameDifficulty difficulty)
        {
            SelectMenuDifficulty(difficulty);
        }

        private void HandleMenuDifficultyZoneTicked()
        {
            if (uiSfx != null) uiSfx.PlayPress();
        }

        private void PreviewDifficultyBoardOnMenu(GameDifficulty difficulty)
        {
            if (!IsReady) return;
            GameLoadResult peek = _context.Sessions.PeekDifficultySlot(difficulty);
            if (peek.Success && peek.Session != null)
            {
                boardView.Synchronize(peek.Session.Board);
                hudView.Show(peek.Session);
                nextTileView.Show(peek.Session.Current, peek.Session.Next);
            }
            else
            {
                boardView.Synchronize(new BoardState());
            }
        }

        private void EnterGameplayFromMenu()
        {
            CancelDelayedRecordSfx();
            HideAllOverlays();
            _state.ResetForSession(_context.Sessions.Session.IsGameOver);
            ResetLiveRecordTracking(_context.Sessions.Session);
            boardView.Synchronize(_context.Sessions.Session.Board);
            RefreshStableViews();
            if (_state.IsGameOver) ShowGameOver();
            else RestoreInteractionIfPossible();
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
                !_state.IsStartMenuOpen &&
                !_state.IsContinuePromptOpen &&
                !_state.IsQuickHelpOpen &&
                !_state.IsPaused &&
                !_state.IsSettingsOpen &&
                !_state.IsRestartConfirmationOpen &&
                _context.Sessions.Session.CanUndo;
        }

        private bool CanShowActiveTile()
        {
            return IsReady &&
                !_state.IsAnimating &&
                !_state.IsGameOver &&
                !_state.IsStartMenuOpen &&
                !_state.IsContinuePromptOpen &&
                !_state.IsQuickHelpOpen;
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
            if (startMenuView != null) startMenuView.Hide();
            if (continueGameView != null) continueGameView.Hide();
            if (quickHelpView != null) quickHelpView.Hide();
            if (pauseView != null) pauseView.Hide();
            if (restartView != null) restartView.Hide();
            if (gameOverView != null) gameOverView.Hide();
            if (settingsView != null) settingsView.Hide();
        }

        private void OnApplicationPause(bool paused)
        {
            if (!IsReady || !paused) return;
            _context.Saves.FlushPending();
            if (_state.IsStartMenuOpen || _state.IsContinuePromptOpen || _state.IsQuickHelpOpen || _state.IsGameOver) return;
            if (_state.IsAnimating) CancelAndResynchronize();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!IsReady || focused) return;
            _context.Saves.FlushPending();
            if (_state.IsStartMenuOpen || _state.IsContinuePromptOpen || _state.IsQuickHelpOpen || _state.IsGameOver) return;
            if (_state.IsAnimating) CancelAndResynchronize();
        }
    }
}
