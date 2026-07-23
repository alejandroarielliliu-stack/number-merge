using System.Collections.Generic;
using UnityEngine;

namespace NumberDrop.Config
{
    [CreateAssetMenu(menuName = "Number Drop/Config/Mobile", fileName = "MobileConfig")]
    public sealed class MobileConfig : ValidatedConfigAsset
    {
        [SerializeField] private int defaultFramesPerSecond = 60;
        [SerializeField] private int[] allowedFramesPerSecond = { 30, 60 };
        [SerializeField] private bool portraitOnly = true;
        [SerializeField] private bool useSafeArea = true;
        [SerializeField] private bool hapticsEnabledByDefault = true;
        [SerializeField] private bool screenShakeEnabledByDefault = true;

        public int DefaultFramesPerSecond { get { return defaultFramesPerSecond; } }
        public int[] AllowedFramesPerSecond { get { return (int[])allowedFramesPerSecond.Clone(); } }
        public bool PortraitOnly { get { return portraitOnly; } }
        public bool UseSafeArea { get { return useSafeArea; } }
        public bool HapticsEnabledByDefault { get { return hapticsEnabledByDefault; } }
        public bool ScreenShakeEnabledByDefault { get { return screenShakeEnabledByDefault; } }

        public void ApplyDefaults()
        {
            defaultFramesPerSecond = 60;
            allowedFramesPerSecond = new[] { 30, 60 };
            portraitOnly = true;
            useSafeArea = true;
            hapticsEnabledByDefault = true;
            screenShakeEnabledByDefault = true;
        }

        public override void CollectValidationErrors(List<string> errors)
        {
            if (defaultFramesPerSecond != 60) errors.Add("Default FPS must be 60.");
            if (allowedFramesPerSecond == null || allowedFramesPerSecond.Length != 2 ||
                allowedFramesPerSecond[0] != 30 || allowedFramesPerSecond[1] != 60)
            {
                errors.Add("Allowed FPS must be exactly 30 and 60, in that order.");
            }

            if (!portraitOnly) errors.Add("Number Drop mobile orientation must remain Portrait.");
            if (!useSafeArea) errors.Add("Safe Area support must remain enabled.");
        }
    }
}
