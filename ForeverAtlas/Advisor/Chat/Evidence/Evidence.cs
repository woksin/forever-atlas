using System.Text.Json;
using ForeverAtlas.Advisor.Providers.Privacy;
using ForeverAtlas.Advisor.Tools.Catalog;
using ForeverAtlas.Advisor.Tools.WorkspaceReads;

namespace ForeverAtlas.Advisor.Chat.Evidence;

internal sealed record EvidenceItem(string Id, string Tool, string Source, JsonElement Observation);

internal sealed class AdvisorEvidence(WorkspaceReads tools)
{
    public async Task<EvidenceItem[]> Collect(WorkspaceToolScope scope, AdvisorDataClasses allowed, CancellationToken token)
    {
        var evidence = new List<EvidenceItem>();
        if (allowed.HasFlag(AdvisorDataClasses.Characters))
            evidence.Add(Item("roster", ToolCatalog.Characters, WorkspaceReads.RosterSource, await tools.Characters(scope, 0, token)));
        if (allowed.HasFlag(AdvisorDataClasses.Inventory))
            evidence.Add(Item("inventory", ToolCatalog.Inventory, WorkspaceReads.RosterSource, await tools.Inventory(scope, 0, token)));
        if (allowed.HasFlag(AdvisorDataClasses.Today))
            evidence.Add(Item("today", ToolCatalog.Today, WorkspaceReads.RosterSource, await tools.Today(scope, token)));
        if (allowed.HasFlag(AdvisorDataClasses.ImportHistory))
            evidence.Add(Item("imports", ToolCatalog.Imports, WorkspaceReads.ImportSource, await tools.Imports(scope, 0, token)));
        return [.. evidence];
    }

    static EvidenceItem Item<T>(string id, string tool, string source, T observation) =>
        new(id, tool, source, JsonSerializer.SerializeToElement(observation, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
}
