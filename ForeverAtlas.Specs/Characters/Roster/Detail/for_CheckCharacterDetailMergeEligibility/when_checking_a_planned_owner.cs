using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Characters.Roster.Detail.for_CheckCharacterDetailMergeEligibility;

public class when_checking_a_planned_owner
{
    public enum OwnerState { Missing, Active, Retired, OtherWorkspace }

    [Theory]
    [InlineData(OwnerState.Missing, false)]
    [InlineData(OwnerState.Active, true)]
    [InlineData(OwnerState.Retired, false)]
    [InlineData(OwnerState.OtherWorkspace, false)]
    public async Task should_allow_an_indexed_owner_only_while_active_in_the_destination(OwnerState state, bool allowed)
    {
        await using var scenario = new CommandScenario<CheckCharacterDetailMergeEligibility>();
        var destination = WorkspaceId.New();
        var observedIn = state == OwnerState.OtherWorkspace ? WorkspaceId.New() : destination;
        var owner = CharacterId.New();
        var observation = new CharacterObserved(observedIn, ImportBatchId.New(), "fixture-account", "fixture-key", "Fixture Mage",
            "Mage", "Human", 42, null, GameRegion.Unknown, GameRuleset.Unknown, DateTimeOffset.UnixEpoch, false);
        object[] history = state switch
        {
            OwnerState.Missing => [observation, new WorkspaceItemRemoved(), new CharacterArchived(observedIn)],
            OwnerState.Retired => [observation, new CharacterArchived(observedIn)],
            OwnerState.Active or OwnerState.OtherWorkspace => [observation],
            _ => throw new ArgumentOutOfRangeException(nameof(state))
        };
        scenario.Given.ForEventSource(owner).Events(history);

        var result = await scenario.Execute(new(destination, owner));

        ((CharacterDetailMergeStatus)result.ResponsePayload! == CharacterDetailMergeStatus.ActiveInWorkspace).ShouldEqual(allowed);
        await scenario.ShouldNotHaveAppendedEvents();
    }
}
