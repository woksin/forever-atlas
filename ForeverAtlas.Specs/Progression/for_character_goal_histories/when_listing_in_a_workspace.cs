using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Gear.GoalSetting;
using ForeverAtlas.Progression.Gear.History;
using ForeverAtlas.Progression.Reputation.GoalSetting;
using ForeverAtlas.Progression.Reputation.History;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Progression.for_character_goal_histories;

/// <summary>
/// Goal changes live on the character's stream and do not name a workspace, so only the workspace that holds the
/// character may list them.
/// </summary>
public class when_listing_in_a_workspace
{
    public enum Source { Reputation, Gear }

    public enum Holder { ThisWorkspace, AnotherWorkspace, DeletedWorkspace, NoWorkspace }

    static readonly WorkspaceId _workspace = WorkspaceId.New();
    static readonly CharacterId _character = CharacterId.New();

    static (IRecentChangeSource Source, IEnumerable<ContributedChange> Changes) Changes(Source source)
    {
        var context = EventContext.EmptyWithEventSourceId(_character) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = 3UL };
        return source switch
        {
            Source.Reputation => (new ReputationGoalChangeSource(),
                ReputationGoalHistory.Reduce(new ReputationGoalSet(9920001, ReputationStanding.Honored), null, context)!.ToChanges()),
            Source.Gear => (new GearGoalChangeSource(),
                GearGoalHistory.Reduce(new GearUpgradeGoalSet(1, 5001, null), null, context)!.ToChanges()),
            _ => throw new ArgumentOutOfRangeException(nameof(source))
        };
    }

    static WorkspaceContents? Contents(Holder holder) => holder switch
    {
        Holder.ThisWorkspace => new(_workspace, false, [_character.Value], []),
        Holder.AnotherWorkspace => new(_workspace, false, [Guid.NewGuid()], []),
        Holder.DeletedWorkspace => new(_workspace, true, [_character.Value], []),
        Holder.NoWorkspace => null,
        _ => throw new ArgumentOutOfRangeException(nameof(holder))
    };

    [Theory]
    [InlineData(Source.Reputation, Holder.ThisWorkspace, 1)]
    [InlineData(Source.Reputation, Holder.AnotherWorkspace, 0)]
    [InlineData(Source.Reputation, Holder.DeletedWorkspace, 0)]
    [InlineData(Source.Reputation, Holder.NoWorkspace, 0)]
    [InlineData(Source.Gear, Holder.ThisWorkspace, 1)]
    [InlineData(Source.Gear, Holder.AnotherWorkspace, 0)]
    [InlineData(Source.Gear, Holder.DeletedWorkspace, 0)]
    [InlineData(Source.Gear, Holder.NoWorkspace, 0)]
    public void should_only_list_the_changes_of_a_character_the_workspace_holds(Source source, Holder holder, int listed)
    {
        var (changeSource, changes) = Changes(source);

        changes.ListedIn(changeSource, _workspace, Contents(holder)).ShouldEqual(listed);
    }
}
