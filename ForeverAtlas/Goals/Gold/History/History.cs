using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Goals.Gold.History;

/// <summary>
/// Coin observed by an import, with the observation time rather than the time of the import.
/// </summary>
public record GoldObservation(DateTimeOffset ObservedAt, Copper Copper, SectionCompleteness Completeness);

/// <summary>
/// Recent gold observations keyed by the character event source where imports append the currency facts.
/// </summary>
[ReadModel]
public record CharacterGoldHistory(CharacterId Id, WorkspaceId WorkspaceId, bool IsDemo, GoldObservation[] Points)
{
    const int MaximumPoints = 30;

    public static ISubject<IEnumerable<CharacterGoldHistory>> GoldHistoryInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        LinkedObservations.ObserveInWorkspace(workspaceId, rm,
            rm.Observe<CharacterGoldHistory>(history => history.WorkspaceId == workspaceId), row => row.Id,
            (id, rows) => rows.FirstOrDefault() is { } first ? first with
            {
                Id = id,
                Points = [.. rows.SelectMany(row => row.Points).DistinctBy(point => point.ObservedAt).OrderBy(point => point.ObservedAt)]
            } : null).AsLiveQuery();

    public static CharacterGoldHistory Reduce(CharacterObserved observed, CharacterGoldHistory? current, EventContext context) =>
        current ?? new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, observed.IsDemo, []);

    public static CharacterGoldHistory? Reduce(CurrencyObserved observed, CharacterGoldHistory? current)
    {
        if (current is null) return null;
        if (observed is not { ObservedAt: { } at, Copper: { } copper }) return current;

        var day = at.UtcDateTime.Date;
        if (current.Points.Any(point => point.ObservedAt.UtcDateTime.Date == day && point.ObservedAt > at))
        {
            return current;
        }

        // A late import can fill an older day but cannot replace a newer observation of the same day.
        return current with
        {
            Points = [.. current.Points
                .Where(point => point.ObservedAt.UtcDateTime.Date != day)
                .Append(new GoldObservation(at, copper, observed.Completeness))
                .OrderByDescending(point => point.ObservedAt)
                .Take(MaximumPoints)]
        };
    }

    public static CharacterGoldHistory? Reduce(WorkspaceItemRemoved removed, CharacterGoldHistory? current) => null;
    public static CharacterGoldHistory? Reduce(CharacterRemovedWithWorkspace removed, CharacterGoldHistory? current) => null;
}
