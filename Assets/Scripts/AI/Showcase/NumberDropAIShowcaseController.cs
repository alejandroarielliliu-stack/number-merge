using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using NumberDrop.Domain;
using NumberDrop.Presentation;
using TMPro;
using Unity.InferenceEngine;
using UnityEngine;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

namespace NumberDrop.AI.Showcase
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public sealed class NumberDropAIShowcaseController : MonoBehaviour
    {
        [Header("Existing game presentation")]
        [SerializeField] private BoardView boardView;
        [SerializeField] private AnimationCoordinator animationCoordinator;
        [SerializeField] private NextTileView nextTileView;
        [SerializeField] private DropPreviewView dropPreviewView;
        [SerializeField] private HudView hudView;
        [SerializeField] private FeedbackController feedbackController;
        [SerializeField] private GameplaySfxController gameplaySfx;
        [SerializeField] private GameOverView gameOverView;

        [Header("Versioned PPO models")]
        [SerializeField] private ModelAsset ppo10M;
        [SerializeField] private ModelAsset ppo8M;

        [Header("Showcase controls")]
        [SerializeField] private TMP_InputField seedInput;
        [SerializeField] private Button startButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button singleStepButton;
        [SerializeField] private Button speed1Button;
        [SerializeField] private Button speed2Button;
        [SerializeField] private Button speed5Button;
        [SerializeField] private Button instantButton;
        [SerializeField] private Button policyButton;
        [SerializeField] private Button diagnosticButton;
        [SerializeField] private TMP_Text policyLabel;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private TMP_Text diagnosticLabel;
        [SerializeField] private CanvasGroup diagnosticPanel;

        private readonly NumberDropHeuristicPolicy _heuristic =
            new NumberDropHeuristicPolicy();
        private readonly NumberDropAdvancedHeuristicPolicy _advancedHeuristic =
            new NumberDropAdvancedHeuristicPolicy();
        private readonly NumberDropRandomPolicy _random =
            new NumberDropRandomPolicy();
        private readonly NumberDropSentisPolicy _ppo =
            new NumberDropSentisPolicy();
        private NumberDropSimulation _simulation;
        private NumberDropTurnTraceCsvWriter _traceWriter;
        private Coroutine _decisionCoroutine;
        private Coroutine _visualCompletionCoroutine;
        private NumberDropSimulationState _pendingBefore;
        private bool[] _pendingValid;
        private NumberDropCounterfactualAnalysis _pendingAnalysis;
        private NumberDropPolicyDecision _pendingDecision;
        private bool _running;
        private bool _paused;
        private bool _singleStep;
        private bool _turnInFlight;
        private bool _instantMode;
        private bool _diagnosticVisible = true;
        private float _playbackSpeed = 1f;
        private ulong _currentSeed = 100000UL;
        private double _cumulativeReward;
        private int _lastAction = -1;
        private int _lastMirroredAction = -1;
        private string _tracePath;
        private ModelAsset _loadedModel;
        private NumberDropShowcasePolicyKind _policyKind =
            NumberDropShowcasePolicyKind.Ppo10M;

        private bool _automatic;
        private bool _quitAfterAutomatic;
        private readonly List<ulong> _automaticSeeds = new List<ulong>();
        private int _automaticSeedIndex;
        private int _completedGames;
        private int _mirrorProbesPerGame;
        private int _mirrorProbeBudget;
        private string _automaticOutput;

        public bool IsRunning { get { return _running; } }
        public bool IsPaused { get { return _paused; } }
        public bool IsTurnInFlight { get { return _turnInFlight; } }
        public bool InstantMode { get { return _instantMode; } }
        public ulong CurrentSeed { get { return _currentSeed; } }
        public int CurrentTurn
        {
            get { return _simulation == null ? 0 : _simulation.Turns; }
        }
        public int LastAction { get { return _lastAction; } }
        public int CompletedGames { get { return _completedGames; } }
        public string TracePath { get { return _tracePath; } }
        public NumberDropShowcasePolicyKind PolicyKind { get { return _policyKind; } }

        public void Configure(
            BoardView board,
            AnimationCoordinator animations,
            NextTileView next,
            DropPreviewView preview,
            HudView hud,
            FeedbackController feedback,
            GameplaySfxController sfx,
            GameOverView gameOver,
            ModelAsset model10M,
            ModelAsset model8M)
        {
            boardView = board;
            animationCoordinator = animations;
            nextTileView = next;
            dropPreviewView = preview;
            hudView = hud;
            feedbackController = feedback;
            gameplaySfx = sfx;
            gameOverView = gameOver;
            ppo10M = model10M;
            ppo8M = model8M;
        }

        public void ConfigureUi(
            TMP_InputField seed,
            Button start,
            Button restart,
            Button pause,
            Button resume,
            Button singleStep,
            Button speed1,
            Button speed2,
            Button speed5,
            Button instant,
            Button policy,
            Button diagnostic,
            TMP_Text policyText,
            TMP_Text status,
            TMP_Text diagnostics,
            CanvasGroup diagnosticsPanel)
        {
            seedInput = seed;
            startButton = start;
            restartButton = restart;
            pauseButton = pause;
            resumeButton = resume;
            singleStepButton = singleStep;
            speed1Button = speed1;
            speed2Button = speed2;
            speed5Button = speed5;
            instantButton = instant;
            policyButton = policy;
            diagnosticButton = diagnostic;
            policyLabel = policyText;
            statusLabel = status;
            diagnosticLabel = diagnostics;
            diagnosticPanel = diagnosticsPanel;
        }

        private IEnumerator Start()
        {
            string[] startupArguments = Environment.GetCommandLineArgs();
            _automatic = HasFlag(
                startupArguments,
                "--numberdrop-showcase-auto");
            Exception initializationError = null;
            try
            {
                ValidateReferences();
                BindControls();
                animationCoordinator.LandingReached += HandleLanding;
                animationCoordinator.MergeImpacted += HandleMerge;
                SetPlaybackSpeed(1f);
                ParseCommandLine();
                RefreshControlLabels();
                ApplyDiagnosticVisibility();
            }
            catch (Exception exception)
            {
                initializationError = exception;
            }

            if (initializationError != null)
            {
                HandleFatalError(initializationError);
                yield break;
            }

            yield return null;
            try
            {
                boardView.RefreshLayout(true);
                if (_automatic)
                {
                    StartAutomaticGame();
                    OpenTraceWriter(_automaticOutput, true);
                }
                else
                {
                    SetStatus("Introduce una semilla y pulsa INICIAR.");
                    UpdateDiagnostic(null, null, null);
                }
            }
            catch (Exception exception)
            {
                HandleFatalError(exception);
            }
        }

        public void StartFromInput()
        {
            ulong seed;
            string raw = seedInput == null ? null : seedInput.text;
            if (!ulong.TryParse(
                raw,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out seed))
            {
                SetStatus("Semilla inválida. Usa un entero entre 0 y 18,446,744,073,709,551,615.");
                return;
            }

            StartGame(seed, true);
            OpenTraceWriter(null, false);
        }

        public void RestartSameSeed()
        {
            if (_simulation == null)
            {
                StartFromInput();
                return;
            }

            StartGame(_currentSeed, true);
            OpenTraceWriter(null, false);
        }

        public void Pause()
        {
            _paused = true;
            _singleStep = false;
            SetStatus(_turnInFlight
                ? "Pausa solicitada; se aplicará al terminar el turno visual."
                : "Pausado.");
            RefreshControlLabels();
        }

        public void Resume()
        {
            if (_simulation == null || _simulation.IsGameOver) return;
            _paused = false;
            _singleStep = false;
            _running = true;
            SetStatus("Reanudado.");
            RefreshControlLabels();
            ScheduleDecision();
        }

        public void AdvanceSingleTurn()
        {
            if (_simulation == null || _simulation.IsGameOver || _turnInFlight)
                return;
            _paused = true;
            _singleStep = true;
            _running = true;
            SetStatus("Avance de un turno.");
            ScheduleDecision();
        }

        public void SetSpeed1() { RequestPlaybackSpeed(1f); }
        public void SetSpeed2() { RequestPlaybackSpeed(2f); }
        public void SetSpeed5() { RequestPlaybackSpeed(5f); }

        public void ToggleInstantMode()
        {
            if (_turnInFlight)
            {
                SetStatus(
                    "Espera a que termine el turno para cambiar el modo visual.");
                return;
            }

            _instantMode = !_instantMode;
            SetStatus(_instantMode
                ? "Modo instantáneo activo: sin animaciones."
                : "Modo visual activo.");
            RefreshControlLabels();
        }

        public void CyclePolicy()
        {
            if (_turnInFlight)
            {
                SetStatus("Espera a que termine el turno para cambiar la política.");
                return;
            }

            _policyKind = (NumberDropShowcasePolicyKind)
                (((int)_policyKind + 1) %
                 Enum.GetValues(typeof(NumberDropShowcasePolicyKind)).Length);
            EnsurePolicyReady();
            RefreshControlLabels();
            if (_simulation != null)
            {
                StartGame(_currentSeed, true);
                OpenTraceWriter(null, false);
            }
        }

        public void ToggleDiagnostic()
        {
            _diagnosticVisible = !_diagnosticVisible;
            ApplyDiagnosticVisibility();
            RefreshControlLabels();
        }

        public void StartGame(ulong seed, bool runAutomatically)
        {
            CancelCurrentTurn();
            _currentSeed = seed;
            _simulation = new NumberDropSimulation(
                GameDifficulty.Normal,
                MergeMode.Adjacent);
            _simulation.Reset(seed);
            _random.Reset(seed);
            _cumulativeReward = 0d;
            _lastAction = -1;
            _lastMirroredAction = -1;
            _mirrorProbeBudget = _mirrorProbesPerGame;
            _running = runAutomatically;
            _paused = !runAutomatically;
            _singleStep = false;
            _turnInFlight = false;
            EnsurePolicyReady();

            if (seedInput != null)
                seedInput.text = seed.ToString(CultureInfo.InvariantCulture);
            if (gameOverView != null) gameOverView.Hide();
            boardView.Synchronize(_simulation.Session.Board);
            hudView.Show(_simulation.Session);
            nextTileView.Show(
                _simulation.Session.Current,
                _simulation.Session.Next);
            dropPreviewView.Hide();
            SetStatus(
                "Partida iniciada: " + PolicyDisplayName +
                ", semilla " + seed.ToString(CultureInfo.InvariantCulture) + ".");
            RefreshControlLabels();
            UpdateDiagnostic(_simulation.GetState(), null, null);
            if (runAutomatically) ScheduleDecision();
        }

        private void ScheduleDecision()
        {
            if (_decisionCoroutine != null ||
                _simulation == null ||
                _simulation.IsGameOver ||
                _turnInFlight ||
                !_running ||
                (_paused && !_singleStep))
            {
                return;
            }

            _decisionCoroutine = StartCoroutine(
                _automatic && _instantMode
                    ? AutomaticInstantDecisionRoutine()
                    : DecisionRoutine());
        }

        private IEnumerator DecisionRoutine()
        {
            yield return null;
            _decisionCoroutine = null;
            if (_simulation == null ||
                _simulation.IsGameOver ||
                _turnInFlight ||
                !_running ||
                (_paused && !_singleStep))
            {
                yield break;
            }

            try
            {
                ExecuteTurn();
            }
            catch (Exception exception)
            {
                HandleFatalError(exception);
            }
        }

        private IEnumerator AutomaticInstantDecisionRoutine()
        {
            yield return null;
            const int TurnsPerFrame = 64;
            while (_simulation != null &&
                   !_simulation.IsGameOver &&
                   _running &&
                   !_paused)
            {
                for (int i = 0; i < TurnsPerFrame; i++)
                {
                    if (_simulation == null ||
                        _simulation.IsGameOver ||
                        !_running ||
                        _paused)
                    {
                        _decisionCoroutine = null;
                        yield break;
                    }

                    try
                    {
                        ExecuteTurn();
                    }
                    catch (Exception exception)
                    {
                        _decisionCoroutine = null;
                        HandleFatalError(exception);
                        yield break;
                    }
                }

                yield return null;
            }

            _decisionCoroutine = null;
        }

        private void ExecuteTurn()
        {
            _turnInFlight = true;
            _pendingBefore = _simulation.GetState();
            _pendingValid = NumberDropActionMask.FromSimulation(_simulation);
            if (NumberDropActionMask.CountValid(_pendingValid) == 0)
            {
                CompleteGame();
                return;
            }

            _pendingAnalysis = NumberDropCounterfactualAnalyzer.Analyze(
                _simulation.Session,
                _pendingBefore,
                _pendingValid);
            _pendingDecision = ChooseAction(_pendingBefore, _pendingValid);
            _lastAction = _pendingDecision.Action;
            _lastMirroredAction = ProbeMirroredAction(_pendingBefore, _pendingValid);

            Vector2 dropStart = Vector2.zero;
            float startScale = 1f;
            if (ShouldUpdatePresentation)
            {
                BoardPosition landing;
                bool valid = _simulation.Session.Board.TryGetLandingPosition(
                    _lastAction,
                    out landing);
                if (!valid)
                {
                    throw new InvalidOperationException(
                        "Showcase policy selected a full column: " + _lastAction);
                }

                dropPreviewView.Show(
                    boardView.Layout,
                    landing,
                    true,
                    _simulation.Session.Current,
                    !_instantMode);
                dropStart = boardView.ConvertCenterToAnimatedLayer(
                    dropPreviewView.RectTransform);
                startScale = boardView.ConvertScaleToAnimatedLayer(
                    dropPreviewView.RectTransform);
                if (gameplaySfx != null && !_instantMode)
                    gameplaySfx.PlayDropStart();
            }

            TurnResult result = _simulation.PlayColumn(_lastAction);
            if (!result.Accepted)
            {
                throw new InvalidOperationException(
                    "The authoritative GameSession rejected a valid showcase action.");
            }

            _cumulativeReward += (double)result.ScoreGained / 1024d;
            if (result.GameOver) _cumulativeReward -= 1d;
            if (ShouldUpdatePresentation)
            {
                hudView.Show(_simulation.Session);
                if (!_instantMode)
                {
                    hudView.AnimateScore(
                        _pendingBefore.Score,
                        _simulation.Session.Score,
                        animationCoordinator.EstimateScoreAnimationDuration(result));
                }
                nextTileView.Show(
                    _simulation.Session.Current,
                    _simulation.Session.Next);
                dropPreviewView.Hide();
            }

            if (_instantMode)
            {
                if (ShouldUpdatePresentation)
                    boardView.Synchronize(result.After);
                CompleteTurnSafely(result);
                return;
            }

            bool started = animationCoordinator.Play(
                result,
                dropStart,
                startScale,
                () => CompleteTurnSafely(result));
            if (!started)
            {
                animationCoordinator.CancelAndSynchronize(result.After);
                CompleteTurnSafely(result);
            }
        }

        private void CompleteTurnSafely(TurnResult result)
        {
            if (!_instantMode)
            {
                if (_visualCompletionCoroutine != null)
                {
                    HandleFatalError(new InvalidOperationException(
                        "A visual turn completion was already pending."));
                    return;
                }

                _visualCompletionCoroutine =
                    StartCoroutine(WaitForVisualCompletion(result));
                return;
            }

            try
            {
                CompleteTurn(result);
            }
            catch (Exception exception)
            {
                HandleFatalError(exception);
            }
        }

        private IEnumerator WaitForVisualCompletion(TurnResult result)
        {
            float elapsed = 0f;
            while ((feedbackController != null &&
                    feedbackController.IsFeedbackActive) ||
                   (hudView != null && hudView.IsScoreAnimating))
            {
                elapsed += Time.unscaledDeltaTime;
                if (elapsed >= 5f)
                {
                    Debug.LogWarning(
                        "Showcase visual-completion watchdog recovered a " +
                        "feedback or HUD animation that exceeded five seconds.");
                    if (feedbackController != null)
                        feedbackController.CancelEffects();
                    if (hudView != null)
                        hudView.CancelScoreAnimation(
                            _simulation.Session.Score);
                    break;
                }
                yield return null;
            }

            _visualCompletionCoroutine = null;
            try
            {
                CompleteTurn(result);
            }
            catch (Exception exception)
            {
                HandleFatalError(exception);
            }
        }

        private NumberDropPolicyDecision ChooseAction(
            NumberDropSimulationState state,
            bool[] valid)
        {
            EnsurePolicyReady();
            if (_policyKind == NumberDropShowcasePolicyKind.Ppo10M ||
                _policyKind == NumberDropShowcasePolicyKind.Ppo8M)
            {
                return _ppo.Decide(state, valid);
            }

            Stopwatch stopwatch = Stopwatch.StartNew();
            int action;
            float[] distribution = new float[valid.Length];
            string status;
            if (_policyKind == NumberDropShowcasePolicyKind.Heuristic)
            {
                action = _heuristic.ChooseAction(state, valid);
                distribution[action] = 1f;
                status = "Política heurística determinista";
            }
            else if (_policyKind == NumberDropShowcasePolicyKind.AdvancedHeuristic)
            {
                NumberDropAdvancedHeuristicDecision decision =
                    _advancedHeuristic.Decide(
                        _simulation.Session,
                        state,
                        valid);
                action = decision.Action;
                distribution[action] = 1f;
                status = "Búsqueda legal de dos jugadas; " +
                         decision.EvaluatedTransitions.ToString(
                             CultureInfo.InvariantCulture) +
                         " transiciones";
            }
            else
            {
                action = _random.ChooseAction(valid);
                int count = NumberDropActionMask.CountValid(valid);
                for (int i = 0; i < valid.Length; i++)
                    distribution[i] = valid[i] ? 1f / count : 0f;
                status = "Distribución uniforme sobre columnas válidas";
            }

            stopwatch.Stop();
            return new NumberDropPolicyDecision
            {
                Action = action,
                Milliseconds = stopwatch.Elapsed.TotalMilliseconds,
                Distribution = distribution,
                DistributionStatus = status
            };
        }

        private int ProbeMirroredAction(
            NumberDropSimulationState state,
            bool[] valid)
        {
            if (_mirrorProbeBudget <= 0 ||
                (_policyKind != NumberDropShowcasePolicyKind.Ppo10M &&
                 _policyKind != NumberDropShowcasePolicyKind.Ppo8M))
            {
                return -1;
            }
            if (state.Turns >= 5 && state.Turns % 10 != 0)
                return -1;

            _mirrorProbeBudget--;
            NumberDropSimulationState reflected =
                NumberDropStateReflection.Reflect(state);
            bool[] reflectedMask = NumberDropStateReflection.ReflectMask(valid);
            return _ppo.Decide(reflected, reflectedMask).Action;
        }

        private void CompleteTurn(TurnResult result)
        {
            if (ShouldUpdatePresentation)
                boardView.Synchronize(result.After);
            NumberDropSimulationState after = _simulation.GetState();
            NumberDropTurnTrace trace = NumberDropTurnTrace.Create(
                PolicyDisplayName,
                ModelDisplayName,
                _pendingBefore,
                _pendingValid,
                _lastAction,
                _pendingAnalysis,
                result,
                after,
                _pendingDecision.Milliseconds,
                _cumulativeReward,
                _pendingDecision.SerializeDistribution(),
                _lastMirroredAction);
            if (_traceWriter != null) _traceWriter.Write(trace);
            _turnInFlight = false;
            if (ShouldUpdatePresentation)
                UpdateDiagnostic(after, _pendingDecision, trace);

            if (_singleStep)
            {
                _singleStep = false;
                _paused = true;
                SetStatus("Turno individual completado.");
            }

            if (result.GameOver)
            {
                CompleteGame();
                return;
            }

            if (!_paused) ScheduleDecision();
        }

        private void CompleteGame()
        {
            _turnInFlight = false;
            _running = false;
            _completedGames++;
            if (gameplaySfx != null && !_instantMode)
                gameplaySfx.PlayGameOver();
            SetStatus(
                "Game over: seed " +
                _currentSeed.ToString(CultureInfo.InvariantCulture) +
                ", score " + _simulation.Session.Score.ToString(
                    CultureInfo.InvariantCulture) +
                ", turnos " + _simulation.Turns.ToString(
                    CultureInfo.InvariantCulture) + ".");
            Debug.Log(
                "Number Drop showcase completed policy=" + PolicyDisplayName +
                " seed=" + _currentSeed.ToString(CultureInfo.InvariantCulture) +
                " score=" + _simulation.Session.Score.ToString(
                    CultureInfo.InvariantCulture) +
                " turns=" + _simulation.Turns.ToString(CultureInfo.InvariantCulture));

            if (_automatic)
            {
                _automaticSeedIndex++;
                if (_automaticSeedIndex < _automaticSeeds.Count)
                {
                    StartCoroutine(StartNextAutomaticGame());
                    return;
                }

                CloseTraceWriter();
                Debug.Log(
                    "Number Drop showcase automatic run completed " +
                    _completedGames.ToString(CultureInfo.InvariantCulture) +
                    " games. Trace: " + _tracePath);
                if (_quitAfterAutomatic)
                {
                    _ppo.Dispose();
                    _loadedModel = null;
                    UnityEngine.Application.Quit(0);
                }
                return;
            }

            CloseTraceWriter();
            if (gameOverView != null) gameOverView.Show(_simulation.Session);
        }

        private IEnumerator StartNextAutomaticGame()
        {
            yield return null;
            try
            {
                if (gameOverView != null) gameOverView.Hide();
                StartAutomaticGame();
            }
            catch (Exception exception)
            {
                HandleFatalError(exception);
            }
        }

        private void StartAutomaticGame()
        {
            if (_automaticSeedIndex < 0 ||
                _automaticSeedIndex >= _automaticSeeds.Count)
            {
                throw new InvalidOperationException(
                    "Automatic showcase seed index is out of range.");
            }

            StartGame(_automaticSeeds[_automaticSeedIndex], true);
        }

        private void EnsurePolicyReady()
        {
            ModelAsset required = null;
            if (_policyKind == NumberDropShowcasePolicyKind.Ppo10M)
                required = ppo10M;
            else if (_policyKind == NumberDropShowcasePolicyKind.Ppo8M)
                required = ppo8M;

            if (required == null)
            {
                if (_policyKind == NumberDropShowcasePolicyKind.Ppo10M ||
                    _policyKind == NumberDropShowcasePolicyKind.Ppo8M)
                {
                    throw new InvalidOperationException(
                        "The selected PPO ModelAsset is not assigned.");
                }
                return;
            }

            if (_loadedModel == required) return;
            _ppo.Load(required);
            _loadedModel = required;
        }

        private void SetPlaybackSpeed(float speed)
        {
            if (!Mathf.Approximately(speed, 1f) &&
                !Mathf.Approximately(speed, 2f) &&
                !Mathf.Approximately(speed, 5f))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(speed),
                    "Showcase speed must be exactly 1, 2 or 5.");
            }

            _playbackSpeed = speed;
            animationCoordinator.SetPlaybackSpeed(speed);
            if (feedbackController != null)
                feedbackController.SetPlaybackSpeed(speed);
            SetStatus(
                "Velocidad visual ×" +
                speed.ToString("0", CultureInfo.InvariantCulture) + ".");
            RefreshControlLabels();
        }

        private void RequestPlaybackSpeed(float speed)
        {
            if (_turnInFlight)
            {
                SetStatus(
                    "Espera a que termine el turno para cambiar la velocidad.");
                return;
            }

            SetPlaybackSpeed(speed);
        }

        private void CancelCurrentTurn()
        {
            if (_decisionCoroutine != null)
            {
                StopCoroutine(_decisionCoroutine);
                _decisionCoroutine = null;
            }
            if (_visualCompletionCoroutine != null)
            {
                StopCoroutine(_visualCompletionCoroutine);
                _visualCompletionCoroutine = null;
            }

            if (animationCoordinator != null)
                animationCoordinator.CancelAndSynchronize();
            if (feedbackController != null) feedbackController.CancelEffects();
            if (hudView != null && _simulation != null)
                hudView.CancelScoreAnimation(_simulation.Session.Score);
            _turnInFlight = false;
        }

        private void HandleLanding()
        {
            if (gameplaySfx != null) gameplaySfx.PlayLanding();
        }

        private void HandleMerge(MergeWave wave)
        {
            if (feedbackController != null)
                feedbackController.OnMergeWave(wave, boardView);
            if (gameplaySfx != null) gameplaySfx.PlayMergeImpact(wave);
        }

        private void UpdateDiagnostic(
            NumberDropSimulationState state,
            NumberDropPolicyDecision decision,
            NumberDropTurnTrace trace)
        {
            if (diagnosticLabel == null) return;
            if (state == null)
            {
                diagnosticLabel.text =
                    "MODELO: " + ModelDisplayName + "\n" +
                    "Esperando una partida.";
                return;
            }

            bool[] valid = NumberDropActionMask.FromState(state);
            int[] heights = NumberDropBoardDiagnostics.GetColumnHeights(state);
            string distribution = decision == null
                ? "N/D hasta la primera decisión"
                : decision.SerializeDistributionCompact();
            string decisionMs = decision == null
                ? "-"
                : decision.Milliseconds.ToString(
                    "0.000",
                    CultureInfo.InvariantCulture) + " ms";
            string previousDecision = trace == null
                ? "N/D hasta completar el primer turno."
                : "BLOQUE / SIGUIENTE: " + trace.CurrentBlock +
                  " / " + trace.NextBlock + "\n" +
                  "COLUMNA: " + trace.Action.ToString(
                      CultureInfo.InvariantCulture) + "\n" +
                  "VÁLIDAS EN ESA DECISIÓN: " + trace.ValidColumns + "\n" +
                  "DURACIÓN: " + decisionMs + "\n" +
                  "P(a): " + distribution;

            diagnosticLabel.text =
                "MODELO: " + ModelDisplayName + "\n" +
                "ESTADO ACTUAL (TRAS EL TURNO)\n" +
                "SEMILLA: " + state.Seed.ToString(CultureInfo.InvariantCulture) + "\n" +
                "TURNO: " + state.Turns.ToString(CultureInfo.InvariantCulture) + "\n" +
                "SCORE: " + state.Score.ToString(CultureInfo.InvariantCulture) + "\n" +
                "RECOMPENSA: " + _cumulativeReward.ToString(
                    "0.000",
                    CultureInfo.InvariantCulture) + "\n" +
                "ACTUAL / SIGUIENTE: " +
                state.Current.Number.ToString(CultureInfo.InvariantCulture) +
                " / " + state.Next.Number.ToString(CultureInfo.InvariantCulture) + "\n" +
                "VÁLIDAS AHORA: " + NumberDropBoardDiagnostics.SerializeMask(valid) + "\n" +
                "ALTURAS AHORA: " + NumberDropBoardDiagnostics.SerializeIntegers(heights) + "\n" +
                "VACÍOS: " + NumberDropBoardDiagnostics.CountEmpty(state).ToString(
                    CultureInfo.InvariantCulture) + "\n" +
                "MÁXIMO: " + state.GetHighestTileOrDefault(
                    new TileValue(2)).Number.ToString(CultureInfo.InvariantCulture) + "\n" +
                "\nÚLTIMA DECISIÓN (ESTADO ANTERIOR)\n" +
                previousDecision + "\n" +
                "CSV: " + (
                    string.IsNullOrWhiteSpace(_tracePath)
                        ? "-"
                        : Path.GetFileName(_tracePath));
        }

        private void BindControls()
        {
            Bind(startButton, StartFromInput);
            Bind(restartButton, RestartSameSeed);
            Bind(pauseButton, Pause);
            Bind(resumeButton, Resume);
            Bind(singleStepButton, AdvanceSingleTurn);
            Bind(speed1Button, SetSpeed1);
            Bind(speed2Button, SetSpeed2);
            Bind(speed5Button, SetSpeed5);
            Bind(instantButton, ToggleInstantMode);
            Bind(policyButton, CyclePolicy);
            Bind(diagnosticButton, ToggleDiagnostic);
        }

        private static void Bind(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null) return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
        }

        private void RefreshControlLabels()
        {
            if (policyLabel != null)
                policyLabel.text = "POLÍTICA: " + PolicyDisplayName;
            SetButtonText(
                instantButton,
                _instantMode ? "INSTANTÁNEO: SÍ" : "INSTANTÁNEO: NO");
            SetButtonText(
                diagnosticButton,
                _diagnosticVisible ? "DIAGNÓSTICO: SÍ" : "DIAGNÓSTICO: NO");
            SetButtonText(
                speed1Button,
                Mathf.Approximately(_playbackSpeed, 1f) ? "X1 ACTIVA" : "X1");
            SetButtonText(
                speed2Button,
                Mathf.Approximately(_playbackSpeed, 2f) ? "X2 ACTIVA" : "X2");
            SetButtonText(
                speed5Button,
                Mathf.Approximately(_playbackSpeed, 5f) ? "X5 ACTIVA" : "X5");
        }

        private static void SetButtonText(Button button, string text)
        {
            if (button == null) return;
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = text;
        }

        private void ApplyDiagnosticVisibility()
        {
            if (diagnosticPanel == null) return;
            diagnosticPanel.alpha = _diagnosticVisible ? 1f : 0f;
            diagnosticPanel.interactable = _diagnosticVisible;
            diagnosticPanel.blocksRaycasts = _diagnosticVisible;
        }

        private void SetStatus(string value)
        {
            if (statusLabel != null) statusLabel.text = value;
        }

        private void OpenTraceWriter(string configuredPath, bool preserveAcrossGames)
        {
            if (!preserveAcrossGames) CloseTraceWriter();
            if (_traceWriter != null) return;
            string path = configuredPath;
            if (string.IsNullOrWhiteSpace(path))
            {
                string directory = Path.Combine(
                    UnityEngine.Application.persistentDataPath,
                    "AIShowcase",
                    "traces");
                string file =
                    "numberdrop-" +
                    PolicyDisplayName.ToLowerInvariant().Replace("-", string.Empty) +
                    "-" + _currentSeed.ToString(CultureInfo.InvariantCulture) +
                    "-" + DateTime.UtcNow.ToString(
                        "yyyyMMdd-HHmmss-fff",
                        CultureInfo.InvariantCulture) +
                    "-" + Guid.NewGuid().ToString("N").Substring(0, 8) +
                    ".csv";
                path = Path.Combine(directory, file);
            }

            _tracePath = Path.GetFullPath(path);
            _traceWriter = new NumberDropTurnTraceCsvWriter(_tracePath);
        }

        private void CloseTraceWriter()
        {
            if (_traceWriter != null) _traceWriter.Dispose();
            _traceWriter = null;
        }

        private void ParseCommandLine()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            _automatic = HasFlag(arguments, "--numberdrop-showcase-auto");
            _quitAfterAutomatic = HasFlag(
                arguments,
                "--numberdrop-showcase-quit");
            _instantMode = HasFlag(
                arguments,
                "--numberdrop-showcase-instant");
            if (HasFlag(
                arguments,
                "--numberdrop-showcase-diagnostics-off"))
            {
                _diagnosticVisible = false;
            }

            string policy = GetValue(
                arguments,
                "--numberdrop-showcase-policy");
            if (ContainsArgument(arguments, "--numberdrop-showcase-policy"))
            {
                RequireCommandLineValue(
                    policy,
                    "--numberdrop-showcase-policy");
                _policyKind = ParsePolicy(policy);
            }

            string speed = GetValue(arguments, "--numberdrop-showcase-speed");
            float parsedSpeed;
            if (ContainsArgument(arguments, "--numberdrop-showcase-speed"))
            {
                RequireCommandLineValue(speed, "--numberdrop-showcase-speed");
                if (!float.TryParse(
                    speed,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out parsedSpeed))
                {
                    throw new ArgumentException(
                        "Invalid showcase speed: " + speed);
                }
                SetPlaybackSpeed(parsedSpeed);
            }

            string mirror = GetValue(
                arguments,
                "--numberdrop-showcase-mirror-probes");
            int parsedMirror;
            if (ContainsArgument(
                arguments,
                "--numberdrop-showcase-mirror-probes"))
            {
                RequireCommandLineValue(
                    mirror,
                    "--numberdrop-showcase-mirror-probes");
                if (!int.TryParse(
                    mirror,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out parsedMirror) ||
                    parsedMirror < 0)
                {
                    throw new ArgumentException(
                        "Invalid mirror-probe count: " + mirror);
                }
                _mirrorProbesPerGame = parsedMirror;
            }

            _automaticOutput = GetValue(
                arguments,
                "--numberdrop-showcase-output");
            if (ContainsArgument(arguments, "--numberdrop-showcase-output"))
            {
                RequireCommandLineValue(
                    _automaticOutput,
                    "--numberdrop-showcase-output");
            }
            if (!_automatic) return;
            if (UnityEngine.Application.isBatchMode)
                _quitAfterAutomatic = true;
            ParseAutomaticSeeds(arguments);
            if (_automaticSeeds.Count == 0)
            {
                throw new ArgumentException(
                    "Automatic showcase mode requires at least one seed.");
            }
        }

        private void ParseAutomaticSeeds(string[] arguments)
        {
            string explicitSeeds = GetValue(
                arguments,
                "--numberdrop-showcase-seeds");
            if (ContainsArgument(arguments, "--numberdrop-showcase-seeds"))
            {
                RequireCommandLineValue(
                    explicitSeeds,
                    "--numberdrop-showcase-seeds");
                string[] parts = explicitSeeds.Split(',');
                for (int i = 0; i < parts.Length; i++)
                {
                    ulong seed;
                    if (!ulong.TryParse(
                        parts[i],
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out seed))
                    {
                        throw new ArgumentException(
                            "Invalid automatic seed: " + parts[i]);
                    }

                    _automaticSeeds.Add(seed);
                }
                return;
            }

            ulong start = 100000UL;
            int games = 1;
            string startRaw = GetValue(
                arguments,
                "--numberdrop-showcase-seed-start");
            string gamesRaw = GetValue(
                arguments,
                "--numberdrop-showcase-games");
            if (ContainsArgument(
                arguments,
                "--numberdrop-showcase-seed-start"))
            {
                RequireCommandLineValue(
                    startRaw,
                    "--numberdrop-showcase-seed-start");
                if (!ulong.TryParse(
                    startRaw,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out start))
                {
                    throw new ArgumentException(
                        "Invalid automatic seed start: " + startRaw);
                }
            }
            if (ContainsArgument(arguments, "--numberdrop-showcase-games"))
            {
                RequireCommandLineValue(
                    gamesRaw,
                    "--numberdrop-showcase-games");
                if (!int.TryParse(
                    gamesRaw,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out games))
                {
                    throw new ArgumentException(
                        "Invalid automatic game count: " + gamesRaw);
                }
            }
            if (games <= 0) throw new ArgumentOutOfRangeException("games");
            for (int i = 0; i < games; i++)
                _automaticSeeds.Add(checked(start + (ulong)i));
        }

        private static NumberDropShowcasePolicyKind ParsePolicy(string value)
        {
            string normalized = value.Trim().ToLowerInvariant().Replace("-", string.Empty);
            if (normalized == "ppo10m") return NumberDropShowcasePolicyKind.Ppo10M;
            if (normalized == "ppo8m") return NumberDropShowcasePolicyKind.Ppo8M;
            if (normalized == "heuristic" || normalized == "heuristico")
                return NumberDropShowcasePolicyKind.Heuristic;
            if (normalized == "advanced" ||
                normalized == "advancedheuristic" ||
                normalized == "heuristicadvanced" ||
                normalized == "heuristicoavanzado")
            {
                return NumberDropShowcasePolicyKind.AdvancedHeuristic;
            }
            if (normalized == "random" || normalized == "aleatorio")
                return NumberDropShowcasePolicyKind.Random;
            throw new ArgumentException("Unknown showcase policy: " + value);
        }

        private static bool HasFlag(string[] arguments, string flag)
        {
            for (int i = 0; i < arguments.Length; i++)
                if (string.Equals(arguments[i], flag, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        private static string GetValue(string[] arguments, string key)
        {
            for (int i = 0; i < arguments.Length - 1; i++)
            {
                if (string.Equals(
                    arguments[i],
                    key,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return arguments[i + 1];
                }
            }

            return null;
        }

        private static bool ContainsArgument(string[] arguments, string key)
        {
            for (int i = 0; i < arguments.Length; i++)
            {
                if (string.Equals(
                    arguments[i],
                    key,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static void RequireCommandLineValue(string value, string key)
        {
            if (string.IsNullOrWhiteSpace(value) ||
                value.StartsWith("--", StringComparison.Ordinal))
            {
                throw new ArgumentException(
                    "Command-line option " + key + " requires a value.");
            }
        }

        private string PolicyDisplayName
        {
            get
            {
                switch (_policyKind)
                {
                    case NumberDropShowcasePolicyKind.Ppo10M: return "PPO-10M";
                    case NumberDropShowcasePolicyKind.Ppo8M: return "PPO-8M";
                    case NumberDropShowcasePolicyKind.Heuristic: return "HEURÍSTICO";
                    case NumberDropShowcasePolicyKind.AdvancedHeuristic:
                        return "HEURÍSTICO PRO";
                    default: return "ALEATORIO";
                }
            }
        }

        private string ModelDisplayName
        {
            get
            {
                if (_policyKind == NumberDropShowcasePolicyKind.Ppo10M)
                    return ppo10M == null ? "PPO-10M (sin asignar)" : ppo10M.name;
                if (_policyKind == NumberDropShowcasePolicyKind.Ppo8M)
                    return ppo8M == null ? "PPO-8M (sin asignar)" : ppo8M.name;
                return PolicyDisplayName;
            }
        }

        private bool ShouldUpdatePresentation
        {
            get { return !_automatic || !_instantMode; }
        }

        private void ValidateReferences()
        {
            if (boardView == null ||
                animationCoordinator == null ||
                nextTileView == null ||
                dropPreviewView == null ||
                hudView == null ||
                ppo10M == null ||
                ppo8M == null)
            {
                throw new InvalidOperationException(
                    "Number Drop AI Showcase has missing scene or model references.");
            }
        }

        private void OnDestroy()
        {
            CloseTraceWriter();
            _ppo.Dispose();
            if (animationCoordinator != null)
            {
                animationCoordinator.LandingReached -= HandleLanding;
                animationCoordinator.MergeImpacted -= HandleMerge;
            }
        }

        private void HandleFatalError(Exception exception)
        {
            _running = false;
            _paused = true;
            _singleStep = false;
            _turnInFlight = false;
            try
            {
                CloseTraceWriter();
            }
            catch (Exception closeException)
            {
                Debug.LogException(closeException);
            }
            Debug.LogException(exception);
            SetStatus("ERROR DEL SHOWCASE: " + exception.Message);
            if (_automatic)
            {
                Debug.LogError(
                    "Number Drop automatic showcase aborted; no process will " +
                    "remain waiting after this fatal error.");
                _ppo.Dispose();
                _loadedModel = null;
                UnityEngine.Application.Quit(2);
            }
        }
    }
}
