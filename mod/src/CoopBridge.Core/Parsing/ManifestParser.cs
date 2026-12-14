using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using CoopBridge.Core.Domain;

namespace CoopBridge.Core.Parsing
{
    public sealed class ManifestParseResult
    {
        public bool Success { get; }
        public BridgeErrorCode ErrorCode { get; }
        public string ErrorMessage { get; }
        public SessionManifest Manifest { get; }

        private ManifestParseResult(
            bool success,
            BridgeErrorCode errorCode,
            string errorMessage,
            SessionManifest manifest)
        {
            Success = success;
            ErrorCode = errorCode;
            ErrorMessage = errorMessage ?? string.Empty;
            Manifest = manifest;
        }

        public static ManifestParseResult Ok(SessionManifest manifest)
        {
            return new ManifestParseResult(true, BridgeErrorCode.None, string.Empty, manifest);
        }

        public static ManifestParseResult Fail(BridgeErrorCode errorCode, string message)
        {
            return new ManifestParseResult(false, errorCode, message, null);
        }
    }

    public static class ManifestParser
    {
        private static readonly Regex SessionIdRegex = new Regex("^[a-zA-Z0-9_-]{4,64}$");

        public static ManifestParseResult Parse(string json)
        {
            Dictionary<string, object> root;
            string error;
            if (!MinimalJsonReader.TryParseObject(json, out root, out error))
            {
                return ManifestParseResult.Fail(BridgeErrorCode.ManifestInvalid, error);
            }

            string schemaVersion;
            string sessionId;
            BridgeErrorCode headerErrorCode;
            if (!TryParseHeader(root, out schemaVersion, out sessionId, out headerErrorCode, out error))
            {
                return ManifestParseResult.Fail(headerErrorCode, error);
            }

            PlayerProfile player;
            if (!TryParsePlayer(root, out player, out error))
            {
                return ManifestParseResult.Fail(BridgeErrorCode.ManifestInvalid, error);
            }

            LocalNetworkEndpoint network;
            if (!TryParseNetwork(root, out network, out error))
            {
                return ManifestParseResult.Fail(BridgeErrorCode.ManifestInvalid, error);
            }

            DisplayLayoutConfig display;
            if (!TryParseDisplay(root, out display, out error))
            {
                return ManifestParseResult.Fail(BridgeErrorCode.ManifestInvalid, error);
            }

            AudioConfig audio;
            ModProfileConfig mods;
            InputProfileConfig input;
            if (!TryParseFlags(root, out audio, out mods, out input, out error))
            {
                return ManifestParseResult.Fail(BridgeErrorCode.ManifestInvalid, error);
            }

            return ManifestParseResult.Ok(
                new SessionManifest(schemaVersion, sessionId, player, network, display, audio, mods, input));
        }

        private static bool TryParseHeader(
            Dictionary<string, object> root,
            out string schemaVersion,
            out string sessionId,
            out BridgeErrorCode errorCode,
            out string error)
        {
            sessionId = null;
            errorCode = BridgeErrorCode.ManifestInvalid;

            if (!TryGetString(root, "schemaVersion", out schemaVersion))
            {
                error = "Missing schemaVersion.";
                return false;
            }

            if (!string.Equals(schemaVersion, SessionManifest.SupportedSchemaVersion, StringComparison.Ordinal))
            {
                errorCode = BridgeErrorCode.SchemaVersionUnsupported;
                error = "Unsupported schemaVersion '" + schemaVersion + "'; expected '" + SessionManifest.SupportedSchemaVersion + "'.";
                return false;
            }

            if (!TryGetString(root, "sessionId", out sessionId) || !SessionIdRegex.IsMatch(sessionId))
            {
                error = "Invalid sessionId.";
                return false;
            }

            errorCode = BridgeErrorCode.None;
            error = string.Empty;
            return true;
        }

        private static bool TryParseFlags(
            Dictionary<string, object> root,
            out AudioConfig audio,
            out ModProfileConfig mods,
            out InputProfileConfig input,
            out string error)
        {
            audio = null;
            mods = null;
            input = null;

            bool muteInstance;
            if (!TryGetSectionBool(root, "audio", "muteInstance", out muteInstance, out error)) return false;

            bool workshopEnabled;
            if (!TryGetSectionBool(root, "mods", "steamWorkshopEnabled", out workshopEnabled, out error)) return false;

            bool controllerEnabled;
            if (!TryGetSectionBool(root, "input", "controllerXInputEnabled", out controllerEnabled, out error)) return false;

            audio = new AudioConfig(muteInstance);
            mods = new ModProfileConfig(workshopEnabled);
            input = new InputProfileConfig(controllerEnabled);
            return true;
        }

        private static bool IsValidPlayerName(string name)
        {
            return name != null
                && name.Length >= 1
                && name.Length <= SessionManifest.MaxPlayerNameLength
                && string.Equals(name.Trim(), name, StringComparison.Ordinal);
        }

