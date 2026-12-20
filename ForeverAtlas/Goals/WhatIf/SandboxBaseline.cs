using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.PlaySessions.Listing;
using ForeverAtlas.Characters.Journey.Timeline;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Goals.Gold;
using ForeverAtlas.Goals.Gold.Feasibility;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Pace;
using ForeverAtlas.Professions;
using ForeverAtlas.Professions.Pace;
using ForeverAtlas.Progression.Leveling.Eta;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Today.ActivityYield;
using ForeverAtlas.Workspaces;
using ListedWorkspace = ForeverAtlas.Workspaces.Workspace.Listing.Workspace;

namespace ForeverAtlas.Goals.WhatIf;

public record SandboxLevel(CharacterId CharacterId, CharacterName Name, int? Target, double? LowPlayedSeconds, double? HighPlayedSeconds);

public record SandboxProfession(CharacterId CharacterId, CharacterName Name, ProfessionKey? Profession, int? Target,
    DateTimeOffset? ProjectedFrom, DateTimeOffset? ProjectedTo);

public record SandboxTreeGoal(AccountGoalId Id, string Name, GoldGoalId? GoldGoalId, DateTimeOffset? ProjectedFrom, DateTimeOffset? ProjectedTo);

public record SandboxGoldGoal(GoldGoalId Id, string Name, long? RemainingCopper, long? LowCopperPerDay, long? HighCopperPerDay,
    DateTimeOffset? ProjectedFrom, DateTimeOffset? ProjectedTo);

internal sealed record SandboxHistory(bool IsDemo, IEnumerable<CharacterPlayReceipt> Receipts, ActivityYieldRow[] Activities);

