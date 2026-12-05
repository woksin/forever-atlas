using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Collections.Goals;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Goals.Gold;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Professions.Matrix.Records;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Reputation.Progress;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Goals.Tree.Overview;

/// <summary>
/// One next step for an open leaf goal. <see cref="Amount"/> is the observed shortfall the step covers (copper,
/// levels, standings, skill points or item units) and stays null when it is unknown.
/// </summary>
public record GoalStep(GoalStepKind Kind, CharacterId? CharacterId, int? ItemId, long? Amount);

/// <summary>
/// One goal of the tree evaluated at the moment of reading. <see cref="Observed"/> and <see cref="Required"/> are
/// in the unit of the measure: copper, level, standing rank, skill, item units or 0/1 for a collection target.
/// For level, reputation and profession goals <see cref="Observed"/> is the lowest value among the owners that
/// have an observation. Unknown stays null, never zero.
/// </summary>
public record AccountGoalProgress(
    AccountGoalId GoalId,
    AccountGoalId? ParentId,
    string Name,
    GoalTarget Target,
    IEnumerable<CharacterId> Owners,
    DateTimeOffset? Deadline,
    IEnumerable<AccountGoalId> DependsOn,
    GoalState State,
    long? Observed,
    long? Required,
    string? SubjectName,
    bool SubjectMissing,
    int UnknownOwners,
    bool IsLowerBound,
    DateTimeOffset? OldestObservedAt,
    DateTimeOffset? MarkedDoneAt,
    int Children,
    int OpenChildren,
    IEnumerable<AccountGoalId> WaitingOn,
    bool IsOverdue,
    bool IsOpenLeaf,
    IEnumerable<GoalStep> NextSteps)
{
    /// <summary>The observed gap to the target, if known. A partial observation can bound rather than fix the gap.</summary>
    public long? Shortfall => State == GoalState.Unknown ? null : GoalTreeMath.Shortfall(Observed, Required);

    /// <summary>Distinguishes an observed reach from a reached measure that relies on a manual statement.</summary>
    public bool ReachedByObservation { get; init; }

    public DateTimeOffset? LastEditedAt { get; init; }

    public int DeadlineRevision { get; init; }
}

public record GoldGoalOption(GoldGoalId Id, string Name);

public record FactionOption(int FactionId, string? Name);

public record CollectionTargetOption(CollectionKind Kind, int CollectibleId);

/// <summary>
/// What a new goal can be linked to in this workspace: only things the app already holds.
/// </summary>
public record GoalTreeOptions(
    IEnumerable<GoldGoalOption> GoldGoals,
    IEnumerable<FactionOption> Factions,
    IEnumerable<string> ProfessionKeys,
    IEnumerable<CollectionTargetOption> CollectionTargets);

