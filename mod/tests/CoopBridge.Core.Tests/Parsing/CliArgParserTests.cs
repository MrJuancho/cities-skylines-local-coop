using CoopBridge.Core.Parsing;
using Xunit;

namespace CoopBridge.Core.Tests.Parsing
{
    public class CliArgParserTests
    {
        private const string DefaultPath = @"C:\Users\P1\AppData\Local\Colossal Order\Cities_Skylines\coop-session.json";

        [Fact]
        public void ExtractManifestPath_FlagFollowedByPathWithSpaces_ReturnsPath()
        {
            string[] args = new[]
            {
                "-popupwindow",
                "-coop-manifest",
                @"C:\Users\Player 1\AppData\Local\Colossal Order\Cities_Skylines\coop-session.json",
                "--noWorkshop"
            };

            string resolved = CliArgParser.ExtractManifestPath(args, DefaultPath);

            Assert.Equal(@"C:\Users\Player 1\AppData\Local\Colossal Order\Cities_Skylines\coop-session.json", resolved);
        }

        [Fact]
        public void ExtractManifestPath_QuotedEqualsSyntax_TrimsQuotesAndReturnsPath()
        {
            string[] args = new[]
            {
                "-coop-manifest=\"D:\\Coop Data\\coop-session.json\""
            };

            string resolved = CliArgParser.ExtractManifestPath(args, DefaultPath);

            Assert.Equal(@"D:\Coop Data\coop-session.json", resolved);
        }

        [Fact]
        public void ExtractManifestPath_FlagAbsentOrMissingValue_FallsBackToDefaultPath()
        {
            Assert.Equal(DefaultPath, CliArgParser.ExtractManifestPath(new[] { "-popupwindow" }, DefaultPath));
            Assert.Equal(DefaultPath, CliArgParser.ExtractManifestPath(new[] { "-coop-manifest" }, DefaultPath));
            Assert.Equal(DefaultPath, CliArgParser.ExtractManifestPath(new[] { "-coop-manifest", "   " }, DefaultPath));
            Assert.Equal(DefaultPath, CliArgParser.ExtractManifestPath(new[] { "-coop-manifest=" }, DefaultPath));
            Assert.Equal(DefaultPath, CliArgParser.ExtractManifestPath(new string[] { null, "" }, DefaultPath));
            Assert.Equal(DefaultPath, CliArgParser.ExtractManifestPath(null, DefaultPath));
        }
    }
}
