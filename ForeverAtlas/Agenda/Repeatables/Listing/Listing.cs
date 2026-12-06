using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Repeatables.Observing;
using ForeverAtlas.Agenda.Resets;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Agenda.Repeatables.Listing;

public record RepeatableQuestStatus(RepeatableQuestReading Reading, RepeatableQuestState State, DateTimeOffset? ResetsAt);

[ReadModel]
public record RepeatableAlt(CharacterId CharacterId, CharacterName Name, bool IsDemo, DateTimeOffset? ObservedAt, DateTimeOffset? DailyResetAt, RepeatableQuestStatus[] Quests)
{
    public static ISubject<IEnumerable<RepeatableAlt>> RepeatablesInWorkspace(WorkspaceId workspaceId, IReadModels models, TimeProvider clock) =>
        LinkedObservations.Observe(workspaceId, models)
            .CombineLatest(Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)),
                (characters, _) => ForCharacters(characters, clock.GetUtcNow()))
            .AsLiveQuery();

    static IEnumerable<RepeatableAlt> ForCharacters(IEnumerable<CharacterDetail> characters, DateTimeOffset now)
    {
        var windows = ResetScheduleFixture.Rules.ToDictionary(rule => (rule.Region, rule.Cadence),
            rule => (Start: ResetOccurrences.Previous(rule, now), End: ResetOccurrences.Next(rule, now)));
        return characters.OrderBy(character => character.Name.Value, StringComparer.OrdinalIgnoreCase).Select(character =>
        {
            var evidence = character.RepeatableQuests;
            return new RepeatableAlt(character.Id, character.Name, character.IsDemo, evidence?.ObservedAt,
                evidence is { DailyResetAt: { } next } && evidence.ObservedAt <= now && next > now ? next : null,
                evidence is null ? [] : [.. evidence.Rows.Select(row =>
                {
                    var window = windows.GetValueOrDefault((character.Region, row.Cadence));
                    var state = IsCurrent(evidence.ObservedAt, window.Start, now) ? StateAt(row, window.Start) : RepeatableQuestState.Unknown;
                    return new RepeatableQuestStatus(row, state, window.End);
                })]);
        }).ToArray();
    }

    static bool IsCurrent(DateTimeOffset observedAt, DateTimeOffset? startsAt, DateTimeOffset now) =>
        observedAt >= startsAt && observedAt <= now;

    static RepeatableQuestState StateAt(RepeatableQuestReading row, DateTimeOffset? start)
    {
        if (row.TurnedInAt >= start) return RepeatableQuestState.Done;
        if (row.SeenInLog) return RepeatableQuestState.Owed;
        if (!row.AssumeResetFlag) return RepeatableQuestState.Unknown;
        return row.CompletionFlag switch
        {
            true => RepeatableQuestState.DoneByAssumedFlag,
            false => RepeatableQuestState.OwedByAssumedFlag,
            _ => RepeatableQuestState.Unknown
        };
    }
}
