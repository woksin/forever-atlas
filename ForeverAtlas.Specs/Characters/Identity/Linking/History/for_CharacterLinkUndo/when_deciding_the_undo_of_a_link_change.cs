using System.Text.Json;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Identity.Linking.History;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Specs.Characters.Identity.Linking.History.given;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Listing;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Specs.Characters.Identity.Linking.History.for_CharacterLinkUndo;

/// <summary>
/// Every retained link change is decided twice against the same replayed stream: by the frozen undo of the workspace
/// journal, with the release it adds on the alias's stream, and by the links' own undo. The events, or the refusal,
/// must be the same.
/// </summary>
public class when_deciding_the_undo_of_a_link_change : a_replayed_link_journal
{
    // The script is stopped after each of its events, so every change is decided both while it is the newest and after later ones.
    public static TheoryData<int> Prefixes => [.. Enumerable.Range(1, Script.Length)];

    static Task<CharacterDetail?> NoCharacter(Guid id) => Task.FromResult<CharacterDetail?>(null);

    static string[] Written(IEnumerable<EventForEventSourceId> events) =>
        [.. events.Select(appended => $"{appended.EventSourceId.Value}:{appended.Event.GetType().Name}:{JsonSerializer.Serialize(appended.Event, appended.Event.GetType())}")];

    static async Task<(string Events, RecentChangeRefusal? Refusal)> Legacy(RecentChanges changes, RecentChange change, CharacterIdentityRoute[] routes)
    {
        var (compensation, problem) = await LegacyUndoChange.Decide(Workspace, changes, change, null, null, null, null, routes, NoCharacter, Now);
        EventForEventSourceId[] events = compensation is null ? [] : [new(Workspace, compensation), .. LegacyUndoChange.Companions(Workspace, compensation)];
        return (string.Join('|', Written(events)), problem is null ? null : new(problem.Message, problem.Code));
    }

    static (string Events, RecentChangeRefusal? Refusal) Own(CharacterLinkHistory history, CharacterLinkHistoryEntry change, CharacterIdentityRoute[] routes)
    {
        if (RecentChangeUndoPlans.Unavailable(history.AvailabilityOf(change, Now), RecentChangeRefusals.GoalsAndWantedItems) is { } unavailable)
            return (string.Empty, unavailable);

        var (events, refusal) = history.DecideUndo(change, routes);
        return (string.Join('|', Written(events)), refusal);
    }

    [Theory]
    [MemberData(nameof(Prefixes))]
    public async Task should_decide_as_the_workspace_journal_did(int events)
    {
        var (legacy, own, routes) = Replay(events);
        var replaced = new CharacterLinkChangeSource().ReplacesLegacyKinds;

        foreach (var change in legacy.Entries.Where(entry => replaced.Contains(entry.Kind)))
            Own(own!, own!.Find(change.Id)!, routes).ShouldEqual(await Legacy(legacy, change, routes));
    }

    [Fact]
    public void should_unlink_on_the_workspace_and_release_the_alias_on_its_own_stream()
    {
        var (_, own, routes) = Replay(2);

        var (events, refusal) = own!.DecideUndo(own.Find(2)!, routes);

        refusal.ShouldBeNull();
        events.Select(appended => (appended.EventSourceId, appended.Event)).SequenceEqual(
        [
            ((EventSourceId)Workspace, (object)new CharacterIdentitiesUnlinked(SecondKept, SecondAlias)),
            ((EventSourceId)SecondAlias, new CharacterIdentityReleased(Workspace, SecondKept))
        ]).ShouldBeTrue();
    }

    [Fact]
    public void should_refuse_a_link_that_no_longer_stands()
    {
        var (_, own, _) = Replay(2);

        var (events, refusal) = own!.DecideUndo(own.Find(2)!, [new(SecondAlias.Value, FirstKept.Value)]);

        events.Any().ShouldBeFalse();
        refusal.ShouldEqual(new RecentChangeRefusal("That link no longer stands."));
    }

    [Fact]
    public void should_refuse_a_link_the_same_alias_was_changed_after_as_the_workspace_journal_did()
    {
        var (_, own, routes) = Replay(Script.Length);

        Own(own!, own!.Find(1)!, routes).Refusal.ShouldEqual(RecentChangeRefusals.GoalsAndWantedItems.Superseded);
    }
}
