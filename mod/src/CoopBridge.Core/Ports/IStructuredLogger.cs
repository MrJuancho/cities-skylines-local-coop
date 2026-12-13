using CoopBridge.Core.Domain;

namespace CoopBridge.Core.Ports
{
    public interface IStructuredLogger
    {
        void Log(
            string instanceId,
            PlayerRole role,
            string sessionId,
            int port,
            SessionConnectionState state,
            string eventName,
            BridgeErrorCode errorCode = BridgeErrorCode.None,
            string detail = "");
    }
}
