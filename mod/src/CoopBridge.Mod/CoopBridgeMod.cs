using System;
using System.IO;
using CoopBridge.Core.Domain;
using CoopBridge.Core.Parsing;
using CoopBridge.Core.Ports;
using CoopBridge.Core.Services;
using CoopBridge.Mod.Adapters;
using ICities;

namespace CoopBridge.Mod
{
    internal sealed class PassiveHudAdapter : IHudControl
    {
        public void ApplyHudScale(float scale) { }

        public void UpdateStatusBadge(PlayerRole role, SessionConnectionState state, string detail)
        {
            UnityEngine.Debug.Log("[CoopBridge][HUD] " + role + " | " + state + " | " + detail);
        }
    }

    public sealed class CoopBridgeMod : IUserMod
    {
        public string Name { get { return "Cities: Skylines Local Co-Op Bridge"; } }
        public string Description { get { return "Automates 2-player local co-op host/join via Nucleus Co-Op and CSM."; } }

        internal static CoopSessionCoordinator Coordinator { get; private set; }

        private readonly MainMenuJoinButton _joinButton = new MainMenuJoinButton();

        public void OnEnabled()
        {
            string profileDir = ResolveProfileDirectory();
            string defaultManifestPath = Path.Combine(profileDir, "coop-session.json");
            string logPath = Path.Combine(profileDir, "coop-bridge.log");

            string manifestPath = CliArgParser.ExtractManifestPath(
                Environment.GetCommandLineArgs(),
                defaultManifestPath);

            IStructuredLogger logger = new FileStructuredLogger(logPath);
            CoopSessionCoordinator coordinator = new CoopSessionCoordinator(
                new CsmReflectionBridge(),
                new UnityAudioAdapter(),
                new PassiveHudAdapter(),
                logger);

            Coordinator = coordinator;

            if (!File.Exists(manifestPath))
            {
                coordinator.Initialize(null);
                return;
            }

            string rawJson = File.ReadAllText(manifestPath);
            ManifestParseResult parsed = ManifestParser.Parse(rawJson);
            if (!parsed.Success)
            {
                logger.Log(
                    "P?",
                    PlayerRole.Host,
                    "none",
                    0,
                    SessionConnectionState.Error,
                    "ManifestParseFailed",
                    parsed.ErrorCode,
                    parsed.ErrorMessage);
                return;
            }

            coordinator.Initialize(parsed.Manifest);
            _joinButton.AttachIfClient(coordinator);
        }

        public void OnDisabled()
        {
            if (Coordinator != null)
            {
                Coordinator.Shutdown();
                Coordinator = null;
            }
        }

        private static string ResolveProfileDirectory()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(Path.Combine(localAppData, "Colossal Order"), "Cities_Skylines");
        }
    }
}
