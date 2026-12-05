using System.Text.Json;
using ForeverAtlas.Advisor.Providers.Privacy;
using ForeverAtlas.Advisor.Tools.Catalog;
using ForeverAtlas.Advisor.Tools.WorkspaceReads;
using ForeverAtlas.Today.Overview;

namespace ForeverAtlas.Advisor.Chat.Evidence;

internal sealed record EvidenceItem(string Id, string Tool, string Source, JsonElement Observation);

internal sealed class AdvisorEvidence(WorkspaceReads tools)
{
    public async Task<EvidenceItem[]> Collect(WorkspaceToolScope scope, AdvisorDataClasses allowed, CancellationToken token)
    {
        var evidence = new List<EvidenceItem>();
        if (allowed.HasFlag(AdvisorDataClasses.Characters))
            evidence.Add(Item("roster", ToolCatalog.Characters, WorkspaceReads.RosterSource, ForProvider(await tools.Characters(scope, 0, token))));
        if (allowed.HasFlag(AdvisorDataClasses.Inventory))
            evidence.Add(Item("inventory", ToolCatalog.Inventory, WorkspaceReads.RosterSource, ForProvider(await tools.Inventory(scope, 0, token))));
        if (allowed.HasFlag(AdvisorDataClasses.Today))
            evidence.Add(Item("today", ToolCatalog.Today, WorkspaceReads.RosterSource, ForProvider(await tools.Today(scope, token))));
        if (allowed.HasFlag(AdvisorDataClasses.ImportHistory))
            evidence.Add(Item("imports", ToolCatalog.Imports, WorkspaceReads.ImportSource, ForProvider(await tools.Imports(scope, 0, token))));
        return [.. evidence];
    }

    // MCP read contracts are private and can evolve independently. Only these fields may enter a provider preview.
    internal static object ForProvider(ToolPage<CharacterObservation> page) => Project(page, (row, alias) => new
    {
        Character = alias, row.Level, row.ObservedAt, row.IsDemo, row.Bags, row.Bank, row.Currency,
    });

    internal static object ForProvider(ToolPage<InventoryObservation> page) => Project(page, (row, alias) => new
    {
        Character = alias, row.Bags, row.Bank, row.IsDemo,
    });

    internal static object ForProvider(ToolPage<ImportObservation> page) => Project(page, (row, _) => new
    {
        row.ExportedAt, row.ImportedAt, row.CharacterCount, row.IsDemo,
    });

    static object ForProvider(AccountSummary summary) => new
    {
        summary.CharacterCount, summary.StaleCount, summary.ObservedLiquidCopper, summary.CharactersWithUnknownCurrency,
        summary.CharactersWithUnknownBank, summary.IsDemo, summary.LatestObservationAt,
    };

    static object Project<T, TShareable>(ToolPage<T> page, Func<T, int, TShareable> project) => new
    {
        Items = page.Items.Select((row, index) => project(row, index + 1)).ToArray(), page.NextPage, page.HasMore,
    };

    static EvidenceItem Item<T>(string id, string tool, string source, T observation) =>
        new(id, tool, source, JsonSerializer.SerializeToElement(observation, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
}
