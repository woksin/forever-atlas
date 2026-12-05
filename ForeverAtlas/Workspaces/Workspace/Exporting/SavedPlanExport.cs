using ForeverAtlas.Workshop.Production;
using ForeverAtlas.Workshop.Production.Listing;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

/// <summary>
/// A saved production plan as it stood when it was last computed (ADR 0028, ADR 0200). The snapshot holds the steps
/// and the prices of that date, each purchase with the time its price was observed, and names characters by their ID
/// in the old workspace. An import restores it as the dated advice it is; nothing is priced again.
/// </summary>
/// <param name="Id">The plan's ID in the old workspace.</param>
/// <param name="Name">The name the player gave the plan.</param>
/// <param name="Snapshot">The computed plan, with its inputs and its prices.</param>
/// <param name="StepInputs">What each craft step consumes, or null for a plan saved before that was recorded.</param>
/// <param name="CompletedSteps">Checklist steps the player ticked off, by index within this snapshot.</param>
/// <param name="SnapshotAt">When the snapshot was computed. Its prices and holdings are no newer than this.</param>
public record SavedPlanExport(Guid Id, string Name, PlanSnapshot Snapshot, PlanStepInput[]? StepInputs, int[] CompletedSteps, DateTimeOffset SnapshotAt)
{
    internal static SavedPlanExport From(SavedPlan plan) =>
        new(plan.Id.Value, plan.Name, Whole(plan.Snapshot), plan.StepInputs, [.. (plan.CompletedSteps ?? []).Order()], plan.SnapshotAt);

    // A snapshot recorded by an older version may lack a list or a text that was added later. The file always holds
    // them, empty, so an import never has to guess; nothing that was recorded is changed.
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

    /// <summary>The longest list of lines the plan holds, the count an import caps (see <c>WorkspaceImportLimits.MaxProductionPlanLines</c>).</summary>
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
