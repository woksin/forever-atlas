using System.Globalization;
using System.Text.Json;
using ForeverAtlas.Advisor.Providers.Privacy;
using ForeverAtlas.Advisor.Tools.Catalog;
using ForeverAtlas.Advisor.Tools.WorkspaceReads;
using ForeverAtlas.Today.Planning;

namespace ForeverAtlas.Advisor.Chat.Evidence;

internal sealed record EvidenceItem(string Id, string Tool, string Source, JsonElement Observation,
    IReadOnlyDictionary<string, string>? LocalAliases = null, string? LocalLink = null, string? LocalSource = null)
{
    public EgressObservation ForProvider() => new(Id, Tool, Source, Observation);
}

internal sealed class AdvisorEvidence(WorkspaceReads tools)
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<EvidenceItem[]> Collect(WorkspaceToolScope scope, AdvisorDataClasses allowed, CancellationToken token)
    {
        var evidence = new List<EvidenceItem>();
        var includeName = allowed.HasFlag(AdvisorDataClasses.NamesAndText);
        var roster = allowed.HasFlag(AdvisorDataClasses.Characters) ? await tools.Characters(scope, 0, token) : null;
        var inventory = allowed.HasFlag(AdvisorDataClasses.Inventory) ? await tools.Inventory(scope, 0, token) : null;
        var plan = allowed.HasFlag(AdvisorDataClasses.TodayPlan) ? await tools.TodayPlan(scope, token) : [];
        var identities = (roster?.Items.Select(row => row.CharacterId) ?? [])
            .Concat(inventory?.Items.Select(row => row.CharacterId) ?? [])
            .Concat(plan.Where(row => row.CharacterId is not null).Select(row => row.CharacterId!.Value));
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
        evidence.AddRange(PlanItems(scope, plan, references, includeName));
        return [.. evidence];
    }

    internal static IEnumerable<EvidenceItem> PlanItems(WorkspaceToolScope scope, IEnumerable<RankedActivity> plan,
        IReadOnlyDictionary<Guid, string> references, bool includeName)
    {
        const string tool = "today_plan";
        foreach (var activity in plan)
        {
            var id = FormattableString.Invariant($"plan-{activity.Rank}");
            var observations = activity.Evidence.Select((fact, index) => (Fact: Egress.Evidence(FormattableString.Invariant($"{id}-e{index + 1}"), fact, includeName),
                LocalSource: Egress.Clean(fact.Source))).ToArray();
            var facts = observations.Select(row => row.Fact).ToArray();
            var reference = activity.CharacterId is { } character ? references[character.Value] : null;
            var aliases = reference is not null && activity.CharacterName is { } name
                ? new Dictionary<string, string> { [reference] = Egress.Clean(name) } : null;
            yield return Item(id, tool, WorkspaceReads.RosterSource, Egress.Activity(id, activity, includeName ? reference : null, includeName, facts),
                aliases, $"/today?workspace={scope.WorkspaceId.Value:D}");
            foreach (var (fact, localSource) in observations)
                yield return Item(fact.Id, tool, fact.Source, fact, localSource: localSource);
        }
    }

    static Dictionary<Guid, string> References(IEnumerable<Guid> identities) =>
        identities.Distinct().Order().Select((id, index) => (id, reference: Egress.Clean("C" + (index + 1).ToString(CultureInfo.InvariantCulture))))
            .ToDictionary(row => row.id, row => row.reference);

    static Dictionary<string, string> Aliases(IEnumerable<(Guid Id, string Name)> identities, Dictionary<Guid, string> references) =>
        identities.DistinctBy(row => row.Id).ToDictionary(row => references[row.Id], row => Egress.Clean(row.Name));

    static EvidenceItem Item<T>(string id, string tool, string source, T observation, IReadOnlyDictionary<string, string>? aliases = null, string? link = null, string? localSource = null) =>
        new(Egress.Clean(id), Egress.Clean(tool), Egress.Clean(source), JsonSerializer.SerializeToElement(observation, Json), aliases, link, localSource);
}
