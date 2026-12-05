using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.OutgoingMail.Transit;
using ForeverAtlas.Workshop.Production;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Inventory.MailRouting.WaitingPlans;

/// <summary>
/// A saved production plan with transfer steps that are not ticked off and whose materials are still observed on
/// the other character. The steps and quantities are those of the plan's snapshot; only the holding is read now.
/// </summary>
/// <param name="SnapshotAt">When the plan was last computed. Its transfer steps are as old as this.</param>
[ReadModel]
public record PlanWaitingOnAlts(PlanId PlanId, string PlanName, DateTimeOffset SnapshotAt, IEnumerable<WaitingMaterial> Materials)
{
    public static ISubject<IEnumerable<PlanWaitingOnAlts>> PlansWaitingOnAlts(WorkspaceId workspaceId, IReadModels rm, TimeProvider clock) =>
        Observable.CombineLatest(
                rm.Observe<SavedPlan>(plan => plan.WorkspaceId == workspaceId),
                rm.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId),
                rm.Observe<CharacterOutgoingMail>(mail => mail.WorkspaceId == workspaceId),
                (plans, characters, outgoing) => WaitingPlanRules.Compose([.. plans], [.. characters], clock.GetUtcNow(), outgoing))
            .AsLiveQuery();
}

/// <summary>
/// One planned transfer that is still open.
/// </summary>
/// <param name="PlannedQuantity">What the plan asked to move.</param>
/// <param name="ObservedOnSource">What the holder's observed bags and bank show now. Null when neither was observed.</param>
/// <param name="OldestObservedAt">The older of the holder's bag and bank observations. Null when one of them has no date.</param>
public record WaitingMaterial(
    int ItemId,
    string Name,
    long PlannedQuantity,
    string FromName,
    string ToName,
    long? ObservedOnSource,
    DateTimeOffset? OldestObservedAt);

static class WaitingPlanRules
{
    internal static IEnumerable<PlanWaitingOnAlts> Compose(SavedPlan[] plans, CharacterDetail[] characters, DateTimeOffset now,
        IEnumerable<CharacterOutgoingMail>? outgoing = null)
    {
        var outgoingById = (outgoing ?? []).ToDictionary(mail => mail.Id);
        var stock = characters.ToDictionary(character => character.Id,
            character => ObservedStock.Of(character, now, outgoingById.GetValueOrDefault(character.Id)));
        return [.. plans.Where(plan => !plan.IsArchived)
            .OrderBy(plan => plan.Name, StringComparer.Ordinal).ThenBy(plan => plan.Id.Value)
            .Select(plan => new PlanWaitingOnAlts(plan.Id, plan.Name, plan.SnapshotAt, [.. Materials(plan, stock)]))
            .Where(plan => plan.Materials.Any())];
    }

    static IEnumerable<WaitingMaterial> Materials(SavedPlan plan, Dictionary<CharacterId, ObservedStock> stock)
    {
        // Step indices address purchases, then transfers, then crafts, in their saved order.
        var index = plan.Snapshot.Plan.Shopping.Count();
        foreach (var transfer in plan.Snapshot.Plan.Transfers)
        {
            var isOpen = !plan.CompletedSteps.Contains(index++);
            if (!isOpen || !stock.TryGetValue(transfer.FromCharacterId, out var held)) continue;
            var observed = held.Quantity(transfer.ItemId);
            // Fully observed and gone: the material was moved or used, whatever the checklist says.
            if (observed == 0 && held.IsFullyObserved) continue;
            var dates = new[] { held.Bags.Age, held.Bank.Age }.Where(age => age.IsObserved).Select(age => age.ObservedAt).ToArray();
            yield return new(transfer.ItemId, transfer.Name, transfer.Quantity, transfer.FromName, transfer.ToName,
                held.IsObserved ? observed : null, dates.Length == 0 || dates.Contains(null) ? null : dates.Min());
        }
    }
}
