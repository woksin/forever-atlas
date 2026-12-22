using Cratis.Arc.Chronicle.Testing.Queries;
using Cratis.Arc.Queries;
using Cratis.Arc.Testing.Queries;
using Cratis.Chronicle.Testing;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Progression.Gear.ReadingHistory;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Progression.Gear.ReadingHistory.for_CharacterGearHistory;

public class when_reading_linked_gear_history
{
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task should_combine_aliases_only_for_an_active_character_in_the_selected_workspace(bool sameWorkspace, bool removed)
    {
        await using var scenario = new QueryScenario<CharacterGearTimeline>();
        scenario.Services.AddHttpContextAccessor();
        var workspace = WorkspaceId.New();
        var owner = CharacterId.New();
        var alias = CharacterId.New();
        var at = new DateTimeOffset(2030, 3, 14, 12, 0, 0, TimeSpan.Zero);
        var batch = ImportBatchId.New();
        CharacterObserved Identity(string key, DateTimeOffset time) => new(workspace, batch, new("fixture-account"), new(key),
            "Character", null, null, 32, null, GameRegion.Unknown, GameRuleset.Unknown, time, false);
        scenario.Given.ForEventSource(owner).Events(Identity("kept", at.AddMinutes(1)),
            new EquipmentObserved(batch, SectionCompleteness.Complete, at.AddMinutes(1), [new(16, 2)]));
        scenario.Given.ForEventSource(alias).Events(Identity("alias", at), new EquipmentObserved(batch, SectionCompleteness.Complete, at, [new(16, 1)]),
            new CharacterIdentityAbsorbed(workspace, owner));
        if (removed) scenario.Given.ForEventSource(owner).Events(new WorkspaceItemRemoved());

        var result = await scenario.Perform(nameof(CharacterGearTimeline.GearHistoryForCharacter),
            new QueryArguments { ["characterId"] = owner.Value, ["workspaceId"] = (sameWorkspace ? workspace : WorkspaceId.New()).Value },
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, string.Join(Environment.NewLine, result.ExceptionMessages));
        ((IEnumerable<CharacterGearTimeline>)result.Data!).SelectMany(row => row.Versions)
            .Select(version => version.Slots.Single().ItemId.Value).ShouldEqual(sameWorkspace && !removed ? [1, 2] : []);
    }

    [Fact]
    public async Task should_return_to_the_kept_characters_gear_after_an_alias_reading_in_between()
    {
        await using var scenario = new QueryScenario<CharacterGearTimeline>();
        scenario.Services.AddHttpContextAccessor();
        var workspace = WorkspaceId.New();
        var owner = CharacterId.New();
        var alias = CharacterId.New();
        var at = new DateTimeOffset(2030, 3, 14, 12, 0, 0, TimeSpan.Zero);
        var batch = ImportBatchId.New();
        CharacterObserved Identity(string key) => new(workspace, batch, new("fixture-account"), new(key),
            "Character", null, null, 32, null, GameRegion.Unknown, GameRuleset.Unknown, at, false);
        EquipmentObserved Gear(int minute, int item) => new(batch, SectionCompleteness.Complete, at.AddMinutes(minute), [new(16, item)]);
        scenario.Given.ForEventSource(owner).Events(Identity("kept"), Gear(0, 1), Gear(10, 1));
        scenario.Given.ForEventSource(alias).Events(Identity("alias"), Gear(5, 2), new CharacterIdentityAbsorbed(workspace, owner));

        var result = await scenario.Perform(nameof(CharacterGearTimeline.GearHistoryForCharacter),
            new QueryArguments { ["characterId"] = owner.Value, ["workspaceId"] = workspace.Value },
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, string.Join(Environment.NewLine, result.ExceptionMessages));
        ((IEnumerable<CharacterGearTimeline>)result.Data!).Single().Versions
            .Select(version => (version.ObservedAt, version.Slots.Single().ItemId.Value))
            .ShouldEqual([(at, 1), (at.AddMinutes(5), 2), (at.AddMinutes(10), 1)]);
    }
}
