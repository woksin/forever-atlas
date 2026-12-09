using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Content;
using ForeverAtlas.Content.Facts.Proposing;

namespace ForeverAtlas.Specs.Content.Facts.Proposing.for_ProposeContentFact;

public class when_citing_an_announcement : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_only_propose_a_fact_if_its_announcement_exists(bool sourceExists)
    {
        await using var scenario = new CommandScenario<ProposeContentFact>();
        scenario.PinGeneratedValue("id", FactId.New());
        var announcement = AnnouncementId.New();
        var observation = new ContentAnnouncementObserved("https://example.com/announcement", "Release notes", null,
            DateTimeOffset.UnixEpoch, GameRegion.Unknown, GameRuleset.Unknown, null, false);
        scenario.Given.ForEventSource(AnnouncementId.New()).Events(observation);
        if (sourceExists) scenario.Given.ForEventSource(announcement).Events(observation);
        var command = new ProposeContentFact(announcement, ContentFactKind.Release, new("  A new release  "),
            [new(ContentSubjectKind.ContentKey, new("release"))], null, ConfidenceClass.Medium);

        var result = await scenario.Execute(command);

        if (sourceExists)
        {
            result.ShouldBeSuccessful();
            var id = Assert.IsType<FactId>(result.ResponsePayload);
            await scenario.ShouldHaveAppendedEvent<ProposeContentFact, ContentFactProposed>(id,
                proposed => proposed.AnnouncementId == announcement && proposed.Assertion == "A new release");
        }
        else
        {
            Assert.Contains(result.ValidationResults, rule => rule.Members.Contains(nameof(command.AnnouncementId), StringComparer.OrdinalIgnoreCase));
            await scenario.ShouldNotHaveAppendedEvents();
        }
    }
}
