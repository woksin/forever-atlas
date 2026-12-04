using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import.Upload;

[Command]
public record PreviewSavedVariables(WorkspaceId WorkspaceId, [property: NotAudited] string Content)
{
    public async Task<Result<ImportPreview, ValidationResult>> Provide(ForeverAtlasDbContext db, CancellationToken cancellationToken)
    {
        var parsed = LuaDataParser.Parse(Content, LuaParseLimits.Default);
        if (parsed.Error is { } parseError)
        {
            return ValidationResult.Error(
                $"Could not read literal SavedVariables data at line {parseError.Line}, column {parseError.Column} ({parseError.Reason}). Export the file again using the Forever Atlas addon.",
                [nameof(Content)], state: parseError.Reason.ToString());
        }

        var normalized = ForeverAtlasSavedVariablesNormalizer.Normalize(parsed.Values!);
        if (normalized.AccountExport is not { } export)
        {
            return ValidationResult.Error(normalized.Errors[0], [nameof(Content)]);
        }

        BatchKey batchKey = export.BatchId;
        var alreadyImported = await db.ImportBatches.AnyAsync(batch => batch.WorkspaceId == WorkspaceId && batch.BatchKey == batchKey, cancellationToken);
        var knownIds = (await db.CharacterDirectory.Where(character => character.WorkspaceId == WorkspaceId)
            .Select(character => character.Id).ToArrayAsync(cancellationToken)).ToHashSet();
        var characters = export.Characters.Select(character => new ImportPreviewCharacter(character.Name, character.Level,
            SectionsOf(character.Sections), knownIds.Contains(CharacterId.For(WorkspaceId, export.AccountAlias, character.SourceCharacterKey))));
        return new ImportPreview(export, alreadyImported, characters.ToArray(), normalized.Warnings);
    }

    public ImportPreview Handle(ImportPreview preview) => preview;

    static ImportPreviewSection[] SectionsOf(ExportedSections sections) =>
    [
        new("Bags", sections.Bags?.Completeness ?? SectionCompleteness.Unknown, sections.Bags?.ObservedAt),
        new("Bank", sections.Bank?.Completeness ?? SectionCompleteness.Unknown, sections.Bank?.ObservedAt),
        new("Equipment", sections.Equipment?.Completeness ?? SectionCompleteness.Unknown, sections.Equipment?.ObservedAt),
        new("Professions", sections.Professions?.Completeness ?? SectionCompleteness.Unknown, sections.Professions?.ObservedAt),
        new("Currency", sections.Currency?.Completeness ?? SectionCompleteness.Unknown, sections.Currency?.ObservedAt)
    ];
}

public class PreviewSavedVariablesValidator : CommandValidator<PreviewSavedVariables>
{
    public PreviewSavedVariablesValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Content).NotEmpty().MaximumLength(LuaParseLimits.Default.MaxInputBytes);
    }
}

public record ImportPreview(AccountExport Export, bool AlreadyImported, IEnumerable<ImportPreviewCharacter> Characters, IEnumerable<string> Warnings);

public record ImportPreviewCharacter(CharacterName Name, int? Level, IEnumerable<ImportPreviewSection> Sections, bool IsKnown);

public record ImportPreviewSection(string Name, SectionCompleteness Completeness, DateTimeOffset? ObservedAt);
