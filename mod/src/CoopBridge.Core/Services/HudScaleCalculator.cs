using System;
using CoopBridge.Core.Domain;

namespace CoopBridge.Core.Services
{
    public static class HudScaleCalculator
    {
        public const float NormalScale = 1.00f;
        public const float CompactScale = 0.80f;
        public const float MinAutoScale = 0.75f;
        public const float MaxAutoScale = 1.00f;

        private const float ReferenceWidth = 1920f;
        private const float ReferenceHeight = 1080f;

        public static float Calculate(DisplayLayoutConfig display)
        {
            if (display == null || display.HudScalePreset == HudScalePreset.Normal)
            {
                return NormalScale;
            }

            if (display.HudScalePreset == HudScalePreset.Compact)
            {
                return CompactScale;
            }

            if (display.LayoutMode == LayoutMode.DualMonitor)
            {
                return NormalScale;
            }

            float widthRatio = display.WindowWidth / ReferenceWidth;
            float heightRatio = display.WindowHeight / ReferenceHeight;
            float rawRatio = Math.Min(widthRatio, heightRatio);
            float clamped = Math.Max(MinAutoScale, Math.Min(MaxAutoScale, rawRatio));
            return (float)Math.Round(clamped, 2, MidpointRounding.AwayFromZero);
        }
    }
}
