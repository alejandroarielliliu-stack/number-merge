using System;
using System.Collections;
using System.Collections.Generic;
using NumberDrop.Config;
using NumberDrop.Domain;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.UI;

namespace NumberDrop.Presentation
{
    public enum TurnAnimationStepType
    {
        SpawnDrop,
        Landing,
        Merge,
        Gravity,
        CascadePause,
        Complete
    }

    public readonly struct TurnAnimationStep
    {
        public TurnAnimationStep(TurnAnimationStepType type, int waveIndex)
        { Type = type; WaveIndex = waveIndex; }
        public TurnAnimationStepType Type { get; }
        public int WaveIndex { get; }
    }

    public sealed class TurnAnimationSequence
    {
        private readonly TurnAnimationStep[] _steps;

        public TurnAnimationSequence(TurnResult result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            List<TurnAnimationStep> steps = new List<TurnAnimationStep>();
            if (result.Accepted && result.Spawn.HasValue)
            {
                steps.Add(new TurnAnimationStep(TurnAnimationStepType.SpawnDrop, 0));
                steps.Add(new TurnAnimationStep(TurnAnimationStepType.Landing, 0));
                MergeWave[] waves = result.GetWaves();
                for (int i = 0; i < waves.Length; i++)
                {
                    steps.Add(new TurnAnimationStep(TurnAnimationStepType.Merge, waves[i].Index));
                    if (waves[i].GetGravityMovements().Length > 0)
                        steps.Add(new TurnAnimationStep(TurnAnimationStepType.Gravity, waves[i].Index));
                    if (i < waves.Length - 1)
                        steps.Add(new TurnAnimationStep(TurnAnimationStepType.CascadePause, waves[i].Index));
                }
            }
            steps.Add(new TurnAnimationStep(TurnAnimationStepType.Complete, result.WaveCount));
            _steps = steps.ToArray();
        }

        public int Count { get { return _steps.Length; } }
        public TurnAnimationStep this[int index] { get { return _steps[index]; } }
        public TurnAnimationStep[] GetSteps() { return (TurnAnimationStep[])_steps.Clone(); }
    }

    [DisallowMultipleComponent]
    public sealed class AnimationCoordinator : MonoBehaviour
    {
        private static readonly ProfilerMarker TileAnimationMarker =
            new ProfilerMarker("NumberDrop.TileAnimation");
        [SerializeField] private BoardView boardView;
        [SerializeField] private AnimationConfig config;
        [SerializeField] private Image dropTrail;
        private Coroutine _routine;
        private Coroutine _trailFadeRoutine;
        private Action _completion;
        private BoardSnapshot _lastAuthoritative;

        public bool IsAnimating { get { return _routine != null; } }
        public TurnAnimationSequence ActiveSequence { get; private set; }
        public event Action<MergeWave> WaveStarted;
        public event Action LandingReached;
        public event Action<BoardPosition, Color> LandingImpacted;
        public event Action<MergeWave> MergeImpacted;
        public float LastDropStartY { get { return _lastDropStartY; } private set { _lastDropStartY = value; } }
        private float _lastDropStartY;
        public float PlaybackSpeed { get; private set; } = 1f;

        public void Configure(BoardView board, AnimationConfig animationConfig)
        { boardView = board; config = animationConfig; }

        public void ConfigureTrail(Image trailImage)
        {
            dropTrail = trailImage;
            if (dropTrail != null) dropTrail.gameObject.SetActive(false);
        }

        public void SetPlaybackSpeed(float speed)
        {
            if (float.IsNaN(speed) || float.IsInfinity(speed) || speed <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(speed));
            }

            PlaybackSpeed = speed;
        }

        public float EstimateScoreAnimationDuration(TurnResult result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            float drop = config == null
                ? AnimationConfig.DefaultDropDuration
                : config.DropDuration;
            float merge = config == null
                ? AnimationConfig.DefaultMergeConvergeDuration
                : config.MergeDuration;
            return Mathf.Max(
                0.02f,
                (drop + result.WaveCount * merge) / PlaybackSpeed);
        }

        public bool Play(TurnResult result, Action completion)
        {
            if (boardView == null || result == null || !result.Spawn.HasValue) return false;
            Vector2 start = boardView.GetSpawnEntryPosition(result.Spawn.Value.Position.Column);
            return Play(result, start, SpawnScale, completion);
        }

