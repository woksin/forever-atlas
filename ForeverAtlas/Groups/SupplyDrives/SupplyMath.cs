using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.SupplyDrives.Listing;

namespace ForeverAtlas.Groups.SupplyDrives;

/// <summary>What one member handed in for a line, and what the member still has promised.</summary>
public record SupplyMemberTotal(GroupMemberId MemberId, long HandedIn, long Promised);

/// <summary>The sums of one line. Promised never includes what the same member has already handed in.</summary>
public record SupplyTotals(long HandedIn, long Promised, long Open, long Extra, SupplyMemberTotal[] Members);

internal static class SupplyMath
{
    // The order counts: a hand-in only reduces what the same member had promised before it.
    internal static SupplyTotals Totals(SupplyNeed need, IEnumerable<SupplyEntry> entries)
    {
        SupplyMemberTotal[] members = [.. entries.Where(entry => entry.NeedId == need.Id && !entry.Withdrawn)
            .GroupBy(entry => entry.MemberId)
            .Select(group => group.Aggregate(new SupplyMemberTotal(group.Key, 0, 0), (total, entry) => entry.Kind == SupplyEntryKind.HandIn
                ? total with { HandedIn = total.HandedIn + entry.Amount, Promised = Math.Max(0, total.Promised - entry.Amount) }
                : total with { Promised = total.Promised + entry.Amount }))];
        var handedIn = members.Sum(member => member.HandedIn);
        var promised = members.Sum(member => member.Promised);
        var open = need.Amount - handedIn - promised;
        return new(handedIn, promised, Math.Max(0, open), Math.Max(0, -open), members);
    }
}
