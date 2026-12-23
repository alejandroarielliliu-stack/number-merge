using NumberDrop.Config;
using NumberDrop.Domain;
using UnityEngine;

namespace NumberDrop.Presentation
{
    [DisallowMultipleComponent]
    public sealed class GameplaySfxController : MonoBehaviour
    {
        // Ascending C-Major Pentatonic scale in semitones from C5:
        // x1=C5, x2=D5, x3=E5, x4=G5, x5=A5, x6=C6, x7=D6, x8+=E6
        private static readonly int[] ComboPentatonicSemitones = { 0, 2, 4, 7, 9, 12, 14, 16 };

        [SerializeField] private AudioService audioService;
        [SerializeField] private AudioConfig config;

        public void Configure(AudioService service, AudioConfig audioConfig)
        {
            audioService = service;
            config = audioConfig;
        }

        public static float GetComboPitch(int waveIndex)
        {
            int clamped = Mathf.Clamp(Mathf.Max(1, waveIndex) - 1, 0, ComboPentatonicSemitones.Length - 1);
            return Mathf.Pow(2f, ComboPentatonicSemitones[clamped] / 12f);
        }

        public void PlayColumnSelect() { Play(SfxCue.UiPress, 1.08f, 0.24f, false); }
        public void PlayDropStart() { Play(SfxCue.DropStart, 1f, 0.80f, false); }
        public void PlayLanding() { Play(SfxCue.Landing, 1f, 0.86f, false); }
        public void PlayInvalid() { Play(SfxCue.Invalid, 1f, 0.80f, false); }
        public void PlayUndo() { Play(SfxCue.Undo, 1f, 0.90f, true); }
        public void PlayRestart() { Play(SfxCue.Restart, 1f, 0.88f, true); }
        public void PlayGameOver() { Play(SfxCue.GameOver, 1f, 0.92f, true); }
        public void PlayNewRecord() { Play(SfxCue.NewRecord, 1f, 0.95f, true); }

        public void PlayMergeImpact(MergeWave wave)
        {
            if (wave == null) return;

            int waveIndex = Mathf.Max(1, wave.Index);
            float comboPitch = GetComboPitch(waveIndex);
            SfxCue primaryCue = waveIndex == 1 ? SfxCue.Merge : SfxCue.Cascade;
            float primaryVolume = Mathf.Clamp(0.84f + (waveIndex - 1) * 0.03f, 0.84f, 1f);
            Play(primaryCue, comboPitch, primaryVolume, true);

            bool hasLargeComponent = false;
            TileMerge[] merges = wave.GetMerges();
            for (int i = 0; i < merges.Length; i++)
            {
                if (merges[i] != null && merges[i].ComponentSize >= 3)
                {
                    hasLargeComponent = true;
                    break;
                }
            }

            if (waveIndex >= 4 || wave.MergeCount >= 2 || hasLargeComponent)
            {
                float bloomVolume = waveIndex >= 4 ? 0.64f : 0.50f;
                Play(SfxCue.MergeBig, 1f, bloomVolume, true);
            }

            if (waveIndex >= 5)
            {
                Play(SfxCue.NewRecord, 1f, 0.54f, true);
            }
        }

        private void Play(SfxCue cue, float pitch = 1f, float volume = 1f, bool exactPitch = false)
        {
            if (audioService != null) audioService.Play(cue, pitch, volume, exactPitch);
        }
    }
}
