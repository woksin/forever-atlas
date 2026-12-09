using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Quests.RewardChoices;

public record QuestRewardChoice(int Index, int? ItemId, int? Quantity, long? VendorUnitCopper, int? BindType)
{
    internal const long MaximumSafeCopper = 9_007_199_254_740_991;

    internal bool IsValid() => Index is > 0 and <= QuestRewardOffer.MaximumChoices && (ItemId is null or > 0) &&
        (Quantity is null or (> 0 and <= 1_000_000)) && (VendorUnitCopper is null or (>= 0 and <= MaximumSafeCopper)) &&
        (BindType is null or (>= 0 and <= 10)) && (ItemId.HasValue || (VendorUnitCopper is null && BindType is null));
}

public record QuestRewardOffer(string Id, int QuestId, string QuestTitle, DateTimeOffset At, QuestRewardChoice[] Choices)
{
    public const int MaximumChoices = 16;

    internal bool IsValid(DateTimeOffset observedAt) => Id is not null && ExportedTalents.IsPlainText(Id, 80) && QuestId > 0 &&
        QuestTitle is not null && ExportedTalents.IsPlainText(QuestTitle, 256) && At > DateTimeOffset.UnixEpoch && At <= observedAt &&
        Choices is { Length: > 0 and <= MaximumChoices } && Choices.All(choice => choice is not null && choice.IsValid()) &&
        Choices.Select(choice => choice.Index).Order().SequenceEqual(Enumerable.Range(1, Choices.Length));
}

public record ExportedQuestRewardOffers(int Version, DateTimeOffset ObservedAt, QuestRewardOffer[] Rows)
{
    public const int MaximumRows = 24;

    internal bool IsValid() => Version == 1 && ObservedAt > DateTimeOffset.UnixEpoch && Rows is { Length: > 0 and <= MaximumRows } &&
        Rows.All(row => row is not null && row.IsValid(ObservedAt)) && Rows.DistinctBy(row => row.Id).Count() == Rows.Length;

    internal ExportedQuestRewardOffers Merge(ExportedQuestRewardOffers? prior)
    {
        if (prior is null) return this;
        var latest = ObservedAt >= prior.ObservedAt ? this : prior;
        var earlier = latest == this ? prior : this;
        return new(1, latest.ObservedAt, [.. latest.Rows.Concat(earlier.Rows).DistinctBy(row => row.Id)
            .OrderByDescending(row => row.At).ThenBy(row => row.Id, StringComparer.Ordinal).Take(MaximumRows)]);
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("quest-reward-offers-observed")]
public record QuestRewardOffersObserved(ImportBatchId ImportBatchId, ExportedQuestRewardOffers Evidence);
