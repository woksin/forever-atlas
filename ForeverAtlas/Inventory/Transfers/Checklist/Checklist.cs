using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Exporting;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.MailRouting.Planning;
using ForeverAtlas.Inventory.OutgoingMail.Transit;
using ForeverAtlas.Inventory.Reservations.Listing;
using ForeverAtlas.Inventory.Stock.Claims;
using ForeverAtlas.Inventory.Storage.Capacity;
using ForeverAtlas.Market.Selling.Advisor;
using ForeverAtlas.Progression.Gear.GearSets;
using ForeverAtlas.Staleness;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Inventory.Transfers.Checklist;

/// <summary>A read-only checklist for one item and recipient. Separate previews do not allocate stock to each other.</summary>
[ReadModel]
public record TransferChecklist(
    TransferNeed Need, string Status, long? LocalQuantity, long? Shortfall, long PlannedQuantity,
    ObservedSectionAge RecipientBags, ObservedSectionAge RecipientBank, MailCapacitySpace RecipientSpace,
    DateTimeOffset EvaluatedAt, DateTimeOffset? StackSizeObservedAt, DateTimeOffset? MailObservedAt, bool IsDemo, TransferChecklistStep[] Steps)
{
    [NotAnExport("Reads a workspace transfer checklist for the in-app planning view.")]
    public static async Task<TransferChecklist?> TransferChecklistForItem(
        WorkspaceId workspaceId, CharacterId recipientId, int itemId, IReadModels models, TimeProvider clock)
    {
        if (itemId <= 0 || await TransferRoster.Load(workspaceId, recipientId, models) is not { } roster) return null;
        var intent = await TransferIntent.Load(workspaceId, roster.Characters, models);
        if (intent.NeedFor(recipientId, itemId) is not { } need) return null;
        var now = clock.GetUtcNow();
        var outgoing = (await models.Current<CharacterOutgoingMail>(row => row.WorkspaceId == workspaceId)).ToDictionary(row => row.Id);
        var recipient = ObservedStock.Of(roster.Recipient, now, outgoing.GetValueOrDefault(recipientId));
        var capacities = (await models.Current<CharacterStorageCapacity>(row => row.WorkspaceId == workspaceId)).ToDictionary(row => row.Id);
        var space = MailCapacity.Space(capacities.GetValueOrDefault(recipientId)?.Bags, InventoryContainer.Bags, now);
        var item = (await models.GetInstanceById<ItemInfo>(ItemInfoId.For(workspaceId, itemId).Value))?.Observation;
        var stackRead = item is { StackSize: > 0 } && item.ObservedAt <= now ? item : null;
        var plan = new TransferChecklist(need, "stockUnknown", null, null, 0,
            recipient.Bags.Age, recipient.Bank.Age, space, now, stackRead?.ObservedAt, null, roster.Recipient.IsDemo, []);
        plan = CheckPrerequisites(plan, recipient, roster, outgoing);
        if (plan.Status != "eligible") return plan;

        var stock = new ChecklistStock(itemId, roster, intent, now, stackRead?.StackSize);
        var protection = await GetProtection(workspaceId, plan, roster, intent, models);
        if (protection.InGearSet) return plan with { Status = "gearSet" };
        var donors = stock.Read(outgoing, capacities);
        var limit = stock.Limit(donors, plan.Shortfall.GetValueOrDefault(), protection.CountedClaims);
        var steps = ChecklistSelection.Choose(stock.Offers(donors), MailCapacity.CurrentFree(space).GetValueOrDefault(), limit, stackRead?.StackSize);
        return plan with { Status = steps.Length == 0 ? "noRoute" : "estimated", Steps = steps, PlannedQuantity = steps.Sum(step => step.Quantity) };
    }

    static TransferChecklist CheckPrerequisites(TransferChecklist plan, ObservedStock recipient, TransferRoster roster,
        IReadOnlyDictionary<CharacterId, CharacterOutgoingMail> outgoing)
    {
        var now = plan.EvaluatedAt;
        if (!Complete(plan.RecipientBags, now) || !Complete(plan.RecipientBank, now)) return plan;

        var itemId = plan.Need.ItemId;
        if (!ChecklistStock.IsBankCurrent(recipient.Bank, outgoing.GetValueOrDefault(roster.Recipient.Id), itemId, now)) return plan;
        var localQuantity = recipient.Quantity(itemId);
        var shortfall = Math.Max(0, plan.Need.Quantity - localQuantity);
        plan = plan with { LocalQuantity = localQuantity, Shortfall = shortfall };
        if (shortfall == 0) return plan with { Status = "covered" };
        if (MailEvidence(roster, itemId, outgoing.Values, now) is { } mail)
            return plan with { Status = "checkMail", MailObservedAt = mail };
        var status = MailCapacity.CurrentFree(plan.RecipientSpace) switch
        {
            null => "capacityUnknown",
            0 => "bagsFull",
            _ => "eligible"
        };
        return plan with { Status = status };
    }

    static async Task<(bool InGearSet, long CountedClaims)> GetProtection(WorkspaceId workspaceId, TransferChecklist plan,
        TransferRoster roster, TransferIntent intent, IReadModels models)
    {
        var itemId = plan.Need.ItemId;
        var reserves = await models.Current<ItemReserve>(reserve => reserve.WorkspaceId == workspaceId && reserve.ItemId == itemId);
        var snapshot = new AccountSnapshot(roster.Characters, [.. reserves], [], plan.EvaluatedAt);
        var sets = await models.Current<CharacterGearSets>(row => row.WorkspaceId == workspaceId);
        if (SellStock.GearSetItems(snapshot, sets).ContainsKey(itemId)) return (true, 0);
        var claims = await StockClaimSources.Load(workspaceId, snapshot, new([], intent.Restock, intent.Plans), models);
        return (false, claims.ForItem(itemId).Sum(claim => claim.CountedQuantity));
    }

    static DateTimeOffset? MailEvidence(TransferRoster roster, int itemId, IEnumerable<CharacterOutgoingMail> outgoing, DateTimeOffset now)
    {
        // Mail never becomes a donor. Check for a pending top-up instead of suggesting a duplicate send.
        if (roster.Recipient.Mail is { ObservedAt: { } at } inbox && RecentMail(at, now) &&
            inbox.Items?.Any(item => item.ItemId == itemId && item.Quantity > 0) == true) return at;
        return InTransitMailRules.Compose(outgoing, roster.Characters, now)
            .Where(mail => mail.RecipientId == roster.Recipient.Id && mail.Items.Any(item => item.ItemId == itemId))
            .Select(mail => (DateTimeOffset?)mail.SentAt).FirstOrDefault();
    }

    internal static bool RecentMail(DateTimeOffset at, DateTimeOffset now) => at <= now && now - at <= StalenessLimits.Mailbox;

    internal static bool Fresh(ObservedSectionAge age, DateTimeOffset now) =>
        age.Knowledge == Knowledge.Known && age.ObservedAt <= now;

    static bool Complete(ObservedSectionAge age, DateTimeOffset now) =>
        age.Completeness == SectionCompleteness.Complete && Fresh(age, now);
}

