using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workshop.Production.Plan;
using ForeverAtlas.Workshop.Production.Saving;
using ForeverAtlas.Workshop.Production.Tracking;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Workshop.Production.Backup;

/// <summary>A saved production plan as the backup file holds it. A copy of the central export row.</summary>
internal sealed record SavedPlanBackup(Guid Id, string Name, PlanSnapshot Snapshot, PlanStepInput[]? StepInputs, int[] CompletedSteps, DateTimeOffset SnapshotAt)
{
    internal static SavedPlanBackup From(SavedPlan plan) =>
        new(plan.Id.Value, plan.Name?.Value ?? string.Empty, Whole(plan.Snapshot), plan.StepInputs, [.. (plan.CompletedSteps ?? []).Order()], plan.SnapshotAt);

    // A snapshot recorded by an older version may lack a list or a text that was added later. The file always holds them, empty.
    static PlanSnapshot Whole(PlanSnapshot snapshot) => snapshot with
    {
        OutputName = snapshot.OutputName ?? string.Empty,
        CatalogVersion = snapshot.CatalogVersion ?? string.Empty,
        Reagents = snapshot.Reagents ?? [],
        Plan = snapshot.Plan with
        {
            RecipeName = snapshot.Plan.RecipeName ?? string.Empty,
            ProducerName = snapshot.Plan.ProducerName ?? string.Empty,
            ProducerReason = snapshot.Plan.ProducerReason ?? string.Empty,
            CraftSteps = [.. snapshot.Plan.CraftSteps ?? []],
            Transfers = [.. snapshot.Plan.Transfers ?? []],
            Shopping = [.. snapshot.Plan.Shopping ?? []],
            Assumptions = [.. snapshot.Plan.Assumptions ?? []],
            Blockers = [.. snapshot.Plan.Blockers ?? []]
        }
    };

    internal int LongestList() => new[]
    {
        Snapshot.Plan.CraftSteps.Count(), Snapshot.Plan.Transfers.Count(), Snapshot.Plan.Shopping.Count(), Snapshot.Plan.Assumptions.Count(),
        Snapshot.Plan.Blockers.Count(), Snapshot.Reagents.Length, StepInputs?.Length ?? 0
    }.Max();

    /// <summary>Every character the plan names, by ID: the chosen crafter, the producer, each step's crafter and each transfer's sender.</summary>
    internal IEnumerable<Guid> Characters() =>
        new[] { Snapshot.Inputs.CrafterId, Snapshot.Plan.ProducerId }
            .Concat(Snapshot.Plan.CraftSteps.Select(step => step.CrafterId))
            .Concat(Snapshot.Plan.Transfers.Select(line => line.FromCharacterId))
            .Where(character => character is not null).Select(character => character!.Value).Distinct();
}

