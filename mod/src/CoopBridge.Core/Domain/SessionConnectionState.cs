namespace CoopBridge.Core.Domain
{
    public enum SessionConnectionState
    {
        Initializing = 0,
        WaitingForCityLoad = 1,
        Hosting = 2,
        ReadyToJoin = 3,
        Connecting = 4,
        Connected = 5,
        Disconnected = 6,
        Error = 7
    }

    public enum BridgeErrorCode
    {
        None = 0,
        ManifestMissing = 1,
        ManifestInvalid = 2,
        SchemaVersionUnsupported = 3,
        MultiplayerModMissing = 4,
        PortInUse = 5,
        HostNotReady = 6,
        ConnectionFailed = 7
    }

    public sealed class BridgeActionResult
    {
        public bool Success { get; }
        public BridgeErrorCode ErrorCode { get; }
        public string Message { get; }

        private BridgeActionResult(bool success, BridgeErrorCode errorCode, string message)
        {
            Success = success;
            ErrorCode = errorCode;
            Message = message ?? string.Empty;
        }

        public static BridgeActionResult Ok(string message = "")
        {
            return new BridgeActionResult(true, BridgeErrorCode.None, message);
        }

        public static BridgeActionResult Fail(BridgeErrorCode errorCode, string message)
        {
            return new BridgeActionResult(false, errorCode, message);
        }
    }
}