[ReadModel]
public record TransferNeed(int ItemId, string? ItemName, long Restock, long Goal, long Craft)
{
    public long Quantity => Math.Max(Restock, Goal) + Craft;

    [NotAnExport("Reads recipient needs for the in-app transfer planner.")]
    public static async Task<IEnumerable<TransferNeed>> TransferNeedsForRecipient(
        WorkspaceId workspaceId, CharacterId recipientId, IReadModels models)
    {
        if (await TransferRoster.Load(workspaceId, recipientId, models) is not { } roster) return [];
        var intent = await TransferIntent.Load(workspaceId, roster.Characters, models);
        return intent.ForRecipient(recipientId);
    }
}

public record TransferChecklistStep(
    CharacterId SourceId, string SourceName, long Quantity, long FromBank,
    DateTimeOffset? BagsObservedAt, DateTimeOffset? BankObservedAt, DateTimeOffset? PickupSpaceObservedAt);

internal sealed record TransferRoster(CharacterDetail Recipient, CharacterDetail[] Characters)
{
    internal static async Task<TransferRoster?> Load(WorkspaceId workspaceId, CharacterId recipientId, IReadModels models)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet || recipientId is null || recipientId == CharacterId.NotSet ||
            await models.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false } workspace) return null;
        var aliases = (workspace.IdentityRoutes ?? []).Select(route => route.AliasCharacterId).ToHashSet();
        var rows = await models.Current<CharacterDetail>(row => row.WorkspaceId == workspaceId && row.RetiredAt == null);
        var own = rows.Where(row => row.IsDemo == workspace.IsDemo && !aliases.Contains(row.Id.Value)).ToArray();
        return own.FirstOrDefault(row => row.Id == recipientId) is { } recipient ? new(recipient, own) : null;
    }
}
