using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Accounts.Import.BagSync.Importing;

/// <summary>
/// Adds the inventory of the confirmed BagSync characters to existing workspace characters, using the same
/// section events as every other inventory source. BagSync records a time only for its own-auction scan; every other
/// section is undated and partial: it fills a container nothing is known about and never replaces a dated observation.
/// </summary>
[Command]
public record ImportBagSyncInventory(
    WorkspaceId WorkspaceId,
    [property: NotAudited] string Content,
    IEnumerable<BagSyncCharacterChoice> Choices) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() =>
        WorkspaceId is not null && !string.IsNullOrEmpty(Content) && Choices is not null && Choices.All(ValidChoice)
            ? ImportBatchId.For(WorkspaceId, BagSyncImport.BatchKeyFor(BagSyncFile.Hash(Content), Choices))
            : EventSourceId.Unspecified;

    public Result<BagSyncImportPlan, ValidationResult> Provide([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, TimeProvider clock)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false })
        {
            return ValidationResult.Error("Choose an existing non-demo workspace.", [nameof(WorkspaceId)]);
        }

        var now = clock.GetUtcNow();
        var result = BagSyncFile.Parse(Content, now);
        if (!result.TryGetResult(out var file))
        {
            return result.GetError();
        }

        var choices = Choices.ToArray();
        var byBagSyncKey = file.Characters.ToDictionary(character => character.Key, StringComparer.Ordinal);
        if (choices.Any(choice => !byBagSyncKey.ContainsKey(choice.BagSyncKey)))
        {
            return ValidationResult.Error("A chosen BagSync character is not in this file. Choose the file again for an updated preview.", [nameof(Choices)]);
        }
        if (choices.Any(choice => !workspace.CharacterIds.Contains(choice.CharacterId.Value)))
        {
            return ValidationResult.Error("Choose characters in this workspace.", [nameof(Choices)]);
        }

        return new BagSyncImportPlan(file.ContentHash, file.SchemaLabel, now,
            [.. choices.Select(choice => new BagSyncImportTarget(choice.CharacterId, byBagSyncKey[choice.BagSyncKey].Sections))]);
    }

    public IEnumerable<EventForEventSourceId> Handle(ImportBatch? existing, BagSyncImportPlan plan)
    {
        if (existing is not null) yield break;

        var batchKey = BagSyncImport.BatchKeyFor(plan.ContentHash, Choices);
        var batchId = ImportBatchId.For(WorkspaceId, batchKey);
        // BagSync stores no export time and no game build. The batch carries the import time; no section is dated by it
        // (own auctions carry BagSync's own scan time).
        yield return new(batchId, new AccountExportImported(
            WorkspaceId, batchKey, AccountAlias.Unknown, BagSyncFile.Source, plan.SchemaLabel, 0, GameBuild.Unknown,
            plan.ImportedAt, plan.Targets.Count, false, null));

        foreach (var target in plan.Targets)
        {
            foreach (var fact in ImportTranslation.SectionsOf(batchId, BagSyncFile.Source, target.Sections))
            {
                yield return new(target.CharacterId, fact);
            }
        }

        yield return new(WorkspaceId, new WorkspaceImportIndexed(batchId, [.. plan.Targets.Select(target => target.CharacterId.Value)]));
    }

    static bool ValidChoice(BagSyncCharacterChoice? choice) =>
        choice is { BagSyncKey.Length: > 0 and <= BagSyncFile.MaxKeyLength, CharacterId: not null } && choice.CharacterId != CharacterId.NotSet;

    public sealed record BagSyncImportPlan(string ContentHash, string SchemaLabel, DateTimeOffset ImportedAt, IReadOnlyList<BagSyncImportTarget> Targets);

    public sealed record BagSyncImportTarget(CharacterId CharacterId, ExportedSections Sections);
}

public class ImportBagSyncInventoryValidator : CommandValidator<ImportBagSyncInventory>
{
    public ImportBagSyncInventoryValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Content).NotEmpty().MaximumLength(LuaParseLimits.Default.MaxInputBytes);
        RuleFor(command => command.Choices)
            .Must(choices => choices is not null && choices.Take(BagSyncFile.MaxCharacters + 1).Count() is >= 1 and <= BagSyncFile.MaxCharacters)
            .WithMessage("Confirm 1 to 200 characters.")
            .DependentRules(() =>
            {
                RuleForEach(command => command.Choices).NotNull().ChildRules(choice =>
                {
                    choice.RuleFor(value => value.BagSyncKey).NotEmpty().MaximumLength(BagSyncFile.MaxKeyLength);
                    choice.RuleFor(value => value.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
                });
                RuleFor(command => command.Choices)
                    .Must(choices => choices.Where(choice => choice is not null).Select(choice => choice.BagSyncKey).Distinct(StringComparer.Ordinal).Count() == choices.Count() &&
                        choices.Where(choice => choice is not null).Select(choice => choice.CharacterId).Distinct().Count() == choices.Count())
                    .WithMessage("Each BagSync character and each workspace character can be chosen once.");
            });
    }
}
