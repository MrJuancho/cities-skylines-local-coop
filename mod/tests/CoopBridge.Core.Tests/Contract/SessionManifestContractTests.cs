using System;
using System.IO;
using CoopBridge.Core.Domain;
using CoopBridge.Core.Parsing;
using Xunit;

namespace CoopBridge.Core.Tests.Contract
{
    public class SessionManifestContractTests
    {
        private static string FixturesDir
        {
            get
            {
                string dir = AppContext.BaseDirectory;
                while (dir != null && !Directory.Exists(Path.Combine(dir, "contracts", "fixtures")))
                {
                    DirectoryInfo parent = Directory.GetParent(dir);
                    dir = parent == null ? null : parent.FullName;
                }

                if (dir == null)
                {
                    throw new DirectoryNotFoundException("Could not locate contracts/fixtures from test output directory.");
                }

                return Path.Combine(dir, "contracts", "fixtures");
            }
        }

        private static string LoadFixture(string fileName)
        {
            return File.ReadAllText(Path.Combine(FixturesDir, fileName));
        }

        [Fact]
        public void Parse_ValidHostFixture_ReturnsImmutableHostManifest()
        {
            string json = LoadFixture("valid-host-splitscreen.json");

            ManifestParseResult result = ManifestParser.Parse(json);

            Assert.True(result.Success, result.ErrorMessage);
            Assert.Equal(BridgeErrorCode.None, result.ErrorCode);
            Assert.NotNull(result.Manifest);
            Assert.Equal("1.0.0", result.Manifest.SchemaVersion);
            Assert.Equal("coop-20261213-001", result.Manifest.SessionId);
            Assert.Equal(0, result.Manifest.Player.Slot);
            Assert.Equal(PlayerRole.Host, result.Manifest.Player.Role);
            Assert.Equal("Player1", result.Manifest.Player.Name);
            Assert.Equal("127.0.0.1", result.Manifest.Network.HostAddress);
            Assert.Equal(4230, result.Manifest.Network.Port);
            Assert.Equal(LayoutMode.SplitVertical, result.Manifest.Display.LayoutMode);
            Assert.Equal(960, result.Manifest.Display.WindowWidth);
            Assert.Equal(1080, result.Manifest.Display.WindowHeight);
            Assert.Equal(HudScalePreset.Auto, result.Manifest.Display.HudScalePreset);
            Assert.False(result.Manifest.Audio.MuteInstance);
            Assert.False(result.Manifest.Mods.SteamWorkshopEnabled);
            Assert.False(result.Manifest.Input.ControllerXInputEnabled);
        }

        [Fact]
        public void Parse_ValidClientFixture_ReturnsImmutableClientManifest()
        {
            string json = LoadFixture("valid-client-splitscreen.json");

            ManifestParseResult result = ManifestParser.Parse(json);

            Assert.True(result.Success, result.ErrorMessage);
            Assert.NotNull(result.Manifest);
            Assert.Equal(1, result.Manifest.Player.Slot);
            Assert.Equal(PlayerRole.Client, result.Manifest.Player.Role);
            Assert.Equal("Player2", result.Manifest.Player.Name);
            Assert.True(result.Manifest.Audio.MuteInstance);
        }

        [Fact]
        public void Parse_InvalidVersionFixture_ReturnsSchemaVersionUnsupported()
        {
            string json = LoadFixture("invalid-version.json");

            ManifestParseResult result = ManifestParser.Parse(json);

            Assert.False(result.Success);
            Assert.Equal(BridgeErrorCode.SchemaVersionUnsupported, result.ErrorCode);
            Assert.False(string.IsNullOrEmpty(result.ErrorMessage));
        }

        [Theory]
        [InlineData("", BridgeErrorCode.ManifestInvalid)]
        [InlineData("{}", BridgeErrorCode.ManifestInvalid)]
        [InlineData("\"just a string\"", BridgeErrorCode.ManifestInvalid)]
        [InlineData("{ not valid json", BridgeErrorCode.ManifestInvalid)]
        [InlineData("{\"schemaVersion\":\"1.0.0\"} trailing", BridgeErrorCode.ManifestInvalid)]
        [InlineData("{\"schemaVersion\":\"unterminated", BridgeErrorCode.ManifestInvalid)]
        public void Parse_EmptyOrMalformedJson_ReturnsManifestInvalid(string raw, BridgeErrorCode expected)
        {
            ManifestParseResult result = ManifestParser.Parse(raw);

            Assert.False(result.Success);
            Assert.Equal(expected, result.ErrorCode);
        }

