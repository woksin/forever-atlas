using System.Reactive.Linq;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Accounts.Import.Diff;

[ReadModel]
public record ImportBatchDiff(DateTimeOffset? PreviousImportedAt, ImportDiffCharacterGroup[] Characters)
{
    public static ISubject<ImportBatchDiff> ImportDiffForBatch(
        WorkspaceId workspaceId, BatchKey batchKey, IReadModels rm, IEventLog log, IEventTypes eventTypes)
    {
        var reader = new BatchObservations(log, eventTypes);
        return Observable.CombineLatest(
                rm.Observe<ImportBatch>(batch => batch.WorkspaceId == workspaceId),
                rm.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId),
                rm.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId),
                (history, characters, workspaces) => Observable.FromAsync(cancellationToken => Build(
                    workspaces.SingleOrDefault(), batchKey, history, characters.ToArray(), reader, cancellationToken)))
            .Switch()
            .AsLiveQuery();
    }

    static async Task<ImportBatchDiff> Build(WorkspaceContents? workspace, BatchKey batchKey,
        IEnumerable<ImportBatch> history, CharacterDetail[] roster, BatchObservations reader, CancellationToken cancellationToken)
    {
        if (workspace is not { IsDeleted: false }) return new(null, []);
        var batches = history.ToArray();
        var selected = batches.SingleOrDefault(batch => batch.BatchKey == batchKey);
        if (selected is null || await reader.Header(selected, cancellationToken) is not { } current) return new(null, []);

        var baseline = await reader.Previous(current, batches, cancellationToken);
        var after = await reader.Read(workspace, current, roster, cancellationToken);
        if (after.Length == 0 && current.Batch.CharacterCount > 0) return new(baseline?.Batch.ImportedAt, []);

        BatchCharacter[] before = baseline is null ? [] : await reader.Read(workspace, baseline, roster, cancellationToken);
        return new(baseline?.Batch.ImportedAt, Compare(before, after, roster, IdentityRoutes.Resolver(workspace.IdentityRoutes)));
    }

    static ImportDiffCharacterGroup[] Compare(
        BatchCharacter[] before, BatchCharacter[] after, CharacterDetail[] roster, Func<CharacterId, CharacterId> resolve)
    {
        var previous = before.ToDictionary(character => character.Id);
        var current = after.ToDictionary(character => character.Id);
        var details = roster.ToDictionary(character => character.Id);
        return [.. current.Keys.Union(previous.Keys).Select(id =>
            {
                var newObservation = current.GetValueOrDefault(id);
                var oldObservation = previous.GetValueOrDefault(id);
                var character = (newObservation ?? oldObservation)!;
                var kept = resolve(id);
                return (Kept: kept, Row: new ImportDiffCharacter(id, character.Name, newObservation is not null,
                    SectionSample.Compare(oldObservation?.Sections, newObservation?.Sections)));
            })
            .GroupBy(entry => entry.Kept)
            .Select(group => new ImportDiffCharacterGroup(group.Key,
                details.GetValueOrDefault(group.Key)?.Name ?? group.First().Row.Name,
                [.. group.Select(entry => entry.Row).OrderBy(row => row.Id != group.Key).ThenBy(row => row.Name.Value, StringComparer.Ordinal)]))
            .OrderBy(group => group.Name.Value, StringComparer.Ordinal).ThenBy(group => group.Id.Value)];
    }
}

public record ImportDiffCharacterGroup(CharacterId Id, CharacterName Name, ImportDiffCharacter[] Observations);

public record ImportDiffCharacter(CharacterId Id, CharacterName Name, bool ObservedInCurrent, ImportSectionDiff[] Sections);

public record ImportSectionDiff(ImportDiffSection Section, ImportDiffState State, long? Previous, long? Current);

public enum ImportDiffSection
{
    Level,
    Gold,
    Bags,
    Bank,
    Equipment,
    Professions,
    CompletedQuests,
    ActiveQuests,
    Auctions,
    MailItems,
    MailExpiries,
    Lockouts,
    WorldBuffs,
    ProfessionCooldowns
}

public enum ImportDiffState
{
    Unchanged,
    Changed,
    NoBaseline,
    NotObserved,
    LimitedEvidence,
    ReportedChange
}
