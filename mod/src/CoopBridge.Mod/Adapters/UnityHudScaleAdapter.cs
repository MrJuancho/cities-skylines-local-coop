using ColossalFramework.UI;
using CoopBridge.Core.Domain;
using CoopBridge.Core.Ports;

namespace CoopBridge.Mod.Adapters
{
    public sealed class UnityHudScaleAdapter : IHudControl
    {
        private readonly CoopStatusBadge _badge;

        public UnityHudScaleAdapter(CoopStatusBadge badge)
        {
            _badge = badge;
        }

        public void ApplyHudScale(float scale)
        {
            UIView view = UIView.GetAView();
            if (view != null)
            {
                view.scale = scale;
            }
        }

        public void UpdateStatusBadge(PlayerRole role, SessionConnectionState state, string detail)
        {
            _badge.Render(role, state, detail);
        }
    }
}
