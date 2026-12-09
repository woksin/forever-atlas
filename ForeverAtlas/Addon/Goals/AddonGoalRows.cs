using System.Globalization;
using System.Text;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Overview;

namespace ForeverAtlas.Addon.Goals;

internal sealed record AddonGoalOwner(Guid CharacterId, string? Name);

internal sealed record AddonGoalRow(
    string Name, string Measure, string State, string? Subject, long? Observed, long? Required, long? Shortfall,
    bool IsLowerBound, bool HasMissingObservations, long? Deadline, AddonGoalOwner[] Owners, string[] Hints)
{
    public int? ItemId { get; init; }
}

internal static class AddonGoalRows
{
    const int MaximumGoals = 200;
    const int MaximumOwners = 20;
    const int MaximumHints = 5;
    const int MaximumLabel = 80;
    const int MaximumHint = 160;
    const long MaximumExactInteger = 9007199254740991;
    static readonly Dictionary<GoalStepKind, string> _generalHints = new()
    {
        [GoalStepKind.ImportObservation] = "Import a fresh observation in Atlas.",
        [GoalStepKind.SetGoldGoal] = "Set the linked gold goal in Atlas.",
        [GoalStepKind.ReviewGoldPace] = "Review the gold goal's pace in Atlas.",
        [GoalStepKind.FarmGold] = "Review gold farming options in Atlas.",
        [GoalStepKind.BuyOnMarket] = "Review the remaining items on the Atlas Market page.",
        [GoalStepKind.CraftInWorkshop] = "Review crafting options in Atlas Workshop.",
        [GoalStepKind.AddCollectionTarget] = "Set the linked collection target in Atlas.",
        [GoalStepKind.PlanCollection] = "Review the collection plan in Atlas.",
        [GoalStepKind.MarkDone] = "When finished, mark the goal done in Atlas."
    };

    internal static AddonGoalRow[] From(GoalTreeOverview overview, CharacterId character, IReadOnlyDictionary<CharacterId, string> names) =>
        [.. overview.Goals.Where(goal => goal.State is GoalState.Unknown or GoalState.Open)
            .Where(goal => !goal.Owners.Any() || goal.Owners.Contains(character))
            .Take(MaximumGoals + 1)
            .Select(goal => ToRow(goal, names))];

    internal static bool WithinLimits(AddonGoalRow[] goals) => goals.Length <= MaximumGoals && goals.All(goal =>
        goal.Owners.Length <= MaximumOwners && FitsNumber(goal.Observed) && FitsNumber(goal.Required) && FitsNumber(goal.Shortfall));

    static AddonGoalRow ToRow(AccountGoalProgress goal, IReadOnlyDictionary<CharacterId, string> names) => new(
        Plain(goal.Name, MaximumLabel) ?? "Unnamed goal",
        // The v1 cache has no sub-goal measure. Unfinished checklist goals have no observable target.
        (goal.Target.Measure == GoalMeasure.SubGoals ? GoalMeasure.Manual : goal.Target.Measure).ToString(),
        goal.State.ToString(),
        Subject(goal),
        goal.Observed,
        goal.Required,
        GoalTreeMath.Shortfall(goal.Observed, goal.Required),
        goal.IsLowerBound,
        goal.UnknownOwners > 0,
        goal.Deadline?.ToUnixTimeSeconds(),
        [.. goal.Owners.Take(MaximumOwners + 1).Select(owner => new AddonGoalOwner(owner.Value, Plain(names.GetValueOrDefault(owner), MaximumLabel)))],
        [.. goal.NextSteps.Take(MaximumHints).Select(step => Plain(Hint(step, names), MaximumHint)!)])
        {
            ItemId = goal.Target.Measure == GoalMeasure.ItemsHeld && goal.Target.ItemId is > 0 ? goal.Target.ItemId : null
        };

    static string? Subject(AccountGoalProgress goal) => Plain(goal.SubjectName, MaximumLabel) ?? (goal.Target.Measure switch
    {
        GoalMeasure.ItemsHeld when goal.Target.ItemId is { } item => FormattableString.Invariant($"Item #{item}"),
        GoalMeasure.Reputation when goal.Target.FactionId is { } faction => FormattableString.Invariant($"Faction #{faction}"),
        GoalMeasure.Collection when goal.Target.CollectibleId is { } collectible => FormattableString.Invariant($"{goal.Target.CollectionKind} #{collectible}"),
        _ => null
    });

    static string Hint(GoalStep step, IReadOnlyDictionary<CharacterId, string> names)
    {
        if (_generalHints.TryGetValue(step.Kind, out var general)) return general;
        var label = Plain(step.Name, MaximumLabel);
        var row = step.Kind switch
        {
            GoalStepKind.ShoppingNeed => $"Review the shopping need in Atlas: {label}.",
            GoalStepKind.MailRoute => $"Review the mail route to {label} in Atlas.",
            GoalStepKind.RestockTarget => $"Review the restock target for {label} in Atlas.",
            GoalStepKind.Recipe => $"Review the recipe in Atlas: {label}.",
            GoalStepKind.ProductionPlan => $"Review the production plan in Atlas: {label}.",
            GoalStepKind.FarmRoute => $"Review the recorded farm route in Atlas: {label}.",
            _ => null
        };
        if (row is not null) return row;
        var character = step.CharacterId is { } id ? Plain(names.GetValueOrDefault(id), MaximumLabel) : null;
        return CharacterHint(step, character ?? "a character");
    }

    static string CharacterHint(GoalStep step, string character) => step.Kind switch
    {
        GoalStepKind.LevelCharacter => $"Work on leveling {character}.",
        GoalStepKind.EarnReputation => $"Work on reputation for {character}.",
        GoalStepKind.RaiseProfession => $"Work on profession skill for {character}.",
        GoalStepKind.TransferFromCharacter => FormattableString.Invariant($"Check {character} for a possible transfer of {step.Amount} units."),
        _ => throw new ArgumentOutOfRangeException(nameof(step), step.Kind, "Unknown goal step kind.")
    };

    static bool FitsNumber(long? value) => value is null or (>= 0 and <= MaximumExactInteger);

    internal static string? Plain(string? value, int limit)
    {
        if (value is null) return null;
        var clean = new StringBuilder(Math.Min(value.Length, limit));
        Span<char> utf16 = stackalloc char[2];
        foreach (var rune in value.EnumerateRunes())
        {
            if (rune.Value == '|' || Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format or
                UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator)
                continue;
            if (clean.Length + rune.Utf16SequenceLength > limit) break;
            clean.Append(utf16[..rune.EncodeToUtf16(utf16)]);
        }

        var text = clean.ToString().Trim();
        return text.Length == 0 ? null : text;
    }
}
