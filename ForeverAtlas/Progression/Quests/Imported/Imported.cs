using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Quests.Imported;

/// <summary>Undated positive evidence from a source file. It does not establish the current quest or attunement state.</summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("quest-completions-imported")]
public record QuestCompletionsImported(ImportBatchId ImportBatchId, string Source, string SourceRevision, int[] CompletedQuestIds);

[ReadModel]
public record ImportedQuestProgress(CharacterId Id, ImportedQuestSource[] Sources)
{
    public static ISubject<IEnumerable<ImportedQuestProgress>> ImportedQuestsForCharacter(CharacterId characterId, IReadModels rm) =>
        LinkedObservations.ObserveFor(characterId, rm, ids => rm.Observe<ImportedQuestProgress>(row => ids.Contains(row.Id)), row => row.Id,
            rows => rows.Length == 0 ? null : new(characterId, [.. rows.SelectMany(row => row.Sources)
                .OrderByDescending(source => source.ImportedAt).DistinctBy(source => source.Source)])).AsLiveQuery();

    public static ImportedQuestProgress? Reduce(WorkspaceItemRemoved removed, ImportedQuestProgress? current) => null;
    public static ImportedQuestProgress? Reduce(CharacterRemovedWithWorkspace removed, ImportedQuestProgress? current) => null;

    public static ImportedQuestProgress Reduce(QuestCompletionsImported imported, ImportedQuestProgress? current, EventContext context)
    {
        var id = new CharacterId(Guid.Parse(context.EventSourceId.Value));
        var sources = current?.Sources.Where(source => source.Source != imported.Source) ?? [];
        return new(id, [.. sources, new(imported.Source, imported.SourceRevision, context.Occurred, imported.CompletedQuestIds)]);
    }
}

public record ImportedQuestSource(string Source, string SourceRevision, DateTimeOffset ImportedAt, int[] CompletedQuestIds);
