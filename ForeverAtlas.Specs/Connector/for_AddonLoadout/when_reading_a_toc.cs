extern alias connector;

using Scan = connector::ForeverAtlas.Connector.AddonLoadoutScan;

namespace ForeverAtlas.Specs.Connector.for_AddonLoadout;

public class when_reading_a_toc : Specification
{
    [Theory]
    [InlineData("\ufeff## Title: Questie\n## Version: v2.3.1-beta+12\r\n## Author: Local Author", "v2.3.1-beta+12")]
    [InlineData("## Title: Questie\n## Version: /outside/file\n## Author: Local Author", null)]
    [InlineData("## Notes: Version v2.3.1\nQuestie.lua", null)]
    public void should_send_only_a_supported_version_header(string toc, string? version) => Scan.ParseVersion(toc).ShouldEqual(version);
}
