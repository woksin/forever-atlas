using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.PlaySessions.Listing;
using ForeverAtlas.Agenda.PlaySessions.Observing;
using ForeverAtlas.Characters.Deaths.Observing;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ListedWorkspace = ForeverAtlas.Workspaces.Workspace.Listing.Workspace;

namespace ForeverAtlas.Characters.Deaths.Summary;

public record DeathZoneCount(string? Zone, int Count);

public record DeathLevelBandCount(int? StartLevel, int Count);

public record RecentCharacterDeath(CharacterId CharacterId, CharacterName Name, bool IsHardcore, ObservedDeath Death);

public record CharacterDeathRisk(CharacterId CharacterId, CharacterName Name, bool IsHardcore, int StartLevel, DeathZoneCount[] Zones);

/// <summary>Retained deaths and paired receipt evidence for the active workspace roster.</summary>
[ReadModel]
public record DeathSummary(int TotalDeaths, DeathZoneCount[] ByZone, DeathLevelBandCount[] ByLevelBand,
    double? DeathsPerPlayedHour, RecentCharacterDeath[] RecentDeaths, CharacterDeathRisk[] CurrentBandRisks, bool IsDemo)
{
    static readonly DeathSummary _empty = new(0, [], [], null, [], [], false);

    public static ISubject<DeathSummary> DeathSummaryInWorkspace(WorkspaceId workspaceId, IReadModels models)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet)
            return new BehaviorSubject<DeathSummary>(_empty);

        return Observable.CombineLatest(
            models.Observe<ListedWorkspace>(row => row.Id == workspaceId),
            models.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId),
            models.Observe<CharacterDeaths>(row => row.WorkspaceId == workspaceId),
            models.Observe<CharacterPlaySessions>(row => row.WorkspaceId == workspaceId),
            (workspaces, roster, deaths, sessions) => workspaces.SingleOrDefault() is { } workspace
                ? Summarize(roster, deaths, sessions, workspace.IsDemo) : _empty)
            .AsLiveQuery();
    }

    internal static DeathSummary Summarize(IEnumerable<CharacterDetail> roster, IEnumerable<CharacterDeaths> deaths,
        IEnumerable<CharacterPlaySessions> sessions, bool isDemo = false)
    {
        var unarchived = roster.Where(row => row.ArchivedAt is null).ToArray();
        var aliases = unarchived.Where(row => row.LinkedInto is not null).ToLookup(row => row.LinkedInto);
        var deathsById = deaths.ToLookup(row => row.Id);
        var sessionsById = sessions.ToLookup(row => row.CharacterId);
        var histories = unarchived.Where(row => row.RetiredAt is null && row.LinkedInto is null).Select(row =>
        {
            var linked = aliases[row.Id];
            var character = LinkedObservations.Combine(row, linked);
            var ids = linked.OrderBy(alias => alias.Id.Value).Select(alias => alias.Id).Prepend(row.Id);
            var observations = ids.SelectMany(id => deathsById[id]).SelectMany(log => log.Records)
                .DistinctBy(death => death.RecordId, StringComparer.Ordinal).ToArray();
            var receipts = ExportedPlaySessions.Retain(ids.SelectMany(id => sessionsById[id]).SelectMany(log => log.Receipts));
            return new History(character, observations, receipts);
        }).ToArray();

        var records = histories.SelectMany(history => history.Deaths).ToArray();
        var bands = records.GroupBy(death => LevelBand(death.Level))
            .OrderBy(group => group.Key is null).ThenBy(group => group.Key)
            .Select(group => new DeathLevelBandCount(group.Key, group.Count()));
        return new(records.Length, CountByZone(records), [.. bands], DeathRate(histories.SelectMany(history => history.Receipts)),
            LatestDeaths(histories), [.. histories.Select(CurrentBandRisk).OfType<CharacterDeathRisk>()
                .OrderBy(risk => risk.Name.Value, StringComparer.Ordinal).ThenBy(risk => risk.CharacterId.Value)], isDemo);
    }

    static double? DeathRate(IEnumerable<PlaySessionReceipt> receipts)
    {
        // An unreported death count is not a zero reading. Pair both sides of the rate on the same receipts.
        var measured = receipts.Where(receipt => receipt is { PlayedTime.Seconds: > 0, Deaths: >= 0 }).ToArray();
        return measured.Length == 0 ? null : measured.Sum(receipt => (double)receipt.Deaths!.Value) * 3600 /
            measured.Sum(receipt => (double)receipt.PlayedTime!.Seconds);
    }

    static RecentCharacterDeath[] LatestDeaths(IEnumerable<History> histories) =>
        [.. histories.SelectMany(history => history.Deaths.Select(death =>
                new RecentCharacterDeath(history.Character.Id, history.Character.Name, history.IsHardcore, death)))
            .OrderByDescending(row => row.Death.At).ThenBy(row => row.CharacterId.Value)
            .ThenBy(row => row.Death.RecordId, StringComparer.Ordinal).Take(10)];

    static CharacterDeathRisk? CurrentBandRisk(History history)
    {
        if (LevelBand(history.Character.Level) is not { } band) return null;

        var zones = CountByZone(history.Deaths.Where(death => death.Zone is not null && LevelBand(death.Level) == band));
        return zones.Length == 0 ? null : new(history.Character.Id, history.Character.Name, history.IsHardcore, band,
            [.. zones.TakeWhile(zone => zone.Count == zones[0].Count)]);
    }

    static DeathZoneCount[] CountByZone(IEnumerable<ObservedDeath> records) =>
        [.. records.GroupBy(death => death.Zone, StringComparer.Ordinal)
            .Select(group => new DeathZoneCount(group.Key, group.Count()))
            .OrderByDescending(zone => zone.Count).ThenBy(zone => zone.Zone, StringComparer.Ordinal)];

    static int? LevelBand(int? level) => level / 10 * 10;

    sealed record History(CharacterDetail Character, ObservedDeath[] Deaths, PlaySessionReceipt[] Receipts)
    {
        public bool IsHardcore => Character.Ruleset.Value == "Hardcore" || Character.ClientBuild?.HardcoreActive == true;
    }
}
