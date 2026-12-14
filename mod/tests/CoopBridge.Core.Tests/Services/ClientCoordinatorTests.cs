using System.Linq;
using CoopBridge.Core.Domain;
using CoopBridge.Core.Services;
using Xunit;

namespace CoopBridge.Core.Tests.Services
{
    public class ClientCoordinatorTests
    {
        [Fact]
        public void Initialize_ClientWithDefaultMute_TransitionsToReadyToJoinAndMutesAudio()
        {
            var bridge = new FakeMultiplayerBridge();
            var audio = new SpyAudioControl();
            var hud = new SpyHudControl();
            var logger = new SpyStructuredLogger();
            var coordinator = new CoopSessionCoordinator(bridge, audio, hud, logger);

            BridgeActionResult result = coordinator.Initialize(ManifestTestFactory.CreateClient(4230, "Player2", muteInstance: true));

            Assert.True(result.Success);
            Assert.Equal(SessionConnectionState.ReadyToJoin, coordinator.State);
            Assert.Equal(new[] { true }, audio.MuteCalls);
            Assert.Equal(SessionConnectionState.ReadyToJoin, hud.BadgeUpdates.Last().State);
        }

        [Fact]
        public void Initialize_ClientWithMuteDisabled_DoesNotMuteAudio()
        {
            var audio = new SpyAudioControl();
            var coordinator = new CoopSessionCoordinator(new FakeMultiplayerBridge(), audio, new SpyHudControl(), new SpyStructuredLogger());

            coordinator.Initialize(ManifestTestFactory.CreateClient(4230, "Player2", muteInstance: false));

            Assert.Equal(new[] { false }, audio.MuteCalls);
        }

        [Fact]
        public void RequestJoin_WhenHostListening_TransitionsThroughConnectingToConnected()
        {
            var bridge = new FakeMultiplayerBridge();
            var hud = new SpyHudControl();
            var coordinator = new CoopSessionCoordinator(bridge, new SpyAudioControl(), hud, new SpyStructuredLogger());
            coordinator.Initialize(ManifestTestFactory.CreateClient(4232, "BuilderTwo"));

            BridgeActionResult result = coordinator.RequestJoin();

            Assert.True(result.Success);
            Assert.Equal(SessionConnectionState.Connected, coordinator.State);
            Assert.Equal(1, bridge.JoinHostCallCount);
            Assert.Equal("127.0.0.1", bridge.LastHostAddress);
            Assert.Equal(4232, bridge.LastPort);
            Assert.Equal("BuilderTwo", bridge.LastPlayerName);
            Assert.Contains(hud.BadgeUpdates, u => u.State == SessionConnectionState.Connecting);
            Assert.Equal(SessionConnectionState.Connected, hud.BadgeUpdates.Last().State);
        }

        [Fact]
        public void RequestJoin_WhenHostNotReady_ReturnsNonBlockingNoticeAndStaysReadyToJoin()
        {
            var bridge = new FakeMultiplayerBridge
            {
                NextJoinHostResult = BridgeActionResult.Fail(
                    BridgeErrorCode.HostNotReady,
                    "Player 1 has not started hosting a city yet — load a city on Player 1 and click Join Local Co-Op again")
            };
            var hud = new SpyHudControl();
            var coordinator = new CoopSessionCoordinator(bridge, new SpyAudioControl(), hud, new SpyStructuredLogger());
            coordinator.Initialize(ManifestTestFactory.CreateClient());

            BridgeActionResult result = coordinator.RequestJoin();

            Assert.False(result.Success);
            Assert.Equal(BridgeErrorCode.HostNotReady, result.ErrorCode);
            Assert.Equal(SessionConnectionState.ReadyToJoin, coordinator.State);
            Assert.Contains("Player 1", hud.BadgeUpdates.Last().Detail);

            bridge.NextJoinHostResult = BridgeActionResult.Ok("Joined!");
            BridgeActionResult retry = coordinator.RequestJoin();
            Assert.True(retry.Success);
            Assert.Equal(SessionConnectionState.Connected, coordinator.State);
        }

