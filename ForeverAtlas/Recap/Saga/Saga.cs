using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Lockouts.Attendance;
using ForeverAtlas.Agenda.PlaySessions.Listing;
using ForeverAtlas.Characters.Deaths.Observing;
using ForeverAtlas.Characters.Journey;
using ForeverAtlas.Characters.Journey.Timeline;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Exporting;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.History;
using ForeverAtlas.Goals.Milestones;
using ForeverAtlas.Goals.Milestones.Observing;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Progression.ForeverMechanics.Observing;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Recap.Bests;
using ForeverAtlas.Recap.Chapter;
using ForeverAtlas.Recap.Feats;
using ForeverAtlas.Recap.Gains;
using ForeverAtlas.Security;
using ForeverAtlas.Today.Challenges.Progress;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using AtlasFeats = ForeverAtlas.Recap.Feats.Feats;

namespace ForeverAtlas.Recap.Saga;

public enum SagaActivity { Exploration, Leveling, Encounters, Farming, Ledger, Goals, Feats }

public record SagaMoment(JourneyMomentKind Kind, DateTimeOffset At, string? Subject, int? Level);
public record SagaFarm(string? RouteName, long CopperPerHour);
public record SagaLedgerRange(long MinimumCopper, long MaximumCopper, int Entries);
public record SagaChapter(string Month, string? Zone, SagaActivity Activity, int[] Levels, int? Deaths,
    int FarmSessions, SagaFarm? BestFarm, SagaLedgerRange? Ledger, int GoalsDone, int FeatsEarned, SagaMoment[] Moments);

/// <summary>Monthly chapters for one character, with only records attributable to that character or their linked aliases.</summary>
[ReadModel]
[LocalOperation(LocalAccess.Owner)]
public record Saga(SagaChapter[] Chapters)
{
    [NotAnExport("Owner-only on-screen saga. Wrapped cards use a separate browser allowlist.")]
    public static async Task<Saga?> SagaForCharacter(WorkspaceId workspaceId, CharacterId characterId, string timeZoneId,
        IReadModels models, TimeProvider clock)
    {
        if (characterId is null || ChapterSpan.PlayerZone(timeZoneId) is not { } zone) return null;
        var workspace = await ReadWorkspace(workspaceId, models);
        if (workspace is null) return null;
        var roster = (await models.Current<CharacterDetail>(row => row.WorkspaceId == workspaceId && !row.IsDemo)).ToArray();
        if (!roster.Any(row => row.Id == characterId && row.LinkedInto is null)) return null;

        var members = LinkedObservations.Members(characterId, roster);
        var now = clock.GetUtcNow();
        var evidence = await ReadFeatEvidence(workspace, zone, roster, models);
        var goals = await ReadGoals(workspaceId, members, models);
        return new(Build(zone, now, CharacterEvidence(evidence, now, members, goals)));
    }

