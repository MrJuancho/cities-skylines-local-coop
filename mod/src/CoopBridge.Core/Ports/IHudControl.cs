using CoopBridge.Core.Domain;

namespace CoopBridge.Core.Ports
{
    public interface IHudControl
    {
        void ApplyHudScale(float scale);
        void UpdateStatusBadge(PlayerRole role, SessionConnectionState state, string detail);
    }
}
