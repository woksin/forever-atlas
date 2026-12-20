using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Groups.Splits;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Groups.Splits.Closing;
using ForeverAtlas.Groups.Splits.Costs;
using ForeverAtlas.Groups.Splits.Linking;
using ForeverAtlas.Groups.Splits.Payouts;
using ForeverAtlas.Groups.Splits.Pot;
using ForeverAtlas.Groups.Splits.Rules;
using ForeverAtlas.Groups.Splits.Seats;
using ForeverAtlas.Groups.Splits.Starting;
using ForeverAtlas.Ledger.Gdkp;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Ledger.GroupSplits.Backup;

[Scoped]
public sealed class GroupSplitsSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "The group splits section is not something Forever Atlas would have exported, so nothing was imported.";
    static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    public string Name => "groupSplits";
    public int MaximumEntries => SplitChange.MaxSplits;
    public IReadOnlyList<string> DependsOn => ["characterIdentities"];
    public WorkspaceBackupPosition Position => new(Restore: 630, Compare: -1, NotMerged: 170);
    public IReadOnlyList<BackupMergeGroup> MergeGroups => [];
    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        new([Name], MaximumEntries, 2000), new([Name, "*", "minutes"], 40, 2010), new([Name, "*", "sent"], 39, 2020),
        new([Name, "*", "items"], SplitChange.MaxRows, 2030), new([Name, "*", "sales"], SplitChange.MaxRows, 2040),
        new([Name, "*", "costs"], SplitChange.MaxRows, 2050)
    ];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        if (context.IsDemo || context.Audience == BackupAudience.MergeSnapshot) return null;
        var splits = await models.Current<GroupSplit>(split => split.WorkspaceId == context.Workspace).WaitAsync(cancellationToken);
        var rows = splits.Where(split => context.SelectedCharacterIds.Contains(split.CharacterId.Value))
            .OrderBy(split => split.Id.Value).Select(SplitExport.From).ToArray();
        return rows.Length == 0 ? null : JsonSerializer.SerializeToElement(rows, _json);
    }

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;
    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<SplitExport[]>(_json);
    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [];
    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(Array.Empty<SplitExport>());

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        if (context.IsMerge) return new([], 0, "");
        var rows = value.Deserialize<SplitExport[]>(_json);
        if (rows is null || rows.Length > MaximumEntries || rows.Any(row => row is null || !row.Valid()) || rows.Select(row => row.Id).Distinct().Count() != rows.Length)
            return new([], 0, "") { Refusal = Invalid };
        var events = new List<EventForEventSourceId>();
        var skipped = 0;
        foreach (var row in rows)
        {
            if (context.Entered(row.Character) is not { } character) { skipped++; continue; }
            var split = row.For(context.Workspace, character, context.Old(row.Id));
            var amounts = SplitMath.Calculate(split);
            if ((!amounts.Ready && (row.ClosedAt is not null || row.Sent.Length > 0)) || row.Sent.Any(sent => amounts.Shares[sent.Seat - 1] <= 0))
                return new([], 0, "") { Refusal = Invalid };
            events.AddRange(row.Events(split, amounts));
            if (context.CheckEventBudget(events.Count) is { } refusal) return new([], 0, "") { Refusal = refusal };
        }
        return new(events, skipped, "groupSplitsCharacterUnavailable") { Summaries = [new(Name, rows.Length - skipped, skipped)] };
    }
}

