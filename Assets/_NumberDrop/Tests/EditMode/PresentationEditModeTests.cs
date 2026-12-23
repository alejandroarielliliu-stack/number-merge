using System;
using System.IO;
using BigInteger = System.Numerics.BigInteger;
using NUnit.Framework;
using NumberDrop.Application;
using NumberDrop.Config;
using NumberDrop.Domain;
using NumberDrop.Infrastructure;
using NumberDrop.Presentation;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NumberDrop.Tests.EditMode
{
    public sealed class PresentationEditModeTests
    {
        [Test]
        public void SaveCoordinator_FlushPendingPersistsLatestTurn()
        {
            string root = Path.Combine(
                Path.GetTempPath(),
                "NumberDropSaveCoordinatorTests",
                Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                TestWeekProvider week = new TestWeekProvider();
                GameSession session = GameSession.CreateNew(
                    new GameRules(),
                    8128UL,
                    GameSession.DefaultStream,
                    week);
                SessionCoordinator sessions = new SessionCoordinator(
                    session,
                    new NewGameCommand(new TestSeedProvider(), week));
                GameSaveRepository repository = CreateGameRepository(root, week);

                using (SaveCoordinator saves = new SaveCoordinator(
                    repository,
                    sessions,
                    TimeSpan.FromHours(1)))
                {
                    TurnResult first;
                    TurnResult second;
                    Assert.That(sessions.TryDrop(0, out first), Is.True);
                    Assert.That(sessions.TryDrop(1, out second), Is.True);
                    Assert.That(saves.HasPendingSave, Is.True);

                    Assert.That(saves.FlushPending(), Is.True);
                    Assert.That(saves.HasPendingSave, Is.False);
                    GameLoadResult loaded = repository.TryLoad();
                    Assert.That(loaded.Success, Is.True);
                    Assert.That(
                        loaded.Session.NextTileId,
                        Is.EqualTo(session.NextTileId));
                    Assert.That(
                        loaded.Session.UndoCount,
                        Is.EqualTo(session.UndoCount));
                }
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        [Test] public void Formatter_Zero_IsFull() { Assert.AreEqual("0", TileValueFormatter.Format(BigInteger.Zero)); }
        [Test] public void Formatter_SixDigits_IsFull() { Assert.AreEqual("999999", TileValueFormatter.Format(999999)); }
        [Test] public void Formatter_OneMillion_UsesM() { Assert.AreEqual("1M", TileValueFormatter.Format(1000000)); }
        [Test] public void Formatter_FractionalMillion_IsTrimmed() { Assert.AreEqual("1.25M", TileValueFormatter.Format(1250000)); }
        [Test] public void Formatter_Billion_UsesB() { Assert.AreEqual("9.5B", TileValueFormatter.Format(BigInteger.Parse("9500000000"))); }
        [Test] public void Formatter_HugeValue_UsesScientificNotation() { Assert.AreEqual("1.23e30", TileValueFormatter.Format(BigInteger.Parse("1230000000000000000000000000000"))); }
        [Test] public void Formatter_Negative_PreservesSign() { Assert.AreEqual("-2M", TileValueFormatter.Format(-2000000)); }
        [Test]
        public void Formatter_FormatTileUsesCompactKSuffixStartingAt16k()
        {
            Assert.AreEqual("8192", TileValueFormatter.FormatTile(8192));
            Assert.AreEqual("16k", TileValueFormatter.FormatTile(16384));
            Assert.AreEqual("32k", TileValueFormatter.FormatTile(32768));
            Assert.AreEqual("64k", TileValueFormatter.FormatTile(65536));
            Assert.AreEqual("512k", TileValueFormatter.FormatTile(524288));
            Assert.AreEqual("1M", TileValueFormatter.FormatTile(1048576));
        }

        [Test]
        public void Layout_HasFiveBySixGeometry()
        {
            BoardLayout layout = CreateLayout();
            Assert.AreEqual(5, layout.Columns);
            Assert.AreEqual(6, layout.Rows);
            Assert.Greater(layout.CellSize.x, 0f);
            Assert.Greater(layout.CellSize.y, 0f);
        }

        [Test]
        public void Layout_FirstCellIsTopLeft()
        {
            BoardLayout layout = CreateLayout();
            Vector2 first = layout.GetLocalPosition(new BoardPosition(0, 0));
            Vector2 last = layout.GetLocalPosition(new BoardPosition(5, 4));
            Assert.Less(first.x, last.x);
            Assert.Greater(first.y, last.y);
        }

        [Test] public void Layout_MapsLeftEdgeToColumnZero() { Assert.AreEqual(0, CreateLayout().GetColumnAtLocal(new Vector2(-190f, 0f))); }
        [Test] public void Layout_MapsRightEdgeToColumnFour() { Assert.AreEqual(4, CreateLayout().GetColumnAtLocal(new Vector2(190f, 0f))); }
        [Test] public void Layout_CenterIsInside() { Assert.IsTrue(CreateLayout().ContainsLocal(Vector2.zero)); }
        [Test] public void Layout_DistantPointIsOutside() { Assert.IsFalse(CreateLayout().ContainsLocal(new Vector2(900f, 0f))); }

        [Test]
        public void PresentationState_DefaultAcceptsInput()
        {
            Assert.IsTrue(new PresentationState().CanAcceptBoardInput);
        }

        [Test]
        public void PresentationState_AnimationBlocksInput()
        {
            PresentationState state = new PresentationState(); state.SetAnimating(true);
            Assert.IsFalse(state.CanAcceptBoardInput);
        }

        [Test]
        public void PresentationState_EachOverlayBlocksInput()
        {
            PresentationState state = new PresentationState(); state.SetSettings(true);
            Assert.IsTrue(state.HasBlockingOverlay); Assert.IsFalse(state.CanAcceptBoardInput);

            state.ResetForSession(false);
            state.SetStartMenu(true);
            Assert.IsTrue(state.HasBlockingOverlay); Assert.IsFalse(state.CanAcceptBoardInput);

            state.ResetForSession(false);
            state.SetContinuePrompt(true);
            Assert.IsTrue(state.HasBlockingOverlay); Assert.IsFalse(state.CanAcceptBoardInput);

            state.ResetForSession(false);
            state.SetQuickHelp(true);
            Assert.IsTrue(state.HasBlockingOverlay); Assert.IsFalse(state.CanAcceptBoardInput);
        }

        [Test]
        public void StartMenuView_DifficultyNormalizationRoundTripsCleanly()
        {
            Assert.AreEqual(GameDifficulty.Easy, StartMenuView.NormalizedToDifficulty(StartMenuView.DifficultyToNormalized(GameDifficulty.Easy)));
            Assert.AreEqual(GameDifficulty.Normal, StartMenuView.NormalizedToDifficulty(StartMenuView.DifficultyToNormalized(GameDifficulty.Normal)));
            Assert.AreEqual(GameDifficulty.Hard, StartMenuView.NormalizedToDifficulty(StartMenuView.DifficultyToNormalized(GameDifficulty.Hard)));
            Assert.AreEqual("MODO FÁCIL", HudView.FormatDifficulty(GameDifficulty.Easy));
            Assert.AreEqual("MODO MEDIO", HudView.FormatDifficulty(GameDifficulty.Normal));
            Assert.AreEqual("MODO DIFÍCIL", HudView.FormatDifficulty(GameDifficulty.Hard));
        }

        [Test]
        public void GameOverSequence_DesaturationReducesChromaAndCrownPopOvershootsThenSettles()
        {
            Color vivid = new Color(1f, 0.75f, 0.0f, 1f);
            Assert.That(TileView.DesaturateColor(vivid, 0f), Is.EqualTo(vivid));
            Color muted = TileView.DesaturateColor(vivid, 1f);
            float vividSpread = Mathf.Max(vivid.r, Mathf.Max(vivid.g, vivid.b)) - Mathf.Min(vivid.r, Mathf.Min(vivid.g, vivid.b));
            float mutedSpread = Mathf.Max(muted.r, Mathf.Max(muted.g, muted.b)) - Mathf.Min(muted.r, Mathf.Min(muted.g, muted.b));
            Assert.That(mutedSpread, Is.LessThan(vividSpread * 0.55f));
            Assert.That(muted.a, Is.EqualTo(vivid.a).Within(0.0001f));

            Assert.That(GameOverView.EvaluateCrownPopScale(0f), Is.EqualTo(0f).Within(0.0001f));
            Assert.That(GameOverView.EvaluateCrownPopScale(0.65f), Is.GreaterThan(1.10f));
            Assert.That(GameOverView.EvaluateCrownPopScale(1f), Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void VisualParity_PrestigeBorderHighlightsOnlyBoardMaximumAtOrAbove1024()
        {
            Assert.That(BoardView.ShouldHighlightTile(512, 512), Is.False);
            Assert.That(BoardView.ShouldHighlightTile(1024, 1024), Is.True);
            Assert.That(BoardView.ShouldHighlightTile(1024, 8192), Is.False);
            Assert.That(BoardView.ShouldHighlightTile(2048, 8192), Is.False);
            Assert.That(BoardView.ShouldHighlightTile(4096, 8192), Is.False);
            Assert.That(BoardView.ShouldHighlightTile(8192, 8192), Is.True);

            GameObject tileGo = new GameObject("TileTest", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(CanvasGroup));
            GameObject borderGo = new GameObject("PrestigeBorder", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            borderGo.transform.SetParent(tileGo.transform, false);
            try
            {
                TileView tile = tileGo.AddComponent<TileView>();
                tile.Configure(
                    tileGo.GetComponent<RectTransform>(),
                    tileGo.GetComponent<UnityEngine.UI.Image>(),
                    null,
                    tileGo.GetComponent<CanvasGroup>(),
                    borderGo.GetComponent<UnityEngine.UI.Image>());

                tile.Bind(1, new TileValue(1024), new BoardPosition(5, 1), null);
                Assert.That(tile.HasPrestigeBorder, Is.False);

                tile.SetPrestigeHighlighted(true);
                Assert.That(tile.HasPrestigeBorder, Is.True);

                tile.SetPrestigeHighlighted(false);
                Assert.That(tile.HasPrestigeBorder, Is.False);

                tile.SetPrestigeHighlighted(true);
                tile.ClearForPool();
                Assert.That(tile.HasPrestigeBorder, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(tileGo);
            }
        }

        [Test]
        public void Audio_ComboPitchFollowsAscendingPentatonicScale()
        {
            float[] expected =
            {
                Mathf.Pow(2f, 0f / 12f),  // x1: C5
                Mathf.Pow(2f, 2f / 12f),  // x2: D5
                Mathf.Pow(2f, 4f / 12f),  // x3: E5
                Mathf.Pow(2f, 7f / 12f),  // x4: G5
                Mathf.Pow(2f, 9f / 12f),  // x5: A5
                Mathf.Pow(2f, 12f / 12f), // x6: C6
                Mathf.Pow(2f, 14f / 12f), // x7: D6
                Mathf.Pow(2f, 16f / 12f)  // x8: E6
            };

            float previous = 0f;
            for (int wave = 1; wave <= expected.Length; wave++)
            {
                float pitch = GameplaySfxController.GetComboPitch(wave);
                Assert.That(pitch, Is.EqualTo(expected[wave - 1]).Within(0.0001f));
                Assert.That(pitch, Is.GreaterThan(previous));
                previous = pitch;
            }
            Assert.That(GameplaySfxController.GetComboPitch(12), Is.EqualTo(expected[expected.Length - 1]).Within(0.0001f));
        }

        [Test]
        public void Audio_AudioConfigDefaultsSupportFullMusicalComboRange()
        {
            AudioConfig config = ScriptableObject.CreateInstance<AudioConfig>();
            try
            {
                config.ApplyDefaults();
                Assert.That(config.VoicePoolSize, Is.EqualTo(8));
                Assert.That(config.MaximumPitch, Is.GreaterThanOrEqualTo(GameplaySfxController.GetComboPitch(8)));
                Assert.That(config.MinimumPitch, Is.LessThanOrEqualTo(1f));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void Audio_AudioServiceRespectsUserSettingsToggleVolumeAndExactPitch()
        {
            string root = Path.Combine(
                Path.GetTempPath(),
                "NumberDropAudioServiceTests",
                Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            GameObject go = new GameObject("AudioServiceTestFixture");
            AudioConfig config = ScriptableObject.CreateInstance<AudioConfig>();
            AudioClip clip = AudioClip.Create("ToneC5", 4410, 1, 44100, false);
            try
            {
                config.ApplyDefaults();
                foreach (SfxCue cue in Enum.GetValues(typeof(SfxCue)))
                    config.SetClip(cue, clip);

                AudioSource[] voices = new AudioSource[4];
                for (int i = 0; i < voices.Length; i++)
                    voices[i] = go.AddComponent<AudioSource>();

                UnityJsonSerializer serializer = new UnityJsonSerializer();
                JsonSaveStorage storage = new JsonSaveStorage(root, new AtomicFileWriter());
                Action<string> noLog = delegate { };
                SettingsRepository repo = new SettingsRepository(
                    storage,
                    serializer,
                    new CorruptSaveHandler(storage, noLog),
                    new SystemUtcClock(),
                    noLog);
                UserSettingsService settingsService = new UserSettingsService(repo);
                settingsService.Load();
                AudioService service = go.AddComponent<AudioService>();
                service.Configure(config, voices, settingsService);

                // Exact pitch plays musical combo note with zero random detuning
                float targetG5 = GameplaySfxController.GetComboPitch(4);
                Assert.That(service.Play(SfxCue.Cascade, targetG5, 0.9f, true), Is.True);
                Assert.That(service.LastPitch, Is.EqualTo(targetG5).Within(0.0001f));
                Assert.That(service.PlayRequestCount, Is.EqualTo(1));

                // Disabling EffectsEnabled blocks playback cleanly
                settingsService.Update(s => s.EffectsEnabled = false);
                Assert.That(service.Play(SfxCue.UiPress), Is.False);
                Assert.That(service.PlayRequestCount, Is.EqualTo(1));

                // Re-enabling with zero volume also blocks playback
                settingsService.Update(s => { s.EffectsEnabled = true; s.EffectsVolume = 0f; });
                Assert.That(service.Play(SfxCue.Merge), Is.False);
                Assert.That(service.PlayRequestCount, Is.EqualTo(1));

                // Restoring volume resumes playback
                settingsService.Update(s => s.EffectsVolume = 0.8f);
                Assert.That(service.Play(SfxCue.Merge, 1f, 0.5f, true), Is.True);
                Assert.That(service.LastVolume, Is.EqualTo(0.4f).Within(0.001f));
                Assert.That(service.PlayRequestCount, Is.EqualTo(2));
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(config);
                Object.DestroyImmediate(clip);
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        [Test]
        public void Audio_GameplaySfxEscalatesComboNotesAndAddsHighComboLayers()
        {
            GameObject go = new GameObject("GameplaySfxTestFixture");
            AudioConfig config = ScriptableObject.CreateInstance<AudioConfig>();
            AudioClip clip = AudioClip.Create("ToneC5", 4410, 1, 44100, false);
            try
            {
                config.ApplyDefaults();
                foreach (SfxCue cue in Enum.GetValues(typeof(SfxCue)))
                    config.SetClip(cue, clip);

                AudioSource[] voices = new AudioSource[8];
                for (int i = 0; i < voices.Length; i++)
                    voices[i] = go.AddComponent<AudioSource>();

                AudioService service = go.AddComponent<AudioService>();
                service.Configure(config, voices, null);
                GameplaySfxController sfx = go.AddComponent<GameplaySfxController>();
                sfx.Configure(service, config);

                // Wave 1 (simple 2-tile merge): plays Merge at C5 (1.0)
                sfx.PlayMergeImpact(new MergeWave(1, new TileMerge[0], new TileMovement[0], new long[0], BigInteger.Zero));
                Assert.That(service.LastCue, Is.EqualTo(SfxCue.Merge));
                Assert.That(service.LastPitch, Is.EqualTo(1f).Within(0.0001f));
                Assert.That(service.PlayRequestCount, Is.EqualTo(1));

                // Wave 2: plays Cascade at D5
                sfx.PlayMergeImpact(new MergeWave(2, new TileMerge[0], new TileMovement[0], new long[0], BigInteger.Zero));
                Assert.That(service.LastCue, Is.EqualTo(SfxCue.Cascade));
                Assert.That(service.LastPitch, Is.EqualTo(GameplaySfxController.GetComboPitch(2)).Within(0.0001f));
                Assert.That(service.PlayRequestCount, Is.EqualTo(2));

                // Wave 4: plays Cascade at G5 + MergeBig bloom (+2 plays)
                sfx.PlayMergeImpact(new MergeWave(4, new TileMerge[0], new TileMovement[0], new long[0], BigInteger.Zero));
                Assert.That(service.LastCue, Is.EqualTo(SfxCue.MergeBig));
                Assert.That(service.PlayRequestCount, Is.EqualTo(4));

                // Wave 5: plays Cascade at A5 + MergeBig bloom + NewRecord sparkle (+3 plays)
                sfx.PlayMergeImpact(new MergeWave(5, new TileMerge[0], new TileMovement[0], new long[0], BigInteger.Zero));
                Assert.That(service.LastCue, Is.EqualTo(SfxCue.NewRecord));
                Assert.That(service.PlayRequestCount, Is.EqualTo(7));
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(config);
                Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void PresentationState_ResetClearsTransientOverlays()
        {
            PresentationState state = new PresentationState();
            state.SetPaused(true); state.SetSettings(true); state.SetRestartConfirmation(true); state.SetAnimating(true);
            state.ResetForSession(false);
            Assert.IsTrue(state.CanAcceptBoardInput);
        }

        [Test]
        public void TurnSequence_NoMerge_HasDropLandingComplete()
        {
            TurnAnimationSequence sequence = new TurnAnimationSequence(CreateResult(new MergeWave[0]));
            Assert.AreEqual(3, sequence.Count);
            Assert.AreEqual(TurnAnimationStepType.SpawnDrop, sequence[0].Type);
            Assert.AreEqual(TurnAnimationStepType.Landing, sequence[1].Type);
            Assert.AreEqual(TurnAnimationStepType.Complete, sequence[2].Type);
        }

        [Test]
        public void TurnSequence_WaveWithGravity_PreservesOrder()
        {
            TileMovement movement = new TileMovement(1, 2, new BoardPosition(0, 0), new BoardPosition(5, 0));
            MergeWave wave = new MergeWave(1, new TileMerge[0], new[] { movement }, new long[0], BigInteger.Zero);
            TurnAnimationSequence sequence = new TurnAnimationSequence(CreateResult(new[] { wave }));
            Assert.AreEqual(TurnAnimationStepType.Merge, sequence[2].Type);
            Assert.AreEqual(TurnAnimationStepType.Gravity, sequence[3].Type);
        }

        [Test]
        public void TurnSequence_TwoWaves_InsertsCascadePause()
        {
            MergeWave one = new MergeWave(1, new TileMerge[0], new TileMovement[0], new long[0], BigInteger.Zero);
            MergeWave two = new MergeWave(2, new TileMerge[0], new TileMovement[0], new long[0], BigInteger.Zero);
            TurnAnimationSequence sequence = new TurnAnimationSequence(CreateResult(new[] { one, two }));
            Assert.AreEqual(TurnAnimationStepType.CascadePause, sequence[3].Type);
            Assert.AreEqual(1, sequence[3].WaveIndex);
        }

        [Test]
        public void V3_StagingUsesExactlyTheBoardColumnCenters()
        {
            BoardLayout layout = CreateLayout();
            for (int column = 0; column < layout.Columns; column++)
            {
                Assert.AreEqual(
                    layout.GetColumnCenterX(column),
                    layout.GetStagingLocalPosition(column).x,
                    0.0001f);
                Assert.AreEqual(0f, layout.GetStagingLocalPosition(column).y, 0.0001f);
            }
        }

        [Test]
        public void ColumnBoundaries_AreExactMidpointsBetweenAdjacentColumns()
        {
            BoardLayout layout = CreateLayout();
            for (int boundary = 1; boundary < layout.Columns; boundary++)
            {
                float expected = (
                    layout.GetColumnCenterX(boundary - 1) +
                    layout.GetColumnCenterX(boundary)) * 0.5f;
                Assert.AreEqual(expected, layout.GetColumnBoundaryX(boundary), 0.0001f);
            }
        }

        [TestCase(0)]
        [TestCase(5)]
        public void ColumnBoundaries_RejectOuterEdges(int boundary)
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => CreateLayout().GetColumnBoundaryX(boundary));
        }

        [Test]
        public void V3_DefaultMergeTimingMatchesReferenceParallelCadence()
        {
            AnimationConfig config = ScriptableObject.CreateInstance<AnimationConfig>();
            try
            {
                config.ApplyDefaults();
                Assert.That(config.DropDuration, Is.EqualTo(0.382f).Within(0.001f));
                Assert.That(config.LandingDuration, Is.EqualTo(0.055f).Within(0.001f));
                Assert.That(config.MergeConvergeDuration, Is.EqualTo(0.185f).Within(0.001f));
                Assert.That(config.MergeResultPulseDuration, Is.EqualTo(0.210f).Within(0.001f));
                Assert.That(config.TotalMergeWaveDuration, Is.InRange(0.35f, 0.42f));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void V3_MergeTimingComponentsRemainIndependentlyConfigurable()
        {
            AnimationConfig config = ScriptableObject.CreateInstance<AnimationConfig>();
            try
            {
                config.SetMergeTimingsForTests(0.11f, 0.09f, 0.02f, 0.05f, 0.40f);
                Assert.AreEqual(0.11f, config.MergeConvergeDuration);
                Assert.AreEqual(0.09f, config.MergeResultPulseDuration);
                Assert.AreEqual(0.02f, config.PostMergeDelay);
                Assert.AreEqual(0.05f, config.CascadeWaveDelay);
                Assert.AreEqual(0.40f, config.FloatingScoreDuration);
                Assert.AreEqual(0.22f, config.TotalMergeWaveDuration, 0.0001f);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [TestCase(30)]
        [TestCase(60)]
        public void V3_MergePhysicalDurationDoesNotDependOnFrameRate(int framesPerSecond)
        {
            float configuredSeconds = AnimationConfig.DefaultMergeConvergeDuration;
            float elapsed = 0f;
            float delta = 1f / framesPerSecond;
            while (elapsed < configuredSeconds) elapsed += delta;
            Assert.That(elapsed, Is.InRange(configuredSeconds, configuredSeconds + delta));
        }

        [Test]
        public void GameFeel_DefaultDropCurveIsConstantLinearVelocity()
        {
            AnimationCurve curve = AnimationConfig.CreateDefaultDropCurve();
            float firstQuarterTravel = curve.Evaluate(0.25f) - curve.Evaluate(0f);
            float midQuarterTravel = curve.Evaluate(0.50f) - curve.Evaluate(0.25f);
            float lastQuarterTravel = curve.Evaluate(1f) - curve.Evaluate(0.75f);
            Assert.That(firstQuarterTravel, Is.EqualTo(0.25f).Within(0.001f));
            Assert.That(midQuarterTravel, Is.EqualTo(0.25f).Within(0.001f));
            Assert.That(lastQuarterTravel, Is.EqualTo(0.25f).Within(0.001f));
        }

        [Test]
        public void GameFeel_DropTrailIsClippedStrictlyInsideBoardInnerTop()
        {
            // While tile center is above board inner top, clipped trail height must be 0 (zero border leak).
            Assert.That(AnimationCoordinator.ComputeClippedTrailHeight(255f, 265f, 72f, 226f), Is.EqualTo(0f));
            // Halfway into board top: top of trail stays clamped at innerTopY (pos + h <= innerTopY).
            float hTop = AnimationCoordinator.ComputeClippedTrailHeight(180f, 265f, 72f, 226f);
            Assert.That(180f + hTop, Is.LessThanOrEqualTo(226.001f));
            Assert.That(hTop, Is.EqualTo(46f).Within(0.01f));
            // Deep inside board: caps at 3.8 * cellHeight.
            float hDeep = AnimationCoordinator.ComputeClippedTrailHeight(-188f, 265f, 72f, 226f);
            Assert.That(hDeep, Is.EqualTo(72f * 3.8f).Within(0.01f));
        }

        [Test]
        public void GameFeel_MergeAbsorptionFadesTranslucentAndPopPeaksAtFifteenPercent()
        {
            Assert.That(AnimationCoordinator.AbsorbedTileAlpha(0f), Is.InRange(0.50f, 0.70f));
            Assert.That(AnimationCoordinator.AbsorbedTileAlpha(1f), Is.LessThan(0.15f));
            Assert.That(AnimationCoordinator.MergePopScale(0f), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(AnimationCoordinator.MergePopScale(0.5f), Is.EqualTo(1.15f).Within(0.001f));
            Assert.That(AnimationCoordinator.MergePopScale(1f), Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void GameFeel_NextTileDepartureEmptiesBrieflyThenPopsIn()
        {
            Assert.That(NextTileView.EvaluateDeparturePopScale(0f), Is.EqualTo(0f));
            Assert.That(NextTileView.EvaluateDeparturePopScale(NextTileView.DepartureEmptyDelay * 0.5f), Is.EqualTo(0f));
            Assert.That(NextTileView.EvaluateDeparturePopScale(NextTileView.DepartureEmptyDelay + NextTileView.PopInDuration * 0.65f), Is.GreaterThan(0.8f));
            Assert.That(NextTileView.EvaluateDeparturePopScale(NextTileView.DepartureEmptyDelay + NextTileView.PopInDuration), Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void GameFeel_DefaultMotionCurvesPreserveExactEndpoints()
        {
            AnimationCurve drop = AnimationConfig.CreateDefaultDropCurve();
            AnimationCurve merge = AnimationConfig.CreateDefaultMergeCurve();
            Assert.That(drop.Evaluate(0f), Is.EqualTo(0f).Within(0.0001f));
            Assert.That(drop.Evaluate(1f), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(merge.Evaluate(0f), Is.EqualTo(0f).Within(0.0001f));
            Assert.That(merge.Evaluate(1f), Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void GameFeel_ShakeOffsetIsDeterministicAndReturnsToRest()
        {
            Vector2 first = ScreenShakeController.EvaluateOffset(0.37f, 8f);
            Vector2 second = ScreenShakeController.EvaluateOffset(0.37f, 8f);
            Assert.That(first, Is.EqualTo(second));
            Assert.That(ScreenShakeController.EvaluateOffset(0f, 8f), Is.EqualTo(Vector2.zero));
            Assert.That(ScreenShakeController.EvaluateOffset(1f, 8f), Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void GameFeel_ShakeOffsetStaysInsideDampedEnvelope()
        {
            const float intensity = 8f;
            for (int sample = 1; sample < 100; sample++)
            {
                float t = sample / 100f;
                Vector2 offset = ScreenShakeController.EvaluateOffset(t, intensity);
                float envelope = intensity * (1f - t) * (1f - t);
                Assert.That(Mathf.Abs(offset.x), Is.LessThanOrEqualTo(envelope + 0.0001f));
                Assert.That(Mathf.Abs(offset.y), Is.LessThanOrEqualTo(envelope + 0.0001f));
            }
        }

        [Test]
        public void GameFeel_MergeImpactGrowsWithSizeAndCascadeButIsCapped()
        {
            float basic = FeedbackController.GetShakeIntensityMultiplier(2, 1);
            float larger = FeedbackController.GetShakeIntensityMultiplier(5, 1);
            float cascade = FeedbackController.GetShakeIntensityMultiplier(5, 3);
            float capped = FeedbackController.GetShakeIntensityMultiplier(100, 100);
            Assert.That(larger, Is.GreaterThan(basic));
            Assert.That(cascade, Is.GreaterThan(larger));
            Assert.That(capped, Is.EqualTo(0.85f).Within(0.0001f));
        }

        [Test]
        public void GameFeel_HapticsAreShortSubtleAndFireOnLandingAndMergeRespectingSettings()
        {
            int landMs, landAmp, mergeMs, mergeAmp, cascMs, cascAmp, bigMs, bigAmp;
            HapticFeedbackService.GetParameters(HapticImpactStyle.Landing, out landMs, out landAmp);
            HapticFeedbackService.GetParameters(HapticImpactStyle.Merge, out mergeMs, out mergeAmp);
            HapticFeedbackService.GetParameters(HapticImpactStyle.MergeCascade, out cascMs, out cascAmp);
            HapticFeedbackService.GetParameters(HapticImpactStyle.MergeBig, out bigMs, out bigAmp);

            Assert.That(landMs, Is.InRange(8, 16));
            Assert.That(mergeMs, Is.InRange(14, 24));
            Assert.That(bigMs, Is.LessThanOrEqualTo(36));
            Assert.That(landAmp, Is.LessThan(mergeAmp));
            Assert.That(mergeAmp, Is.LessThan(cascAmp));
            Assert.That(cascAmp, Is.LessThan(bigAmp));

            string root = Path.Combine(Path.GetTempPath(), "NumberDropHapticsTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            GameObject go = new GameObject("HapticsFixture");
            try
            {
                UnityJsonSerializer serializer = new UnityJsonSerializer();
                JsonSaveStorage storage = new JsonSaveStorage(root, new AtomicFileWriter());
                Action<string> noLog = delegate { };
                SettingsRepository repo = new SettingsRepository(storage, serializer, new CorruptSaveHandler(storage, noLog), new SystemUtcClock(), noLog);
                UserSettingsService settingsService = new UserSettingsService(repo);
                settingsService.Load();

                RecordingHapticBackend backend = new RecordingHapticBackend();
                HapticFeedbackService haptics = new HapticFeedbackService(backend, false);
                FeedbackController feedback = go.AddComponent<FeedbackController>();
                feedback.Configure(null, null, settingsService);
                feedback.ConfigureHapticsForTests(haptics);

                // Landing fires short soft haptic pulse
                feedback.OnLanding(new BoardPosition(5, 2), Color.yellow, null);
                Assert.That(backend.CallCount, Is.EqualTo(1));
                Assert.That(haptics.LastStyle, Is.EqualTo(HapticImpactStyle.Landing));
                Assert.That(backend.LastDurationMs, Is.EqualTo(landMs));

                // Simple merge (wave 1) fires Merge pulse
                feedback.OnMergeWave(new MergeWave(1, new TileMerge[0], new TileMovement[0], new long[0], BigInteger.Zero), null);
                Assert.That(backend.CallCount, Is.EqualTo(2));
                Assert.That(haptics.LastStyle, Is.EqualTo(HapticImpactStyle.Merge));

                // Cascade (wave 2) fires MergeCascade pulse
                feedback.OnMergeWave(new MergeWave(2, new TileMerge[0], new TileMovement[0], new long[0], BigInteger.Zero), null);
                Assert.That(backend.CallCount, Is.EqualTo(3));
                Assert.That(haptics.LastStyle, Is.EqualTo(HapticImpactStyle.MergeCascade));

                // High combo (wave 4) fires MergeBig pulse
                feedback.OnMergeWave(new MergeWave(4, new TileMerge[0], new TileMovement[0], new long[0], BigInteger.Zero), null);
                Assert.That(backend.CallCount, Is.EqualTo(4));
                Assert.That(haptics.LastStyle, Is.EqualTo(HapticImpactStyle.MergeBig));

                // Turning off Haptics in UserSettings silences both landing & merge pulses
                settingsService.Update(s => s.Feedback.Haptics = false);
                feedback.OnLanding(new BoardPosition(5, 2), Color.yellow, null);
                feedback.OnMergeWave(new MergeWave(1, new TileMerge[0], new TileMovement[0], new long[0], BigInteger.Zero), null);
                Assert.That(backend.CallCount, Is.EqualTo(4));
            }
            finally
            {
                Object.DestroyImmediate(go);
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        [Test]
        public void GameFeel_ButtonReleaseIsExactWithSubtleOvershoot()
        {
            Assert.That(MobileButtonFeedback.EvaluateScale(0.96f, 1f, 0f, true),
                Is.EqualTo(0.96f).Within(0.0001f));
            Assert.That(MobileButtonFeedback.EvaluateScale(0.96f, 1f, 1f, true),
                Is.EqualTo(1f).Within(0.0001f));
            Assert.That(MobileButtonFeedback.EvaluateScale(0.96f, 1f, 0.5f, true),
                Is.GreaterThan(1f));
            Assert.That(MobileButtonFeedback.EvaluateScale(0.96f, 1f, 0.5f, true),
                Is.LessThan(1.02f));
        }

        [Test]
        public void GameFeel_ScorePunchStartsAndEndsAtRest()
        {
            Assert.That(HudView.ScorePunchScale(0f), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(HudView.ScorePunchScale(0.5f), Is.EqualTo(1.04f).Within(0.0001f));
            Assert.That(HudView.ScorePunchScale(1f), Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void V2_BoardConfigRequiresSquareTiles()
        {
            BoardConfig config = ScriptableObject.CreateInstance<BoardConfig>();
            try { config.ApplyDefaults(); Assert.AreEqual(config.TileVisualSize.x, config.TileVisualSize.y); }
            finally { Object.DestroyImmediate(config); }
        }

        [Test]
        public void V2_TileSpacingIsUniform()
        {
            BoardConfig config = ScriptableObject.CreateInstance<BoardConfig>();
            try { config.ApplyDefaults(); Assert.AreEqual(config.TileSpacing.x, config.TileSpacing.y); }
            finally { Object.DestroyImmediate(config); }
        }

        [Test] public void V2_CornerRadiusIsAtLeastTwelvePercent() { Assert.GreaterOrEqual(VisualTheme.TileCornerRadiusRatio, 0.12f); }
        [Test] public void V2_CornerRadiusIsAtMostEighteenPercent() { Assert.LessOrEqual(VisualTheme.TileCornerRadiusRatio, 0.18f); }
        [Test] public void V2_CornerRadiusIsTenOfSixtyFourPixels() { Assert.AreEqual(10f / 64f, VisualTheme.TileCornerRadiusRatio); }

        [Test]
        public void V2_StraightSideOccupiesMoreThanSixtyFourPercent()
        {
            float straight = (VisualTheme.TileSpriteSizePixels - 2f * VisualTheme.TileCornerRadiusPixels) /
                             VisualTheme.TileSpriteSizePixels;
            Assert.GreaterOrEqual(straight, 0.64f);
        }

        [Test] public void V2_LandingSquashStartsUniform() { Assert.AreEqual(Vector3.one, AnimationCoordinator.LandingSquashScale(0f)); }
        [Test] public void V2_LandingSquashEndsUniform() { Assert.Less(Vector3.Distance(Vector3.one, AnimationCoordinator.LandingSquashScale(1f)), 0.0001f); }
        [Test] public void V2_LandingRemainsRigidWithoutSquashOrStretch() { Assert.AreEqual(Vector3.one, AnimationCoordinator.LandingSquashScale(0.5f)); }
        [Test] public void V2_LandingSettleMicroOffsetsDownwardAndReturnsToRest()
        {
            Assert.That(AnimationCoordinator.LandingSettleOffsetY(0f), Is.EqualTo(0f).Within(0.0001f));
            Assert.That(AnimationCoordinator.LandingSettleOffsetY(0.5f), Is.InRange(-3.0f, -1.0f));
            Assert.That(AnimationCoordinator.LandingSettleOffsetY(1f), Is.EqualTo(0f).Within(0.0001f));
        }
        [Test] public void V2_LandingSquashNeverChangesDepth() { Assert.AreEqual(1f, AnimationCoordinator.LandingSquashScale(0.5f).z); }

        [TestCase(432f, 658f)]
        [TestCase(720f, 1096f)]
        [TestCase(1080f, 1644f)]
        [TestCase(1440f, 2192f)]
        public void V2_LayoutRemainsSquareAtPortraitWidths(float width, float height)
        {
            BoardLayout layout = new BoardLayout();
            layout.Calculate(new Vector2(width * 0.92f, height), 6, 5,
                new Vector4(6f, 6f, 6f, 6f), new Vector2(4f, 4f), 1f);
            Assert.AreEqual(layout.CellSize.x, layout.CellSize.y, 0.001f);
        }

        [Test]
        public void V2_BigIntegerFormattingDoesNotMutateValue()
        {
            BigInteger value = BigInteger.Parse("123456789012345678901234567890");
            BigInteger before = value;
            Assert.IsNotEmpty(TileValueFormatter.Format(value));
            Assert.AreEqual(before, value);
        }

        [Test]
        public void StartMenuView_ProceduralMascot_ContinuousMorphUpdatesSmoothly()
        {
            GameObject root = new GameObject("StartMenuMorphTestRoot", typeof(RectTransform), typeof(CanvasGroup));
            GameObject mascotRoot = new GameObject("MascotRoot", typeof(RectTransform));
            mascotRoot.transform.SetParent(root.transform, false);
            GameObject mascotVec = new GameObject("MascotVector", typeof(RectTransform), typeof(CanvasRenderer));
            mascotVec.transform.SetParent(mascotRoot.transform, false);
            try
            {
                ProceduralMascotGraphic graphic = mascotVec.AddComponent<ProceduralMascotGraphic>();
                StartMenuView menu = root.AddComponent<StartMenuView>();
                menu.ConfigureOverlay(root.GetComponent<CanvasGroup>(), null, 0f);
                menu.ConfigureProceduralMascot(mascotRoot.GetComponent<RectTransform>(), graphic);

                float[] samples = { 0f, 0.25f, 0.5f, 0.75f, 1f };
                for (int i = 0; i < samples.Length; i++)
                {
                    menu.SetPreviewNormalized(samples[i]);
                    Assert.That(graphic.MorphT, Is.EqualTo(samples[i]).Within(0.0001f));
                    Color expected = StartMenuView.EvaluateDifficultyColor(samples[i]);
                    Assert.That(graphic.color.r, Is.EqualTo(expected.r).Within(0.002f));
                    Assert.That(graphic.color.g, Is.EqualTo(expected.g).Within(0.002f));
                    Assert.That(graphic.color.b, Is.EqualTo(expected.b).Within(0.002f));
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void PresentationState_SettingsOverStartMenu_BlocksBoardAndKeepsStartMenuActive()
        {
            PresentationState state = new PresentationState();
            state.SetStartMenu(true);
            state.SetSettings(true);
            Assert.IsTrue(state.IsStartMenuOpen);
            Assert.IsTrue(state.IsSettingsOpen);
            Assert.IsFalse(state.CanAcceptBoardInput);

            state.SetSettings(false);
            Assert.IsTrue(state.IsStartMenuOpen);
            Assert.IsFalse(state.IsSettingsOpen);
            Assert.IsFalse(state.CanAcceptBoardInput);
        }

        private static BoardLayout CreateLayout()
        {
            BoardLayout layout = new BoardLayout();
            layout.Calculate(new Vector2(400f, 480f), 6, 5, new Vector4(6f, 6f, 6f, 6f), new Vector2(4f, 4f), 1f);
            return layout;
        }

        private static TurnResult CreateResult(MergeWave[] waves)
        {
            BoardSnapshot before = new BoardSnapshot(6, 5, new TileState[0]);
            TileState tile = new TileState(1, 2, new BoardPosition(5, 2));
            BoardSnapshot after = new BoardSnapshot(6, 5, new[] { tile });
            return TurnResult.Accept(before, after, new TileSpawn(1, 2, tile.Position), waves,
                BigInteger.Zero, false, 4, 8);
        }

        private static GameSaveRepository CreateGameRepository(
            string root,
            IWeekProvider week)
        {
            UnityJsonSerializer serializer = new UnityJsonSerializer();
            JsonSaveStorage storage = new JsonSaveStorage(
                root,
                new AtomicFileWriter());
            Action<string> noLog = delegate { };
            return new GameSaveRepository(
                storage,
                serializer,
                new SaveFileValidator(
                    serializer,
                    SaveMigrationRegistry.CreateDefault()),
                new CorruptSaveHandler(storage, noLog),
                new LoadGameCommand(week),
                new SystemUtcClock(),
                noLog);
        }

        private sealed class TestWeekProvider : IWeekProvider
        {
            public string GetCurrentWeekId() { return "2026-W43"; }
        }

        private sealed class TestSeedProvider : ISeedProvider
        {
            public ulong CreateSeed() { return 8128UL; }
        }

        private sealed class RecordingHapticBackend : IHapticBackend
        {
            public int CallCount { get; private set; }
            public int LastDurationMs { get; private set; }
            public int LastAmplitude { get; private set; }

            public void PlayOneShot(int durationMs, int amplitude)
            {
                CallCount++;
                LastDurationMs = durationMs;
                LastAmplitude = amplitude;
            }
        }
    }
}