    static async Task<WorkspaceContents?> ReadWorkspace(WorkspaceId workspaceId, IReadModels models)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet) return null;
        var workspace = await models.GetInstanceById<WorkspaceContents>(workspaceId.Value);
        return workspace is { IsDeleted: false, IsDemo: false } && workspace.Id == workspaceId ? workspace : null;
    }

    static SagaEvidence CharacterEvidence(FeatEvidence evidence, DateTimeOffset now, CharacterId[] members, IEnumerable<SagaGoalCompletion> goals) =>
        new()
        {
            Journey = evidence.Journeys.Where(row => members.Contains(row.Id)).SelectMany(row => row.Moments)
                .DistinctBy(row => row.Key, StringComparer.Ordinal),
            Played = evidence.Played.Where(row => members.Contains(row.Id)).SelectMany(row => row.Snapshots),
            Deaths = evidence.Deaths.Where(row => members.Contains(row.Id)).SelectMany(row => row.Records)
                .DistinctBy(row => row.RecordId, StringComparer.Ordinal),
            Farms = evidence.Farms.Where(row => row.CharacterId is { } owner && members.Contains(owner)),
            Ledger = evidence.Ledger.Where(row => row.CharacterId is { } owner && members.Contains(owner)),
            Goals = goals,
            Feats = AtlasFeats.Evaluate(evidence, now).Entries.SelectMany(row => row.Tiers)
                .Where(row => row.CharacterId is { } owner && members.Contains(owner)).Select(row => row.EarnedAt).OfType<DateTimeOffset>(),
        };

    // Compose from materialized snapshots rather than opening and immediately cancelling every live Feats stream.
    static async Task<FeatEvidence> ReadFeatEvidence(WorkspaceContents workspace, TimeZoneInfo zone, CharacterDetail[] roster, IReadModels models)
    {
        var id = workspace.Id;
        var members = roster.Select(row => row.Id).ToHashSet();
        var farms = await ChapterRecap.ReadFarms(id, models);
        var ledger = await ChapterRecap.ReadLedger(id, models, farms);
        var sessions = await models.Current<CharacterPlaySessions>(row => row.WorkspaceId == id);
        var goals = await models.GetInstanceById<GoalTree>(id.Value);
        var challenges = await models.GetInstanceById<AcceptedChallenges>(id.Value);
        var journal = await models.GetInstanceById<JournalatorLogBook>(id.Value);
        var invoices = await models.Current<AuctionMailOutcome>(row => row.WorkspaceId == id && !row.IsSample);
        var returns = await models.Current<ReturnedAuctionMail>(row => row.WorkspaceId == id && !row.IsSample);
        return new(zone)
        {
            Roster = roster,
            Farms = farms,
            Ledger = ledger,
            Receipts = CharacterPlayReceipt.Compose(roster, sessions),
            Goals = goals is { IsDeleted: false } && goals.Id == id ? goals.Goals : [],
            Journeys = await models.Current<CharacterJourney>(row => members.Contains(row.Id)),
            Deaths = await models.Current<CharacterDeaths>(row => row.WorkspaceId == id),
            Played = await models.Current<CharacterPlayedTime>(row => row.WorkspaceId == id),
            Skills = await models.Current<ProfessionObservationHistory>(row => row.WorkspaceId == id),
            Legacy = await models.Current<CharacterForeverProgression>(row => members.Contains(row.Id)),
            Raids = await models.Current<RaidAttendanceEvidence>(row => row.WorkspaceId == id),
            Auctions = new(workspace, journal?.Id == id ? journal : null, invoices, returns),
            WeeklyChallenges = challenges?.Id == id ? challenges.Entries : [],
        };
    }

    internal static SagaChapter[] Build(TimeZoneInfo zone, DateTimeOffset now, SagaEvidence evidence)
    {
        var calendar = new ChapterSpan(DateOnly.MinValue, DateOnly.MaxValue, zone);
        DateOnly MonthOf(DateTimeOffset at)
        {
            var day = calendar.DayOf(at);
            return day.AddDays(1 - day.Day);
        }
        ILookup<DateOnly, T> ByMonth<T>(IEnumerable<T> rows, Func<T, DateTimeOffset> at) =>
            rows.Where(row => at(row) <= now).ToLookup(row => MonthOf(at(row)));

        var journey = ByMonth(evidence.Journey, row => row.OccurredAt);
        var played = ByMonth(evidence.Played.Where(row => row.Level is > 0), row => row.At);
        var deaths = ByMonth(evidence.Deaths, row => row.At);
        var farms = ByMonth(evidence.Farms.Where(row => row is { IsSample: false, State: FarmSessionState.Ended, EndedAt: not null }), row => row.EndedAt!.Value);
        var cash = ByMonth(evidence.Ledger.Where(LedgerMath.IsCounted), row => row.At);
        var goals = ByMonth(evidence.Goals, row => row.At);
        var feats = ByMonth(evidence.Feats, at => at);

        var months = journey.Select(group => group.Key).Concat(played.Select(group => group.Key))
            .Concat(deaths.Select(group => group.Key)).Concat(farms.Select(group => group.Key)).Concat(cash.Select(group => group.Key))
            .Concat(goals.Select(group => group.Key)).Concat(feats.Select(group => group.Key)).Distinct().OrderDescending();
        return [.. months.Select(month => Summarize(month, now, new(journey[month], [.. played[month]], deaths[month].Count(),
            [.. farms[month]], [.. cash[month]], goals[month].DistinctBy(row => (row.Kind, row.Id)).Count(), feats[month].Count())))
            .OfType<SagaChapter>()];
    }

    static SagaChapter? Summarize(DateOnly month, DateTimeOffset now, SagaMonth evidence)
    {
        var moments = evidence.Journey.Where(IsKeyMoment).OrderByDescending(row => row.OccurredAt).ThenBy(row => row.Key, StringComparer.Ordinal).ToArray();
        var levels = ChapterProgress.ReachedLevels(evidence.Played, moments.Where(row => row.Kind == JourneyMomentKind.LevelReached));
        // The same death may be in both sources; prefer the larger retained count rather than adding them.
        var deaths = Math.Max(evidence.RecordedDeaths, evidence.Journey.Count(row => row.Kind == JourneyMomentKind.Died));
        var title = Title([
            .. ZoneCandidates(moments), new(SagaActivity.Leveling, levels.Length),
            new(SagaActivity.Encounters, deaths + moments.Count(row => row.Kind == JourneyMomentKind.BossKilled)),
            new(SagaActivity.Farming, evidence.Farms.Length), new(SagaActivity.Ledger, evidence.Ledger.Length),
            new(SagaActivity.Goals, evidence.GoalsDone), new(SagaActivity.Feats, evidence.FeatsEarned),
        ]);
        if (title is null) return null;
        var farm = PersonalBests.BestFarmRates(evidence.Farms, now).OrderByDescending(row => row.At)
            .ThenBy(row => row.SessionId.Value).FirstOrDefault();
        var ledger = evidence.Ledger;
        return new(month.ToString("yyyy-MM", CultureInfo.InvariantCulture), title.Zone, title.Activity, levels, deaths == 0 ? null : deaths,
            evidence.Farms.Length, farm is null ? null : new(farm.RouteName, farm.CopperPerHour),
            ledger.Length == 0 ? null : new(ledger.Min(row => row.SignedCopper), ledger.Max(row => row.SignedCopper), ledger.Length),
            evidence.GoalsDone, evidence.FeatsEarned, [.. moments.Select(row => new SagaMoment(row.Kind, row.OccurredAt,
                row.Kind == JourneyMomentKind.LevelReached ? null : row.Subject?.Trim(),
                row.Kind == JourneyMomentKind.LevelReached ? row.Number : null))]);
    }

    static bool IsKeyMoment(JourneyMoment moment) => moment switch
    {
        { Kind: JourneyMomentKind.LevelReached, Number: > 0 } => true,
        { Kind: JourneyMomentKind.BossKilled } => true,
        { Kind: JourneyMomentKind.ZoneFirstVisited } => !string.IsNullOrWhiteSpace(moment.Subject),
        _ => false,
    };

    // Prefer more evidence, then the fixed activity order, then the ordinal zone name.
    static SagaTitle? Title(SagaTitle[] candidates) => candidates.Where(candidate => candidate.Count > 0)
        .OrderByDescending(candidate => candidate.Count).ThenBy(candidate => candidate.Activity)
        .ThenBy(candidate => candidate.Zone, StringComparer.Ordinal).FirstOrDefault();

    static IEnumerable<SagaTitle> ZoneCandidates(JourneyMoment[] moments) => moments
        .Where(row => row.Kind == JourneyMomentKind.ZoneFirstVisited).Select(row => row.Subject!.Trim())
        .GroupBy(name => name, StringComparer.OrdinalIgnoreCase)
        .Select(zone => new SagaTitle(SagaActivity.Exploration, zone.Count(), zone.Min(StringComparer.Ordinal)));

    static async Task<IEnumerable<SagaGoalCompletion>> ReadGoals(WorkspaceId id, CharacterId[] members, IReadModels models)
    {
        var history = await models.GetInstanceById<GoalHistory>(id.Value);
        if (history is null || history.Id != id) return [];
        var reached = await models.GetInstanceById<GoalReachedLog>(id.Value);
        var account = history.Entries.Where(entry => entry is { Kind: GoalChangeKind.MarkedDone, Undone: false, UndoOf: null, GoalId: not null })
            .Where(entry => entry.PriorGoals.Any(goal => goal.Id == entry.GoalId && goal.Owners.Any(members.Contains)))
            .Select(entry => new SagaGoalCompletion(GoalKind.Account, entry.GoalId!.Value, entry.At));
        return reached?.Id == id ? account.Concat(ObservedGoldGoals(history, reached.Entries, members)) : account;
    }

    static IEnumerable<SagaGoalCompletion> ObservedGoldGoals(GoalHistory history, GoalReachedEntry[] reached, CharacterId[] members)
    {
        // An observed gold goal can be attributed only when all retained versions agree on its owner.
        var gold = (history.GoldGoals?.Goals ?? []).Concat(history.Entries.Select(entry => entry.Gold?.Before).OfType<GoldGoal>())
            .Concat(history.Entries.Select(entry => entry.Gold?.After).OfType<GoldGoal>()).ToLookup(goal => goal.Id.Value);
        return reached.Where(entry => entry.Kind == GoalKind.Gold)
            .Where(entry => gold[entry.GoalId].Select(goal => goal.CharacterId).Distinct().ToArray() is [{ } owner] && members.Contains(owner))
            .Select(entry => new SagaGoalCompletion(entry.Kind, entry.GoalId, entry.ObservedAt));
    }

    sealed record SagaTitle(SagaActivity Activity, int Count, string? Zone = null);
    sealed record SagaMonth(IEnumerable<JourneyMoment> Journey, ObservedProgressSnapshot[] Played, int RecordedDeaths,
        FarmSessionView[] Farms, LedgerLine[] Ledger, int GoalsDone, int FeatsEarned);
}

internal sealed record SagaGoalCompletion(GoalKind Kind, Guid Id, DateTimeOffset At);

internal sealed record SagaEvidence
{
    internal IEnumerable<JourneyMoment> Journey { get; init; } = [];
    internal IEnumerable<ObservedProgressSnapshot> Played { get; init; } = [];
    internal IEnumerable<ObservedDeath> Deaths { get; init; } = [];
    internal IEnumerable<FarmSessionView> Farms { get; init; } = [];
    internal IEnumerable<LedgerLine> Ledger { get; init; } = [];
    internal IEnumerable<SagaGoalCompletion> Goals { get; init; } = [];
    internal IEnumerable<DateTimeOffset> Feats { get; init; } = [];
}
