using System.Text.Json.Serialization;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.Splits.Costs;
using ForeverAtlas.Groups.Splits.Linking;
using ForeverAtlas.Groups.Splits.Rules;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Security;

namespace ForeverAtlas.Groups.Splits.Statement;

public record SplitStatementSeat(int Seat, long ShareCopper, int Minutes, bool Sent,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Label = null);

// The copy DTO is an allowlist. Neither member IDs, character IDs, split IDs, nor free text (instance names) belong here.
[ReadModel]
[LocalOperation(LocalAccess.DirectLoopback | LocalAccess.PrivateRead)]
public record GroupSplitStatement(SplitRule Rule, SplitStatementSeat[] Seats, long GrossCopper, long FeesCopper,
    long ReturnedDepositsCopper, long LostDepositsCopper, long CostsCopper, long DeductionsCopper, long NetCopper,
    long BankerCutCopper, long RemainderCopper, long? UnsoldEstimateCopper, long OwedCopper, bool Ready)
{
    public static async Task<GroupSplitStatement?> StatementForSplit(WorkspaceId workspaceId, GroupSplitId splitId, bool includeLabels,
        IReadModels models, GroupMembersStore members, CancellationToken token)
    {
        var split = await SplitQueries.Find(workspaceId, splitId, models, token);
        if (split is null) return null;
        return Create(split, includeLabels && !SplitQueries.IsSample(split) ? await SplitQueries.Labels(split, members, token) : null);
    }

    internal static GroupSplitStatement Create(GroupSplit split, IReadOnlyDictionary<GroupMemberId, string>? labels = null)
    {
        var amounts = SplitMath.Calculate(split);
        var seats = split.Seats.Select((seat, index) => new SplitStatementSeat(seat.Number, amounts.Shares[index], seat.Minutes, split.Sent.Any(sent => sent.Seat == seat.Number),
            labels is not null && seat.MemberId is not null ? labels.GetValueOrDefault(seat.MemberId, GroupMembersStore.ForgottenLabel) : null)).ToArray();
        return new(split.Rule, seats, amounts.GrossCopper, amounts.FeesCopper, amounts.ReturnedDepositsCopper, amounts.LostDepositsCopper,
            amounts.CostsCopper, amounts.DeductionsCopper, amounts.NetCopper, amounts.BankerCutCopper, amounts.RemainderCopper,
            split.Rule.ShowUnsoldEstimate ? amounts.UnsoldEstimateCopper : null, seats.Skip(1).Where(seat => !seat.Sent).Sum(seat => seat.ShareCopper), amounts.Ready);
    }
}

public record SplitItemView(int ItemId, int Quantity, int Sold, int VendorSold, long EstimateUnitCopper);

[ReadModel]
[LocalOperation(LocalAccess.DirectLoopback | LocalAccess.PrivateRead)]
public record SplitDetails(GroupSplit Split, GroupSplitStatement Statement, SplitItemView[] Items)
{
    public static async Task<SplitDetails?> DetailsForSplit(WorkspaceId workspaceId, GroupSplitId splitId, IReadModels models,
        GroupMembersStore members, CancellationToken token)
    {
        var split = await SplitQueries.Find(workspaceId, splitId, models, token);
        if (split is null) return null;
        var labels = SplitQueries.IsSample(split) ? null : await SplitQueries.Labels(split, members, token);
        return new(split, GroupSplitStatement.Create(split, labels), [.. split.Items.Select(item => new SplitItemView(item.ItemId, item.Quantity,
            split.Sales.Where(sale => sale.ItemId == item.ItemId).Sum(sale => sale.Quantity),
            split.Sales.Where(sale => sale.ItemId == item.ItemId && sale.IsVendor).Sum(sale => sale.Quantity),
            item.EstimateUnitCopper))]);
    }
}