        [Theory]
        [InlineData("split_horizontal", "compact", LayoutMode.SplitHorizontal, HudScalePreset.Compact)]
        [InlineData("dual_monitor", "normal", LayoutMode.DualMonitor, HudScalePreset.Normal)]
        public void Parse_AlternateLayoutAndHudPresets_ParsesExpectedEnums(
            string layoutRaw,
            string presetRaw,
            LayoutMode expectedLayout,
            HudScalePreset expectedPreset)
        {
            string json = LoadFixture("valid-host-splitscreen.json")
                .Replace("split_vertical", layoutRaw)
                .Replace("\"auto\"", "\"" + presetRaw + "\"");

            ManifestParseResult result = ManifestParser.Parse(json);

            Assert.True(result.Success, result.ErrorMessage);
            Assert.Equal(expectedLayout, result.Manifest.Display.LayoutMode);
            Assert.Equal(expectedPreset, result.Manifest.Display.HudScalePreset);
        }

        [Fact]
        public void Parse_PlayerNameWithEscapedQuote_DecodesJsonEscapeCleanly()
        {
            string json = LoadFixture("valid-host-splitscreen.json")
                .Replace("\"Player1\"", "\"P1\\\\Host\"");

            ManifestParseResult result = ManifestParser.Parse(json);

            Assert.True(result.Success, result.ErrorMessage);
            Assert.Equal(@"P1\Host", result.Manifest.Player.Name);
        }

        [Theory]
        [InlineData("\"slot\": 0", "\"slot\": 2")]
        [InlineData("\"role\": \"host\"", "\"role\": \"client\"")]
        [InlineData("\"name\": \"Player1\"", "\"name\": \"\"")]
        [InlineData("\"name\": \"Player1\"", "\"name\": \" Player1 \"")]
        [InlineData("\"name\": \"Player1\"", "\"name\": \"123456789012345678901234567890123\"")]
        [InlineData("\"hostAddress\": \"127.0.0.1\"", "\"hostAddress\": \"192.168.1.5\"")]
        [InlineData("\"port\": 4230", "\"port\": 80")]
        [InlineData("\"port\": 4230", "\"port\": 70000")]
        [InlineData("\"windowWidth\": 960", "\"windowWidth\": 320")]
        [InlineData("\"windowHeight\": 1080", "\"windowHeight\": 200")]
        [InlineData("\"layoutMode\": \"split_vertical\"", "\"layoutMode\": \"quad\"")]
        [InlineData("\"sessionId\": \"coop-20261213-001\"", "\"sessionId\": \"ab\"")]
        [InlineData("\"hudScalePreset\": \"auto\"", "\"hudScalePreset\": \"giant\"")]
        [InlineData("\"muteInstance\": false", "\"muteInstance\": \"nope\"")]
        [InlineData("\"steamWorkshopEnabled\": false", "\"steamWorkshopEnabled\": null")]
        [InlineData("\"controllerXInputEnabled\": false", "\"controllerXInputEnabled\": 1")]
        [InlineData("\"player\": {", "\"player_missing\": {")]
        [InlineData("\"network\": {", "\"network_missing\": {")]
        [InlineData("\"display\": {", "\"display_missing\": {")]
        public void Parse_ViolatedDomainInvariant_ReturnsManifestInvalid(string original, string replacement)
        {
            string mutated = LoadFixture("valid-host-splitscreen.json").Replace(original, replacement);

            ManifestParseResult result = ManifestParser.Parse(mutated);

            Assert.False(result.Success);
            Assert.Equal(BridgeErrorCode.ManifestInvalid, result.ErrorCode);
            Assert.False(string.IsNullOrEmpty(result.ErrorMessage));
        }
    }
}
