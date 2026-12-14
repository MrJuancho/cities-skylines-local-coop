using ICities;

namespace CoopBridge.Mod
{
    public sealed class CoopLoadingExtension : LoadingExtensionBase
    {
        public override void OnLevelLoaded(LoadMode mode)
        {
            if (mode != LoadMode.NewGame && mode != LoadMode.LoadGame && mode != LoadMode.NewGameFromScenario)
            {
                return;
            }

            if (CoopBridgeMod.Coordinator != null)
            {
                CoopBridgeMod.Coordinator.OnCityLoaded();
            }
        }

        public override void OnLevelUnloading()
        {
            if (CoopBridgeMod.Coordinator != null)
            {
                CoopBridgeMod.Coordinator.OnCityUnloaded();
            }
        }
    }
}