        public bool Play(
            TurnResult result,
            Vector2 dropStart,
            float startScale,
            Action completion)
        {
            if (result == null || !result.Accepted || !result.Spawn.HasValue || boardView == null) return false;
            if (_routine != null) return false;
            ActiveSequence = new TurnAnimationSequence(result);
            _lastAuthoritative = result.After;
            _completion = completion;
            LastDropStartY = dropStart.y;
            using (TileAnimationMarker.Auto())
                _routine = StartCoroutine(PlayRoutine(result, dropStart, startScale));
            return true;
        }

        public void CancelAndSynchronize(BoardState authoritativeBoard)
        {
            CancelAndSynchronize(authoritativeBoard == null ? null : authoritativeBoard.CreateSnapshot());
        }

        public void CancelAndSynchronize()
        {
            CancelAndSynchronize(_lastAuthoritative);
        }

        public void CancelAndSynchronize(BoardSnapshot authoritativeBoard)
        {
            if (_routine != null) StopCoroutine(_routine);
            _routine = null;
            if (_trailFadeRoutine != null) StopCoroutine(_trailFadeRoutine);
            _trailFadeRoutine = null;
            if (dropTrail != null) dropTrail.gameObject.SetActive(false);
            _completion = null;
            ActiveSequence = null;
            _lastAuthoritative = null;
            if (authoritativeBoard != null && boardView != null) boardView.Synchronize(authoritativeBoard);
        }

        private IEnumerator PlayRoutine(
            TurnResult result,
            Vector2 dropStart,
            float startScale)
        {
            TileSpawn spawn = result.Spawn.Value;
            TileView dropped = boardView.AddSpawn(spawn);
            RectTransform dropRect = dropped.RectTransform;
            Vector2 end = boardView.GetPosition(spawn.Position);
            Color tileColor = boardView.GetVisualStyle(spawn.Value).Fill;
            dropRect.anchoredPosition = dropStart;
            dropRect.localScale = Vector3.one * startScale;

            float rowPitch = boardView.Layout.CellSize.y + boardView.Layout.Spacing.y;
            float fullTravel = Mathf.Max(1f, boardView.Layout.Rows * rowPitch);
            float actualTravel = Mathf.Max(0f, dropStart.y - end.y);
            float distanceFactor = Mathf.Clamp(actualTravel / fullTravel, 0.14f, 1.15f);

            yield return AnimateDropWithTrail(
                dropRect,
                dropStart,
                end,
                startScale,
                1f,
                DropDuration * distanceFactor,
                DropCurve,
                tileColor);
            dropped.SetPosition(spawn.Position);

            MergeWave[] waves = result.GetWaves();
            Action landed = LandingReached;
            if (landed != null) landed();

            if (waves.Length == 0)
            {
                // Clean landing: micro vertical settle (zero squash/stretch) + crisp bottom-edge sparks.
                Action<BoardPosition, Color> impacted = LandingImpacted;
                if (impacted != null) impacted(spawn.Position, tileColor);
                yield return SettleLanding(dropRect, end, LandingDuration);
            }

            for (int waveIndex = 0; waveIndex < waves.Length; waveIndex++)
            {
                Action<MergeWave> waveStarted = WaveStarted;
                if (waveStarted != null) waveStarted(waves[waveIndex]);
                yield return AnimateMergeWave(waves[waveIndex]);
                if (waveIndex < waves.Length - 1 && CascadeWaveDelay > 0f)
                    yield return Delay(CascadeWaveDelay);
            }

            boardView.Synchronize(result.After);
            Action completed = _completion;
            _completion = null;
            _routine = null;
            ActiveSequence = null;
            if (completed != null) completed();
        }

