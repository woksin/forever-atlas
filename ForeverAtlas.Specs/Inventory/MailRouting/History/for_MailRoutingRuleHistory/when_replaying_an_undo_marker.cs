using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.MailRouting.Defining;
using ForeverAtlas.Inventory.MailRouting.History;
using ForeverAtlas.Inventory.MailRouting.Updating;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Journal;

namespace ForeverAtlas.Specs.Inventory.MailRouting.History.for_MailRoutingRuleHistory;

public class when_replaying_an_undo_marker
{
    [Theory]
    [InlineData(19L, 21UL, 19L, 20L)] // The retained change and its adjacent compensation.
    [InlineData(19L, 22UL, 19L, null)] // An intervening event makes the newest entry not the compensation.
    [InlineData(10L, 21UL, null, 20L)] // The compensation pushed the undone change outside the cap.
    [InlineData(20L, 21UL, 20L, null)] // An entry cannot be its own compensation.
    [InlineData(9L, 22UL, null, null)] // Neither event belongs to this history.
    public void should_mark_the_retained_change_and_only_an_adjacent_newer_compensation(
        long change, ulong markerSequence, long? undoneId, long? compensationId)
    {
        var workspace = WorkspaceId.New();
        var rule = MailRoutingRuleId.New();
        var destination = CharacterId.New();
        EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(rule) with
        {
            Occurred = DateTimeOffset.UnixEpoch,
            SequenceNumber = sequence
        };

        var history = MailRoutingRuleHistory.Reduce(
            new MailRoutingRuleDefined(workspace, "Cloth", MailRoutingMatch.Item, [12], null, destination, 0, 0), null, At(10));
        for (ulong sequence = 11; sequence <= 20; sequence++)
        {
            history = MailRoutingRuleHistory.Reduce(
                new MailRoutingRuleUpdated("Cloth", MailRoutingMatch.Item, [12], null, destination, 0, (int)sequence), history, At(sequence));
        }

        var marked = MailRoutingRuleHistory.Reduce(new StreamChangeUndone(change), history, At(markerSequence))!;

        marked.ToChanges().Select(entry => (entry.Id, entry.Undone, entry.UndoOf))
            .SequenceEqual(Enumerable.Range(11, 10).Select(id => ((long)id, id == undoneId, id == compensationId ? (long?)change : null)))
            .ShouldBeTrue();
    }
}
