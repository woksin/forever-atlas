using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Characters.Roster.Detail.for_CheckCharacterDetailMergeEligibility;

public class when_replaying_character_detail_for_merge
{
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _character = CharacterId.New();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task should_still_be_ineligible_when_only_one_retirement_reason_is_cleared(bool restoreArchive)
    {
        var kept = CharacterId.New();
        var status = await Check(_workspace, ObservedIn(_workspace), new CharacterArchived(_workspace),
            new CharacterIdentityAbsorbed(_workspace, kept),
            restoreArchive ? (object)new CharacterRestored(_workspace) : new CharacterIdentityReleased(_workspace, kept));

        status.ShouldEqual(CharacterDetailMergeStatus.Ineligible);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task should_treat_removed_details_as_missing_unless_observed_again(bool observeAgain)
    {
        object[] history = [ObservedIn(_workspace), new CharacterArchived(_workspace), new WorkspaceItemRemoved(), new CharacterArchived(_workspace)];
        if (observeAgain) history = [.. history, ObservedIn(_workspace)];

        var status = await Check(_workspace, history);

        status.ShouldEqual(observeAgain ? CharacterDetailMergeStatus.ActiveInWorkspace : CharacterDetailMergeStatus.Missing);
    }

    [Fact]
    public async Task should_keep_the_first_workspace_until_the_detail_is_removed()
    {
        var other = WorkspaceId.New();
        var status = await Check(other, ObservedIn(_workspace), ObservedIn(other));

        status.ShouldEqual(CharacterDetailMergeStatus.Ineligible);
    }

    async Task<CharacterDetailMergeStatus> Check(WorkspaceId requestedWorkspace, params object[] history)
    {
        await using var scenario = new CommandScenario<CheckCharacterDetailMergeEligibility>();
        scenario.Given.ForEventSource(_character).Events(history);
        var result = await scenario.Execute(new(requestedWorkspace, _character));
        return (CharacterDetailMergeStatus)result.ResponsePayload!;
    }

    static CharacterObserved ObservedIn(WorkspaceId workspace) => new(workspace, ImportBatchId.New(), "fixture-account", "fixture-key", "Fixture Mage",
        "Mage", "Human", 42, null, GameRegion.Unknown, GameRuleset.Unknown, DateTimeOffset.UnixEpoch, false);
}