/// <summary>Workspace observations and existing pace estimates for a browser-only counterfactual.</summary>
[ReadModel]
public record SandboxBaseline(DateTimeOffset AsOf, bool IsDemo, double? ObservedHoursPerWeek, ActivityYieldRow[] Activities,
    SandboxLevel[] Levels, SandboxProfession[] Professions, SandboxTreeGoal[] TreeGoals, SandboxGoldGoal[] GoldGoals)
{
    public static ISubject<IEnumerable<SandboxBaseline>> SandboxBaselineForWorkspace(WorkspaceId workspaceId, IReadModels models, TimeProvider clock)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet)
            return Observable.Return(Enumerable.Empty<SandboxBaseline>()).AsLiveQuery();

        return models.Observe<ListedWorkspace>(row => row.Id == workspaceId)
            .Select(rows => rows.SingleOrDefault()?.IsDemo)
            .DistinctUntilChanged()
            .Select(isDemo => isDemo is { } demo ? ObserveBaseline(workspaceId, models, clock, demo)
                : Observable.Return(Enumerable.Empty<SandboxBaseline>()))
            .Switch()
            .AsLiveQuery();
    }

    static IObservable<IEnumerable<SandboxBaseline>> ObserveBaseline(WorkspaceId workspaceId, IReadModels models, TimeProvider clock, bool demo) =>
        Observable.CombineLatest(
            models.Observe<GoalTree>(tree => tree.Id == workspaceId && !tree.IsDeleted),
            GoalPaceEvidence.Observe(workspaceId, models, includeGold: true),
            CharacterPlayReceipt.PlayReceiptsInWorkspace(workspaceId, models),
            ActivityYieldComparison.ActivityYieldForWorkspace(workspaceId, 28, models, clock),
            Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(5)),
            (trees, evidence, receipts, activity, _) => (IEnumerable<SandboxBaseline>)[Build(
                trees.SingleOrDefault()?.Goals ?? [], evidence, new(demo, receipts, activity.Activities), clock.GetUtcNow())]);

    internal static SandboxBaseline Build(AccountGoal[] goals, GoalPaceEvidence evidence, SandboxHistory history, DateTimeOffset now) =>
        new(now, history.IsDemo, ObservedHours(history, now), history.Activities,
            LevelsFor(evidence), ProfessionsFor(evidence, goals), TreeFor(goals, evidence, now), GoldFor(evidence, now));

    static IEnumerable<(DateTimeOffset Start, DateTimeOffset End)> RecentIntervals(SandboxHistory history, DateTimeOffset cutoff, DateTimeOffset now) =>
        history.Receipts.Where(row => row.IsDemo == history.IsDemo && row.Receipt.EndedAt > cutoff && row.Receipt.EndedAt <= now &&
                row.Receipt.StartedAt < row.Receipt.EndedAt)
            .Select(row => (Start: row.Receipt.StartedAt < cutoff ? cutoff : row.Receipt.StartedAt, End: row.Receipt.EndedAt))
            .OrderBy(interval => interval.Start);

    static double? ObservedHours(SandboxHistory history, DateTimeOffset now)
    {
        var cutoff = now.AddDays(-28);
        // Overlapping receipts across characters are elapsed time, not additional hours in the week.
        var hours = 0d;
        var through = cutoff;
        foreach (var (start, end) in RecentIntervals(history, cutoff, now))
        {
            if (end <= through) continue;
            hours += (end - (start < through ? through : start)).TotalHours;
            through = end;
        }
        return hours > 0 ? hours / 4 : null;
    }

    static SandboxLevel[] LevelsFor(GoalPaceEvidence evidence)
    {
        var played = evidence.Played.ToLookup(row => row.Id);
        var journeys = evidence.History.Journeys.ToLookup(row => row.Id);
        var levels = new List<SandboxLevel>();
        foreach (var character in evidence.Directory)
        {
            var members = LinkedObservations.Members(character.Id, evidence.Roster);
            var snapshots = CharacterPlayedTime.Combine(character.Id, [.. members.SelectMany(id => played[id])]);
            var journey = CharacterJourney.Combine(character.Id, [.. members.SelectMany(id => journeys[id])]);
            var (eta, _) = LevelingEta.Evaluate(character, snapshots, journey);
            if (eta.Level is { } level && eta.LevelCap == level) continue;
            var duration = eta.Level is { } observed && eta.LevelCap is { } cap ? eta.PlayedTime.ForLevels(cap - observed) : null;
            levels.Add(new(character.Id, character.Name, eta.LevelCap, duration?.MinimumSeconds, duration?.MaximumSeconds));
        }
        return [.. levels];
    }

    static SandboxProfession[] ProfessionsFor(GoalPaceEvidence evidence, AccountGoal[] goals)
    {
        var characters = evidence.Directory.ToDictionary(row => row.Id);
        return [.. SkillPaceCalculation.Build(evidence.Roster, evidence.Professions, goals)
            .Where(pace => characters.ContainsKey(pace.CharacterId))
            .SelectMany(pace => ProfessionTargets(pace, characters[pace.CharacterId].Name))];
    }

    static IEnumerable<SandboxProfession> ProfessionTargets(SkillPace pace, CharacterName name)
    {
        if (pace.HasMixedSources)
            return [new(pace.CharacterId, name, null, null, null, null)];

        return pace.Professions.Where(profession => profession.Target is not { } target ||
                !(profession.Readings.LastOrDefault(reading => reading.Value is not null)?.Value >= target))
            .Select(profession => new SandboxProfession(pace.CharacterId, name, profession.ProfessionKey, profession.Target,
                profession.Earliest, profession.Latest));
    }

    static SandboxTreeGoal[] TreeFor(AccountGoal[] goals, GoalPaceEvidence evidence, DateTimeOffset now)
    {
        var byId = goals.ToDictionary(goal => goal.Id);
        return [.. GoalPaceCalculation.Evaluate(goals, evidence, now).Select(pace =>
        {
            var goal = byId[pace.GoalId];
            var gold = goal.Target.Measure == GoalMeasure.Gold && goal.Target.GoldGoalId is { } id ? new GoldGoalId(id) : null;
            return new SandboxTreeGoal(goal.Id, goal.Name, gold, pace.ProjectedFrom, pace.ProjectedTo);
        })];
    }

    static SandboxGoldGoal[] GoldFor(GoalPaceEvidence evidence, DateTimeOffset now) =>
        [.. (evidence.Gold.Book?.Goals ?? []).Select(goal => GoldProjection(goal, evidence, now)).OfType<SandboxGoldGoal>()];

    static SandboxGoldGoal? GoldProjection(GoldGoal goal, GoalPaceEvidence evidence, DateTimeOffset now)
    {
        var progress = GoldGoalMath.Evaluate(goal, evidence.Directory, evidence.Gold.Counted, now);
        var remaining = progress.UnobservedCharacters == 0 ? progress.RemainingCopper : null;
        if (remaining == 0) return null;
        var pace = GoldFeasibilityMath.LedgerPace(goal, evidence.Gold.Counted, now);
        return new(goal.Id, goal.Name, remaining, pace.LowCopperPerDay, pace.HighCopperPerDay,
            remaining is { } copper ? GoalPaceCalculation.Project(now, copper, pace.HighCopperPerDay) : null,
            remaining is { } needed ? GoalPaceCalculation.Project(now, needed, pace.LowCopperPerDay) : null);
    }
}