        private IEnumerator AnimateMergeWave(MergeWave wave)
        {
            TileMerge[] merges = wave.GetMerges();
            List<TileView> absorbedViews = new List<TileView>();
            List<Vector2> absorbedStarts = new List<Vector2>();
            List<Vector2> absorbedEnds = new List<Vector2>();
            List<TileView> survivors = new List<TileView>();
            for (int i = 0; i < merges.Length; i++)
            {
                TileMerge merge = merges[i];
                TileView survivor;
                if (!boardView.TryGetTile(merge.SurvivorBefore.Id, out survivor)) continue;
                boardView.MoveToAnimatedLayer(survivor);
                if (!survivors.Contains(survivor)) survivors.Add(survivor);
                TileState[] absorbed = merge.GetAbsorbedTiles();
                for (int j = 0; j < absorbed.Length; j++)
                {
                    TileView view;
                    if (!boardView.TryGetTile(absorbed[j].Id, out view)) continue;
                    boardView.MoveToAnimatedLayer(view);
                    absorbedViews.Add(view);
                    absorbedStarts.Add(view.RectTransform.anchoredPosition);
                    absorbedEnds.Add(survivor.RectTransform.anchoredPosition);
                }
            }

            // Ensure absorbed tiles slide cleanly underneath the opaque survivor (and above dropTrail).
            if (dropTrail != null) dropTrail.transform.SetAsFirstSibling();
            for (int i = 0; i < survivors.Count; i++)
                survivors[i].transform.SetAsLastSibling();

            // Converge (first 60% = translucent glide into survivor; final 40% = crisp anticipation beat).
            float duration = MergeConvergeDuration;
            if (duration > 0f)
            {
                const float slideFraction = 0.60f;
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float norm = Mathf.Clamp01(elapsed / duration);
                    if (norm < slideFraction)
                    {
                        float slideNorm = Mathf.Clamp01(norm / slideFraction);
                        float t = MergeCurve.Evaluate(slideNorm);
                        float alpha = AbsorbedTileAlpha(slideNorm);
                        for (int i = 0; i < absorbedViews.Count; i++)
                        {
                            RectTransform rect = absorbedViews[i].RectTransform;
                            rect.anchoredPosition = Vector2.LerpUnclamped(absorbedStarts[i], absorbedEnds[i], t);
                            rect.localScale = Vector3.one;
                            absorbedViews[i].SetAlpha(alpha);
                        }
                    }
                    else
                    {
                        for (int i = 0; i < absorbedViews.Count; i++)
                        {
                            absorbedViews[i].RectTransform.anchoredPosition = absorbedEnds[i];
                            absorbedViews[i].SetAlpha(0f);
                        }
                    }
                    yield return null;
                }
            }

            for (int i = 0; i < absorbedViews.Count; i++) boardView.Release(absorbedViews[i].TileId);
            for (int i = 0; i < merges.Length; i++)
            {
                TileMerge merge = merges[i];
                TileView survivor;
                if (!boardView.TryGetTile(merge.SurvivorAfter.Id, out survivor)) continue;
                boardView.SetTileValueAndPosition(merge.SurvivorAfter.Id, merge.SurvivorAfter);
                survivor.ResetVisualState();
                survivor.transform.SetAsLastSibling();
            }

            Action<MergeWave> impacted = MergeImpacted;
            if (impacted != null) impacted(wave);

            // Pop (1.00x -> 1.15x -> 1.00x) runs IN PARALLEL with gravity settling, matching the reference video.
            TileMovement[] movements = wave.GetGravityMovements();
            TileView[] gravViews = new TileView[movements.Length];
            Vector2[] gravStarts = new Vector2[movements.Length];
            Vector2[] gravEnds = new Vector2[movements.Length];
            int maxRowDelta = 1;
            for (int i = 0; i < movements.Length; i++)
            {
                boardView.TryGetTile(movements[i].TileId, out gravViews[i]);
                if (gravViews[i] == null) continue;
                boardView.MoveToAnimatedLayer(gravViews[i]);
                gravStarts[i] = gravViews[i].RectTransform.anchoredPosition;
                gravEnds[i] = boardView.GetPosition(movements[i].To);
                int delta = Mathf.Abs(movements[i].To.Row - movements[i].From.Row);
                if (delta > maxRowDelta) maxRowDelta = delta;
            }
            for (int i = 0; i < survivors.Count; i++)
                if (survivors[i] != null) survivors[i].transform.SetAsLastSibling();

            float pulseDuration = MergeResultPulseDuration;
            float gravityDuration = movements.Length > 0
                ? Mathf.Max(pulseDuration, (0.185f + Mathf.Max(0, maxRowDelta - 1) * 0.055f) / PlaybackSpeed)
                : 0f;
            float combinedDuration = Mathf.Max(pulseDuration, gravityDuration);

            if (combinedDuration > 0f)
            {
                float elapsed = 0f;
                while (elapsed < combinedDuration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    if (pulseDuration > 0f && survivors.Count > 0)
                    {
                        float pulseNorm = Mathf.Clamp01(elapsed / pulseDuration);
                        float scale = MergePopScale(pulseNorm);
                        for (int i = 0; i < survivors.Count; i++)
                        {
                            if (survivors[i] != null)
                                survivors[i].RectTransform.localScale = Vector3.one * scale;
                        }
                    }

                    if (gravityDuration > 0f && gravViews.Length > 0)
                    {
                        // Begin falling after a crisp 1-frame beat so the value flip reads cleanly while expanding.
                        float gravNorm = Mathf.Clamp01((elapsed / gravityDuration - 0.05f) / 0.90f);
                        float eased = gravNorm * gravNorm * (3f - 2f * gravNorm);
                        for (int i = 0; i < gravViews.Length; i++)
                        {
                            if (gravViews[i] != null)
                                gravViews[i].RectTransform.anchoredPosition =
                                    Vector2.LerpUnclamped(gravStarts[i], gravEnds[i], eased);
                        }
                    }
                    yield return null;
                }
            }

