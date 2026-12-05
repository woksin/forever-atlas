using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Accounts.Import.Syndicator.Importing;

/// <summary>
/// Adds the inventory of the confirmed Syndicator characters to existing workspace characters, using the same
/// section events as every other inventory source. Syndicator records no observation time, so its sections are
/// undated and partial: they fill a container nothing is known about and never replace a dated observation.
/// </summary>
[Command]
public record ImportSyndicatorInventory(
    WorkspaceId WorkspaceId,
    [property: NotAudited] string Content,
    IEnumerable<SyndicatorCharacterChoice> Choices) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() =>
        WorkspaceId is not null && !string.IsNullOrEmpty(Content) && Choices is not null && Choices.All(ValidChoice)
            ? ImportBatchId.For(WorkspaceId, SyndicatorImport.BatchKeyFor(SyndicatorFile.Hash(Content), Choices))
            : EventSourceId.Unspecified;

    public Result<SyndicatorImportPlan, ValidationResult> Provide([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, TimeProvider clock)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false })
        {
            return ValidationResult.Error("Choose an existing non-demo workspace.", [nameof(WorkspaceId)]);
        }

        var result = SyndicatorFile.Parse(Content);
        if (!result.TryGetResult(out var file))
        {
            return result.GetError();
        }

        var choices = Choices.ToArray();
        var bySyndicatorKey = file.Characters.ToDictionary(character => character.Key, StringComparer.Ordinal);
        if (choices.Any(choice => !bySyndicatorKey.ContainsKey(choice.SyndicatorKey)))
        {
            return ValidationResult.Error("A chosen Syndicator character is not in this file. Choose the file again for an updated preview.", [nameof(Choices)]);
        }
        if (choices.Any(choice => !workspace.CharacterIds.Contains(choice.CharacterId.Value)))
        {
            return ValidationResult.Error("Choose characters in this workspace.", [nameof(Choices)]);
        }

        return new SyndicatorImportPlan(file.ContentHash, file.SchemaLabel, clock.GetUtcNow(),
            [.. choices.Select(choice => new SyndicatorImportTarget(choice.CharacterId, bySyndicatorKey[choice.SyndicatorKey].Sections))]);
    }

    public IEnumerable<EventForEventSourceId> Handle(ImportBatch? existing, SyndicatorImportPlan plan)
    {
        if (existing is not null) yield break;

        var batchKey = SyndicatorImport.BatchKeyFor(plan.ContentHash, Choices);
        var batchId = ImportBatchId.For(WorkspaceId, batchKey);
        // Syndicator stores no export time and no game build. The batch carries the import time; no section is dated by it.
        yield return new(batchId, new AccountExportImported(
            WorkspaceId, batchKey, AccountAlias.Unknown, SyndicatorFile.Source, plan.SchemaLabel, 0, GameBuild.Unknown,
            plan.ImportedAt, plan.Targets.Count, false, null));

        foreach (var target in plan.Targets)
        {
            foreach (var fact in ImportTranslation.SectionsOf(batchId, SyndicatorFile.Source, target.Sections))
            {
                yield return new(target.CharacterId, fact);
            }
        }

        yield return new(WorkspaceId, new WorkspaceImportIndexed(batchId, [.. plan.Targets.Select(target => target.CharacterId.Value)]));
    }

    static bool ValidChoice(SyndicatorCharacterChoice? choice) =>
        choice is { SyndicatorKey.Length: > 0 and <= 128, CharacterId: not null } && choice.CharacterId != CharacterId.NotSet;

    public sealed record SyndicatorImportPlan(string ContentHash, string SchemaLabel, DateTimeOffset ImportedAt, IReadOnlyList<SyndicatorImportTarget> Targets);

    public sealed record SyndicatorImportTarget(CharacterId CharacterId, ExportedSections Sections);
}

public class ImportSyndicatorInventoryValidator : CommandValidator<ImportSyndicatorInventory>
{
    public ImportSyndicatorInventoryValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Content).NotEmpty().MaximumLength(LuaParseLimits.Default.MaxInputBytes);
        RuleFor(command => command.Choices)
            .Must(choices => choices is not null && choices.Take(SyndicatorFile.MaxCharacters + 1).Count() is >= 1 and <= SyndicatorFile.MaxCharacters)
            .WithMessage("Confirm 1 to 200 characters.")
            .DependentRules(() =>
            {
                RuleForEach(command => command.Choices).NotNull().ChildRules(choice =>
                {
                    choice.RuleFor(value => value.SyndicatorKey).NotEmpty().MaximumLength(128);
                    choice.RuleFor(value => value.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
                });
                RuleFor(command => command.Choices)
                    .Must(choices => choices.Where(choice => choice is not null).Select(choice => choice.SyndicatorKey).Distinct(StringComparer.Ordinal).Count() == choices.Count() &&
                        choices.Where(choice => choice is not null).Select(choice => choice.CharacterId).Distinct().Count() == choices.Count())
                    .WithMessage("Each Syndicator character and each workspace character can be chosen once.");
            });
    }
}
