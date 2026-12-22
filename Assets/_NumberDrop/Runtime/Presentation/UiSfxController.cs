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

        public void PlayPress() { Play(SfxCue.UiPress); }
        public void PlayOpen() { Play(SfxCue.OverlayOpen); }
        public void PlayClose() { Play(SfxCue.OverlayClose); }
        public void PlayConfirm() { Play(SfxCue.Confirm); }
        public void PlayCancel() { Play(SfxCue.Cancel); }
        public void PlayOptionChanged() { Play(SfxCue.OptionChanged); }

        private void Play(SfxCue cue)
        {
            if (audioService != null) audioService.Play(cue);
        }
    }
}
