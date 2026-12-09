using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Collections.Goals;

namespace ForeverAtlas.Goals.Tree;

/// <summary>
/// The player's statement of what a goal asks for. Only the fields of the chosen measure are set:
/// Gold: <see cref="GoldGoalId"/>. Level: <see cref="Amount"/> (level). Reputation: <see cref="FactionId"/> and
/// <see cref="Standing"/>. ProfessionSkill: <see cref="ProfessionKey"/> and <see cref="Amount"/> (skill).
/// ItemsHeld: <see cref="ItemId"/> and <see cref="Amount"/> (quantity). Collection: <see cref="CollectionKind"/>
/// and <see cref="CollectibleId"/>. Manual and SubGoals: nothing.
/// </summary>
public record GoalTarget(
    GoalMeasure Measure,
    Guid? GoldGoalId = null,
    int? FactionId = null,
    ReputationStanding? Standing = null,
    string? ProfessionKey = null,
    int? ItemId = null,
    CollectionKind? CollectionKind = null,
    int? CollectibleId = null,
    long? Amount = null)
{
    public const int MaximumProfessionKeyLength = 80;

    // Input sanity only. Level and skill caps are not verified for Forever, so no game cap is assumed.
    public const long MaximumAmount = 1_000_000_000;

    public static readonly GoalTarget Manual = new(GoalMeasure.Manual);

    /// <summary>
    /// Whether the measure needs at least one owner character to be evaluated.
    /// </summary>
    public bool NeedsOwner => Measure is GoalMeasure.Level or GoalMeasure.Reputation or GoalMeasure.ProfessionSkill;

    /// <summary>
    /// The first reason the target cannot be evaluated as stated, or null when it is well formed.
    /// </summary>
    public string? Problem() => Measure switch
    {
        GoalMeasure.Manual or GoalMeasure.SubGoals => null,
        GoalMeasure.Gold => GoldGoalId is null || GoldGoalId == Guid.Empty ? "Choose a gold goal." : null,
        GoalMeasure.Level => AmountProblem("level"),
        GoalMeasure.Reputation => FactionId is null or <= 0 ? "Choose a faction." :
            Standing is null or ReputationStanding.Unknown || !Enum.IsDefined(Standing.Value) ? "Choose a standing." : null,
        GoalMeasure.ProfessionSkill => string.IsNullOrWhiteSpace(ProfessionKey) || ProfessionKey.Length > MaximumProfessionKeyLength
            ? "Choose a profession." : AmountProblem("skill"),
        GoalMeasure.ItemsHeld => ItemId is null or <= 0 ? "Enter an item id." : AmountProblem("quantity"),
        GoalMeasure.Collection => CollectionKind is null || !Enum.IsDefined(CollectionKind.Value) || CollectibleId is null or <= 0
            ? "Choose a collection target." : null,
        _ => "Choose what the goal is measured against."
    };

    /// <summary>
    /// The target reduced to the fields its measure uses, so a stored goal never carries stray values.
    /// </summary>
    public GoalTarget Normalized() => Measure switch
    {
        GoalMeasure.SubGoals => new(Measure),
        GoalMeasure.Gold => new(Measure, GoldGoalId: GoldGoalId),
        GoalMeasure.Level => new(Measure, Amount: Amount),
        GoalMeasure.Reputation => new(Measure, FactionId: FactionId, Standing: Standing),
        GoalMeasure.ProfessionSkill => new(Measure, ProfessionKey: ProfessionKey!.Trim(), Amount: Amount),
        GoalMeasure.ItemsHeld => new(Measure, ItemId: ItemId, Amount: Amount),
        GoalMeasure.Collection => new(Measure, CollectionKind: CollectionKind, CollectibleId: CollectibleId),
        _ => Manual
    };

    string? AmountProblem(string what) => Amount is null or < 1 or > MaximumAmount ? $"Enter the {what} to reach." : null;
}
