using Cratis.Arc.Chronicle.Commands;
using ForeverAtlas.Today.Planning;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Today.Preferences.Setting;

/// <summary>
/// Sets the goals and constraints the advisor plans with: objective, time budget, gold reserve, risk limit,
/// playstyle filters and the weights of the custom objective.
/// </summary>
[Command]
public record SetPlanningPreferences(
    WorkspaceId WorkspaceId,
    string Objective,
    int AvailableMinutes,
    long ReserveCopper,
    double MaxRisk,
    IEnumerable<string> AvoidedKinds,
    IEnumerable<string> PreferredKinds,
    double GoldWeight,
    double ProgressWeight,
    double RiskWeight,
    double PreferenceWeight,
    bool DemoteContentAffected = false) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public PlanningPreferencesSet Handle() => new(
        Objective,
        AvailableMinutes,
        ReserveCopper,
        MaxRisk,
        [.. (AvoidedKinds ?? []).Distinct().Order(StringComparer.Ordinal)],
        [.. (PreferredKinds ?? []).Distinct().Order(StringComparer.Ordinal)],
        GoldWeight,
        ProgressWeight,
        RiskWeight,
        PreferenceWeight,
        Objectives.ModelVersion,
        DemoteContentAffected);
}

public class SetPlanningPreferencesValidator : CommandValidator<SetPlanningPreferences>
{
    public SetPlanningPreferencesValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Objective).Must(objective => Objectives.All.Contains(objective)).WithMessage("The objective is not one of the presets.");
        RuleFor(command => command.AvailableMinutes).InclusiveBetween(PlanningPreferences.MinimumMinutes, PlanningPreferences.MaximumMinutes);
        RuleFor(command => command.ReserveCopper).GreaterThanOrEqualTo(0);
        RuleFor(command => command.MaxRisk).InclusiveBetween(0, 1);
        RuleForEach(command => command.AvoidedKinds).Must(kind => ActivityKinds.All.Contains(kind)).WithMessage("Unknown activity kind.");
        RuleForEach(command => command.PreferredKinds).Must(kind => ActivityKinds.All.Contains(kind)).WithMessage("Unknown activity kind.");
        RuleFor(command => command.GoldWeight).InclusiveBetween(0, 10);
        RuleFor(command => command.ProgressWeight).InclusiveBetween(0, 10);
        RuleFor(command => command.RiskWeight).InclusiveBetween(0, 10);
        RuleFor(command => command.PreferenceWeight).InclusiveBetween(0, 10);
    }
}

[EventType("planning-preferences-set")]
public record PlanningPreferencesSet(
    string Objective,
    int AvailableMinutes,
    long ReserveCopper,
    double MaxRisk,
    IEnumerable<string> AvoidedKinds,
    IEnumerable<string> PreferredKinds,
    double GoldWeight,
    double ProgressWeight,
    double RiskWeight,
    double PreferenceWeight,
    string ModelVersion,
    bool DemoteContentAffected = false);

/// <summary>
/// The planning preferences of a workspace. The last set wins; a workspace that never set any plans with
/// <see cref="Default"/>.
/// </summary>
[ReadModel]
public record PlanningPreferences(
    WorkspaceId Id,
    string Objective,
    int AvailableMinutes,
    long ReserveCopper,
    double MaxRisk,
    IEnumerable<string> AvoidedKinds,
    IEnumerable<string> PreferredKinds,
    double GoldWeight,
    double ProgressWeight,
    double RiskWeight,
    double PreferenceWeight,
    string ModelVersion,
    DateTimeOffset? SetAt,
    bool DemoteContentAffected = false)
{
    public static PlanningPreferences? Reduce(WorkspaceDeleted removed, PlanningPreferences? current) => null;

    public const int MinimumMinutes = 5;
    public const int MaximumMinutes = 480;

    public static PlanningPreferences Default(WorkspaceId workspaceId) =>
        new(workspaceId, Objectives.Balanced, 60, 0, 1, [], [], 0.6, 0.6, 0.3, 0.2, Objectives.ModelVersion, null, false);

    public static ISubject<IEnumerable<PlanningPreferences>> PreferencesForWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<PlanningPreferences>(preferences => preferences.Id == workspaceId);

    public static PlanningPreferences Reduce(PlanningPreferencesSet set, PlanningPreferences? current, EventContext context) => new(
        current?.Id ?? new WorkspaceId(Guid.Parse(context.EventSourceId.Value)),
        set.Objective,
        set.AvailableMinutes,
        set.ReserveCopper,
        set.MaxRisk,
        set.AvoidedKinds,
        set.PreferredKinds,
        set.GoldWeight,
        set.ProgressWeight,
        set.RiskWeight,
        set.PreferenceWeight,
        set.ModelVersion,
        context.Occurred,
        set.DemoteContentAffected);
}