/// <summary>The saved production plans. A plan restores as several events, so the section reports its own summary row of plans, and a plan
/// that names a character that cannot be placed is left out whole and counted as skipped, with a warning of its own kind.</summary>
[Scoped]
public sealed class ProductionPlansSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";
    const int MaxPlanNameLength = 120;
    const int MaxPlanLabelLength = 1000;
    const int MaxPlanNoteLength = 8000;
    const long MaxPlanUnits = 1_000_000_000_000;
    const long MaxPlanCopper = 1_000_000_000_000_000;

    public string Name => WorkspaceImportSections.ProductionPlans;

    public int MaximumEntries => WorkspaceImportLimits.MaxProductionPlans;

    public IReadOnlyList<string> DependsOn => [];

    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    // The legacy rows, each at its legacy place in the cap order.
    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        new([Name], WorkspaceImportLimits.MaxProductionPlans, WorkspaceBackupLegacy.CapOrder("productionPlans")),
        Nested(["stepInputs"], WorkspaceImportLimits.MaxProductionPlanLines),
        // A step is a purchase, a transfer or a craft, so there are at most three lists of them to tick off.
        Nested(["completedSteps"], WorkspaceImportLimits.MaxProductionPlanLines * 3),
        Nested(["snapshot", "reagents"], WorkspaceImportLimits.MaxProductionPlanLines),
        Nested(["snapshot", "plan", "craftSteps"], WorkspaceImportLimits.MaxProductionPlanLines),
        Nested(["snapshot", "plan", "transfers"], WorkspaceImportLimits.MaxProductionPlanLines),
        Nested(["snapshot", "plan", "shopping"], WorkspaceImportLimits.MaxProductionPlanLines),
        Nested(["snapshot", "plan", "assumptions"], WorkspaceImportLimits.MaxProductionPlanLines),
        Nested(["snapshot", "plan", "blockers"], WorkspaceImportLimits.MaxProductionPlanLines)
    ];

    // A plan is the same plan by its key, so a second plan with that key in the file is shown as differing and never added.
    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Entries, WorkspaceImportLimits.MaxProductionPlans) { Placement = BackupRowPlacement.Keyed, ShadowRepeats = true }];

    // The export reports the count of plans and, separately, the longest list of any one plan.
    public IEnumerable<ExportOverLimit> OverLimits(JsonElement captured)
    {
        if (captured.ValueKind != JsonValueKind.Array) yield break;
        if (captured.GetArrayLength() > WorkspaceImportLimits.MaxProductionPlans)
            yield return new(Name, captured.GetArrayLength(), WorkspaceImportLimits.MaxProductionPlans);
        var longest = captured.EnumerateArray().Select(LongestList).DefaultIfEmpty(0).Max();
        if (longest > WorkspaceImportLimits.MaxProductionPlanLines)
            yield return new(WorkspaceImportSections.ProductionPlanLines, longest, WorkspaceImportLimits.MaxProductionPlanLines);
    }

    // No raw shape or typed check existed: a malformed value is the unreadable-file refusal of the binding.
    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    public void Bind(JsonElement value, JsonSerializerOptions json) => Read(value, json);

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var plans = (await models.Current<SavedPlan>(plan => plan.WorkspaceId == context.Workspace).WaitAsync(cancellationToken))
            .Where(plan => !plan.IsArchived).DistinctBy(plan => plan.Id)
            .OrderBy(plan => plan.SnapshotAt).ThenBy(plan => plan.Id.Value).Select(SavedPlanBackup.From).ToArray();
        return plans.Length == 0 ? null : JsonSerializer.SerializeToElement(plans, context.Json);
    }

    // A saved plan is the same plan when it has the same name and asks for the same recipe, quantity, market and
    // crafter (ADR 0200). When it was computed is not part of that.
    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [.. (Read(value, side.Json) ?? []).Where(plan => plan is not null)
        .Select(plan => new BackupEntry(null,
            Text(Normalised(plan.Name), plan.Snapshot.Inputs.RecipeId, plan.Snapshot.Inputs.Quantity, plan.Snapshot.Inputs.MarketKey,
                side.Who(plan.Snapshot.Inputs.CrafterId?.Value)),
            Text(plan.SnapshotAt.ToUnixTimeMilliseconds(), plan.CompletedSteps.Order().ToArray()),
            JsonSerializer.SerializeToElement(plan, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    // A saved plan is restored as the advice it was on its saved date (ADR 0028, ADR 0200): the snapshot is recorded as the file holds it,
    // with the time it was computed, and nothing is priced again. A plan that names a character this workspace cannot place is left out whole.
    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        var plans = Read(value, context.Json) ?? [];
        if (plans.Length == 0) return new([], 0, string.Empty) { Summaries = [] };
        if (plans.Length > WorkspaceImportLimits.MaxProductionPlans) return Refused($"The saved production plans section {Invalid}");

        var workspace = context.Workspace;
        var events = new List<EventForEventSourceId>();
        var seen = new HashSet<Guid>();
        int restored = 0, notFound = 0, retired = 0;
        foreach (var plan in plans)
        {
            if (plan is null || plan.Id == Guid.Empty || !seen.Add(plan.Id)) return Refused($"A saved production plan {Invalid}");
            if (!ValidPlan(plan)) return Refused($"The saved production plan \"{Shown(plan.Name)}\" {Invalid}");

            var named = plan.Characters().ToArray();
            var placed = named.ToDictionary(old => old, context.Entered);
            if (placed.Values.Any(character => character is null))
            {
                notFound++;
                continue;
            }

            // A merge plans nothing for a character that is off the roster, and moves no step to another character (ADR 0191).
            // A new workspace restores the plan as it was, on the kept character where the file itself links one away.
            if (context.IsMerge && named.Any(old => context.IsLinkedAway(old) || context.IsRetiredHere(placed[old]!)))
            {
                retired++;
                continue;
            }

            var snapshot = Moved(plan.Snapshot, character => placed[character.Value]!);
            var id = new PlanId(ObservationIdentifier.For("imported-production-plan", workspace, context.Old(plan.Id)));
            var revision = ObservationIdentifier.For("imported-production-plan-revision", workspace, context.Old(plan.Id));
            var planned = new List<EventForEventSourceId>
            {
                // The fingerprint is of the snapshot as recorded here, so a later preview is compared with what this workspace holds.
                new(id, new PlanSaved(workspace, plan.Name.Trim(), snapshot, revision, snapshot.Fingerprint(plan.StepInputs ?? []), plan.SnapshotAt)) { Occurred = plan.SnapshotAt }
            };
            if (plan.StepInputs is { } inputs)
                planned.Add(new(id, new ProductionPlanStepInputsRecorded(revision, inputs)) { Occurred = plan.SnapshotAt });
            // When a step was ticked off is not in the file; that it was is.
            planned.AddRange(plan.CompletedSteps.Order().Select(step => new EventForEventSourceId(id, new PlanStepCompleted(revision, step))));
            planned.Add(new(workspace, new WorkspaceProductionPlanIndexed(id.Value)));
            events.AddRange(planned);
            restored++;
            if (context.CheckEventBudget(events.Count) is { } tooMany) return Refused(tooMany);
        }

        var warnings = new Dictionary<string, int>();
        if (notFound > 0) warnings[WorkspaceImportWarnings.ProductionPlanCharacterNotFound] = notFound;
        if (retired > 0) warnings[WorkspaceImportWarnings.ProductionPlanCharacterRetired] = retired;
        // The legacy row counts plans, not events.
        return new(events, 0, string.Empty) { Summaries = [new(Name, restored, plans.Length - restored)], Warnings = warnings };
    }

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, Cratis.Arc.Commands.ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    BackupCapRule Nested(string[] below, int limit)
    {
        var path = new[] { Name, "*" }.Concat(below).ToArray();
        return new(path, limit, WorkspaceBackupLegacy.CapOrder(path));
    }

    static int LongestList(JsonElement plan)
    {
        static int Length(JsonElement from, params string[] path)
        {
            var at = from;
            foreach (var part in path)
                if (at.ValueKind != JsonValueKind.Object || !at.TryGetProperty(part, out at)) return 0;
            return at.ValueKind == JsonValueKind.Array ? at.GetArrayLength() : 0;
        }

        return new[]
        {
            Length(plan, "snapshot", "plan", "craftSteps"), Length(plan, "snapshot", "plan", "transfers"), Length(plan, "snapshot", "plan", "shopping"),
            Length(plan, "snapshot", "plan", "assumptions"), Length(plan, "snapshot", "plan", "blockers"), Length(plan, "snapshot", "reagents"),
            Length(plan, "stepInputs")
        }.Max();
    }

    static BackupSectionPlan Refused(string text) => new([], 0, string.Empty) { Refusal = text };

    // The file's reader binds names without regard to case.
    static SavedPlanBackup[]? Read(JsonElement value, JsonSerializerOptions json) =>
        value.Deserialize<SavedPlanBackup[]>(new JsonSerializerOptions(json) { PropertyNameCaseInsensitive = true });

    // Refusals quote the file; keep the quote short and on one line.
    static string Shown(string? text) =>
        string.Concat((text ?? string.Empty).Where(character => !char.IsControl(character)).Take(60));

    // Names are the same when they read the same: case and spacing do not make a second entry.
    static string Normalised(string? name) =>
        string.Join(' ', (name ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

    static string Text(params object?[] parts) => JsonSerializer.Serialize(parts);

    static PlanSnapshot Moved(PlanSnapshot snapshot, Func<CharacterId, CharacterId> placed) => snapshot with
    {
        Inputs = snapshot.Inputs with { CrafterId = snapshot.Inputs.CrafterId is { } crafter ? placed(crafter) : null },
        Plan = snapshot.Plan with
        {
            ProducerId = snapshot.Plan.ProducerId is { } producer ? placed(producer) : null,
            CraftSteps = snapshot.Plan.CraftSteps.Select(step => step with { CrafterId = step.CrafterId is { } by ? placed(by) : null }).ToArray(),
            Transfers = snapshot.Plan.Transfers.Select(line => line with { FromCharacterId = placed(line.FromCharacterId) }).ToArray(),
            Shopping = snapshot.Plan.Shopping.ToArray(),
            Assumptions = snapshot.Plan.Assumptions.ToArray(),
            Blockers = snapshot.Plan.Blockers.ToArray()
        }
    };

    // Whether the plan is one the workshop could have saved. The file is not trusted: every list, every text and
    // every number a screen or another feature reads is checked before the plan is recorded.
    static bool ValidPlan(SavedPlanBackup plan) =>
        HasEveryList(plan) && plan.SnapshotAt != default && plan.Name.Trim().Length is > 0 and <= MaxPlanNameLength &&
        plan.LongestList() <= WorkspaceImportLimits.MaxProductionPlanLines &&
        ValidSummary(plan.Snapshot) && ValidLines(plan.Snapshot) && ValidStepReferences(plan);

    static bool HasEveryList(SavedPlanBackup plan) => plan is
    {
        Name: not null, CompletedSteps: not null,
        Snapshot:
        {
            Inputs.IsValid: true, Reagents: not null,
            Plan: { CraftSteps: not null, Transfers: not null, Shopping: not null, Assumptions: not null, Blockers: not null }
        }
    };

    static bool ValidSummary(PlanSnapshot snapshot) =>
        snapshot is { OutputItemId: null or > 0, OutputQuantity: null or (>= 0 and <= MaxPlanUnits), Plan: { RecipeId: >= 0, Quantity: >= 0 and <= ProductionPlan.MaxQuantity } computed } &&
        Money(computed.NewSpendCopper) && Money(computed.KnownSpendCopper) && Money(computed.EconomicCostCopper) &&
        NamesSomebodyOrNobody(snapshot.Inputs.CrafterId) && NamesSomebodyOrNobody(computed.ProducerId) &&
        Label(snapshot.OutputName) && Label(snapshot.CatalogVersion) && Label(computed.Status) &&
        Label(computed.RecipeName) && Label(computed.ProducerName) && Note(computed.ProducerReason);

    static bool ValidLines(PlanSnapshot snapshot) =>
        snapshot.Plan.CraftSteps.All(ValidCraftStep) && snapshot.Plan.Transfers.All(ValidTransfer) && snapshot.Plan.Shopping.All(ValidPurchase) &&
        snapshot.Plan.Assumptions.All(Note) && snapshot.Plan.Blockers.All(Note) &&
        snapshot.Reagents.All(reagent => reagent is { ItemId: > 0, Quantity: >= 0 and <= MaxPlanUnits } && Label(reagent.Name)) &&
        TotalsInRange(snapshot.Reagents.Select(reagent => (reagent.ItemId, reagent.Quantity)));

    // What a plan needs of one item is the sum of its lines for that item. Each line is in range here, so the sum cannot overflow.
    static bool TotalsInRange(IEnumerable<(int ItemId, long Quantity)> lines) =>
        lines.GroupBy(line => line.ItemId).All(item => item.Sum(line => line.Quantity) <= MaxPlanUnits);

    // Step indices address purchases, then transfers, then crafts, within this snapshot.
    static bool ValidStepReferences(SavedPlanBackup plan)
    {
        var steps = plan.Snapshot.StepCount;
        return plan.CompletedSteps.All(step => step >= 0 && step < steps) && plan.CompletedSteps.Distinct().Count() == plan.CompletedSteps.Length &&
            (plan.StepInputs ?? []).All(input => input is { StepIndex: >= 0, ItemId: > 0, Quantity: >= 0 and <= MaxPlanUnits } && input.StepIndex < steps) &&
            TotalsInRange((plan.StepInputs ?? []).Select(input => (input.ItemId, input.Quantity)));
    }

    static bool ValidCraftStep(CraftStep? step) => step is { RecipeId: > 0, Crafts: >= 0 and <= MaxPlanUnits } && NamesSomebodyOrNobody(step.CrafterId) &&
        Label(step.RecipeName) && Label(step.CrafterName) && Label(step.CatalogSource) && Note(step.Note) &&
        (step.ObservedOutput is null || (step.CatalogSource == "observed" && step.ObservedOutput is { ItemId: > 0, Units: > 0 and <= MaxPlanUnits }));

    static bool ValidTransfer(TransferLine? line) => line is { ItemId: > 0, Quantity: >= 0 and <= MaxPlanUnits, FromCharacterId: not null } && NamesSomebodyOrNobody(line.FromCharacterId) &&
        Label(line.Name) && Label(line.FromName) && Label(line.ToName) && Label(line.Knowledge) && Note(line.Note);

    static bool ValidPurchase(ShoppingLine? line) => line is
        {
            ItemId: > 0, Quantity: >= 0 and <= MaxPlanUnits, UnknownRemainder: >= 0 and <= MaxPlanUnits, AvailableQuantity: null or (>= 0 and <= MaxPlanUnits)
        } && Money(line.UnitCopper) && Money(line.TotalCopper) &&
        Label(line.Name) && Label(line.Source) && Note(line.Note);

    // A character is named or it is not; the empty ID names nobody and is never written by the workshop.
    static bool NamesSomebodyOrNobody(CharacterId? character) => character is null || character.Value != Guid.Empty;

    static bool Money(long? copper) => copper is null or (>= -MaxPlanCopper and <= MaxPlanCopper);

    static bool Label(string? text) => text is { Length: <= MaxPlanLabelLength };

    static bool Note(string? text) => text is { Length: <= MaxPlanNoteLength };
}
