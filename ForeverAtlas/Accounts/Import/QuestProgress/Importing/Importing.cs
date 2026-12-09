using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.AdapterDrift.Reporting;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Progression.Quests.Imported;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Accounts.Import.QuestProgress.Importing;

/// <summary>Adds one confirmed source character's undated quest evidence without replacing client or manual state.</summary>
[Command]
public record ImportQuestProgress(
    WorkspaceId WorkspaceId,
    CharacterId CharacterId,
    [property: NotAudited] SourceCharacterKey SourceCharacter,
    [property: NotAudited] string Content) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() =>
        WorkspaceId is not null && CharacterId is not null && SourceCharacter is { Value.Length: > 0 and <= QuestProgressFile.MaxCharacterKeyLength } &&
        !string.IsNullOrEmpty(Content) && Content.Length <= LuaParseLimits.Default.MaxInputBytes
            ? ImportBatchId.For(WorkspaceId, BatchKeyFor())
            : EventSourceId.Unspecified;

    public Result<QuestProgressPlan, ValidationResult> Provide([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false } || !workspace.CharacterIds.Contains(CharacterId.Value))
        {
            return ValidationResult.Error("Choose an existing character in this non-demo workspace.", [nameof(CharacterId)]);
        }

        var result = QuestProgressFile.Parse(Content);
        if (!result.TryGetResult(out var file)) return result.GetError();

        var character = file.Characters.FirstOrDefault(candidate => candidate.Key == SourceCharacter?.Value);
        if (character is null)
        {
            return ValidationResult.Error("The chosen character is not in the quest progress file. Preview the file again.", [nameof(SourceCharacter)]);
        }

        return new QuestProgressPlan(file.Source, file.SourceRevision, character.CompletedQuestIds);
    }

    public IEnumerable<EventForEventSourceId> Handle(QuestProgressImportReceipt? existing, QuestProgressPlan plan)
    {
        if (existing is not null) yield break;

        var batchId = ImportBatchId.For(WorkspaceId, BatchKeyFor());
        yield return new(batchId, new QuestProgressImportRecorded());
        yield return new(WorkspaceId, new PinnedAdapterImportAccepted(string.Equals(plan.Source, QuestProgressFile.QuestieSource, StringComparison.Ordinal) ? "questie" : "restedxp"));
        yield return new(CharacterId, new QuestCompletionsImported(batchId, plan.Source, plan.SourceRevision, plan.CompletedQuestIds));
        yield return new(WorkspaceId, new WorkspaceImportIndexed(batchId, [CharacterId.Value]));
    }

    BatchKey BatchKeyFor()
    {
        var key = ObservationIdentifier.For("quest-progress", WorkspaceId, CharacterId.Value.ToString("D"), SourceCharacter.Value, Content);
        return $"quest-progress:{key:D}";
    }

    public sealed record QuestProgressPlan(string Source, string SourceRevision, int[] CompletedQuestIds);
}

public class ImportQuestProgressValidator : CommandValidator<ImportQuestProgress>
{
    public ImportQuestProgressValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.SourceCharacter == null ? null : command.SourceCharacter.Value)
            .NotEmpty().MaximumLength(QuestProgressFile.MaxCharacterKeyLength)
            .OverridePropertyName(nameof(ImportQuestProgress.SourceCharacter));
        RuleFor(command => command.Content).NotEmpty().MaximumLength(LuaParseLimits.Default.MaxInputBytes);
    }
}
