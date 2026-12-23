using System;
using NumberDrop.Infrastructure;
using UnityEngine;

namespace NumberDrop.Presentation
{
    public enum HapticImpactStyle
    {
        Selection,
        Landing,
        Merge,
        MergeCascade,
        MergeBig
    }

    public interface IHapticBackend
    {
        void PlayOneShot(int durationMs, int amplitude);
    }

    public sealed class HapticFeedbackService
    {
        private const float MinimumIntervalSeconds = 0.024f;
        private IHapticBackend _backend;
        private float _lastTriggerRealtime = -10f;
        private readonly bool _enforceCooldown;

        public HapticFeedbackService()
            : this(NativeHapticBackend.Instance, true)
        {
        }

        public HapticFeedbackService(IHapticBackend backend, bool enforceCooldown = false)
        {
            _backend = backend ?? NativeHapticBackend.Instance;
            _enforceCooldown = enforceCooldown;
        }

        public int TriggerCount { get; private set; }
        public HapticImpactStyle LastStyle { get; private set; }
        public int LastDurationMs { get; private set; }
        public int LastAmplitude { get; private set; }

        public void SetBackend(IHapticBackend backend)
        {
            _backend = backend ?? NativeHapticBackend.Instance;
        }

        public static void GetParameters(HapticImpactStyle style, out int durationMs, out int amplitude)
        {
            switch (style)
            {
                case HapticImpactStyle.Selection:
                    durationMs = 8;
                    amplitude = 32;
                    return;
                case HapticImpactStyle.Landing:
                    durationMs = 12;
                    amplitude = 44;
                    return;
                case HapticImpactStyle.Merge:
                    durationMs = 18;
                    amplitude = 78;
                    return;
                case HapticImpactStyle.MergeCascade:
                    durationMs = 24;
                    amplitude = 114;
                    return;
                default: // MergeBig
                    durationMs = 32;
                    amplitude = 150;
                    return;
            }
        }

        public static HapticImpactStyle GetMergeImpactStyle(int affectedTileCount, int waveIndex)
        {
            if (waveIndex >= 4 || affectedTileCount >= 5) return HapticImpactStyle.MergeBig;
            if (waveIndex >= 2 || affectedTileCount >= 3) return HapticImpactStyle.MergeCascade;
            return HapticImpactStyle.Merge;
        }

        public bool Trigger(HapticImpactStyle style, UserSettings settings)
        {
            if (settings != null && (settings.Feedback == null || !settings.Feedback.Haptics))
                return false;

            if (_enforceCooldown && UnityEngine.Application.isPlaying)
            {
                float now = Time.realtimeSinceStartup;
                if (now - _lastTriggerRealtime < MinimumIntervalSeconds)
                    return false;
                _lastTriggerRealtime = now;
            }

            int durationMs;
            int amplitude;
            GetParameters(style, out durationMs, out amplitude);
            LastStyle = style;
            LastDurationMs = durationMs;
            LastAmplitude = amplitude;
            TriggerCount++;

            if (_backend != null) _backend.PlayOneShot(durationMs, amplitude);
            return true;
        }

        private sealed class NativeHapticBackend : IHapticBackend
        {
            public static readonly NativeHapticBackend Instance = new NativeHapticBackend();

#if UNITY_ANDROID && !UNITY_EDITOR
            private bool _initialized;
            private bool _supported;
            private bool _hasAmplitudeControl;
            private int _sdkInt;
            private AndroidJavaObject _vibrator;
            private AndroidJavaClass _vibrationEffectClass;
#endif

            private NativeHapticBackend() { }

            public void PlayOneShot(int durationMs, int amplitude)
            {
                if (durationMs <= 0) return;
#if UNITY_ANDROID && !UNITY_EDITOR
                PlayAndroidOneShot(durationMs, Mathf.Clamp(amplitude, 1, 255));
#endif
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            private void EnsureInitialized()
            {
                if (_initialized) return;
                _initialized = true;
                try
                {
                    using (AndroidJavaClass version = new AndroidJavaClass("android.os.Build$VERSION"))
                    {
                        _sdkInt = version.GetStatic<int>("SDK_INT");
                    }

                    using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                    {
                        if (activity == null) return;
                        if (_sdkInt >= 31)
                        {
                            using (AndroidJavaObject manager = activity.Call<AndroidJavaObject>("getSystemService", "vibrator_manager"))
                            {
                                if (manager != null) _vibrator = manager.Call<AndroidJavaObject>("getDefaultVibrator");
                            }
                        }
                        if (_vibrator == null)
                        {
                            _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                        }
                    }

                    if (_vibrator == null || !_vibrator.Call<bool>("hasVibrator")) return;
                    _supported = true;
                    if (_sdkInt >= 26)
                    {
                        _vibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect");
                        _hasAmplitudeControl = _vibrator.Call<bool>("hasAmplitudeControl");
                    }
                }
                catch (Exception)
                {
                    _supported = false;
                }
            }

            private void PlayAndroidOneShot(int durationMs, int amplitude)
            {
                EnsureInitialized();
                if (!_supported || _vibrator == null) return;
                try
                {
                    if (_sdkInt >= 26 && _vibrationEffectClass != null)
                    {
                        int amp = _hasAmplitudeControl ? amplitude : -1; // VibrationEffect.DEFAULT_AMPLITUDE
                        using (AndroidJavaObject effect = _vibrationEffectClass.CallStatic<AndroidJavaObject>(
                            "createOneShot",
                            (long)durationMs,
                            amp))
                        {
                            if (effect != null) _vibrator.Call("vibrate", effect);
                        }
                    }
                    else
                    {
                        _vibrator.Call("vibrate", (long)durationMs);
                    }
                }
                catch (Exception)
                {
                    // Ignore hardware/permission faults gracefully on non-vibrating devices.
                }
            }
#endif
        }
    }
}