/// <summary>
/// The goal tree of a workspace evaluated at the moment of reading against the last observations. Nothing here
/// is stored, forecast or taken from game data the app does not hold.
/// </summary>
[ReadModel]
public record GoalTreeOverview(
    WorkspaceId WorkspaceId,
    IEnumerable<AccountGoalProgress> Goals,
    GoalTreeOptions Options,
    int OpenGoals,
    int OpenLeafGoals,
    int OverdueGoals,
    bool ContainsDemoData,
    DateTimeOffset EvaluatedAt)
{
    // Deadlines and staleness move with the clock without any new fact.
    static readonly TimeSpan _reevaluateEvery = TimeSpan.FromMinutes(5);

    public static ISubject<IEnumerable<GoalTreeOverview>> GoalTreeInWorkspace(WorkspaceId workspaceId, IReadModels rm, TimeProvider clock) =>
        Observable.CombineLatest(
                rm.Observe<GoalTree>(tree => tree.Id == workspaceId && !tree.IsDeleted),
                rm.Observe<CharacterDirectoryEntry>(character => character.WorkspaceId == workspaceId && character.RetiredAt == null),
                rm.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId),
                rm.Observe<CharacterProfessionRecords>(records => records.WorkspaceId == workspaceId),
                rm.Observe<GoldGoalBook>(book => book.Id == workspaceId && !book.IsDeleted),
                rm.Observe<CollectionGoalBook>(book => book.Id == workspaceId && !book.IsDeleted),
                Observable.Timer(TimeSpan.Zero, _reevaluateEvery),
                (trees, directory, characters, _, gold, collections, _) =>
                    new Authored(trees.FirstOrDefault(), PinnedSections.Apply(directory, characters), gold.FirstOrDefault(), collections.FirstOrDefault()))
            .Select(authored => Observable.FromAsync(() => Load(workspaceId, authored, rm, clock)))
            .Switch()
            .AsLiveQuery();

    static async Task<IEnumerable<GoalTreeOverview>> Load(WorkspaceId workspaceId, Authored authored, IReadModels rm, TimeProvider clock)
    {
        var snapshot = await AccountSnapshot.Load(workspaceId, rm, clock);
        var professions = await ProfessionState.Load(workspaceId, snapshot, rm);
        var characterIds = snapshot.Characters.Select(character => character.Id).ToHashSet();

        // Reputation state carries no workspace, so it is narrowed to the workspace's characters here.
        var reputations = (await rm.Current<ReputationState>()).Where(state => characterIds.Contains(state.Id)).ToArray();
        return [GoalTreeMath.Evaluate(workspaceId, authored.Tree, new(snapshot, professions, authored.Directory, reputations, authored.Gold, authored.Collections))];
    }

    // What the live sources hold at one moment; the snapshot-based evidence is loaded beside it.
    sealed record Authored(GoalTree? Tree, CharacterDirectoryEntry[] Directory, GoldGoalBook? Gold, CollectionGoalBook? Collections);
}

/// <summary>
/// The observations a goal tree is read against, all taken from existing read models.
/// </summary>
public record GoalEvidence(
    AccountSnapshot Snapshot,
    ProfessionState Professions,
    IReadOnlyCollection<CharacterDirectoryEntry> Directory,
    IReadOnlyCollection<ReputationState> Reputations,
    GoldGoalBook? GoldGoals,
    CollectionGoalBook? Collections);

public static class GoalTreeMath
{
    const int MaximumTransferSteps = 3;

    public static GoalTreeOverview Evaluate(WorkspaceId workspaceId, GoalTree? tree, GoalEvidence evidence)
    {
        var now = evidence.Snapshot.Now;
        var goals = tree?.Goals ?? [];
        var measured = goals.ToDictionary(goal => goal.Id, goal => Measure(goal, evidence, now));
        var childrenByParent = goals.ToLookup(goal => goal.ParentId);
        var states = ResolveStates(goals, childrenByParent, measured);
        bool Done(AccountGoalId id) => IsDone(states[id]);

        var progress = goals.OrderBy(goal => goal.DefinedAt).Select(goal =>
        {
            var measurement = measured[goal.Id];
            var done = Done(goal.Id);
            var children = childrenByParent[goal.Id].ToArray();
            var openChildren = children.Count(child => !Done(child.Id));

            // A dependency that is no longer in the tree holds nothing back.
            AccountGoalId[] waitingOn = [.. goal.DependsOn.Where(id => states.ContainsKey(id) && !Done(id))];
            var openLeaf = !done && openChildren == 0;
            return new AccountGoalProgress(
                goal.Id,
                goal.ParentId is not null && states.ContainsKey(goal.ParentId) ? goal.ParentId : null,
                goal.Name,
                goal.Target,
                goal.Owners,
                goal.Deadline,
                goal.DependsOn,
                states[goal.Id],
                measurement.Observed,
                measurement.Required,
                measurement.SubjectName,
                measurement.SubjectMissing,
                measurement.UnknownOwners,
                measurement.IsLowerBound,
                measurement.OldestObservedAt,
                goal.MarkedDoneAt,
                children.Length,
                openChildren,
                waitingOn,
                !done && goal.Deadline <= now,
                openLeaf,
                openLeaf && waitingOn.Length == 0 ? [.. Steps(goal, states[goal.Id], measurement, evidence)] : [])
            {
                ReachedByObservation = states[goal.Id] == GoalState.Reached && ReachedByObservation(goal.Target.Measure, measurement),
                LastEditedAt = goal.LastEditedAt,
                DeadlineRevision = goal.DeadlineRevision
            };
        }).ToArray();

        return new(
            workspaceId,
            progress,
            Options(evidence),
            progress.Count(goal => !Done(goal.GoalId)),
            progress.Count(goal => goal.IsOpenLeaf),
            progress.Count(goal => goal.IsOverdue),
            evidence.Snapshot.IsDemo,
            now);
    }

