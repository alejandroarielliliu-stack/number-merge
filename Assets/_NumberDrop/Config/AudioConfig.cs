using System.Collections.Generic;
using UnityEngine;

namespace NumberDrop.Config
{
    [CreateAssetMenu(menuName = "Number Drop/Config/Audio", fileName = "AudioConfig")]
    public sealed class AudioConfig : ValidatedConfigAsset
    {
        [SerializeField] private AudioClip musicLoop;
        [SerializeField] private AudioClipCatalog clips = new AudioClipCatalog();
        [Range(4, 16), SerializeField] private int voicePoolSize = 8;
        [Range(0.5f, 1.5f), SerializeField] private float minimumPitch = 0.75f;
        [Range(0.5f, 2.6f), SerializeField] private float maximumPitch = 2.55f;
        [Range(0f, 0.08f), SerializeField] private float subtlePitchVariation = 0.01f;
        [Range(0f, 0.25f), SerializeField] private float cascadePitchStep = 0.12246f;
        [Range(0f, 1f), SerializeField] private float defaultMusicVolume = 0.7f;
        [Range(0f, 1f), SerializeField] private float defaultEffectsVolume = 0.85f;

        public AudioClip MusicLoop { get { return musicLoop; } }
        public AudioClipCatalog Clips { get { return clips; } }
        public int VoicePoolSize { get { return voicePoolSize; } }
        public float MinimumPitch { get { return minimumPitch; } }
        public float MaximumPitch { get { return maximumPitch; } }
        public float SubtlePitchVariation { get { return subtlePitchVariation; } }
        public float CascadePitchStep { get { return cascadePitchStep; } }
        public float DefaultMusicVolume { get { return defaultMusicVolume; } }
        public float DefaultEffectsVolume { get { return defaultEffectsVolume; } }

        public void ApplyDefaults()
        {
            if (clips == null) clips = new AudioClipCatalog();
            voicePoolSize = 8;
            minimumPitch = 0.75f;
            maximumPitch = 2.55f;
            subtlePitchVariation = 0.01f;
            cascadePitchStep = 0.12246f;
            defaultMusicVolume = 0.7f;
            defaultEffectsVolume = 0.85f;
        }

        public void SetClip(SfxCue cue, AudioClip clip)
        {
            if (clips == null) clips = new AudioClipCatalog();
            clips.Set(cue, clip);
        }

        public override void CollectValidationErrors(List<string> errors)
        {
            if (defaultMusicVolume < 0f || defaultMusicVolume > 1f ||
                defaultEffectsVolume < 0f || defaultEffectsVolume > 1f)
            {
                errors.Add("Default audio volumes must remain between 0 and 1.");
            }
            if (clips == null) errors.Add("Audio clip catalog is missing.");
            else clips.CollectMissing(errors);
            if (voicePoolSize < 4 || voicePoolSize > 16)
                errors.Add("SFX voice pool size must remain between 4 and 16.");
            if (minimumPitch <= 0f || maximumPitch < minimumPitch)
                errors.Add("SFX pitch bounds are invalid.");
        }
    }
}
