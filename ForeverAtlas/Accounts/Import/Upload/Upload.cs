using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import.Upload;

[Command]
public record PreviewSavedVariables(WorkspaceId WorkspaceId, [property: NotAudited] string Content)
{
    [Unprotected("Preview is advisory and appends no events; confirmation protects the import decision.")]
    public async Task<Result<ImportPreview, ValidationResult>> Provide(IReadModels rm, CancellationToken cancellationToken)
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

        var batchId = ImportBatchId.For(WorkspaceId, export.BatchId);
        // A session read folds the batch's events instead of waiting for its materialized row.
        var alreadyImported = await rm.GetInstanceById<ImportBatch>(batchId.Value, ReadModelSessionId.New()).WaitAsync(cancellationToken) is not null;
        var directory = await CharacterDirectoryEntry.CharactersInWorkspace(WorkspaceId, rm).FirstAsync().ToTask(cancellationToken);
        var knownIds = directory.Select(character => character.Id).ToHashSet();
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