            for (int i = 0; i < survivors.Count; i++)
                if (survivors[i] != null) survivors[i].RectTransform.localScale = Vector3.one;
            for (int i = 0; i < gravViews.Length; i++)
                if (gravViews[i] != null) boardView.PlaceAt(gravViews[i], movements[i].To);

            if (PostMergeDelay > 0f) yield return Delay(PostMergeDelay);
        }

        public static Vector3 LandingSquashScale(float normalizedTime)
        {
            // Reference parity: crisp arcade block stays 100% rigid (no squash/stretch deformation).
            return Vector3.one;
        }

        public static float LandingSettleOffsetY(float normalizedTime)
        {
            float t = Mathf.Clamp01(normalizedTime);
            if (t <= 0f || t >= 1f) return 0f;
            return -Mathf.Sin(t * Mathf.PI) * 2.5f * (1f - t * 0.35f);
        }

        public static float AbsorbedTileAlpha(float slideNormalizedTime)
        {
            float t = Mathf.Clamp01(slideNormalizedTime);
            return Mathf.Lerp(0.62f, 0.08f, t);
        }

        public static float MergePopScale(float normalizedTime)
        {
            float t = Mathf.Clamp01(normalizedTime);
            return 1f + Mathf.Sin(t * Mathf.PI) * 0.15f;
        }

        private static IEnumerator SettleLanding(RectTransform rect, Vector2 restPos, float duration)
        {
            if (duration <= 0f)
            {
                rect.anchoredPosition = restPos;
                rect.localScale = Vector3.one;
                yield break;
            }
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                rect.anchoredPosition = restPos + new Vector2(0f, LandingSettleOffsetY(t));
                rect.localScale = Vector3.one;
                yield return null;
            }
            rect.anchoredPosition = restPos;
            rect.localScale = Vector3.one;
        }

        public static float ComputeClippedTrailHeight(
            float tileY,
            float dropStartY,
            float cellHeight,
            float innerTopY)
        {
            float maxTrailHeight = cellHeight * 3.8f;
            float travel = Mathf.Max(0f, dropStartY - tileY);
            float desiredHeight = Mathf.Min(maxTrailHeight, travel + cellHeight * 0.65f);
            float maxAllowedHeight = Mathf.Max(0f, innerTopY - tileY);
            return Mathf.Min(desiredHeight, maxAllowedHeight);
        }

        private IEnumerator AnimateDropWithTrail(
            RectTransform rect,
            Vector2 start,
            Vector2 end,
            float startScale,
            float endScale,
            float duration,
            AnimationCurve curve,
            Color tileColor)
        {
            float cellWidth = boardView == null ? 72f : boardView.Layout.CellSize.x;
            float cellHeight = boardView == null ? 72f : boardView.Layout.CellSize.y;
            float maxTrailHeight = cellHeight * 3.8f;
            float innerTopY = boardView != null && boardView.InnerTopY > 0f
                ? boardView.InnerTopY
                : (boardView == null ? 240f : boardView.Layout.ContentSize.y * 0.5f);

            if (dropTrail != null)
            {
                if (_trailFadeRoutine != null) { StopCoroutine(_trailFadeRoutine); _trailFadeRoutine = null; }
                dropTrail.gameObject.SetActive(true);
                dropTrail.transform.SetAsFirstSibling();
                Color trailColor = tileColor;
                trailColor.a = 0.54f;
                dropTrail.color = trailColor;
                dropTrail.rectTransform.sizeDelta = new Vector2(cellWidth, 0f);
                dropTrail.rectTransform.anchoredPosition = start;
            }

            if (duration <= 0f)
            {
                rect.anchoredPosition = end;
                rect.localScale = Vector3.one * endScale;
                if (dropTrail != null) dropTrail.gameObject.SetActive(false);
                yield break;
            }

            float finalTrailHeight = 0f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = curve.Evaluate(Mathf.Clamp01(elapsed / duration));
                Vector2 pos = Vector2.LerpUnclamped(start, end, t);
                rect.anchoredPosition = pos;
                rect.localScale = Vector3.one * Mathf.LerpUnclamped(startScale, endScale, t);
                if (dropTrail != null)
                {
                    finalTrailHeight = ComputeClippedTrailHeight(pos.y, start.y, cellHeight, innerTopY);
                    RectTransform tr = dropTrail.rectTransform;
                    tr.sizeDelta = new Vector2(cellWidth, finalTrailHeight);
                    tr.anchoredPosition = new Vector2(pos.x, pos.y);
                }
                yield return null;
            }

            rect.anchoredPosition = end;
            rect.localScale = Vector3.one * endScale;
            if (dropTrail != null && isActiveAndEnabled)
            {
                finalTrailHeight = ComputeClippedTrailHeight(end.y, start.y, cellHeight, innerTopY);
                RectTransform tr = dropTrail.rectTransform;
                tr.sizeDelta = new Vector2(cellWidth, finalTrailHeight);
                tr.anchoredPosition = end;
                if (finalTrailHeight > 1f)
                {
                    float retractDuration = Mathf.Clamp(0.25f * (finalTrailHeight / Mathf.Max(1f, maxTrailHeight)), 0.08f, 0.25f) / PlaybackSpeed;
                    _trailFadeRoutine = StartCoroutine(RetractTrailIntoTile(cellWidth, finalTrailHeight, retractDuration));
                }
                else
                {
                    dropTrail.gameObject.SetActive(false);
                }
            }
            else if (dropTrail != null)
            {
                dropTrail.gameObject.SetActive(false);
            }
        }

        private IEnumerator RetractTrailIntoTile(float width, float startHeight, float duration)
        {
            if (dropTrail == null) yield break;
            RectTransform tr = dropTrail.rectTransform;
            Color startColor = dropTrail.color;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float currentHeight = Mathf.Max(0f, startHeight * (1f - t));
                tr.sizeDelta = new Vector2(width, currentHeight);
                float alphaFactor = t > 0.65f ? 1f - ((t - 0.65f) / 0.35f) : 1f;
                Color c = startColor;
                c.a = startColor.a * alphaFactor;
                dropTrail.color = c;
                yield return null;
            }
            dropTrail.gameObject.SetActive(false);
            _trailFadeRoutine = null;
        }

        private static IEnumerator AnimatePositionAndScale(
            RectTransform rect, Vector2 start, Vector2 end, float startScale, float endScale,
            float duration, AnimationCurve curve)
        {
            if (duration <= 0f)
            {
                rect.anchoredPosition = end;
                rect.localScale = Vector3.one * endScale;
                yield break;
            }
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = curve.Evaluate(Mathf.Clamp01(elapsed / duration));
                rect.anchoredPosition = Vector2.LerpUnclamped(start, end, t);
                rect.localScale = Vector3.one * Mathf.LerpUnclamped(startScale, endScale, t);
                yield return null;
            }
            rect.anchoredPosition = end;
            rect.localScale = Vector3.one * endScale;
        }

        private static IEnumerator Delay(float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration) { elapsed += Time.unscaledDeltaTime; yield return null; }
        }

        private float DropDuration { get { return (config == null ? AnimationConfig.DefaultDropDuration : config.DropDuration) / PlaybackSpeed; } }
        private float LandingDuration { get { return (config == null ? AnimationConfig.DefaultLandingDuration : config.LandingDuration) / PlaybackSpeed; } }
        private float MergeConvergeDuration { get { return (config == null ? AnimationConfig.DefaultMergeConvergeDuration : config.MergeConvergeDuration) / PlaybackSpeed; } }
        private float MergeResultPulseDuration { get { return (config == null ? AnimationConfig.DefaultMergeResultPulseDuration : config.MergeResultPulseDuration) / PlaybackSpeed; } }
        private float PostMergeDelay { get { return (config == null ? AnimationConfig.DefaultPostMergeDelay : config.PostMergeDelay) / PlaybackSpeed; } }
        private float CascadeWaveDelay { get { return (config == null ? AnimationConfig.DefaultCascadeWaveDelay : config.CascadeWaveDelay) / PlaybackSpeed; } }
        private float SpawnScale { get { return config == null ? AnimationConfig.DefaultSpawnScale : config.SpawnScale; } }
        private AnimationCurve DropCurve { get { return config == null || config.DropCurve == null ? AnimationCurve.Linear(0,0,1,1) : config.DropCurve; } }
        private AnimationCurve MergeCurve { get { return config == null || config.MergeCurve == null ? AnimationCurve.Linear(0,0,1,1) : config.MergeCurve; } }
    }
}