        private static bool TryParsePlayer(
            Dictionary<string, object> root,
            out PlayerProfile player,
            out string error)
        {
            player = null;
            Dictionary<string, object> section;
            if (!TryGetSection(root, "player", out section, out error)) return false;

            int slot;
            if (!TryGetInt(section, "slot", out slot) || (slot != 0 && slot != 1))
            {
                error = "player.slot must be 0 or 1.";
                return false;
            }

            string roleRaw;
            PlayerRole expectedRole = slot == 0 ? PlayerRole.Host : PlayerRole.Client;
            string expectedRoleText = slot == 0 ? "host" : "client";
            if (!TryGetString(section, "role", out roleRaw) || !string.Equals(roleRaw, expectedRoleText, StringComparison.Ordinal))
            {
                error = "player.role does not match player.slot.";
                return false;
            }

            string name;
            if (!TryGetString(section, "name", out name) || !IsValidPlayerName(name))
            {
                error = "player.name must be a trimmed string of 1..32 characters.";
                return false;
            }

            player = new PlayerProfile(slot, expectedRole, name);
            return true;
        }

        private static bool TryParseNetwork(
            Dictionary<string, object> root,
            out LocalNetworkEndpoint network,
            out string error)
        {
            network = null;
            Dictionary<string, object> section;
            if (!TryGetSection(root, "network", out section, out error)) return false;

            string hostAddress;
            if (!TryGetString(section, "hostAddress", out hostAddress)
                || !string.Equals(hostAddress, SessionManifest.RequiredHostAddress, StringComparison.Ordinal))
            {
                error = "network.hostAddress must be '127.0.0.1'.";
                return false;
            }

            int port;
            if (!TryGetInt(section, "port", out port)
                || port < SessionManifest.MinPort
                || port > SessionManifest.MaxPort)
            {
                error = "network.port must be within 1024..65535.";
                return false;
            }

            network = new LocalNetworkEndpoint(hostAddress, port);
            return true;
        }

        private static bool TryParseDimensions(
            Dictionary<string, object> section,
            out int width,
            out int height,
            out string error)
        {
            height = 0;
            if (!TryGetInt(section, "windowWidth", out width) || width < SessionManifest.MinWindowWidth)
            {
                error = "display.windowWidth must be >= 640.";
                return false;
            }

            if (!TryGetInt(section, "windowHeight", out height) || height < SessionManifest.MinWindowHeight)
            {
                error = "display.windowHeight must be >= 480.";
                return false;
            }

            error = string.Empty;
            return true;
        }

        private static bool TryParseDisplay(
            Dictionary<string, object> root,
            out DisplayLayoutConfig display,
            out string error)
        {
            display = null;
            Dictionary<string, object> section;
            if (!TryGetSection(root, "display", out section, out error)) return false;

            string layoutRaw;
            LayoutMode layoutMode;
            if (!TryGetString(section, "layoutMode", out layoutRaw) || !TryParseLayoutMode(layoutRaw, out layoutMode))
            {
                error = "display.layoutMode is invalid.";
                return false;
            }

            int width;
            int height;
            if (!TryParseDimensions(section, out width, out height, out error)) return false;

            string presetRaw;
            HudScalePreset preset;
            if (!TryGetString(section, "hudScalePreset", out presetRaw) || !TryParseHudPreset(presetRaw, out preset))
            {
                error = "display.hudScalePreset is invalid.";
                return false;
            }

            display = new DisplayLayoutConfig(layoutMode, width, height, preset);
            return true;
        }

        private static bool TryParseLayoutMode(string raw, out LayoutMode mode)
        {
            if (raw == "split_horizontal") { mode = LayoutMode.SplitHorizontal; return true; }
            if (raw == "split_vertical") { mode = LayoutMode.SplitVertical; return true; }
            if (raw == "dual_monitor") { mode = LayoutMode.DualMonitor; return true; }
            mode = LayoutMode.SplitVertical;
            return false;
        }

        private static bool TryParseHudPreset(string raw, out HudScalePreset preset)
        {
            if (raw == "auto") { preset = HudScalePreset.Auto; return true; }
            if (raw == "compact") { preset = HudScalePreset.Compact; return true; }
            if (raw == "normal") { preset = HudScalePreset.Normal; return true; }
            preset = HudScalePreset.Auto;
            return false;
        }

        private static bool TryGetSection(
            Dictionary<string, object> root,
            string key,
            out Dictionary<string, object> section,
            out string error)
        {
            object raw;
            if (root.TryGetValue(key, out raw))
            {
                section = raw as Dictionary<string, object>;
                if (section != null)
                {
                    error = string.Empty;
                    return true;
                }
            }

            section = null;
            error = "Missing or invalid '" + key + "' section.";
            return false;
        }

        private static bool TryGetSectionBool(
            Dictionary<string, object> root,
            string sectionKey,
            string fieldKey,
            out bool value,
            out string error)
        {
            value = false;
            Dictionary<string, object> section;
            if (!TryGetSection(root, sectionKey, out section, out error)) return false;

            object raw;
            if (section.TryGetValue(fieldKey, out raw) && raw is bool)
            {
                value = (bool)raw;
                return true;
            }

            error = sectionKey + "." + fieldKey + " must be a boolean.";
            return false;
        }

        private static bool TryGetString(Dictionary<string, object> map, string key, out string value)
        {
            object raw;
            if (map.TryGetValue(key, out raw) && raw is string)
            {
                value = (string)raw;
                return true;
            }

            value = null;
            return false;
        }

        private static bool TryGetInt(Dictionary<string, object> map, string key, out int value)
        {
            object raw;
            if (map.TryGetValue(key, out raw) && raw is int)
            {
                value = (int)raw;
                return true;
            }

            value = 0;
            return false;
        }
    }
}
