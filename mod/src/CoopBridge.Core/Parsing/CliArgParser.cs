using System;

namespace CoopBridge.Core.Parsing
{
    public static class CliArgParser
    {
        private const string ManifestFlag = "-coop-manifest";
        private const string ManifestFlagPrefix = "-coop-manifest=";

        public static string ExtractManifestPath(string[] args, string defaultPath)
        {
            if (args == null || args.Length == 0)
            {
                return defaultPath;
            }

            for (int i = 0; i < args.Length; i++)
            {
                string current = args[i];
                if (string.IsNullOrEmpty(current))
                {
                    continue;
                }

                if (string.Equals(current, ManifestFlag, StringComparison.OrdinalIgnoreCase))
                {
                    return ResolveNextValue(args, i + 1, defaultPath);
                }

                if (current.StartsWith(ManifestFlagPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    string inlineValue = CleanPath(current.Substring(ManifestFlagPrefix.Length));
                    return string.IsNullOrEmpty(inlineValue) ? defaultPath : inlineValue;
                }
            }

            return defaultPath;
        }

        private static string ResolveNextValue(string[] args, int valueIndex, string defaultPath)
        {
            if (valueIndex >= args.Length)
            {
                return defaultPath;
            }

            string candidate = CleanPath(args[valueIndex]);
            return string.IsNullOrEmpty(candidate) ? defaultPath : candidate;
        }

        private static string CleanPath(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return string.Empty;
            }

            string trimmed = raw.Trim();
            if (trimmed.Length >= 2 && trimmed[0] == '"' && trimmed[trimmed.Length - 1] == '"')
            {
                trimmed = trimmed.Substring(1, trimmed.Length - 2).Trim();
            }

            return trimmed;
        }
    }
}
