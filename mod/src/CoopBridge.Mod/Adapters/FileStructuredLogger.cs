using System;
using System.IO;
using System.Text;
using CoopBridge.Core.Domain;
using CoopBridge.Core.Ports;

namespace CoopBridge.Mod.Adapters
{
    public sealed class FileStructuredLogger : IStructuredLogger
    {
        private readonly string _logFilePath;

        public FileStructuredLogger(string logFilePath)
        {
            _logFilePath = logFilePath;
        }

        public void Log(
            string instanceId,
            PlayerRole role,
            string sessionId,
            int port,
            SessionConnectionState state,
            string eventName,
            BridgeErrorCode errorCode = BridgeErrorCode.None,
            string detail = "")
        {
            string line = FormatLine(
                DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                instanceId,
                role,
                sessionId,
                port,
                state,
                eventName,
                errorCode,
                detail);

            UnityEngine.Debug.Log(line);

            if (string.IsNullOrEmpty(_logFilePath))
            {
                return;
            }

            try
            {
                string dir = Path.GetDirectoryName(_logFilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                File.AppendAllText(_logFilePath, line + Environment.NewLine, Encoding.UTF8);
            }
            catch
            {
                // Avoid crashing Unity lifecycle if log file is momentarily locked.
            }
        }

        private static string FormatLine(
            string timestamp,
            string instanceId,
            PlayerRole role,
            string sessionId,
            int port,
            SessionConnectionState state,
            string eventName,
            BridgeErrorCode errorCode,
            string detail)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append('[').Append(timestamp).Append("] [CoopBridge] ");
            sb.Append("instance=").Append(instanceId);
            sb.Append(" role=").Append(role == PlayerRole.Host ? "host" : "client");
            sb.Append(" session=").Append(sessionId);
            sb.Append(" port=").Append(port);
            sb.Append(" state=").Append(state);
            sb.Append(" event=").Append(eventName);

            if (errorCode != BridgeErrorCode.None)
            {
                sb.Append(" errorCode=").Append(errorCode);
            }

            if (!string.IsNullOrEmpty(detail))
            {
                string escaped = detail.Replace("\\", "\\\\").Replace("\"", "\\\"");
                sb.Append(" detail=\"").Append(escaped).Append('"');
            }

            return sb.ToString();
        }
    }
}
