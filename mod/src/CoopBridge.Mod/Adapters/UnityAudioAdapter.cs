using ColossalFramework;
using CoopBridge.Core.Ports;

namespace CoopBridge.Mod.Adapters
{
    public sealed class UnityAudioAdapter : IAudioControl
    {
        private const string MainVolumeKey = "mainAudioVolume";
        private const string SettingsFileName = "gameSettings";

        public void SetInstanceMuted(bool muted)
        {
            if (!muted)
            {
                return;
            }

            SavedFloat mainVolume = new SavedFloat(MainVolumeKey, SettingsFileName, 1f, true);
            mainVolume.value = 0f;
        }
    }
}