// The workspace backup deliberately omits member references and labels. Evidence keys identify only sale records;
// the optional farm relation is detached on restore because imported farm sessions use destination-local IDs.
internal record SplitExport(Guid Id, Guid Character, string Instance, string Date, int[] Minutes, SplitRule Rule,
    SplitItem[] Items, SplitSale[] Sales, SplitCost[] Costs, SplitSentPayout[] Sent, DateTimeOffset? ClosedAt)
{
    internal static SplitExport From(GroupSplit split) => new(split.Id.Value, split.CharacterId.Value, split.Instance, split.Date,
        [.. split.Seats.Select(seat => seat.Minutes)], split.Rule, split.Items, split.Sales, split.Costs, split.Sent, split.ClosedAt);

    internal bool Valid() => Id != Guid.Empty && Character != Guid.Empty && SplitChange.Plain(Instance, 120) && GdkpRaidDate.IsValid(new(Date)) &&
        Minutes is { Length: >= 2 and <= 40 } && Minutes.All(minute => minute is >= 0 and <= 10_080) &&
        Rule is { BankerCutPercent: >= 0 and <= 20 } && Enum.IsDefined(Rule.Weighting) &&
        Items is { Length: <= SplitChange.MaxRows } && Items.All(item => item is { ItemId: > 0, Quantity: > 0 and <= SplitChange.MaxQuantity,
            EstimateUnitCopper: >= 0 and <= SplitChange.MaxEstimateUnitCopper }) && Items.Select(item => item.ItemId).Distinct().Count() == Items.Length &&
        ValidSales() && Costs is { Length: <= SplitChange.MaxRows } && Costs.All(cost => cost is { Copper: > 0 and <= SplitChange.MaxCopper } &&
            cost.Id != Guid.Empty && Enum.IsDefined(cost.Kind)) && Costs.Select(cost => cost.Id).Distinct().Count() == Costs.Length &&
        Sent is { Length: <= 39 } && Sent.All(sent => sent is not null && sent.Seat >= 2 && sent.Seat <= Minutes.Length &&
            sent.SentAt > DateTimeOffset.UnixEpoch && (ClosedAt is null || sent.SentAt <= ClosedAt)) &&
        Sent.Select(sent => sent.Seat).Distinct().Count() == Sent.Length && (ClosedAt is null || ClosedAt > DateTimeOffset.UnixEpoch);

    bool ValidSales() => Sales is { Length: <= SplitChange.MaxRows } && Sales.All(sale => sale is not null && SplitSaleEvidence.Valid(sale)) &&
        Sales.Select(sale => sale.Key).Distinct(StringComparer.Ordinal).Count() == Sales.Length && Sales.GroupBy(sale => sale.ItemId)
            .All(group => group.Sum(sale => sale.Quantity) <= (Items.SingleOrDefault(item => item.ItemId == group.Key)?.Quantity ?? 0));

    internal GroupSplit For(WorkspaceId workspace, CharacterId character, string source) =>
        new(new(ObservationIdentifier.For("restored-group-split", workspace, source)), workspace, character, Instance, Date,
            Minutes.Length, null, Rule, [.. Minutes.Select((minutes, index) => new SplitSeat(index + 1, Minutes: minutes))], Items, Sales, Costs, Sent, ClosedAt);

    internal IEnumerable<EventForEventSourceId> Events(GroupSplit split, SplitAmounts amounts)
    {
        yield return new(split.Id, new GroupSplitStarted(split.WorkspaceId, split.CharacterId, Instance, Date, split.SeatCount));
        yield return new(split.WorkspaceId, new WorkspaceGroupSplitIndexed(split.Id.Value));
        yield return new(split.Id, new GroupSplitRuleSet(Rule));
        foreach (var seat in split.Seats.Where(seat => seat.Minutes > 0)) yield return new(split.Id, new GroupSplitSeatTimeRecorded(seat.Number, seat.Minutes));
        foreach (var item in Items) yield return new(split.Id, new GroupSplitPotItemAdded(item));
        foreach (var sale in Sales) yield return new(split.Id, new GroupSplitSaleLinked(sale));
        foreach (var cost in Costs) yield return new(split.Id, new GroupSplitCostRecorded(cost));
        foreach (var sent in Sent)
            foreach (var @event in GroupSplitCash.RecordPayout(split, sent.Seat, amounts.Shares[sent.Seat - 1], sent.SentAt)) yield return @event;
        if (ClosedAt is { } closed) yield return new(split.Id, new GroupSplitClosed(closed));
    }
}
