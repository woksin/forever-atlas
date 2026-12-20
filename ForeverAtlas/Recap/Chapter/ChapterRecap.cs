using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Instances.Observing;
using ForeverAtlas.Characters.Journey.Timeline;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Exporting;
using ForeverAtlas.Farming.Routes.ListingAuthored;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Goals.History;
using ForeverAtlas.Goals.Milestones.Observing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Ledger.Trades;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Progression.Reputation.ObservationHistory;
using ForeverAtlas.Recap.Gains;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Recap.Chapter;

public record ChapterCoverage(int RecordedDays, int SpanDays);
public record ChapterCash(ChapterCoverage Coverage, LedgerCategoryTotal[] Kinds);
public record ChapterFarmRoute(string Name, long NetCopper);
public record ChapterLootSource(string Kind, long LootedCopper);
public record ChapterFarming(ChapterCoverage Coverage, long? ActiveSeconds, ChapterFarmRoute[] BestRoutes, ChapterLootSource[] BestLootSources, bool HasUncountedTime);
public record ChapterLevels(Guid CharacterId, string Character, int[] LevelsReached);
public record ChapterProfession(Guid CharacterId, string Character, string Profession, long? SkillGained);
public record ChapterReputation(Guid CharacterId, string Character, int FactionId, string? FactionName, ReputationStanding? From, ReputationStanding To, long? Points);
public record ChapterInstance(string? Name, bool? Raid, int Entries);
public record ChapterGoal(string? Name, int? CollectibleId, DateTimeOffset At);
public record ChapterGoalSection(ChapterCoverage Coverage, ChapterGoal[] Goals);

/// <summary>The owner's retained records for a chapter; missing evidence is never a zero.</summary>
[ReadModel]
[LocalOperation(LocalAccess.Owner)]
public record ChapterRecap(
    ChapterCash ObservedCash, ChapterCash TypedCash, ChapterFarming ObservedFarming, ChapterFarming TypedFarming,
    ChapterCoverage LevelCoverage, ChapterLevels[] Levels, ChapterCoverage ProfessionCoverage, ChapterProfession[] Professions,
    ChapterCoverage InstanceCoverage, ChapterInstance[] Instances, ChapterCoverage ReputationCoverage, ChapterReputation[] Reputation,
    ChapterGoalSection ObservedGoalsDone, ChapterGoalSection TypedGoalsDone, ChapterGoalSection TypedGoalsDropped)
{
    [NotAnExport("Owner-only on-screen recap of retained workspace records.")]
    public static async Task<ChapterRecap?> ChapterBetweenDates(
        WorkspaceId workspaceId, string startDate, string endDate, string timeZoneId, IReadModels models, TimeProvider clock)
    {
        if (ChapterSpan.Parse(startDate, endDate, timeZoneId, clock.GetUtcNow()) is not { } span) return null;
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet) return null;
        var workspace = await models.GetInstanceById<WorkspaceContents>(workspaceId.Value);
        if (workspace is not { IsDeleted: false, IsDemo: false } || workspace.Id != workspaceId) return null;

        var progress = await ReadProgress(workspace, span, models);
        var farms = await ReadFarms(workspaceId, models);
        var ledger = await ReadLedger(workspaceId, models, farms);
        var history = await models.GetInstanceById<GoalHistory>(workspaceId.Value);
        var reached = await models.GetInstanceById<GoalReachedLog>(workspaceId.Value);
        return ChapterActivity.Build(span, ledger, farms, progress,
            history?.Id == workspaceId ? history : null, reached?.Id == workspaceId ? reached.Entries : []);
    }

    static async Task<ChapterProgress> ReadProgress(WorkspaceContents workspace, ChapterSpan span, IReadModels models)
    {
        var roster = (await models.Current<CharacterDetail>(row => row.WorkspaceId == workspace.Id && !row.IsDemo)).ToArray();
        var ids = roster.Select(row => row.Id).ToHashSet();
        return new(span, roster,
            await models.Current<CharacterPlayedTime>(row => row.WorkspaceId == workspace.Id),
            await models.Current<CharacterJourney>(row => ids.Contains(row.Id)),
            await models.Current<ProfessionObservationHistory>(row => row.WorkspaceId == workspace.Id),
            await models.Current<ReputationObservationHistory>(row => ids.Contains(row.Id)),
            await models.Current<CharacterInstanceEntries>(row => row.WorkspaceId == workspace.Id));
    }

    internal static async Task<FarmSessionView[]> ReadFarms(WorkspaceId workspaceId, IReadModels models)
    {
        var routes = await models.GetInstanceById<AuthoredFarmRouteBook>(workspaceId.Value);
        var names = (routes?.Routes ?? []).SelectMany(route => route.Versions).ToDictionary(version => version.Id, version => version.Definition.Name);
        var farms = await models.Current<FarmSession>(row => row.WorkspaceId == workspaceId && !row.IsSample);
        return [.. farms.Select(FarmSessionMath.ToView).Select(farm => farm.AuthoredRouteVersionId is { } id
            ? farm with { RouteName = names.GetValueOrDefault(id) } : farm)];
    }

    internal static async Task<LedgerLine[]> ReadLedger(WorkspaceId workspaceId, IReadModels models, FarmSessionView[] farms) =>
        LedgerMath.Lines(
            await models.Current<LedgerEntry>(row => row.WorkspaceId == workspaceId), farms,
            await models.Current<PositionCashFlows>(row => row.WorkspaceId == workspaceId),
            (await models.Current<LedgerReconciliation>(row => row.WorkspaceId == workspaceId)).FirstOrDefault(),
            await models.Current<AuctionMailOutcome>(row => row.WorkspaceId == workspaceId),
            (await models.GetInstanceById<JournalatorLogBook>(workspaceId.Value))?.Logs);
}
