using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Inventory.Transfers.Plan;

[ReadModel]
public record DirectTransferPlan(string? Refusal, int Reserve, long Shortage, int OmittedSources, long OmittedTentativeQuantity, IEnumerable<DirectTransferSource> Sources, long RecipientMailbox = 0)
{
    const int MaxSources = 50;

    public static async Task<DirectTransferPlan> PlanDirectTransfer(WorkspaceId workspaceId, int itemId, int quantity, CharacterId recipientId, IReadModels rm, TimeProvider clock)
    {
        if (itemId <= 0 || quantity is < 1 or > 10_000)
            return new("Choose an item and a whole quantity from 1 to 10,000.", 0, 0, 0, 0, []);

        var snapshot = await AccountSnapshot.Load(workspaceId, rm, clock);
        var characters = snapshot.Characters.ToDictionary(character => character.Id);
        if (!characters.TryGetValue(recipientId, out var recipient))
            return new("The recipient is not observed in this workspace.", 0, 0, 0, 0, []);

        // Sources are other characters' bags and bank only (IsAvailableTo for another character, ADR 0027): their mail needs
        // its own transfer step and an auction listing is not available.
        var sources = snapshot.Holdings
            .Where(h => h.ItemId == itemId && h.CharacterId != recipientId && snapshot.IsAvailableTo(h, recipientId))
            .Select(h => new DirectTransferSource(h.CharacterId, h.CharacterName, h.Location, h.Quantity, h.Knowledge, h.ObservedAt,
                string.Join(" ", TransferScope.Blockers(characters[h.CharacterId], recipient)), 0))
            .OrderByDescending(source => source.IsCandidate)
            .ThenBy(source => source.CharacterName, StringComparer.Ordinal)
            .ThenBy(source => source.CharacterId.Value)
            .ThenBy(source => source.Location, StringComparer.Ordinal)
            .ToArray();
        // Do not rely on the recipient, excluded donors or stale observations to cover the reserve.
        var reserve = snapshot.ReserveFor(itemId);
        var available = Math.Max(0, sources.Where(s => s.IsCandidate).Sum(s => s.ObservedQuantity) - reserve);
        var remaining = Math.Min(quantity, available);
        var shortage = quantity - remaining;
        var visible = new List<DirectTransferSource>();
        foreach (var source in sources.Take(MaxSources))
        {
            var tentative = source.IsCandidate ? Math.Min(remaining, source.ObservedQuantity) : 0;
            remaining -= tentative;
            visible.Add(source with { TentativeQuantity = tentative });
        }

        // Already with the recipient (fresh, non-COD mail by policy): shown, not subtracted from the requested additional copies.
        var inRecipientMailbox = snapshot.Holdings
            .Where(h => h.ItemId == itemId && h.CharacterId == recipientId && h.Location == InventoryLocation.Mail && snapshot.IsAvailableStock(h))
            .Sum(h => h.Quantity);
        return new(null, reserve, shortage, Math.Max(0, sources.Length - MaxSources), remaining, visible, inRecipientMailbox);
    }
}

public record DirectTransferSource(CharacterId CharacterId, string CharacterName, string Location, long ObservedQuantity,
    string Knowledge, DateTimeOffset? ObservedAt, string ScopeBlockers, long TentativeQuantity)
{
    internal bool IsCandidate => ScopeBlockers.Length == 0 && Knowledge == Holdings.Knowledge.Known;
}