    static Dictionary<AccountGoalId, GoalState> ResolveStates(
        AccountGoal[] goals, ILookup<AccountGoalId?, AccountGoal> childrenByParent, IReadOnlyDictionary<AccountGoalId, Measurement> measurements)
    {
        var states = new Dictionary<AccountGoalId, GoalState>();
        GoalState Resolve(AccountGoal goal)
        {
            if (states.TryGetValue(goal.Id, out var state)) return state;
            state = StateOf(goal, measurements[goal.Id]);
            if (goal.Target.Measure == GoalMeasure.SubGoals && state == GoalState.Open)
            {
                var children = childrenByParent[goal.Id];
                if (children.Any() && children.All(child => IsDone(Resolve(child)))) state = GoalState.Reached;
            }

            states.Add(goal.Id, state);
            return state;
        }

        foreach (var goal in goals) Resolve(goal);
        return states;
    }

    static bool IsDone(GoalState state) => state is GoalState.Reached or GoalState.MarkedDone;

    static GoalState StateOf(AccountGoal goal, Measurement measurement) =>
        goal.MarkedDoneAt is not null ? GoalState.MarkedDone :
        measurement.Reached is true ? GoalState.Reached :
        measurement.Reached is false || goal.Target.Measure is GoalMeasure.Manual or GoalMeasure.SubGoals ? GoalState.Open :
        GoalState.Unknown;

    static bool ReachedByObservation(GoalMeasure measure, Measurement measurement) => measure switch
    {
        GoalMeasure.Manual or GoalMeasure.Collection or GoalMeasure.SubGoals => false,
        GoalMeasure.ProfessionSkill => measurement.Owners.All(owner => !owner.IsManual),
        _ => true
    };

    static Measurement Measure(AccountGoal goal, GoalEvidence evidence, DateTimeOffset now) => goal.Target.Measure switch
    {
        GoalMeasure.Gold => Gold(goal, evidence, now),
        GoalMeasure.Level => PerOwner(goal, goal.Target.Amount, null, owner =>
            evidence.Directory.FirstOrDefault(character => character.Id == owner) is { Level: { } level } character
                ? new OwnerValue(owner, level, character.LastObservedAt)
                : new OwnerValue(owner, null, null)),
        GoalMeasure.Reputation => PerOwner(goal, (long?)goal.Target.Standing, FactionName(goal.Target.FactionId, evidence), owner => Standing(owner, goal.Target.FactionId, evidence)),
        GoalMeasure.ProfessionSkill => PerOwner(goal, goal.Target.Amount, goal.Target.ProfessionKey, owner => Skill(owner, goal.Target.ProfessionKey, evidence)),
        GoalMeasure.ItemsHeld => Items(goal, evidence),
        GoalMeasure.Collection => Collection(goal, evidence),
        _ => Measurement.Manual
    };

