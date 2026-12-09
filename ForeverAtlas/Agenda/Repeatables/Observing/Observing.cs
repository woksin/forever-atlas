using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Resets;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.Repeatables.Observing;

public record RepeatableQuestReading(
    int QuestId, string? Name, ResetCadence Cadence, bool CadenceAssumed, bool AssumeResetFlag,
    bool SeenInLog, bool? CompletionFlag, DateTimeOffset? TurnedInAt, Copper? RewardCopper, int? Reputation)
{
    internal bool IsValid(DateTimeOffset observedAt) => QuestId > 0 && Enum.IsDefined(Cadence) &&
        (Name is null || ExportedTalents.IsPlainText(Name, 128)) &&
        (TurnedInAt is null || TurnedInAt > DateTimeOffset.UnixEpoch && TurnedInAt <= observedAt) &&
        (RewardCopper is null || RewardCopper.Value is >= 0 and <= 100_000_000) &&
        (Reputation is null or (>= 0 and <= 100_000));
}

public record ExportedRepeatableQuests(int Version, DateTimeOffset ObservedAt, RepeatableQuestReading[] Rows, DateTimeOffset? DailyResetAt = null)
{
    public const int CurrentVersion = 1;
    public const int MaximumRows = 32;

    internal bool IsValid() => Version == CurrentVersion && ObservedAt > DateTimeOffset.UnixEpoch &&
        (DailyResetAt is null || DailyResetAt > ObservedAt && DailyResetAt.Value - ObservedAt <= TimeSpan.FromDays(2)) &&
        Rows is { Length: <= MaximumRows } && Rows.All(row => row is not null && row.IsValid(ObservedAt)) &&
        Rows.DistinctBy(row => row.QuestId).Count() == Rows.Length;

    internal ExportedRepeatableQuests Merge(ExportedRepeatableQuests? prior) => prior is null || ObservedAt > prior.ObservedAt ? this : prior;
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("repeatable-quests-observed")]
public record RepeatableQuestsObserved(ImportBatchId ImportBatchId, ExportedRepeatableQuests Evidence);
