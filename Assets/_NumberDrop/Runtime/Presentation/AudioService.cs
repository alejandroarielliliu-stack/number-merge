using NumberDrop.Config;
using NumberDrop.Infrastructure;
using Unity.Profiling;
using UnityEngine;

namespace NumberDrop.Presentation
{
    [DisallowMultipleComponent]
    public sealed class AudioService : MonoBehaviour
    {
        private static readonly ProfilerMarker PlayMarker =
            new ProfilerMarker("NumberDrop.AudioPlay");

        [SerializeField] private AudioConfig config;
        [SerializeField] private AudioSource[] voices;
        private UserSettingsService _settings;
        private int _voiceCursor;
        private int _variationCursor;

        public int VoiceCount { get { return voices == null ? 0 : voices.Length; } }
        public SfxCue LastCue { get; private set; }
        public float LastPitch { get; private set; } = 1f;
        public float LastVolume { get; private set; }
        public int PlayRequestCount { get; private set; }
        public bool IsConfigured { get { return config != null && VoiceCount > 0; } }

        public void Configure(
            AudioConfig audioConfig,
            AudioSource[] voicePool,
            UserSettingsService settings)
        {
            if (_settings != null) _settings.Changed -= HandleSettingsChanged;
            config = audioConfig;
            voices = voicePool;
            _settings = settings;
            if (_settings != null) _settings.Changed += HandleSettingsChanged;
            ConfigureVoices();
            ApplyCurrentVolume();
        }

        public void BindSettings(UserSettingsService settings)
        {
            if (_settings != null) _settings.Changed -= HandleSettingsChanged;
            _settings = settings;
            if (_settings != null) _settings.Changed += HandleSettingsChanged;
            ApplyCurrentVolume();
        }

        public bool Play(SfxCue cue, float pitch = 1f, float volumeScale = 1f, bool exactPitch = false)
        {
            using (PlayMarker.Auto())
            {
                if (config == null || config.Clips == null || voices == null || voices.Length == 0)
                    return false;
                UserSettings settings = _settings == null ? null : _settings.Current;
                if (settings != null && (!settings.EffectsEnabled || settings.EffectsVolume <= 0.0001f))
                    return false;
                if (volumeScale <= 0.0001f)
                    return false;
                AudioClip clip = config.Clips.Get(cue);
                if (clip == null) return false;

                AudioSource voice = GetVoice();
                if (voice == null) return false;
                float variation = exactPitch
                    ? 0f
                    : ((_variationCursor++ % 5) - 2) * config.SubtlePitchVariation * 0.5f;
                float finalPitch = Mathf.Clamp(
                    pitch + variation,
                    config.MinimumPitch,
                    config.MaximumPitch);
                float settingsVolume = settings == null
                    ? config.DefaultEffectsVolume
                    : settings.EffectsVolume;
                float finalVolume = Mathf.Clamp01(settingsVolume * volumeScale);
                voice.clip = clip;
                voice.pitch = finalPitch;
                voice.volume = finalVolume;
                voice.Play();
                LastCue = cue;
                LastPitch = finalPitch;
                LastVolume = finalVolume;
                PlayRequestCount++;
                return true;
            }
        }

        public void StopAll()
        {
            if (voices == null) return;
            for (int i = 0; i < voices.Length; i++)
                if (voices[i] != null) voices[i].Stop();
        }

        private AudioSource GetVoice()
        {
            for (int i = 0; i < voices.Length; i++)
            {
                int index = (_voiceCursor + i) % voices.Length;
                AudioSource candidate = voices[index];
                if (candidate == null || candidate.isPlaying) continue;
                _voiceCursor = (index + 1) % voices.Length;
                return candidate;
            }

            AudioSource fallback = voices[_voiceCursor % voices.Length];
            _voiceCursor = (_voiceCursor + 1) % voices.Length;
            if (fallback != null) fallback.Stop();
            return fallback;
        }

        private void ConfigureVoices()
        {
            if (voices == null) return;
            for (int i = 0; i < voices.Length; i++)
            {
                AudioSource voice = voices[i];
                if (voice == null) continue;
                voice.playOnAwake = false;
                voice.loop = false;
                voice.spatialBlend = 0f;
                voice.priority = 128;
            }
        }

        private void HandleSettingsChanged(UserSettings settings)
        {
            ApplyCurrentVolume();
            if (settings != null && !settings.EffectsEnabled) StopAll();
        }

        private void ApplyCurrentVolume()
        {
            if (voices == null) return;
            UserSettings settings = _settings == null ? null : _settings.Current;
            float volume = settings == null
                ? (config == null ? 1f : config.DefaultEffectsVolume)
                : (settings.EffectsEnabled ? settings.EffectsVolume : 0f);
            for (int i = 0; i < voices.Length; i++)
                if (voices[i] != null) voices[i].volume = volume;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) StopAll();
        }

        private void OnDisable()
        {
            StopAll();
        }

        private void OnDestroy()
        {
            if (_settings != null) _settings.Changed -= HandleSettingsChanged;
        }
    }
}
