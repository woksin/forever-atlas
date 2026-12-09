using System.Reflection;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.Observation;
using Cratis.Chronicle.Reactors;
using ForeverAtlas.Advisor.Tools.Catalog;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Erasure;

public class when_checking_erasure_coverage
{
    [Fact]
    public void should_declare_the_exact_ownership_of_every_event_type()
    {
        var declared = EventOwnershipRules.EventTypes
            .Select(type => (Id: EventOwnershipRules.Id(type), Ownership: type.GetCustomAttribute<OwnedByAttribute>(false)?.Ownership))
            .OrderBy(entry => entry.Id, StringComparer.Ordinal);

        // ById rejects a declaration that disagrees with the legacy rule for the same ID.
        var effective = EventOwnershipRules.ById
            .Select(entry => (Id: entry.Key, Ownership: (EventOwnership?)entry.Value))
            .OrderBy(entry => entry.Id, StringComparer.Ordinal);

        ShouldCollectionExtensions.ShouldEqual(declared, effective);
    }

    [Fact]
    public void should_index_the_exact_event_types_and_generations_in_the_batch_handler()
    {
        var expected = EventOwnershipRules.EventTypes.Select(Registration).OrderBy(entry => entry.Id, StringComparer.Ordinal);
        var observed = typeof(WorkspaceSourceIndex).GetMethod(nameof(WorkspaceSourceIndex.Index), [typeof(EventBatch)])!
            .GetCustomAttributes<ObservesAttribute>(false)
            .Select(attribute => Registration(attribute.EventType))
            .OrderBy(entry => entry.Id, StringComparer.Ordinal);

        ShouldCollectionExtensions.ShouldEqual(observed, expected);
    }

    [Fact]
    public void should_subscribe_to_exactly_the_event_types_the_ownership_rules_classify()
    {
        var subscribed = typeof(WorkspaceSourceIndex).GetMethod(nameof(WorkspaceSourceIndex.Index), [typeof(EventBatch)])!
            .GetCustomAttributes<ObservesAttribute>(false)
            .Select(attribute => EventOwnershipRules.Id(attribute.EventType))
            .OrderBy(entry => entry, StringComparer.Ordinal);

        // ById is the legacy table merged with the declared ownership, so this holds the generated subscription to the legacy set.
        ShouldCollectionExtensions.ShouldEqual(subscribed, EventOwnershipRules.ById.Keys.OrderBy(entry => entry, StringComparer.Ordinal));
    }

    [Fact]
    public void should_preserve_the_source_index_reactor_registration()
    {
        var reactor = typeof(WorkspaceSourceIndex).GetCustomAttribute<ReactorAttribute>(false)!;

        (reactor.Id.Value, reactor.EventSequenceId?.Value, reactor.EffectEpoch).ShouldEqual(("workspace-source-index", (string?)null, 0u));
    }

    [Fact]
    public void should_not_offer_workspace_erasure_in_the_mcp_catalog() =>
        Assert.DoesNotContain(ToolCatalog.Entries, entry => entry.Name.Contains("erasure", StringComparison.OrdinalIgnoreCase) ||
            entry.Name.Contains("erase", StringComparison.OrdinalIgnoreCase));

    static (Type Type, string Id, EventTypeGeneration Generation) Registration(Type type) =>
        (type, EventOwnershipRules.Id(type), type.GetCustomAttribute<EventTypeAttribute>(false)!.Generation);
}
