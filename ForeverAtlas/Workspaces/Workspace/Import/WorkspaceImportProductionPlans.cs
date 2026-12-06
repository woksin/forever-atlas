using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workshop.Production;
using ForeverAtlas.Workshop.Production.Plan;
using ForeverAtlas.Workshop.Production.Saving;
using ForeverAtlas.Workshop.Production.Tracking;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        const int MaxPlanNameLength = 120;
        const int MaxPlanLabelLength = 1000;
        const int MaxPlanNoteLength = 8000;

        // The planner stops at 50 million material units for a whole plan. A file may hold no quantity, and no total
        // for one item, above this: sums over a plan's lines, and over every plan that needs an item, stay far from overflow.
        const long MaxPlanUnits = 1_000_000_000_000;

        // Likewise for money: no price or spend in a plan is beyond this many copper, in either direction.
        const long MaxPlanCopper = 1_000_000_000_000_000;

        // A saved plan is restored as the advice it was on its saved date (ADR 0028, ADR 0200): the snapshot is recorded
        // as the file holds it, with the time it was computed, and nothing is priced again. Only the characters it
        // names are moved to their IDs in this workspace. A plan that names a character this workspace cannot place
        // is left out whole, so no step points at a character that is not there.
        string? AddProductionPlans()
        {
            if (export.ProductionPlans is not { Length: > 0 } plans) return null;
            if (plans.Length > WorkspaceImportLimits.MaxProductionPlans) return $"The saved production plans section {Invalid}";

            var seen = new HashSet<Guid>();
            var restored = 0;
            foreach (var plan in plans)
            {
                if (plan is null || plan.Id == Guid.Empty || !seen.Add(plan.Id)) return $"A saved production plan {Invalid}";
                if (!ValidPlan(plan)) return $"The saved production plan \"{Shown(plan.Name)}\" {Invalid}";

                var named = plan.Characters().ToArray();
                var placed = named.ToDictionary(old => old, Entered);
                if (placed.Values.Any(character => character is null))
                {
                    Warn(WorkspaceImportWarnings.ProductionPlanCharacterNotFound);
                    continue;
                }

                // A merge plans nothing for a character that is off the roster, and moves no step to another character (ADR 0191).
                // A new workspace restores the plan as it was, on the kept character where the file itself links one away.
                if (seed is not null && named.Any(old => IsLinkedAway(old) || IsRetiredHere(placed[old]!)))
                {
                    Warn(WorkspaceImportWarnings.ProductionPlanCharacterRetired);
                    continue;
                }

                var snapshot = Moved(plan.Snapshot, character => placed[character.Value]!);
                var id = new PlanId(ObservationIdentifier.For("imported-production-plan", workspace, Old(plan.Id)));
                var revision = ObservationIdentifier.For("imported-production-plan-revision", workspace, Old(plan.Id));
                // The fingerprint is of the snapshot as recorded here, so a later preview is compared with what this workspace holds.
                Events.Add(new(id, new PlanSaved(workspace, plan.Name.Trim(), snapshot, revision, snapshot.Fingerprint(plan.StepInputs ?? []), plan.SnapshotAt))
                {
                    Occurred = plan.SnapshotAt
                });
                if (plan.StepInputs is { } inputs)
                    Events.Add(new(id, new ProductionPlanStepInputsRecorded(revision, inputs)) { Occurred = plan.SnapshotAt });
                // When a step was ticked off is not in the file; that it was is.
                Events.AddRange(plan.CompletedSteps.Order().Select(step => new EventForEventSourceId(id, new PlanStepCompleted(revision, step))));
                Events.Add(new(workspace, new WorkspaceProductionPlanIndexed(id.Value)));
                restored++;
                if (TooManyEvents() is { } tooMany) return tooMany;
            }

            Sections.Add(new(WorkspaceImportSections.ProductionPlans, restored, plans.Length - restored));
            return null;
        }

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
        static bool ValidPlan(SavedPlanExport plan) =>
            HasEveryList(plan) && plan.SnapshotAt != default && plan.Name.Trim().Length is > 0 and <= MaxPlanNameLength &&
            plan.LongestList() <= WorkspaceImportLimits.MaxProductionPlanLines &&
            ValidSummary(plan.Snapshot) && ValidLines(plan.Snapshot) && ValidStepReferences(plan);

        static bool HasEveryList(SavedPlanExport plan) => plan is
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

        // What a plan needs of one item is the sum of its lines for that item: the step inputs, or the reagents of a
        // plan saved before step inputs were recorded. Each line is in range here, so the sum cannot overflow.
        static bool TotalsInRange(IEnumerable<(int ItemId, long Quantity)> lines) =>
            lines.GroupBy(line => line.ItemId).All(item => item.Sum(line => line.Quantity) <= MaxPlanUnits);

        // Step indices address purchases, then transfers, then crafts, within this snapshot.
        static bool ValidStepReferences(SavedPlanExport plan)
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
}
