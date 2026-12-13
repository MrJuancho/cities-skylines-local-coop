using CoopBridge.Core.Domain;

namespace CoopBridge.Core.Ports
{
    public interface IMultiplayerBridge
    {
        bool IsAvailable(out string diagnosticMessage);
        BridgeActionResult StartHost(int port, string hostPlayerName);
        BridgeActionResult JoinHost(string hostAddress, int port, string clientPlayerName);
        BridgeActionResult Disconnect();
        bool IsConnectedOrHosting();
    }
}
