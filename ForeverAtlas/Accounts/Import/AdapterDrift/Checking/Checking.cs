using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.AdapterDrift.Reporting;
using ForeverAtlas.Accounts.Import.AllTheThings;
using ForeverAtlas.Accounts.Import.DataStore;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Accounts.Import.Journalator;
using ForeverAtlas.Accounts.Import.LootAddons;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Providers.SavedPrices;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Accounts.Import.AdapterDrift.Checking;

/// <summary>Diagnoses a selected file before preview. Only the server-derived shape can be appended.</summary>
[Command]
public record CheckAdapterLayout(WorkspaceId WorkspaceId, ImportAdapterId AdapterId, [property: NotAudited] string[] Files, bool Report = true, ImportAdapterId? ExpectedAdapterId = null) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null ? WorkspaceId : EventSourceId.Unspecified;

    public async Task<Result<AdapterLayoutCheck, ValidationResult>> Provide(
        WorkspaceContents? workspace, AdapterDriftReport? current, IReadModels models, CancellationToken cancellationToken)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false })
            return ValidationResult.Error("Choose an existing non-demo workspace.", [nameof(WorkspaceId)]);

        var adapter = AdapterId?.Value ?? string.Empty;
        var differences = new List<LayoutDifference>();
        PinnedLayouts.Layout? layout = null;
        foreach (var file in Files)
        {
            var parsed = adapter switch
            {
                "auctioneer" => LuaDataParser.ParsePackedAssignments(file, AuctioneerScanProvider.OuterLimits),
                "journalator" => LuaDataParser.ParsePackedAssignments(file, JournalatorFile.Limits),
                "allthethings" => LuaDataParser.Parse(file, AllTheThingsFile.Limits),
                LootAddonFile.Gargul or LootAddonFile.Council => LuaDataParser.Parse(file, LootAddonFile.Limits),
                _ => LuaDataParser.Parse(file, LuaParseLimits.Default)
            };
            if (parsed.Values is not { } values) continue; // Syntax and size errors are not evidence of a new layout.
            layout = adapter switch
            {
                "account" => PinnedLayouts.Identify(values, PinnedLayouts.AccountAdapterIds) ?? Expected(PinnedLayouts.AccountAdapterIds),
                "gear" => PinnedLayouts.Identify(values, "itemrack", "outfitter") ?? Expected("itemrack", "outfitter"),
                "quest" => PinnedLayouts.Identify(values, "questie", "restedxp") ?? Expected("questie", "restedxp"),
                "farm" => PinnedLayouts.IdentifyFarm(values, ExpectedAdapterId?.Value),
                _ => PinnedLayouts.For(adapter)
            };
            if (layout is null) continue;
            // Preserve the existing one-adapter-per-file decision. A source hint only identifies a missing root.
            if (adapter != "datastore" && !layout.Roots.Any(values.ContainsKey) && PinnedLayouts.RecognizesAny(values))
                continue;
            foreach (var difference in PinnedLayouts.Check(layout, values)) LayoutShape.Add(difference, differences);
        }

        if (layout is null || differences.Count == 0) return new AdapterLayoutCheck(null, false);
        // Layout recency is a workspace-wide batch history read, not a lookup of the command stream.
        var batches = await models.Current<ImportBatch>(batch => batch.WorkspaceId == WorkspaceId).WaitAsync(cancellationToken);
        var finding = AdapterDriftReport.For(layout.Id, [.. differences], current, batches);
        var previous = current?.Adapters.FirstOrDefault(state => state.AdapterId == layout.Id);
        var append = Report && (previous is not { DriftAt: { } driftAt } || !previous.Differences.SequenceEqual(differences) ||
            finding.LastGoodImport is { } accepted && accepted >= driftAt);
        return new AdapterLayoutCheck(finding, append);

        PinnedLayouts.Layout? Expected(params string[] allowed) =>
            ExpectedAdapterId?.Value is { } id && allowed.Contains(id) ? PinnedLayouts.For(id) : null;
    }

    public (AdapterLayoutCheck, IEnumerable<EventForEventSourceId>) Handle(AdapterLayoutCheck check) =>
        (check with { Append = false }, check is { Append: true, Drift: { } drift }
            ? [new(WorkspaceId, new AdapterLayoutDriftDetected(drift.AdapterId, drift.Differences))] : []);
}

public record AdapterLayoutCheck(AdapterDriftFinding? Drift, bool Append);

public class CheckAdapterLayoutValidator : CommandValidator<CheckAdapterLayout>
{
    public CheckAdapterLayoutValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.AdapterId == null ? null : command.AdapterId.Value)
            .Must(id => id is "account" or "gear" or "quest" or "farm" || PinnedLayouts.For(id ?? string.Empty) is not null)
            .OverridePropertyName(nameof(CheckAdapterLayout.AdapterId));
        RuleFor(command => command.Files).Must((command, files) => files is { Length: >= 1 and <= 6 } &&
            (command.AdapterId?.Value == "datastore" || files.Length == 1) &&
            files.All(file => !string.IsNullOrWhiteSpace(file)) && files.Sum(file => (long)file.Length) <= (command.AdapterId?.Value == "datastore" ? DataStoreFiles.MaxBytes : LuaParseLimits.Default.MaxInputBytes));
    }
}
