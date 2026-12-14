using System.Linq;
using CoopBridge.Core.Domain;
using CoopBridge.Core.Services;
using Xunit;

namespace CoopBridge.Core.Tests.Services
{
    public class HostCoordinatorTests
    {
        [Fact]
        public void Initialize_HostWithCsmAvailable_TransitionsToWaitingForCityLoadAndLeavesAudioUnmuted()
        {
            var bridge = new FakeMultiplayerBridge();
            var audio = new SpyAudioControl();
            var hud = new SpyHudControl();
            var logger = new SpyStructuredLogger();
            var coordinator = new CoopSessionCoordinator(bridge, audio, hud, logger);

            BridgeActionResult result = coordinator.Initialize(ManifestTestFactory.CreateHost());

            Assert.True(result.Success);
            Assert.Equal(SessionConnectionState.WaitingForCityLoad, coordinator.State);
            Assert.Equal(BridgeErrorCode.None, coordinator.LastErrorCode);
            Assert.Equal(new[] { false }, audio.MuteCalls);
            Assert.Equal(SessionConnectionState.WaitingForCityLoad, hud.BadgeUpdates.Last().State);
            Assert.Contains(logger.Entries, e => e.EventName == "Initialized" && e.State == SessionConnectionState.WaitingForCityLoad);
        }

        [Fact]
        public void OnCityLoaded_HostStartsLocalServerAndIsIdempotentOnRepeatCalls()
        {
            var bridge = new FakeMultiplayerBridge();
            var audio = new SpyAudioControl();
            var hud = new SpyHudControl();
            var logger = new SpyStructuredLogger();
            var coordinator = new CoopSessionCoordinator(bridge, audio, hud, logger);
            coordinator.Initialize(ManifestTestFactory.CreateHost(4235, "MayorOne"));

            BridgeActionResult first = coordinator.OnCityLoaded();
            BridgeActionResult second = coordinator.OnCityLoaded();

            Assert.True(first.Success);
            Assert.True(second.Success);
            Assert.Equal(SessionConnectionState.Hosting, coordinator.State);
            Assert.Equal(1, bridge.StartHostCallCount);
            Assert.Equal(4235, bridge.LastPort);
            Assert.Equal("MayorOne", bridge.LastPlayerName);
            Assert.Equal(SessionConnectionState.Hosting, hud.BadgeUpdates.Last().State);
        }

        [Fact]
        public void OnCityUnloaded_DisconnectsAndReturnsToWaitingForCityLoad()
        {
            var bridge = new FakeMultiplayerBridge();
            var coordinator = new CoopSessionCoordinator(bridge, new SpyAudioControl(), new SpyHudControl(), new SpyStructuredLogger());
            coordinator.Initialize(ManifestTestFactory.CreateHost());
            coordinator.OnCityLoaded();

            coordinator.OnCityUnloaded();

            Assert.Equal(1, bridge.DisconnectCallCount);
            Assert.Equal(SessionConnectionState.WaitingForCityLoad, coordinator.State);
        }

        [Fact]
        public void OnCityLoaded_WhenPortInUse_TransitionsToErrorWithActionableDiagnostic()
        {
            var bridge = new FakeMultiplayerBridge
            {
                NextStartHostResult = BridgeActionResult.Fail(BridgeErrorCode.PortInUse, "UDP port 4230 is already in use.")
            };
            var hud = new SpyHudControl();
            var logger = new SpyStructuredLogger();
            var coordinator = new CoopSessionCoordinator(bridge, new SpyAudioControl(), hud, logger);
            coordinator.Initialize(ManifestTestFactory.CreateHost());

            BridgeActionResult result = coordinator.OnCityLoaded();

            Assert.False(result.Success);
            Assert.Equal(SessionConnectionState.Error, coordinator.State);
            Assert.Equal(BridgeErrorCode.PortInUse, coordinator.LastErrorCode);
            Assert.Contains("4230", hud.BadgeUpdates.Last().Detail);
            Assert.Contains(logger.Entries, e => e.ErrorCode == BridgeErrorCode.PortInUse);
        }

        [Fact]
        public void Initialize_WhenCsmMissing_TransitionsToErrorAndBlocksHosting()
        {
            var bridge = new FakeMultiplayerBridge
            {
                Available = false,
                AvailabilityDiagnostic = "CSM (Cities: Skylines Multiplayer) mod is not installed or enabled."
            };
            var hud = new SpyHudControl();
            var coordinator = new CoopSessionCoordinator(bridge, new SpyAudioControl(), hud, new SpyStructuredLogger());

            BridgeActionResult initResult = coordinator.Initialize(ManifestTestFactory.CreateHost());
            BridgeActionResult loadResult = coordinator.OnCityLoaded();

            Assert.False(initResult.Success);
            Assert.False(loadResult.Success);
            Assert.Equal(SessionConnectionState.Error, coordinator.State);
            Assert.Equal(BridgeErrorCode.MultiplayerModMissing, coordinator.LastErrorCode);
            Assert.Equal(0, bridge.StartHostCallCount);
            Assert.Contains("CSM", hud.BadgeUpdates.Last().Detail);
        }

        [Fact]
        public void RequestJoin_OnHostInstance_DoesNotCallJoinHost()
        {
            var bridge = new FakeMultiplayerBridge();
            var coordinator = new CoopSessionCoordinator(bridge, new SpyAudioControl(), new SpyHudControl(), new SpyStructuredLogger());
            coordinator.Initialize(ManifestTestFactory.CreateHost());

            BridgeActionResult result = coordinator.RequestJoin();

            Assert.False(result.Success);
            Assert.Equal(0, bridge.JoinHostCallCount);
            Assert.Equal(SessionConnectionState.WaitingForCityLoad, coordinator.State);
        }

        [Fact]
        public void Initialize_WithNullManifest_EntersManifestMissingErrorAndShutdownIsSafe()
        {
            var coordinator = new CoopSessionCoordinator(
                new FakeMultiplayerBridge(),
                new SpyAudioControl(),
                new SpyHudControl(),
                new SpyStructuredLogger());

            BridgeActionResult result = coordinator.Initialize(null);

            Assert.False(result.Success);
            Assert.Equal(SessionConnectionState.Error, coordinator.State);
            Assert.Equal(BridgeErrorCode.ManifestMissing, coordinator.LastErrorCode);

            coordinator.Shutdown();
            Assert.Equal(SessionConnectionState.Disconnected, coordinator.State);
        }

        [Fact]
        public void OnDisconnected_OnHost_ReturnsToWaitingForCityLoad()
        {
            var bridge = new FakeMultiplayerBridge();
            var coordinator = new CoopSessionCoordinator(bridge, new SpyAudioControl(), new SpyHudControl(), new SpyStructuredLogger());
            coordinator.Initialize(ManifestTestFactory.CreateHost());
            coordinator.OnCityLoaded();

            coordinator.OnDisconnected(string.Empty);

            Assert.Equal(SessionConnectionState.WaitingForCityLoad, coordinator.State);
        }
    }
}
