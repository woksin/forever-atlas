using ForeverAtlas.Recap.Screenshots.Indexing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Recap.Screenshots.Indexing.for_ReportScreenshotListing;

public class when_validating_reported_names : Specification
{
    [Theory]
    [InlineData("folder/shot.png")]
    [InlineData("folder\\shot.png")]
    [InlineData("C:shot.png")]
    [InlineData("shot.txt")]
    public void should_refuse_non_image_names_or_paths(string name) => Validate(name).ShouldBeFalse();

    [Fact]
    public void should_refuse_an_overlong_name() => Validate(new string('a', 252) + ".png").ShouldBeFalse();

    static bool Validate(string name) => new ReportScreenshotListingValidator().Validate(
        new ReportScreenshotListing(WorkspaceId.New(), new([new(name, DateTimeOffset.UnixEpoch)], 0))).IsValid;
}