        [Fact]
        public void OnDisconnected_AllowsOneClickRejoin()
        {
            var bridge = new FakeMultiplayerBridge();
            var coordinator = new CoopSessionCoordinator(bridge, new SpyAudioControl(), new SpyHudControl(), new SpyStructuredLogger());
            coordinator.Initialize(ManifestTestFactory.CreateClient());
            coordinator.RequestJoin();

            coordinator.OnDisconnected("Host closed city.");

            Assert.Equal(SessionConnectionState.ReadyToJoin, coordinator.State);
            BridgeActionResult rejoin = coordinator.RequestJoin();
            Assert.True(rejoin.Success);
            Assert.Equal(SessionConnectionState.Connected, coordinator.State);
            Assert.Equal(2, bridge.JoinHostCallCount);
        }

        [Fact]
        public void RequestJoin_WhenFatalConnectionError_TransitionsToErrorState()
        {
            var bridge = new FakeMultiplayerBridge
            {
                NextJoinHostResult = BridgeActionResult.Fail(BridgeErrorCode.ConnectionFailed, "Mod mismatch with host.")
            };
            var coordinator = new CoopSessionCoordinator(bridge, new SpyAudioControl(), new SpyHudControl(), new SpyStructuredLogger());
            coordinator.Initialize(ManifestTestFactory.CreateClient());

            BridgeActionResult result = coordinator.RequestJoin();

            Assert.False(result.Success);
            Assert.Equal(SessionConnectionState.Error, coordinator.State);
            Assert.Equal(BridgeErrorCode.ConnectionFailed, coordinator.LastErrorCode);
        }

        [Fact]
        public void Initialize_WhenCsmMissing_TransitionsToErrorAndBlocksJoin()
        {
            var bridge = new FakeMultiplayerBridge
            {
                Available = false,
                AvailabilityDiagnostic = "CSM (Cities: Skylines Multiplayer) mod is not installed or enabled."
            };
            var coordinator = new CoopSessionCoordinator(bridge, new SpyAudioControl(), new SpyHudControl(), new SpyStructuredLogger());

            BridgeActionResult init = coordinator.Initialize(ManifestTestFactory.CreateClient());
            BridgeActionResult join = coordinator.RequestJoin();

            Assert.False(init.Success);
            Assert.False(join.Success);
            Assert.Equal(SessionConnectionState.Error, coordinator.State);
            Assert.Equal(BridgeErrorCode.MultiplayerModMissing, coordinator.LastErrorCode);
            Assert.Equal(0, bridge.JoinHostCallCount);
        }

        [Fact]
        public void Shutdown_WhenConnected_CallsDisconnectAndTransitionsToDisconnected()
        {
            var bridge = new FakeMultiplayerBridge();
            var coordinator = new CoopSessionCoordinator(bridge, new SpyAudioControl(), new SpyHudControl(), new SpyStructuredLogger());
            coordinator.Initialize(ManifestTestFactory.CreateClient());
            coordinator.RequestJoin();

            coordinator.Shutdown();

            Assert.Equal(1, bridge.DisconnectCallCount);
            Assert.Equal(SessionConnectionState.Disconnected, coordinator.State);
        }

        [Fact]
        public void OnCityLoaded_OnClientInstance_DoesNotStartHostServer()
        {
            var bridge = new FakeMultiplayerBridge();
            var coordinator = new CoopSessionCoordinator(bridge, new SpyAudioControl(), new SpyHudControl(), new SpyStructuredLogger());
            coordinator.Initialize(ManifestTestFactory.CreateClient());

            BridgeActionResult result = coordinator.OnCityLoaded();

            Assert.True(result.Success);
            Assert.Equal(0, bridge.StartHostCallCount);
            Assert.Equal(SessionConnectionState.ReadyToJoin, coordinator.State);
        }
    }
}
