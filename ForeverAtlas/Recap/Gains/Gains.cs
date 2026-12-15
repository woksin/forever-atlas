using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Ledger.GoldHistory;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Progression.Reputation.ObservationHistory;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Recap.Gains;

/// <summary>
/// What one character gained between two dates, from the player's own dated snapshots. Each section is the last
/// observation on or before the end of each date in the chosen time zone; a section with no such observation is
/// "not observed" rather than zero.
/// </summary>
[ReadModel]
public record CharacterGains(
    CharacterId Id, WorkspaceId WorkspaceId, string Name, bool IsDemo, ObservedChange Level, ObservedChange Gold, ReputationGains Reputation)
{
    public ProfessionGain[] Professions { get; init; } = [];
    public CollectionGain[] Collections { get; init; } = [];

    public static ISubject<IEnumerable<CharacterGains>> GainsBetweenDates(
        WorkspaceId workspaceId, string fromDate, string toDate, string timeZoneId, IReadModels rm)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet ||
            !TryEndOfDay(fromDate, timeZoneId, out var fromEnd) || !TryEndOfDay(toDate, timeZoneId, out var toEnd) || fromEnd >= toEnd)
        {
            return new BehaviorSubject<IEnumerable<CharacterGains>>([]);
        }

        return Observable.CombineLatest(
            rm.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId),
            rm.Observe<CharacterPlayedTime>(row => row.WorkspaceId == workspaceId),
            rm.Observe<CharacterCoinLog>(row => row.WorkspaceId == workspaceId),
            rm.Observe<ReputationObservationHistory>(_ => true),
            rm.Observe<ProfessionObservationHistory>(row => row.WorkspaceId == workspaceId),
            rm.Observe<CollectionObservationHistory>(row => row.WorkspaceId == workspaceId),
            (roster, played, coins, reputation, professions, collections) => Build(roster, played, coins, reputation, professions, collections, fromEnd, toEnd))
            .AsLiveQuery();
    }

    internal static IEnumerable<CharacterGains> Build(IEnumerable<CharacterDetail> roster, IEnumerable<CharacterPlayedTime> played,
        IEnumerable<CharacterCoinLog> coins, IEnumerable<ReputationObservationHistory> reputation, IEnumerable<ProfessionObservationHistory> professions,
        IEnumerable<CollectionObservationHistory> collections, DateTimeOffset fromEnd, DateTimeOffset toEnd)
    {
        var characters = roster.ToArray();
        var aliases = characters.Where(row => row.LinkedInto is not null).ToLookup(row => row.LinkedInto!);
        var levels = played.ToLookup(row => row.Id);
        var coinLogs = coins.ToLookup(row => row.Id);
        var standings = reputation.ToLookup(row => row.Id);
        var professionHistory = professions.ToLookup(row => row.Id);
        var collectionHistory = collections.ToLookup(row => row.Id);
        return [.. characters.Where(row => row.RetiredAt is null).OrderBy(row => row.Name.Value, StringComparer.OrdinalIgnoreCase).Select(character =>
        {
            var members = new[] { character.Id }.Concat(aliases[character.Id].Select(alias => alias.Id)).ToArray();
            var levelPoints = members.SelectMany(id => levels[id]).SelectMany(row => row.Snapshots)
                .Where(snapshot => snapshot.Level is not null).Select(snapshot => new DatedFigure(snapshot.At, snapshot.Level!.Value));
            var goldPoints = members.SelectMany(id => coinLogs[id]).SelectMany(row => row.Observations)
                .Where(point => point.Copper is not null).Select(point => new DatedFigure(point.At, point.Copper!.Value));
            var snapshots = members.SelectMany(id => standings[id]).SelectMany(row => row.Snapshots);
            return new CharacterGains(character.Id, character.WorkspaceId, character.Name.Value, character.IsDemo,
                GainsComparison.Compare(levelPoints, fromEnd, toEnd), GainsComparison.Compare(goldPoints, fromEnd, toEnd),
                GainsComparison.CompareReputation(snapshots, fromEnd, toEnd))
            {
                Professions = GainsComparison.CompareProfessions([.. members.SelectMany(id => professionHistory[id])], fromEnd, toEnd),
                Collections = GainsComparison.CompareCollections([.. members.SelectMany(id => collectionHistory[id])], fromEnd, toEnd)
            };
        })];
    }

    internal static bool TryEndOfDay(string date, string timeZoneId, out DateTimeOffset end)
    {
        end = default;
        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var day) ||
            string.IsNullOrWhiteSpace(timeZoneId) || !TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone))
        {
            return false;
        }

        end = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(day.AddDays(1).ToDateTime(TimeOnly.MinValue), zone), TimeSpan.Zero).AddTicks(-1);
        return true;
    }
}
