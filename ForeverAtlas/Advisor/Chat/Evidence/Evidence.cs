using System.Globalization;
using System.Text.Json;
using ForeverAtlas.Advisor.Providers.Privacy;
using ForeverAtlas.Advisor.Tools.Catalog;
using ForeverAtlas.Advisor.Tools.WorkspaceReads;

namespace ForeverAtlas.Advisor.Chat.Evidence;

internal sealed record EvidenceItem(string Id, string Tool, string Source, JsonElement Observation,
    IReadOnlyDictionary<string, string>? LocalAliases = null);

internal sealed class AdvisorEvidence(WorkspaceReads tools)
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<EvidenceItem[]> Collect(WorkspaceToolScope scope, AdvisorDataClasses allowed, CancellationToken token)
    {
        var evidence = new List<EvidenceItem>();
        var includeName = allowed.HasFlag(AdvisorDataClasses.NamesAndText);
        var roster = allowed.HasFlag(AdvisorDataClasses.Characters) ? await tools.Characters(scope, 0, token) : null;
        var inventory = allowed.HasFlag(AdvisorDataClasses.Inventory) ? await tools.Inventory(scope, 0, token) : null;
        var identities = (roster?.Items.Select(row => (row.CharacterId, row.Name)) ?? [])
            .Concat(inventory?.Items.Select(row => (row.CharacterId, row.Name)) ?? []);
        var references = References(identities);
        if (roster is not null)
            evidence.Add(Item("roster", ToolCatalog.Characters, WorkspaceReads.RosterSource,
                Egress.Page(roster, row => Egress.Character(row, references[row.CharacterId], includeName)),
                Aliases(roster.Items.Select(row => (row.CharacterId, row.Name)), references)));
        if (inventory is not null)
            evidence.Add(Item("inventory", ToolCatalog.Inventory, WorkspaceReads.RosterSource,
                Egress.Page(inventory, row => Egress.Inventory(row, references[row.CharacterId], includeName)),
                Aliases(inventory.Items.Select(row => (row.CharacterId, row.Name)), references)));
        if (allowed.HasFlag(AdvisorDataClasses.Today))
            evidence.Add(Item("today", ToolCatalog.Today, WorkspaceReads.RosterSource, await tools.Today(scope, token)));
        if (allowed.HasFlag(AdvisorDataClasses.ImportHistory))
            evidence.Add(Item("imports", ToolCatalog.Imports, WorkspaceReads.ImportSource,
                Egress.Page(await tools.Imports(scope, 0, token), Egress.Import)));
        return [.. evidence];
    }

    static Dictionary<Guid, string> References(IEnumerable<(Guid Id, string Name)> identities) =>
        identities.Select(row => row.Id).Distinct().Order().Select((id, index) => (id, reference: "C" + (index + 1).ToString(CultureInfo.InvariantCulture)))
            .ToDictionary(row => row.id, row => row.reference);

    static Dictionary<string, string> Aliases(IEnumerable<(Guid Id, string Name)> identities, Dictionary<Guid, string> references) =>
        identities.DistinctBy(row => row.Id).ToDictionary(row => references[row.Id], row => Egress.Clean(row.Name));

    static EvidenceItem Item<T>(string id, string tool, string source, T observation, IReadOnlyDictionary<string, string>? aliases = null) =>
        new(Egress.Clean(id), Egress.Clean(tool), Egress.Clean(source), JsonSerializer.SerializeToElement(observation, Json), aliases);
}
