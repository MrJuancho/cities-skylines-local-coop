using System.Linq;
using CoopBridge.Core.Domain;
using CoopBridge.Core.Services;
using Xunit;

namespace CoopBridge.Core.Tests.Services
{
    public class HudScaleCalculatorTests
    {
        [Fact]
        public void Calculate_NormalPreset_AlwaysReturnsOne()
        {
            var display = new DisplayLayoutConfig(LayoutMode.SplitVertical, 960, 1080, HudScalePreset.Normal);

            Assert.Equal(1.00f, HudScaleCalculator.Calculate(display));
        }

        [Fact]
        public void Calculate_CompactPreset_AlwaysReturnsZeroPointEight()
        {
            var display = new DisplayLayoutConfig(LayoutMode.DualMonitor, 1920, 1080, HudScalePreset.Compact);

            Assert.Equal(0.80f, HudScaleCalculator.Calculate(display));
        }

        [Fact]
        public void Calculate_AutoOnDualMonitor_ReturnsOne()
        {
            var display = new DisplayLayoutConfig(LayoutMode.DualMonitor, 1920, 1080, HudScalePreset.Auto);

            Assert.Equal(1.00f, HudScaleCalculator.Calculate(display));
        }

        [Theory]
        [InlineData(LayoutMode.SplitVertical, 960, 1080, 0.75f)]
        [InlineData(LayoutMode.SplitHorizontal, 1920, 540, 0.75f)]
        [InlineData(LayoutMode.SplitVertical, 1280, 1440, 0.75f)]
        [InlineData(LayoutMode.SplitVertical, 1600, 1080, 0.83f)]
        [InlineData(LayoutMode.SplitHorizontal, 1920, 972, 0.90f)]
        [InlineData(LayoutMode.SplitVertical, 1920, 1080, 1.00f)]
        [InlineData(LayoutMode.SplitVertical, 2560, 1440, 1.00f)]
        public void Calculate_AutoOnSplitScreen_ClampsAndRoundsToTwoDecimals(
            LayoutMode layout,
            int width,
            int height,
            float expectedScale)
        {
            var display = new DisplayLayoutConfig(layout, width, height, HudScalePreset.Auto);

            float scale = HudScaleCalculator.Calculate(display);

            Assert.Equal(expectedScale, scale);
        }

        [Fact]
        public void CoordinatorInitialize_AppliesComputedHudScaleToHudAdapter()
        {
            var hud = new SpyHudControl();
            var coordinator = new CoopSessionCoordinator(
                new FakeMultiplayerBridge(),
                new SpyAudioControl(),
                hud,
                new SpyStructuredLogger());

            coordinator.Initialize(ManifestTestFactory.CreateHost());

            Assert.Single(hud.AppliedScales);
            Assert.Equal(0.75f, hud.AppliedScales.Single());
        }
    }
}
