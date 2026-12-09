using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Goals.Gold;
using ForeverAtlas.Goals.Tree.Completing;
using ForeverAtlas.Goals.Tree.Defining;
using ForeverAtlas.Goals.Tree.Linking;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Goals.Tree.Backup;

/// <summary>
/// The account goal tree of a workspace backup (ADR 0143). Shadowed until the central step is released, together with the gold goals and
/// place notes (legacy <c>WorkspaceImportPlan.AddAccountGoals</c> and the account goals block of <c>WorkspaceMerge</c>).
/// </summary>
[Scoped]
public sealed class AccountGoalsSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";
    const string GoldGoals = "goldGoals";
    const char Separator = '\u001f';

    public string Name => "accountGoals";

    public int MaximumEntries => GoalTree.MaximumGoals;

    // goldGoals: the names a measure points at, the skipped goals it published and, in a merge, the held and withheld ones.
    public IReadOnlyList<string> DependsOn => ["accountExports", "characterIdentities", "characterIdentityDecisions", GoldGoals];

    // Restore step 180, compare step 220; no admission, shape or typed check in the legacy table.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        new(["accountGoals"], GoalTree.MaximumGoals, WorkspaceBackupLegacy.CapOrder("accountGoals")),
        new(["accountGoals", "*", "owners"], GoalTree.MaximumOwners, WorkspaceBackupLegacy.CapOrder("accountGoals", "*", "owners")),
        new(["accountGoals", "*", "dependsOn"], GoalTree.MaximumDependencies, WorkspaceBackupLegacy.CapOrder("accountGoals", "*", "dependsOn"))
    ];

    // Keyed by the goal's path; the cap is the tree's own.
    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Entries, GoalTree.MaximumGoals) { Placement = BackupRowPlacement.Keyed }];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var tree = await models.GetInstanceById<GoalTree>(context.Workspace.Value).WaitAsync(cancellationToken);
        var goals = (tree?.Goals ?? []).OrderBy(goal => goal.DefinedAt).ThenBy(goal => goal.Id.Value).Select(AccountGoalExport.From).ToArray();
        return goals.Length == 0 ? null : JsonSerializer.SerializeToElement(goals, context.Json);
    }

    // Binds as the legacy deserialization of the file did; a failure refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<AccountGoalExport[]>(json);

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    // The merge compares against the protected read of the tree, as the legacy overlay did.
    public BackupGuarded? Guarded(BackupGuardedReads reads, JsonSerializerOptions json)
    {
        var goals = (reads.Get<GoalTree>()?.Goals ?? []).OrderBy(goal => goal.DefinedAt).ThenBy(goal => goal.Id.Value).Select(AccountGoalExport.From).ToArray();
        return new(goals.Length == 0 ? null : JsonSerializer.SerializeToElement(goals, json));
    }

    // A goal is the same goal when it has the same name under the same chain of parents.
    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side)
    {
        var goals = value.Deserialize<AccountGoalExport[]>(side.Json) ?? [];
        var paths = new Paths(goals);
        var goldNames = (side.Dependency(GoldGoals) is { ValueKind: JsonValueKind.Array } gold ? gold.Deserialize<GoldGoalExport[]>(side.Json) ?? [] : [])
            .OfType<GoldGoalExport>().GroupBy(goal => goal.Id).ToDictionary(group => group.Key, group => Normalised(group.First().Name));
        string GoldGoal(Guid id) => goldNames.TryGetValue(id, out var name) ? name : "?" + id.ToString("N");

        return [.. goals.Select(goal => new BackupEntry(
            null, paths.Of(goal.Id),
            Text(
                JsonSerializer.Serialize(goal.Target with { GoldGoalId = null }, side.Json),
                goal.Target.GoldGoalId is { } linkedGold ? GoldGoal(linkedGold) : null,
                goal.Owners.Select(owner => side.Who(owner)).Order(StringComparer.Ordinal).ToArray(), Instant(goal.Deadline),
                goal.DependsOn.Select(paths.Of).Order(StringComparer.Ordinal).ToArray(), goal.MarkedDoneAt is not null),
            JsonSerializer.SerializeToElement(goal, side.Json)))];
    }

    // The restore reads the whole file tree through Merge.File, as the legacy merge handed over the file's goals.
    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        var workspace = context.Workspace;
        var merging = context.IsMerge;
        static BackupSectionPlan Refused(string text) => new([], 0, WorkspaceImportWarnings.GoalCharacterNotFound) { Refusal = text };

        // In a merge the whole file tree is handed on: goals the workspace holds stay as they are and new ones link to them.
        var source = merging && context.Merge?.File(Name) is { } file ? file : value;
        if (source.Deserialize<AccountGoalExport[]>(context.Json) is not { } goals) return new([], 0, WorkspaceImportWarnings.GoalCharacterNotFound) { Summaries = [] };
        if (goals.Length > GoalTree.MaximumGoals) return Refused($"The account goals section {Invalid}");

        var byId = new Dictionary<Guid, AccountGoalExport>();
        foreach (var goal in goals)
        {
            if (goal is not { Name: not null, Target: not null, Owners: not null, DependsOn: not null } || goal.Id == Guid.Empty || !byId.TryAdd(goal.Id, goal) ||
                goal.Owners.Length > GoalTree.MaximumOwners || goal.DependsOn.Length > GoalTree.MaximumDependencies ||
                goal.Owners.Contains(Guid.Empty) || goal.Owners.Distinct().Count() != goal.Owners.Length ||
                goal.ParentId == Guid.Empty || goal.DependsOn.Contains(Guid.Empty))
                return Refused($"An account goal {Invalid}");
        }

        // Goals the workspace already holds, by the file's id; a gold goal the workspace already holds, likewise.
        var heldAccount = new Dictionary<Guid, AccountGoalId>();
        foreach (var match in context.Merge?.Matches(Name) ?? [])
            if (match.Live is not null && match.Incoming.Value.Deserialize<AccountGoalExport>(context.Json) is { } incoming &&
                match.Live.Value.Deserialize<AccountGoalExport>(context.Json) is { } live)
                heldAccount[incoming.Id] = new(live.Id);
        var heldGold = new Dictionary<Guid, GoldGoalId>();
        var withheldGold = new HashSet<Guid>();
        var goldMatches = context.Merge?.Matches(GoldGoals) ?? [];
        foreach (var match in goldMatches)
        {
            if (match.Incoming.Value.Deserialize<GoldGoalExport>(context.Json) is not { } incoming) continue;
            if (match.Live is not null && match.Live.Value.Deserialize<GoldGoalExport>(context.Json) is { } live) heldGold[incoming.Id] = new(live.Id);
            else if (context.Merge?.Taken(GoldGoals) is null) withheldGold.Add(incoming.Id);
        }

        AccountGoalId AccountGoalFor(Guid oldId) => heldAccount.TryGetValue(oldId, out var live)
            ? live : new(ObservationIdentifier.For("imported-account-goal", workspace, context.Old(oldId)));
        GoldGoalId GoldGoalFor(Guid oldId) => heldGold.TryGetValue(oldId, out var live)
            ? live : new(ObservationIdentifier.For("imported-gold-goal", workspace, context.Old(oldId)));
        bool AlreadyHeld(AccountGoalExport goal) => merging && heldAccount.ContainsKey(goal.Id);
        var unplaceable = merging
            ? "cannot be placed in this workspace's goal tree, so nothing was merged. Skip the account goals to merge the rest."
            : Invalid;

        // A link to a goal the file does not hold contradicts the file. A measure names a gold goal the file holds, or it refuses.
        var fileGold = merging && context.Merge?.File(GoldGoals) is { } mergedGold ? mergedGold : context.Dependency(GoldGoals);
        var goldGoals = (fileGold is { ValueKind: JsonValueKind.Array } goldValue ? goldValue.Deserialize<GoldGoalExport[]>(context.Json) ?? [] : [])
            .OfType<GoldGoalExport>().Select(gold => gold.Id).ToHashSet();
        if (goals.Any(goal => (goal.ParentId is { } parent && !byId.ContainsKey(parent)) || goal.DependsOn.Any(dependency => !byId.ContainsKey(dependency)) ||
                (goal.Target is { Measure: GoalMeasure.Gold, GoldGoalId: { } gold } && !goldGoals.Contains(gold))))
            return Refused($"The account goals section {Invalid}");

        // Two graphs, each checked as the goal tree checks it. Sitting under a goal: one parent, no loop, defined parents first.
        var depths = new Dictionary<Guid, int>();
        foreach (var goal in goals)
        {
            var depth = 0;
            var seen = new HashSet<Guid> { goal.Id };
            var step = goal;
            while (step.ParentId is { } parent)
            {
                if (!seen.Add(parent)) return Refused($"The account goals section {Invalid}");
                step = byId[parent];
                depth++;
            }

            depths[goal.Id] = depth;
        }

        var byParent = goals.OrderBy(goal => depths[goal.Id]).ThenBy(goal => goal.DefinedAt).ThenBy(goal => goal.Id).ToList();

        // Waiting on a goal: no loop, and a goal is linked after the goals it waits on. A parent may wait on its own child.
        var byDependency = new List<AccountGoalExport>();
        var linked = new HashSet<Guid>();
        var pending = goals.OrderBy(goal => goal.DefinedAt).ThenBy(goal => goal.Id).ToList();
        while (pending.Count > 0)
        {
            var ready = pending.Where(goal => goal.DependsOn.All(linked.Contains)).ToList();
            if (ready.Count == 0) return Refused($"The account goals section {Invalid}");
            foreach (var goal in ready)
            {
                byDependency.Add(goal);
                linked.Add(goal.Id);
            }

            pending.RemoveAll(goal => linked.Contains(goal.Id));
        }

        // The whole graph goes through the commands first. A character the file lacks stands in as a placeholder, so
        // that leaving the goal out later cannot hide a problem with its target, links or depth.
        var defineValidator = new DefineAccountGoalValidator();
        var linkValidator = new LinkAccountGoalValidator();
        var tree = (merging ? context.Guarded.Get<GoalTree>() : null) ?? new GoalTree(workspace, [], false);
        var defined = new Dictionary<Guid, AccountGoalDefined>();
        foreach (var goal in byParent.Where(goal => !AlreadyHeld(goal)))
        {
            var target = goal.Target is { Measure: GoalMeasure.Gold, GoldGoalId: { } gold } ? goal.Target with { GoldGoalId = GoldGoalFor(gold).Value } : goal.Target;
            var define = new DefineAccountGoal(workspace, AccountGoalFor(goal.Id), goal.Name, target,
                goal.Owners.Select(owner => context.RawCharacter(owner) ?? CharacterId.New()).ToArray(),
                goal.Deadline, goal.ParentId is { } parentId ? AccountGoalFor(parentId) : null, null);
            if (!defineValidator.Validate(define).IsValid || !define.DecideDefinition(tree).TryGetResult(out var recorded))
                return Refused($"The account goal \"{Shown(goal.Name)}\" {unplaceable}");
            defined[goal.Id] = recorded;
            tree = tree with { Goals = [.. tree.Goals, new AccountGoal(recorded.GoalId, recorded.Name, recorded.Target, recorded.Owners, recorded.Deadline, recorded.ParentId, [], goal.DefinedAt, null)] };
        }

        var links = new Dictionary<Guid, AccountGoalLinked>();
        foreach (var goal in byDependency.Where(goal => goal.DependsOn.Length > 0 && !AlreadyHeld(goal)))
        {
            var link = new LinkAccountGoal(workspace, AccountGoalFor(goal.Id), goal.ParentId is { } parentId ? AccountGoalFor(parentId) : null, goal.DependsOn.Select(AccountGoalFor).ToArray());
            if (!linkValidator.Validate(link).IsValid || !link.Handle(tree).TryGetResult(out var recorded))
                return Refused($"The account goal \"{Shown(goal.Name)}\" {unplaceable}");
            links[goal.Id] = recorded;
            tree = tree with { Goals = [.. tree.Goals.Select(existing => existing.Id == recorded.GoalId ? existing with { ParentId = recorded.ParentId, DependsOn = recorded.DependsOn } : existing)] };
        }

        // Now the goals the file cannot place: for a character it lacks, or measuring a gold goal that was left out. What
        // sits under or waits on a left-out goal goes with it, so the tree has no dangling link. Gold goals left out are
        // the ones the gold goals section skipped and, in a merge, the ones the file holds that the workspace neither has nor is adding.
        var skippedGold = context.Published(GoldGoals);
        var warnings = new Dictionary<string, int>();
        void Warn(string code) => warnings[code] = warnings.GetValueOrDefault(code) + 1;
        var leftOut = new HashSet<Guid>();
        var held = goals.Where(AlreadyHeld).Select(goal => goal.Id).ToHashSet();
        foreach (var goal in goals.Where(goal => !held.Contains(goal.Id)))
        {
            if (goal.Owners.Any(owner => context.RawCharacter(owner) is null))
            {
                leftOut.Add(goal.Id);
                Warn(WorkspaceImportWarnings.GoalCharacterNotFound);
            }
            else if (goal.Target is { Measure: GoalMeasure.Gold, GoldGoalId: { } gold } && (skippedGold.ContainsKey(gold.ToString("N")) || withheldGold.Contains(gold)))
            {
                leftOut.Add(goal.Id);
                Warn(WorkspaceImportWarnings.AccountGoalGoldGoalLeftOut);
            }
        }

        for (var grew = true; grew;)
        {
            grew = false;
            foreach (var goal in goals.Where(candidate => !leftOut.Contains(candidate.Id) && !held.Contains(candidate.Id) &&
                ((candidate.ParentId is { } parent && leftOut.Contains(parent)) || candidate.DependsOn.Any(leftOut.Contains))))
            {
                leftOut.Add(goal.Id);
                Warn(WorkspaceImportWarnings.AccountGoalLinkedToLeftOut);
                grew = true;
            }
        }

        // Replay order the reducer needs: every goal defined after its parent, then the dependencies, then the done marks.
        var events = new List<EventForEventSourceId>();
        var restoredIds = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var goal in byParent.Where(goal => defined.ContainsKey(goal.Id) && !leftOut.Contains(goal.Id)))
        {
            events.Add(new(workspace, defined[goal.Id]) { Occurred = goal.DefinedAt });
            restoredIds[goal.Id.ToString("N")] = "restored";
        }

        foreach (var goal in byDependency.Where(goal => links.ContainsKey(goal.Id) && !leftOut.Contains(goal.Id)))
            events.Add(new(workspace, links[goal.Id]) { Occurred = goal.DefinedAt });
        foreach (var goal in byParent.Where(goal => goal.MarkedDoneAt is not null && defined.ContainsKey(goal.Id) && !leftOut.Contains(goal.Id)))
            events.Add(new(workspace, new AccountGoalCompletionMarked(AccountGoalFor(goal.Id), true)) { Occurred = goal.MarkedDoneAt!.Value });

        // The legacy row counts goals, not events: what the file holds less what the workspace keeps and what was left out.
        return new(events, leftOut.Count, WorkspaceImportWarnings.GoalCharacterNotFound)
        {
            Published = restoredIds,
            Warnings = warnings,
            Summaries = goals.Length > 0 ? [new(Name, goals.Length - held.Count - leftOut.Count, leftOut.Count)] : []
        };
    }

    // Refusals quote the file; keep the quote short and on one line.
    static string Shown(string? text) =>
        string.Concat((text ?? string.Empty).Where(character => !char.IsControl(character)).Take(60));

    // Names are the same when they read the same: case and spacing do not make a second entry.
    static string Normalised(string? name) =>
        string.Join(' ', (name ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

    static long? Instant(DateTimeOffset? at) => at?.ToUnixTimeMilliseconds();

    static string Text(params object?[] parts) => JsonSerializer.Serialize(parts);

    // A tree goal's names from the root down; a goal the side does not hold is only ever itself.
    sealed class Paths(IEnumerable<AccountGoalExport> goals)
    {
        readonly Dictionary<Guid, AccountGoalExport> _goals = goals.Where(goal => goal is not null).GroupBy(goal => goal.Id).ToDictionary(group => group.Key, group => group.First());
        readonly Dictionary<Guid, string> _paths = [];

        public string Of(Guid id)
        {
            if (_paths.TryGetValue(id, out var known)) return known;
            var names = new List<string>();
            var seen = new HashSet<Guid>();
            for (Guid? step = id; step is { } at && seen.Add(at);)
            {
                if (!_goals.TryGetValue(at, out var goal))
                {
                    names.Add("?" + at.ToString("N"));
                    break;
                }

                names.Add(Normalised(goal.Name));
                step = goal.ParentId;
            }

            names.Reverse();
            return _paths[id] = string.Join(Separator, names);
        }
    }
}
