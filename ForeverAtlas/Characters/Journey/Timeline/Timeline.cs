using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journey.Importing;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Characters.Journey.Timeline;

/// <summary>
/// The dated moments recorded for one character, oldest first. Totals and time-to-level come from the moments, not from stored counts.
/// </summary>
[ReadModel]
public record CharacterJourney(CharacterId Id, string? SourceId, IEnumerable<JourneyMoment> Moments)
{
    public static async Task<CharacterJourney?> JourneyForCharacter(CharacterId id, IReadModels rm)
    {
        var ids = await LinkedObservations.Members(id, rm);
        var histories = (await Task.WhenAll(ids.Select(member => rm.GetInstanceById<CharacterJourney>(member.Value))))
            .OfType<CharacterJourney>().ToArray();
        return Combine(id, histories);
    }

    internal static CharacterJourney? Combine(CharacterId id, CharacterJourney[] histories) =>
        histories.FirstOrDefault() is { } first ? first with
        {
            Id = id,
            Moments = histories.SelectMany(row => row.Moments).DistinctBy(moment => moment.Key).OrderBy(moment => moment.OccurredAt).ToArray()
        } : null;

    public static CharacterJourney? Reduce(WorkspaceItemRemoved removed, CharacterJourney? current) => null;
    public static CharacterJourney? Reduce(CharacterRemovedWithWorkspace removed, CharacterJourney? current) => null;

    public static CharacterJourney Reduce(JourneyMomentsRecorded recorded, CharacterJourney? current, EventContext context)
    {
        var id = new CharacterId(Guid.Parse(context.EventSourceId.Value));
        var known = current?.Moments.Select(moment => moment.Key).ToHashSet(StringComparer.Ordinal) ?? [];
        var added = recorded.Moments.Where(moment => known.Add(moment.Key)).ToArray();
        return new(id, current?.SourceId ?? recorded.SourceId, (current?.Moments ?? []).Concat(added).OrderBy(moment => moment.OccurredAt).ToArray());
    }
}
