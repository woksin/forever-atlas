using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.MailRouting.Defining;
using ForeverAtlas.Inventory.MailRouting.History;
using ForeverAtlas.Inventory.MailRouting.Removing;
using ForeverAtlas.Inventory.MailRouting.Restoring;
using ForeverAtlas.Inventory.MailRouting.Updating;
using ForeverAtlas.Specs.Progression;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Changes.Listing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Inventory.MailRouting.History.for_MailRoutingRuleHistory;

public class when_replaying_the_rule_stream
{
    [Fact]
    public void should_list_each_legacy_change_once_with_the_same_row_and_availability()
    {
        var workspace = WorkspaceId.New();
        var rule = MailRoutingRuleId.New();
        var correlation = Guid.NewGuid();
        var group = Guid.NewGuid();
        var source = new MailRoutingRuleChangeSource();
        var contents = new WorkspaceContents(workspace, false, [], []);
        var defined = new MailRoutingRuleDefined(workspace, "Cloth", MailRoutingMatch.ItemList, [12, 34], null, CharacterId.New(), 1, 2);
        var unchanged = new MailRoutingRuleUpdated(defined.Name, defined.Match, [12, 34], null, defined.DestinationId, 1, 2);
        var itemsOnly = unchanged with { ItemIds = [12, 56] };
        var updated = new MailRoutingRuleUpdated("Materials", MailRoutingMatch.ItemList, [12, 56], null, CharacterId.New(), 5, 7);
        var removed = new MailRoutingRuleRemoved();
        var restored = new MailRoutingRuleRestored(workspace, updated.Name, updated.Match, updated.ItemIds, updated.PlanId,
            updated.DestinationId, updated.KeepOnSource, updated.Priority, DateTimeOffset.UnixEpoch);

        EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(rule) with
        {
            Occurred = DateTimeOffset.UnixEpoch,
            SequenceNumber = sequence,
            CorrelationId = new(correlation),
            Tags = [new(BulkEditRecorded.TagFor(group))]
        };

        var legacy = StreamChanges.Reduce(defined, null, At(1));
        var history = MailRoutingRuleHistory.Reduce(defined, null, At(1));
        legacy = StreamChanges.Reduce(unchanged, legacy, At(2));
        history = MailRoutingRuleHistory.Reduce(unchanged, history, At(2));
        legacy = StreamChanges.Reduce(itemsOnly, legacy, At(3));
        history = MailRoutingRuleHistory.Reduce(itemsOnly, history, At(3));
        legacy = StreamChanges.Reduce(updated, legacy, At(4));
        history = MailRoutingRuleHistory.Reduce(updated, history, At(4));
        legacy = StreamChanges.Reduce(removed, legacy, At(5))!;
        history = MailRoutingRuleHistory.Reduce(removed, history, At(5))!;

        history.ToChanges().ShouldRenderAs(legacy, source, workspace, contents);
        var afterWindow = DateTimeOffset.UnixEpoch + RecentChanges.UndoWindow + TimeSpan.FromTicks(1);
        history.ToChanges().Select(change => change.AvailabilityAt(afterWindow))
            .SequenceEqual(legacy.Entries.Select(entry => legacy.AvailabilityOf(entry, afterWindow))).ShouldBeTrue();

        legacy = StreamChanges.Reduce(restored, legacy, At(6));
        history = MailRoutingRuleHistory.Reduce(restored, history, At(6))!;
        history.ToChanges().ShouldRenderAs(legacy!, source, workspace, contents);

        legacy = StreamChanges.Reduce(new StreamChangeUndone(5), legacy)!;
        history = MailRoutingRuleHistory.Reduce(new StreamChangeUndone(5), history, At(7))!;
        history.ToChanges().ShouldRenderAs(legacy, source, workspace, contents);
    }
}
