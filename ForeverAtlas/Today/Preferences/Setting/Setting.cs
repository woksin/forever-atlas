using Cratis.Arc.Chronicle.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Today.Planning;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Today.Preferences.Setting;

/// <summary>
/// Sets the goals and constraints the advisor plans with: objective, time budget, gold reserve, risk limit,
/// playstyle filters and the weights of the custom objective.
/// </summary>
[Command]
public record SetPlanningPreferences(
    WorkspaceId WorkspaceId,
    PlanningObjective Objective,
    PlanningMinutes AvailableMinutes,
    Copper? ReserveCopper,
    PlanningRiskLimit MaxRisk,
    IEnumerable<PlanningActivityKind> AvoidedKinds,
    IEnumerable<PlanningActivityKind> PreferredKinds,
    PlanningWeight GoldWeight,
    PlanningWeight ProgressWeight,
    PlanningWeight RiskWeight,
    PlanningWeight PreferenceWeight,
    bool DemoteContentAffected = false) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public PlanningPreferencesSet Handle() => new(
        Objective.Value,
        AvailableMinutes.Value,
        ReserveCopper?.Value ?? 0,
        MaxRisk?.Value ?? 0,
        [.. (AvoidedKinds ?? []).Select(kind => kind.Value).Distinct().Order(StringComparer.Ordinal)],
        [.. (PreferredKinds ?? []).Select(kind => kind.Value).Distinct().Order(StringComparer.Ordinal)],
        GoldWeight?.Value ?? 0,
        ProgressWeight?.Value ?? 0,
        RiskWeight?.Value ?? 0,
        PreferenceWeight?.Value ?? 0,
        Objectives.ModelVersion,
        DemoteContentAffected);
}

public class SetPlanningPreferencesValidator : CommandValidator<SetPlanningPreferences>
{
    public SetPlanningPreferencesValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => ObjectiveText(command.Objective))
            .Must(objective => Objectives.All.Contains(objective)).WithMessage("The objective is not one of the presets.")
            .OverridePropertyName(nameof(SetPlanningPreferences.Objective));
        RuleFor(command => MinutesOrZero(command.AvailableMinutes))
            .InclusiveBetween(PlanningPreferences.MinimumMinutes, PlanningPreferences.MaximumMinutes)
            .OverridePropertyName(nameof(SetPlanningPreferences.AvailableMinutes));
        RuleFor(command => (command.ReserveCopper == null ? (long?)null : command.ReserveCopper.Value) ?? 0)
            .GreaterThanOrEqualTo(0)
            .OverridePropertyName(nameof(SetPlanningPreferences.ReserveCopper)).WithName("Reserve Copper");
        RuleFor(command => DecimalOrZero(command.MaxRisk))
            .InclusiveBetween(0, 1)
            .OverridePropertyName(nameof(SetPlanningPreferences.MaxRisk));
        RuleForEach(command => command.AvoidedKinds).Must(IsKnownKind).WithMessage("Unknown activity kind.");
        RuleForEach(command => command.PreferredKinds).Must(IsKnownKind).WithMessage("Unknown activity kind.");
        RuleFor(command => DecimalOrZero(command.GoldWeight))
            .InclusiveBetween(0, 10)
            .OverridePropertyName(nameof(SetPlanningPreferences.GoldWeight));
        RuleFor(command => DecimalOrZero(command.ProgressWeight))
            .InclusiveBetween(0, 10)
            .OverridePropertyName(nameof(SetPlanningPreferences.ProgressWeight));
        RuleFor(command => DecimalOrZero(command.RiskWeight))
            .InclusiveBetween(0, 10)
            .OverridePropertyName(nameof(SetPlanningPreferences.RiskWeight));
        RuleFor(command => DecimalOrZero(command.PreferenceWeight))
            .InclusiveBetween(0, 10)
            .OverridePropertyName(nameof(SetPlanningPreferences.PreferenceWeight));
    }

    static double DecimalOrZero(PlanningRiskLimit? limit) => limit?.Value ?? 0;

    static double DecimalOrZero(PlanningWeight? weight) => weight?.Value ?? 0;

    static int MinutesOrZero(PlanningMinutes? minutes) => minutes?.Value ?? 0;

    static string? ObjectiveText(PlanningObjective? objective) => objective?.Value;

    static bool IsKnownKind(PlanningActivityKind? kind) => ActivityKinds.All.Contains(kind?.Value);
}

[OwnedBy(EventOwnership.ViaSource)]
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
    Copper ReserveCopper,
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
