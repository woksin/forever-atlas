using System.Text.Json;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Goals.History;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Specs.Goals.History.given;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Listing;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Specs.Goals.History.for_GoalUndo;

/// <summary>
/// Every retained goal change is decided twice against the same replayed stream: by the frozen undo of the workspace
/// journal and by the goals' own undo. The compensation, or the refusal, must be the same.
/// </summary>
public class when_deciding_the_undo_of_a_goal_change : a_replayed_goal_journal
{
    // The script is stopped after each of its events, so every change is decided both while it is the newest and after later ones.
    public static TheoryData<int> Prefixes => [.. Enumerable.Range(1, Script.Length)];

    // No character of the roster is active, so writing back a gold goal that counted one is refused both ways.
    static Task<CharacterDetail?> NoCharacter(Guid id) => Task.FromResult<CharacterDetail?>(null);

    static string? Written(object? compensation) => compensation is null ? null : $"{compensation.GetType().Name}:{JsonSerializer.Serialize(compensation, compensation.GetType())}";

    static async Task<(string? Compensation, RecentChangeRefusal? Refusal)> Legacy(RecentChanges changes, RecentChange change)
    {
        var (compensation, problem) = await LegacyUndoChange.Decide(
            Workspace, changes, change, new GoalTree(Workspace, changes.Goals, false), null, changes.GoldGoals, changes.CollectionGoals, [], NoCharacter, Now);
        return (Written(compensation), problem is null ? null : new(problem.Message, problem.Code));
    }

    static async Task<(string? Compensation, RecentChangeRefusal? Refusal)> Own(GoalHistory history, GoalHistoryEntry change)
    {
        if (RecentChangeUndoPlans.Unavailable(history.AvailabilityOf(change, Now), RecentChangeRefusals.GoalsAndWantedItems) is { } unavailable)
            return (null, unavailable);

        var (compensation, problem) = await GoalUndo.Decide(
            Workspace, change, new GoalTree(Workspace, history.Goals, false), history.GoldGoals, history.CollectionGoals, NoCharacter);
        return (Written(compensation), problem is null ? null : new(problem.Message, problem.Code));
    }

    [Theory]
    [MemberData(nameof(Prefixes))]
    public async Task should_decide_as_the_workspace_journal_did(int events)
    {
        var (legacy, own) = Replay(events);
        var replaced = new GoalChangeSource().ReplacesLegacyKinds;

        foreach (var change in legacy.Entries.Where(entry => replaced.Contains(entry.Kind)))
            (await Own(own!, own!.Find(change.Id)!)).ShouldEqual(await Legacy(legacy, change));
    }

    [Fact]
    public async Task should_write_a_change_back_for_some_and_refuse_others()
    {
        var (_, own) = Replay(Script.Length);

        var decisions = await Task.WhenAll(own!.Entries.Select(entry => Own(own, entry)));

        (decisions.Any(decision => decision.Compensation is not null), decisions.Any(decision => decision.Refusal is not null)).ShouldEqual((true, true));
    }
}
