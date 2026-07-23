using System;
using System.Collections;
using System.Collections.Generic;
using NumberDrop.Config;
using NumberDrop.Domain;
using Unity.Profiling;
using UnityEngine;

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
        private Coroutine _routine;
        private Action _completion;
        private BoardSnapshot _lastAuthoritative;

        public bool IsAnimating { get { return _routine != null; } }
        public TurnAnimationSequence ActiveSequence { get; private set; }
        public event Action<MergeWave> WaveStarted;

        public void Configure(BoardView board, AnimationConfig animationConfig)
        { boardView = board; config = animationConfig; }

        public bool Play(TurnResult result, Action completion)
        {
            if (result == null || !result.Accepted || !result.Spawn.HasValue || boardView == null) return false;
            if (_routine != null) return false;
            ActiveSequence = new TurnAnimationSequence(result);
            _lastAuthoritative = result.After;
            _completion = completion;
            using (TileAnimationMarker.Auto())
                _routine = StartCoroutine(PlayRoutine(result));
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
            _completion = null;
            ActiveSequence = null;
            _lastAuthoritative = null;
            if (authoritativeBoard != null && boardView != null) boardView.Synchronize(authoritativeBoard);
        }

        private IEnumerator PlayRoutine(TurnResult result)
        {
            TileSpawn spawn = result.Spawn.Value;
            TileView dropped = boardView.AddSpawn(spawn);
            RectTransform dropRect = dropped.RectTransform;
            Vector2 start = boardView.GetSpawnEntryPosition(spawn.Position.Column);
            Vector2 end = boardView.GetPosition(spawn.Position);
            dropRect.anchoredPosition = start;
            dropRect.localScale = Vector3.one * SpawnScale;
            float distanceFactor = Mathf.Max(0.35f, (spawn.Position.Row + 1f) / Mathf.Max(1f, boardView.Layout.Rows));
            yield return AnimatePositionAndScale(dropRect, start, end, SpawnScale, 1f, DropDuration * distanceFactor, DropCurve);
            dropped.SetPosition(spawn.Position);
            yield return Pulse(dropRect, LandingDuration);

            MergeWave[] waves = result.GetWaves();
            for (int waveIndex = 0; waveIndex < waves.Length; waveIndex++)
            {
                Action<MergeWave> waveStarted = WaveStarted;
                if (waveStarted != null) waveStarted(waves[waveIndex]);
                yield return AnimateMerges(waves[waveIndex]);
                TileMovement[] movements = waves[waveIndex].GetGravityMovements();
                if (movements.Length > 0) yield return AnimateGravity(movements);
                if (waveIndex < waves.Length - 1) yield return Delay(BetweenWavesDuration);
            }

            boardView.Synchronize(result.After);
            Action completed = _completion;
            _completion = null;
            _routine = null;
            ActiveSequence = null;
            if (completed != null) completed();
        }

        private IEnumerator AnimateMerges(MergeWave wave)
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

            float duration = MergeDuration;
            if (duration > 0f)
            {
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = MergeCurve.Evaluate(Mathf.Clamp01(elapsed / duration));
                    for (int i = 0; i < absorbedViews.Count; i++)
                    {
                        RectTransform rect = absorbedViews[i].RectTransform;
                        rect.anchoredPosition = Vector2.LerpUnclamped(absorbedStarts[i], absorbedEnds[i], t);
                        rect.localScale = Vector3.one * Mathf.Lerp(1f, 0.12f, t);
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
                survivor.RectTransform.localScale = Vector3.one;
            }
            yield return Pulse(survivors, LandingDuration * 1.45f);
        }

        private IEnumerator AnimateGravity(TileMovement[] movements)
        {
            TileView[] views = new TileView[movements.Length];
            Vector2[] starts = new Vector2[movements.Length];
            Vector2[] ends = new Vector2[movements.Length];
            for (int i = 0; i < movements.Length; i++)
            {
                boardView.TryGetTile(movements[i].TileId, out views[i]);
                if (views[i] == null) continue;
                boardView.MoveToAnimatedLayer(views[i]);
                starts[i] = views[i].RectTransform.anchoredPosition;
                ends[i] = boardView.GetPosition(movements[i].To);
            }

            float duration = DropDuration * 0.72f;
            if (duration > 0f)
            {
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = DropCurve.Evaluate(Mathf.Clamp01(elapsed / duration));
                    for (int i = 0; i < views.Length; i++)
                        if (views[i] != null) views[i].RectTransform.anchoredPosition = Vector2.LerpUnclamped(starts[i], ends[i], t);
                    yield return null;
                }
            }

            for (int i = 0; i < views.Length; i++)
                if (views[i] != null) boardView.PlaceAt(views[i], movements[i].To);
        }

        public static Vector3 LandingSquashScale(float normalizedTime)
        {
            float wave = Mathf.Sin(Mathf.Clamp01(normalizedTime) * Mathf.PI);
            return new Vector3(1f + wave * 0.045f, 1f - wave * 0.09f, 1f);
        }

        private static IEnumerator Pulse(RectTransform rect, float duration)
        {
            if (duration <= 0f)
            {
                rect.localScale = Vector3.one;
                yield break;
            }
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                rect.localScale = LandingSquashScale(t);
                yield return null;
            }
            rect.localScale = Vector3.one;
        }

        private static IEnumerator Pulse(IList<TileView> views, float duration)
        {
            if (views == null || views.Count == 0 || duration <= 0f) yield break;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float wave = Mathf.Sin(t * Mathf.PI);
                float scale = 1f + wave * 0.12f;
                for (int i = 0; i < views.Count; i++)
                {
                    TileView view = views[i];
                    if (view == null) continue;
                    view.RectTransform.localScale = Vector3.one * scale;
                    view.SetHighlightStrength(1f + wave * 2.4f);
                }
                yield return null;
            }
            for (int i = 0; i < views.Count; i++)
            {
                TileView view = views[i];
                if (view == null) continue;
                view.RectTransform.localScale = Vector3.one;
                view.SetHighlightStrength(1f);
            }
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

        private float DropDuration { get { return config == null ? 0.30f : config.DropDuration; } }
        private float LandingDuration { get { return config == null ? 0.10f : config.LandingDuration; } }
        private float MergeDuration { get { return config == null ? 0.17f : config.MergeDuration; } }
        private float BetweenWavesDuration { get { return config == null ? 0.08f : config.BetweenWavesDuration; } }
        private float SpawnScale { get { return config == null ? 0.82f : config.SpawnScale; } }
        private AnimationCurve DropCurve { get { return config == null || config.DropCurve == null ? AnimationCurve.Linear(0,0,1,1) : config.DropCurve; } }
        private AnimationCurve MergeCurve { get { return config == null || config.MergeCurve == null ? AnimationCurve.Linear(0,0,1,1) : config.MergeCurve; } }
    }
}