    // Built on the gold goal evaluation (ADR 0034). Pace needs the ledger and stays on the Ledger screen, so no cash flows are passed.
    static Measurement Gold(AccountGoal goal, GoalEvidence evidence, DateTimeOffset now)
    {
        var linked = goal.Target.GoldGoalId is { } id ? evidence.GoldGoals?.Find(new GoldGoalId(id)) : null;
        if (linked is null) return Measurement.Missing;

        var gold = GoldGoalMath.Evaluate(linked, evidence.Directory, Array.Empty<LedgerLine>(), now);
        return new(
            gold.ObservedCopper,
            gold.TargetCopper,
            gold.ObservedCopper is null ? null : (bool?)(gold.RemainingCopper == 0),
            linked.Name,
            false,
            gold.UnobservedCharacters,
            gold.ObservedCopper is not null && gold.UnobservedCharacters > 0,
            gold.OldestGoldObservedAt,
            []);
    }

    // Every owner has to reach the target. One owner observed below it keeps the goal open; otherwise a missing
    // observation leaves the goal unknown rather than reached.
    static Measurement PerOwner(AccountGoal goal, long? required, string? subjectName, Func<CharacterId, OwnerValue> read)
    {
        OwnerValue[] values = [.. goal.Owners.Select(read)];
        var known = values.Where(value => value.Value is not null).ToArray();
        var unknown = values.Length - known.Length;
        bool? reached = required is null || values.Length == 0 ? null :
            known.Any(value => value.Value < required) ? false :
            unknown == 0 ? true : null;
        return new(
            known.Length == 0 ? null : known.Min(value => value.Value),
            required,
            reached,
            subjectName,
            false,
            unknown,
            false,
            known.Length == 0 ? null : known.Min(value => value.ObservedAt),
            values);
    }

    static OwnerValue Standing(CharacterId owner, int? factionId, GoalEvidence evidence)
    {
        var state = evidence.Reputations.FirstOrDefault(candidate => candidate.Id == owner);
        if (state is null || state.Completeness == SectionCompleteness.Unknown) return new(owner, null, null);

        // A faction the character's export does not list has no observed standing; it is not assumed neutral.
        var faction = state.Factions.FirstOrDefault(candidate => candidate.FactionId == factionId);
        return faction is null || faction.Standing == ReputationStanding.Unknown
            ? new OwnerValue(owner, null, null)
            : new OwnerValue(owner, (long)faction.Standing, state.ObservedAt);
    }

    // A profession no import or manual entry shows for the character is unknown, not skill zero.
    static OwnerValue Skill(CharacterId owner, string? professionKey, GoalEvidence evidence)
    {
        var key = ProfessionKeys.ForRecipeCatalog(professionKey ?? string.Empty);
        var profession = evidence.Professions.Professions.FirstOrDefault(candidate => candidate.CharacterId == owner && candidate.ProfessionKey == key);
        return profession is { SkillKnown: true } && profession.Knowledge != Knowledge.Unknown
            ? new OwnerValue(owner, profession.Skill, profession.RecordedAt, profession.Source == ProfessionState.Manual)
            : new OwnerValue(owner, null, null);
    }

    // Available stock by the shared availability rule (ADR 0027), of the owners or, without owners, the workspace.
    static Measurement Items(AccountGoal goal, GoalEvidence evidence)
    {
        var snapshot = evidence.Snapshot;
        var itemId = goal.Target.ItemId ?? 0;
        var scope = snapshot.Characters.Where(character => goal.Owners.Length == 0 || goal.Owners.Contains(character.Id)).ToArray();
        var missingOwners = goal.Owners.Length == 0 ? 0 : goal.Owners.Count(owner => scope.All(character => character.Id != owner));
        var unobserved = scope.Count(character => !Observed(character.Bags) || !Observed(character.Bank)) + missingOwners;
        var scopeIds = scope.Select(character => character.Id).ToHashSet();
        var held = snapshot.Holdings
            .Where(holding => holding.ItemId == itemId && scopeIds.Contains(holding.CharacterId) && snapshot.IsAvailableStock(holding))
            .ToArray();
        var quantity = held.Sum(holding => holding.Quantity);
        var required = goal.Target.Amount;

        // With nothing seen and an unobserved bag or bank in scope, the quantity is unknown rather than zero.
        long? observed = scope.Length == 0 || (quantity == 0 && unobserved > 0) ? null : quantity;

        // A shortfall seen while part of the scope is unobserved is still a shortfall; it is flagged as a lower bound.
        bool? reached = required is null ? null :
            quantity >= required ? true :
            observed is null ? null : false;
        return new(
            observed,
            required,
            reached,
            null,
            false,
            unobserved,
            observed is not null && unobserved > 0,
            held.Length == 0 ? null : held.Min(holding => holding.ObservedAt),
            []);
    }

