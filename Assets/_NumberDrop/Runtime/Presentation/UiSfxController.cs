using NumberDrop.Config;
using UnityEngine;

namespace NumberDrop.Presentation
{
    [DisallowMultipleComponent]
    public sealed class UiSfxController : MonoBehaviour
    {
        [SerializeField] private AudioService audioService;

        public void Configure(AudioService service)
        {
            audioService = service;
        }

        public void PlayPress() { Play(SfxCue.UiPress, 1f, 0.72f, false); }
        public void PlayOpen() { Play(SfxCue.OverlayOpen, 1f, 0.82f, true); }
        public void PlayClose() { Play(SfxCue.OverlayClose, 1f, 0.78f, true); }
        public void PlayConfirm() { Play(SfxCue.Confirm, 1f, 0.88f, true); }
        public void PlayCancel() { Play(SfxCue.Cancel, 1f, 0.80f, true); }
        public void PlayOptionChanged() { Play(SfxCue.OptionChanged, 1f, 0.80f, true); }

        private void Play(SfxCue cue, float pitch = 1f, float volume = 1f, bool exactPitch = false)
        {
            if (audioService != null) audioService.Play(cue, pitch, volume, exactPitch);
        }
    }
}
