using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journey.Timeline;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Exporting;
using ForeverAtlas.Progression.Leveling.Eta;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Progression.Leveling.RestedXp;
using ForeverAtlas.Progression.Leveling.TargetClearing;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Leveling.Targets;

/// <summary>The legacy workspace-source fold used for live state and protected target decisions.</summary>
[ReadModel]
public record LevelingTargetBook(WorkspaceId Id, LevelingTarget[] Entries)
{
    internal LevelingTarget? Find(CharacterId id) => Entries.FirstOrDefault(target => target.CharacterId == id);

    public static LevelingTargetBook Reduce(LevelingTargetSet set, LevelingTargetBook? current) =>
        new(set.WorkspaceId, [.. (current?.Entries ?? []).Where(target => target.CharacterId != set.Target.CharacterId), set.Target.ToTarget()]);

    public static LevelingTargetBook? Reduce(LevelingTargetCleared cleared, LevelingTargetBook? current) => current is null ? null :
        current with { Entries = [.. current.Entries.Where(target => target.CharacterId != cleared.CharacterId)] };

    public static LevelingTargetBook? Reduce(WorkspaceDeleted deleted, LevelingTargetBook? current) => null;
}

/// <summary>An active character's target and the evidence for its deadline outlook; never an inferred level.</summary>
[ReadModel]
public record LevelingTargetOutlook(StoredLevelingTarget Target, TargetCharacterEvidence Character, TargetPaceEvidence Pace, TargetRestedEvidence Rested)
{
    [NotAnExport("Reads private leveling targets and observed pace in one active workspace.")]
    public static ISubject<IEnumerable<LevelingTargetOutlook>> LevelingTargetsInWorkspace(WorkspaceId workspaceId, IReadModels models, TimeProvider clock) =>
        Observable.CombineLatest(
            models.Observe<LevelingTargetBook>(book => book.Id == workspaceId),
            models.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId && !workspace.IsDeleted),
            (books, workspaces) => workspaces.Any() ? books.FirstOrDefault()?.Entries ?? [] : Array.Empty<LevelingTarget>())
        .Select(targets => ObserveTargets(workspaceId, targets, models, clock)).Switch().AsLiveQuery();

    static IObservable<IEnumerable<LevelingTargetOutlook>> ObserveTargets(
        WorkspaceId workspaceId, LevelingTarget[] targets, IReadModels models, TimeProvider clock)
    {
        if (targets.Length == 0) return Observable.Return<IEnumerable<LevelingTargetOutlook>>([]);
        var ids = targets.Select(target => target.CharacterId).ToArray();
        var roster = models.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId);
        var evidence = roster.Select(rows => rows.Where(row => ids.Contains(row.Id) || (row.LinkedInto != null && ids.Contains(row.LinkedInto)))
                .Select(row => row.Id).OrderBy(id => id.Value).ToArray())
            .DistinctUntilChanged(members => string.Join(",", members.Select(id => id.Value)))
            .Select(members => Observable.CombineLatest(
                models.Observe<CharacterPlayedTime>(row => row.WorkspaceId == workspaceId && members.Contains(row.Id)),
                models.Observe<CharacterJourney>(row => members.Contains(row.Id)),
                (played, journeys) => new Histories(played, journeys))).Switch();

        return Observable.CombineLatest(
            models.Observe<CharacterDirectoryEntry>(row => row.WorkspaceId == workspaceId && row.RetiredAt == null && ids.Contains(row.Id)),
            roster, evidence, Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)),
            (directory, rows, observed, _) => Compose(targets, new(directory, rows), observed, clock.GetUtcNow()));
    }

    static IEnumerable<LevelingTargetOutlook> Compose(LevelingTarget[] targets, Roster roster, Histories histories, DateTimeOffset now)
    {
        var characterById = PinnedSections.Apply(roster.Directory, roster.Details).ToDictionary(row => row.Id);
        var playedById = histories.Played.ToLookup(row => row.Id);
        var journeyById = histories.Journeys.ToLookup(row => row.Id);
        var members = roster.Details.Where(row => row.LinkedInto is not null).ToLookup(row => row.LinkedInto);
        return targets.Where(target => characterById.ContainsKey(target.CharacterId)).Select(target =>
        {
            var id = target.CharacterId;
            var ids = members[id].Select(row => row.Id).Prepend(id).ToArray();
            var characterHistories = new Histories(ids.SelectMany(member => playedById[member]), ids.SelectMany(member => journeyById[member]));
            return Outlook(target, characterById[id], characterHistories, now);
        }).OrderBy(row => row.Target.Date, StringComparer.Ordinal).ThenBy(row => row.Target.CharacterId.Value).ToArray();
    }

    static LevelingTargetOutlook Outlook(LevelingTarget target, CharacterDirectoryEntry character, Histories histories, DateTimeOffset now)
    {
        var logs = histories.Played.ToArray();
        var journey = CharacterJourney.Combine(character.Id, histories.Journeys.ToArray());
        var (eta, observedAt) = LevelingEta.Evaluate(character, CharacterPlayedTime.Combine(character.Id, logs), journey);
        var levels = Math.Max(0, target.Level.Value - (eta.Level ?? target.Level.Value));
        var history = RestedXpBank.LatestHistory(character.Id, logs);
        var logout = history?.Snapshots.LastOrDefault();
        var rested = RestedXpRules.Alt(character with { Level = eta.Level }, history, now);
        var secondsSaved = levels > 0 ? OptimisticSaving(rested.Forecast, logout, observedAt, eta.PlayedTime.MinimumSeconds) : 0;
        // The outlook keeps the original numeric level and ISO day on the wire; the book stays typed.
        return new(StoredLevelingTarget.From(target), new(character.Name, character.IsDemo, eta.Level, observedAt),
            new(eta.PlayedTime.ForLevels(levels), eta.CalendarTime.ForLevels(levels)), new(rested.Forecast, secondsSaved));
    }

    // Credit only the known bar, at most half its remaining XP (all eligible kills at double XP), and only at the
    // fast end. The measured pace already reflects how the player played; the unadjusted slow end is not improved.
    static double OptimisticSaving(RestedXpRange? bank, ObservedProgressSnapshot? logout, DateTimeOffset? levelObservedAt, double? fastestLevel) =>
        bank is { High: > 0 } && logout is { XpMax: > 0, Xp: >= 0 } && (levelObservedAt is null || logout.At >= levelObservedAt.Value) && fastestLevel is { } seconds
            ? seconds * Math.Min(bank.High, (logout.XpMax.Value - logout.Xp.Value) / 2d) / logout.XpMax.Value
            : 0;

    record Roster(IEnumerable<CharacterDirectoryEntry> Directory, IEnumerable<CharacterDetail> Details);

    record Histories(IEnumerable<CharacterPlayedTime> Played, IEnumerable<CharacterJourney> Journeys);
}

/// <summary>The character label and latest evidence for its observed level.</summary>
public record TargetCharacterEvidence(CharacterName Name, bool IsDemo, int? Level, DateTimeOffset? LevelObservedAt);

/// <summary>Time ranges for the remaining levels, before the conditional rested allowance.</summary>
public record TargetPaceEvidence(LevelPace Played, LevelPace Calendar);

/// <summary>Conditional rested projection and its allowance on the fast end of played time only.</summary>
public record TargetRestedEvidence(RestedXpRange? Forecast, double OptimisticPlayedSecondsSaved);