    static Measurement Collection(AccountGoal goal, GoalEvidence evidence)
    {
        var target = goal.Target is { CollectionKind: { } kind, CollectibleId: { } id } ? evidence.Collections?.Find(kind, id) : null;
        return target is null
            ? Measurement.Missing
            : new Measurement(target.ManuallyAcquiredAt is null ? 0 : 1, 1, target.ManuallyAcquiredAt is not null, null, false, 0, false, target.ManuallyAcquiredAt, []);
    }

    static IEnumerable<GoalStep> Steps(AccountGoal goal, GoalState state, Measurement measurement, GoalEvidence evidence)
    {
        var measure = goal.Target.Measure;
        if (measurement.SubjectMissing) return [new(measure == GoalMeasure.Gold ? GoalStepKind.SetGoldGoal : GoalStepKind.AddCollectionTarget, null, null, null)];
        if (measure is GoalMeasure.Manual or GoalMeasure.SubGoals) return [new(GoalStepKind.MarkDone, null, null, null)];

        // Something in scope has no observation: importing is the step that can change that.
        IEnumerable<GoalStep> import = state == GoalState.Unknown || measurement.UnknownOwners > 0
            ? [new(GoalStepKind.ImportObservation, null, null, null)]
            : [];
        return [.. import, .. MeasureSteps(goal, state, measurement, evidence)];
    }

    internal static long? Shortfall(long? observed, long? required) =>
        observed is { } value && required is { } target ? Math.Max(0, target - value) : null;

    static IEnumerable<GoalStep> MeasureSteps(AccountGoal goal, GoalState state, Measurement measurement, GoalEvidence evidence)
    {
        var shortfall = Shortfall(measurement.Observed, measurement.Required);
        return goal.Target.Measure switch
        {
            GoalMeasure.Level => OwnerSteps(GoalStepKind.LevelCharacter, measurement),
            GoalMeasure.Reputation => OwnerSteps(GoalStepKind.EarnReputation, measurement),
            GoalMeasure.ProfessionSkill => OwnerSteps(GoalStepKind.RaiseProfession, measurement),
            GoalMeasure.Gold when state == GoalState.Open => [new(GoalStepKind.ReviewGoldPace, null, null, shortfall), new(GoalStepKind.FarmGold, null, null, null)],
            GoalMeasure.ItemsHeld when state == GoalState.Open && shortfall is > 0 => ItemSteps(goal, shortfall.Value, evidence.Snapshot),
            GoalMeasure.Collection when state == GoalState.Open => [new(GoalStepKind.PlanCollection, null, null, null)],
            _ => []
        };
    }

    // One step per owner observed below the target, with that owner's own shortfall.
    static IEnumerable<GoalStep> OwnerSteps(GoalStepKind kind, Measurement measurement) =>
        measurement.Owners
            .Where(owner => owner.Value < measurement.Required)
            .Select(owner => new GoalStep(kind, owner.CharacterId, null, measurement.Required - owner.Value));

