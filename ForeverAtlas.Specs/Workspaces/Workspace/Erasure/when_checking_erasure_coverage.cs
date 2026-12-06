using Cratis.Chronicle.Events;
using Cratis.Chronicle.Observation;
using ForeverAtlas.Advisor.Tools.Catalog;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Erasure;

public class when_checking_erasure_coverage
{
    [Fact]
    public void should_classify_and_index_every_event_type()
    {
        var eventTypes = EventOwnershipRules.EventTypes.Select(EventOwnershipRules.Id).Order(StringComparer.Ordinal).ToArray();
        var observed = typeof(WorkspaceSourceIndex).GetMethod(nameof(WorkspaceSourceIndex.Index))!.GetCustomAttributes(false)
            .Select(attribute => attribute.GetType())
            .Where(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ObservesAttribute<>))
            .Select(type => EventOwnershipRules.Id(type.GetGenericArguments()[0]));

        Assert.Equal(eventTypes, EventOwnershipRules.ById.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(eventTypes, observed.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void should_not_offer_workspace_erasure_in_the_mcp_catalog() =>
        Assert.DoesNotContain(ToolCatalog.Entries, entry => entry.Name.Contains("erasure", StringComparison.OrdinalIgnoreCase) ||
            entry.Name.Contains("erase", StringComparison.OrdinalIgnoreCase));
}
