using System.Text.Json;
using ForeverAtlas.Advisor.Tools.WorkspaceReads;
using ForeverAtlas.Inventory.Restock.History;
using ForeverAtlas.Inventory.Restock.Templates.Listing;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Progression.Raids.Plans;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations;

public class when_reading_effective_restock_gaps : given.two_workspaces
{
    const int InheritedItem = 14;
    const int ForeignItem = 15;
    readonly Guid _templateId = Guid.NewGuid();
    ObservationPage<ScreenObservation> _result = null!;
    JsonElement _details;

    void Establish()
    {
        Rows(new RestockTemplateBook(_granted, [new(new(_templateId), "Shared supplies", null, null, [new(InheritedItem, 8, null)], _observedAt)]),
            new RestockTemplateBook(_foreign, [new(new(Guid.NewGuid()), "Other supplies", null, null, [new(ForeignItem, 99, null)], _observedAt)]));
        Rows<RestockHistory>();
        Rows<RaidPlan>();
        Rows<ReturnedAuctionMail>();
        Rows<JournalatorLogBook>();
    }

    async Task Because()
    {
        _result = await Call(tools => tools.RestockGaps(default));
        _details = JsonSerializer.SerializeToElement(_result.UntrustedObservations.Single().UntrustedDetails);
    }

    [Fact]
    public void should_return_only_the_granted_character_and_its_inherited_target() =>
        (_details.GetProperty("CharacterId").GetGuid(), _details.GetProperty("ItemId").GetInt32(), _details.GetProperty("TargetQuantity").GetInt32())
            .ShouldEqual((_ownCharacter.Value, InheritedItem, 8));

    [Fact]
    public void should_keep_the_gap_unknown_without_inventory_evidence() =>
        _details.GetProperty("Shortfall").ValueKind.ShouldEqual(JsonValueKind.Null);

    [Fact]
    public void should_reference_the_inherited_target_source() =>
        (_details.GetProperty("TargetSourceId").GetGuid(), _details.GetProperty("TargetIsInherited").GetBoolean()).ShouldEqual((_templateId, true));

    [Fact]
    public void should_date_the_effective_target_evidence() =>
        _result.UntrustedObservations.Single().UntrustedSources.Select(source => source.NewestObservedAt).ShouldContain((DateTimeOffset?)_observedAt);
}
