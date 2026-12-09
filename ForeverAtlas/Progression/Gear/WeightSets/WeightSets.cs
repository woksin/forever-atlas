using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Gear.WeightSets;

/// <summary>
/// Saves a named custom weight set for a workspace. An imported profile goes through the same command: it is data with
/// allowlisted stat keys and bounded numbers, so nothing executable or unknown is ever applied.
/// </summary>
[Command]
public record SaveCustomStatWeights(WorkspaceId WorkspaceId, WeightSetName Name, IEnumerable<StatValue> Weights, WeightSetSourceLabel SourceLabel)
{
    public (WeightSetId, IEnumerable<EventForEventSourceId>) Handle([GeneratedValue] WeightSetId id) =>
        (id, [new(id, new CustomStatWeightsSaved(WorkspaceId, Name.Value.Trim(), Weights.ToArray(), SourceLabel.Value.Trim()))]);
}

public class SaveCustomStatWeightsValidator : CommandValidator<SaveCustomStatWeights>
{
    const decimal MaximumWeight = 1000m;

    public SaveCustomStatWeightsValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Name == null ? null : command.Name.Value)
            .NotEmpty().MaximumLength(80).Must(PlainText).WithMessage("The name must be plain text.")
            .OverridePropertyName(nameof(SaveCustomStatWeights.Name));
        RuleFor(command => command.SourceLabel == null ? null : command.SourceLabel.Value)
            .NotEmpty().MaximumLength(120).Must(PlainText).WithMessage("The source label must be plain text.")
            .OverridePropertyName(nameof(SaveCustomStatWeights.SourceLabel));
        RuleFor(command => command.Weights)
            .Must(weights => weights is not null && weights.Take(FixtureCatalog.Stats.Count + 1).Count() is var count && count >= 1 && count <= FixtureCatalog.Stats.Count)
            .WithMessage("A weight set needs at least one weight and no more than one per known stat.")
            .Must(weights => weights is null || weights.All(weight => weight is not null && FixtureCatalog.IsStat(weight.Stat?.Value)))
            .WithMessage("A weight set may only use known stat keys.")
            .Must(weights => weights is null || weights.Where(weight => weight?.Stat is not null).GroupBy(weight => weight.Stat.Value).All(group => group.Count() == 1))
            .WithMessage("Each stat may appear once.")
            .Must(weights => weights is null || weights.All(weight => weight is not null && Math.Abs(weight.Value) <= MaximumWeight))
            .WithMessage("Weights must be between -1000 and 1000.");
    }

    static bool PlainText(string? value) => value is null || !value.Any(character => char.IsControl(character) || character is '<' or '>' or '{' or '}' or '`');
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("custom-stat-weights-saved")]
public record CustomStatWeightsSaved(WorkspaceId WorkspaceId, string Name, IEnumerable<StatValue> Weights, string SourceLabel);

[ReadModel]
public record StatWeightSet(
    WeightSetId Id,
    WorkspaceId WorkspaceId,
    string Name,
    IEnumerable<StatValue> Weights,
    string SourceLabel,
    int Version,
    DateTimeOffset SavedAt)
{
    public static StatWeightSet? Reduce(WorkspaceItemRemoved removed, StatWeightSet? current) => null;
    public static StatWeightSet? Reduce(WeightSetRemovedWithWorkspace removed, StatWeightSet? current) => null;

    public static ISubject<IEnumerable<StatWeightSet>> WeightSetsInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<StatWeightSet>(set => set.WorkspaceId == workspaceId);

    public static StatWeightSet Reduce(CustomStatWeightsSaved saved, StatWeightSet? current, EventContext context) =>
        new(new WeightSetId(Guid.Parse(context.EventSourceId.Value)), saved.WorkspaceId, saved.Name, saved.Weights, saved.SourceLabel,
            (current?.Version ?? 0) + 1, context.Occurred);
}
