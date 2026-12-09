using System.Security.Cryptography;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.AdapterDrift.Reporting;
using ForeverAtlas.Accounts.Import.AddonCost;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Accounts.Import.LootAddons.Reading;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Accounts.Import.LootAddons.Importing;

[Command]
public sealed record ImportLootAddon(WorkspaceId WorkspaceId, ImportAdapterId AdapterId, [property: NotAudited] string Content) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => BatchKeyFor() is { } batch ? ImportBatchId.For(WorkspaceId, batch) : EventSourceId.Unspecified;

    public async Task<Result<LootAddonImportPlan, ValidationResult>> Provide([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace,
        IReadModels models, TimeProvider clock, CancellationToken cancellationToken)
    {
        // Matching can select several characters from the workspace roster; this is a collection read.
        var selection = await LootAddonSelection.Read(WorkspaceId, workspace, AdapterId?.Value ?? string.Empty, Content, models, cancellationToken);
        if (!selection.TryGetResult(out var matched)) return selection.GetError();
        if (matched.Targets.Length == 0 || BatchKeyFor() is not { } batch)
            return ValidationResult.Error("The file contains no loot records for a matching character in this workspace.", [nameof(Content)]);
        return new LootAddonImportPlan(batch, clock.GetUtcNow(), LuaDataParser.Utf8.GetByteCount(Content), matched.Targets, matched.UnmatchedReserveRows);
    }

    public (LootAddonImportSummary, IEnumerable<EventForEventSourceId>) Handle(ImportBatch? existing, LootAddonImportPlan plan) =>
        (new(plan.UnmatchedReserveRows), existing is null ? Events(plan) : []);

    IEnumerable<EventForEventSourceId> Events(LootAddonImportPlan plan)
    {
        var id = ImportBatchId.For(WorkspaceId, plan.Batch);
        yield return new(id, new AccountExportImported(WorkspaceId, plan.Batch, AccountAlias.Unknown, AdapterId.Value,
            LootAddonFile.Version(AdapterId.Value), 0, GameBuild.Unknown, plan.ImportedAt, plan.Targets.Length, false, null));
        foreach (var target in plan.Targets)
            yield return new(target.CharacterId, new CharacterLootAddonEvidenceRecorded(WorkspaceId, target.Entries));
        yield return new(WorkspaceId, new WorkspaceImportIndexed(id, [.. plan.Targets.Select(target => target.CharacterId.Value)]));
        yield return new(WorkspaceId, new PinnedAdapterImportAccepted(AdapterId.Value));
        yield return new(WorkspaceId, new LootAddonCostObserved(AdapterId.Value, new ExportedAddonCost(plan.ImportedAt, null, null, plan.FileBytes)));
    }

    BatchKey? BatchKeyFor()
    {
        if (WorkspaceId is null || WorkspaceId == WorkspaceId.NotSet || !LootAddonFile.IsSupported(AdapterId?.Value) ||
            string.IsNullOrEmpty(Content) || Content.Length > LootAddonFile.MaxBytes) return null;
        try
        {
            var bytes = LuaDataParser.Utf8.GetBytes(Content);
            return bytes.Length <= LootAddonFile.MaxBytes ? new BatchKey($"{AdapterId!.Value}:{Convert.ToHexString(SHA256.HashData(bytes))}") : null;
        }
        catch (System.Text.EncoderFallbackException)
        {
            return null;
        }
    }
}

public sealed record LootAddonImportPlan(BatchKey Batch, DateTimeOffset ImportedAt, int FileBytes, LootAddonTarget[] Targets, int UnmatchedReserveRows);

public sealed record LootAddonImportSummary(int UnmatchedReserveRows);

public sealed class ImportLootAddonValidator : CommandValidator<ImportLootAddon>
{
    public ImportLootAddonValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.AdapterId == null ? null : command.AdapterId.Value)
            .Must(LootAddonFile.IsSupported)
            .OverridePropertyName(nameof(ImportLootAddon.AdapterId));
        RuleFor(command => command.Content).NotEmpty().MaximumLength(LootAddonFile.MaxBytes);
    }
}
