using System.Text;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Accounts.Import.DataStore.Importing;

/// <summary>Adds partial, undated DataStore sections to the workspace characters explicitly chosen in preview.</summary>
[Command]
public record ImportDataStoreInventory(
    WorkspaceId WorkspaceId,
    [property: NotAudited] string[] Files,
    DataStoreCharacterChoice[] Choices) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId()
    {
        if (WorkspaceId is null || !DataStoreFiles.WithinSize(Files) || !DataStoreImport.ValidChoices(Choices)) return EventSourceId.Unspecified;
        try
        {
            return ImportBatchId.For(WorkspaceId, DataStoreImport.BatchKeyFor(Files, Choices));
        }
        catch (EncoderFallbackException)
        {
            return EventSourceId.Unspecified;
        }
    }

    public Result<DataStoreImportPlan, ValidationResult> Provide([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, TimeProvider clock)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false })
        {
            return ValidationResult.Error("Choose an existing non-demo workspace.", [nameof(WorkspaceId)]);
        }

        var result = DataStoreFiles.Parse(Files);
        if (!result.TryGetResult(out var file)) return result.GetError();

        var characters = file.Characters.Where(character => character.HasInventory).ToDictionary(character => character.Id);
        if (!DataStoreImport.ValidChoices(Choices) || Choices.Any(choice => !characters.ContainsKey(choice.DataStoreId)))
        {
            return ValidationResult.Error("Choose one supported DataStore record per character. Preview the files again if they changed.", [nameof(Choices)]);
        }
        if (Choices.Any(choice => !workspace.CharacterIds.Contains(choice.CharacterId.Value)))
        {
            return ValidationResult.Error("Choose characters in this workspace.", [nameof(Choices)]);
        }

        return new DataStoreImportPlan(DataStoreImport.BatchKeyFor(Files, Choices), clock.GetUtcNow(),
            [.. Choices.Select(choice => new DataStoreImportTarget(choice.CharacterId, characters[choice.DataStoreId].Sections))]);
    }

    public IEnumerable<EventForEventSourceId> Handle(ImportBatch? existing, DataStoreImportPlan plan)
    {
        if (existing is not null) yield break;

        var batchId = ImportBatchId.For(WorkspaceId, plan.BatchKey);
        yield return new(batchId, new AccountExportImported(
            WorkspaceId, plan.BatchKey, AccountAlias.Unknown, DataStoreFiles.Source, DataStoreFiles.Layout, 0, GameBuild.Unknown,
            plan.ImportedAt, plan.Targets.Count, false, null));
        foreach (var target in plan.Targets)
        {
            foreach (var fact in ImportTranslation.SectionsOf(batchId, DataStoreFiles.Source, target.Sections))
            {
                yield return new(target.CharacterId, fact);
            }

            if (target.Sections.Bank?.Capacity is { } capacity)
            {
                yield return new(target.CharacterId, new StorageContainerCapacityObserved(
                    WorkspaceId, batchId, InventoryContainer.Bank, null, capacity, DataStoreFiles.Source));
            }
        }
        yield return new(WorkspaceId, new WorkspaceImportIndexed(batchId, [.. plan.Targets.Select(target => target.CharacterId.Value)]));
    }

    public sealed record DataStoreImportPlan(BatchKey BatchKey, DateTimeOffset ImportedAt, IReadOnlyList<DataStoreImportTarget> Targets);

    public sealed record DataStoreImportTarget(CharacterId CharacterId, ExportedSections Sections);
}

public class ImportDataStoreInventoryValidator : CommandValidator<ImportDataStoreInventory>
{
    public ImportDataStoreInventoryValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Files).Must(DataStoreFiles.WithinSize)
            .WithMessage("Choose DataStore.lua and one to five supported module files (8 MiB total).");
        RuleFor(command => command.Choices).Must(DataStoreImport.ValidChoices)
            .WithMessage("Confirm 1 to 200 distinct DataStore and workspace character pairs.");
    }
}
