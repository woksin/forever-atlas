using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Progression.Gear.Targets;
using ForeverAtlas.Progression.Gear.Targets.Horizon;
using ForeverAtlas.Progression.Gear.Targets.Setting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Progression.Gear.Targets.Horizon.for_SetGearTargetHorizon;

public class when_citing_a_guide
{
    [Theory]
    [InlineData("/guide", 0, false)]
    [InlineData("http://example.org/guide", 0, false)]
    [InlineData("javascript:alert(0)", 0, false)]
    [InlineData("https://user@example.org/guide", 0, false)]
    [InlineData("https://example.org/", 301, false)]
    [InlineData("https://example.org/", 300, true)]
    public async Task should_record_horizon_and_citation_only_with_a_valid_guide(string link, int length, bool allowed)
    {
        if (length != 0) link = link.PadRight(length, 'a');
        await using var scenario = new CommandScenario<SetGearTargetHorizon>();
        var workspace = WorkspaceId.New();
        var character = CharacterId.New();
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Personal"), false), new GearTargetSet(character, 1, 100));
        scenario.Given.ForEventSource(character).Events(new CharacterObserved(workspace, ImportBatchId.For(workspace, "initial"),
            "account", "alt", "Alt", null, null, 12, null, "eu", "forever", DateTimeOffset.UnixEpoch, false));

        var result = await scenario.Execute(new(workspace, character, new(1), new(100), GearTargetHorizon.Final, new("my guide"), new(link)),
            TestContext.Current.CancellationToken);

        if (allowed)
        {
            result.ShouldBeSuccessful();
            await scenario.ShouldHaveAppendedEvent<SetGearTargetHorizon, GearTargetHorizonSet>(workspace, fact => fact.Horizon == GearTargetHorizon.Final);
            await scenario.ShouldHaveAppendedEvent<SetGearTargetHorizon, GearTargetSourceNoted>(workspace,
                fact => fact.GuideLink != null && fact.GuideLink.Value == link && fact.SourceNote != null && fact.SourceNote.Value == "my guide");
        }
        else
        {
            result.ShouldBeRejected();
            result.ValidationResults.Single().Members.ShouldEqual(["guideLink"]);
            await scenario.ShouldNotHaveAppendedEvents();
        }
    }
}