    // Stock other characters hold comes first; what is still missing can be bought or crafted.
    static IEnumerable<GoalStep> ItemSteps(AccountGoal goal, long shortfall, AccountSnapshot snapshot)
    {
        var itemId = goal.Target.ItemId ?? 0;
        var transfers = Transfers(goal, itemId, shortfall, snapshot);
        var remaining = shortfall - transfers.Sum(step => step.Amount ?? 0);
        return remaining <= 0
            ? transfers
            : [.. transfers, new(GoalStepKind.BuyOnMarket, null, itemId, remaining), new(GoalStepKind.CraftInWorkshop, null, itemId, remaining)];
    }

    // Bags and bank of characters outside the owners: stock another character can be asked to send. Binding is not
    // checked here; the Inventory screen shows it where it was observed.
    static List<GoalStep> Transfers(AccountGoal goal, int itemId, long shortfall, AccountSnapshot snapshot)
    {
        var steps = new List<GoalStep>();
        if (goal.Owners.Length == 0) return steps;
        var remaining = shortfall;
        var holders = snapshot.Holdings
            .Where(holding => holding.ItemId == itemId && holding.IsTransferable && !goal.Owners.Contains(holding.CharacterId))
            .GroupBy(holding => holding.CharacterId)
            .Select(group => (CharacterId: group.Key, Quantity: group.Sum(holding => holding.Quantity)))
            .Where(holder => holder.Quantity > 0)
            .OrderByDescending(holder => holder.Quantity)
            .Take(MaximumTransferSteps);
        foreach (var holder in holders)
        {
            if (remaining <= 0) break;
            var amount = Math.Min(remaining, holder.Quantity);
            steps.Add(new(GoalStepKind.TransferFromCharacter, holder.CharacterId, itemId, amount));
            remaining -= amount;
        }

        return steps;
    }

    static GoalTreeOptions Options(GoalEvidence evidence)
    {
        // Factions the workspace's characters were observed with. The synthetic catalog is offered only beside demo data.
        var observed = evidence.Reputations
            .SelectMany(state => state.Factions.Select(faction => faction.FactionId))
            .Concat(evidence.Snapshot.IsDemo ? FixtureCatalog.Factions.Select(faction => faction.Key.Value) : [])
            .Distinct()
            .Order();
        return new(
            [.. (evidence.GoldGoals?.Goals ?? []).OrderBy(goal => goal.SetAt).Select(goal => new GoldGoalOption(goal.Id, goal.Name))],
            [.. observed.Select(id => new FactionOption(id, FactionName(id, evidence)))],
            [.. evidence.Professions.Professions.Select(profession => profession.ProfessionKey).Distinct().Order(StringComparer.Ordinal)],
            [.. (evidence.Collections?.Targets ?? []).Select(target => new CollectionTargetOption(target.Kind, target.CollectibleId.Value))]);
    }

    // The name as the game client showed it, else the catalog's; a faction neither names stays unnamed.
    static string? FactionName(int? factionId, GoalEvidence evidence) =>
        factionId is not { } id ? null :
        evidence.Reputations.SelectMany(state => state.Standings ?? []).FirstOrDefault(row => row.FactionId == id && !string.IsNullOrWhiteSpace(row.Name))?.Name
            ?? FixtureCatalog.Faction(id)?.Name;

    static bool Observed(InventorySection? section) => section is not null && section.Completeness != SectionCompleteness.Unknown;

    sealed record OwnerValue(CharacterId CharacterId, long? Value, DateTimeOffset? ObservedAt, bool IsManual = false);

    sealed record Measurement(
        long? Observed,
        long? Required,
        bool? Reached,
        string? SubjectName,
        bool SubjectMissing,
        int UnknownOwners,
        bool IsLowerBound,
        DateTimeOffset? OldestObservedAt,
        OwnerValue[] Owners)
    {
        public static readonly Measurement Manual = new(null, null, null, null, false, 0, false, null, []);
        public static readonly Measurement Missing = new(null, null, null, null, true, 0, false, null, []);
    }
}
