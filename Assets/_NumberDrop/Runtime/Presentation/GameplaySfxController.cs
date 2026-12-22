using NumberDrop.Config;
using NumberDrop.Domain;
using UnityEngine;

namespace NumberDrop.Presentation
{
    [DisallowMultipleComponent]
    public sealed class GameplaySfxController : MonoBehaviour
    {
        [SerializeField] private AudioService audioService;
        [SerializeField] private AudioConfig config;

        public void Configure(AudioService service, AudioConfig audioConfig)
        {
            audioService = service;
            config = audioConfig;
        }

        public void PlayDropStart() { Play(SfxCue.DropStart); }
        public void PlayLanding() { Play(SfxCue.Landing, 1f, 0.88f); }
        public void PlayInvalid() { Play(SfxCue.Invalid, 0.96f, 0.82f); }
        public void PlayUndo() { Play(SfxCue.Undo); }
        public void PlayRestart() { Play(SfxCue.Restart); }
        public void PlayGameOver() { Play(SfxCue.GameOver); }
        public void PlayNewRecord() { Play(SfxCue.NewRecord); }

        public void PlayMergeImpact(MergeWave wave)
        {
            if (wave == null) return;
            SfxCue cue = wave.Index >= 3 || wave.MergeCount >= 3
                ? SfxCue.MergeBig
                : (wave.Index > 1 ? SfxCue.Cascade : SfxCue.Merge);
            float step = config == null ? 0.045f : config.CascadePitchStep;
            Play(cue, 1f + Mathf.Max(0, wave.Index - 1) * step);
        }

        private void Play(SfxCue cue, float pitch = 1f, float volume = 1f)
        {
            if (audioService != null) audioService.Play(cue, pitch, volume);
        }
    }
}
