using System.Collections.Generic;
using UnityEngine;

namespace NumberDrop.Config
{
    [CreateAssetMenu(menuName = "Number Drop/Config/Audio", fileName = "AudioConfig")]
    public sealed class AudioConfig : ValidatedConfigAsset
    {
        [SerializeField] private AudioClip musicLoop;
        [SerializeField] private AudioClip dropClip;
        [SerializeField] private AudioClip mergeClip;
        [SerializeField] private AudioClip gameOverClip;
        [Range(0f, 1f), SerializeField] private float defaultMusicVolume = 0.7f;
        [Range(0f, 1f), SerializeField] private float defaultEffectsVolume = 1f;

        public AudioClip MusicLoop { get { return musicLoop; } }
        public AudioClip DropClip { get { return dropClip; } }
        public AudioClip MergeClip { get { return mergeClip; } }
        public AudioClip GameOverClip { get { return gameOverClip; } }
        public float DefaultMusicVolume { get { return defaultMusicVolume; } }
        public float DefaultEffectsVolume { get { return defaultEffectsVolume; } }

        public void ApplyDefaults()
        {
            defaultMusicVolume = 0.7f;
            defaultEffectsVolume = 1f;
        }

        public override void CollectValidationErrors(List<string> errors)
        {
            if (defaultMusicVolume < 0f || defaultMusicVolume > 1f ||
                defaultEffectsVolume < 0f || defaultEffectsVolume > 1f)
            {
                errors.Add("Default audio volumes must remain between 0 and 1.");
            }
        }
    }
}
