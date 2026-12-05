using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Settings.Accessibility.Preferences;

/// <summary>
/// Sets how the interface is displayed while this workspace is selected. The preferences are replaced as a
/// whole. The text scale is a percentage in fixed steps from 100 to 200.
/// </summary>
[Command]
public record SetAccessibilityPreferences(
    WorkspaceId WorkspaceId,
    ReducedMotion ReducedMotion,
    ContrastLevel Contrast,
    int TextScalePercent,
    TimeFormat TimeFormat)
{
    public static readonly int[] TextScaleSteps = [100, 125, 150, 175, 200];

    public AccessibilityPreferencesSet Handle() => new(ReducedMotion, Contrast, TextScalePercent, TimeFormat);
}

public class SetAccessibilityPreferencesValidator : CommandValidator<SetAccessibilityPreferences>
{
    public SetAccessibilityPreferencesValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.ReducedMotion).IsInEnum();
        RuleFor(command => command.Contrast).IsInEnum();
        RuleFor(command => command.TextScalePercent).Must(percent => SetAccessibilityPreferences.TextScaleSteps.Contains(percent))
            .WithMessage("Choose a text scale of 100, 125, 150, 175 or 200 percent.");
        RuleFor(command => command.TimeFormat).IsInEnum();
    }
}

/// <summary>
/// A workspace's accessibility display preferences were set.
/// </summary>
[EventType("accessibility-preferences-set")]
public record AccessibilityPreferencesSet(ReducedMotion ReducedMotion, ContrastLevel Contrast, int TextScalePercent, TimeFormat TimeFormat);

/// <summary>
/// The current accessibility preferences of a workspace. A workspace that never set them has no row; the
/// interface then follows the operating system.
/// </summary>
[ReadModel]
public record AccessibilityPreferences(WorkspaceId Id, ReducedMotion ReducedMotion, ContrastLevel Contrast, int TextScalePercent, TimeFormat TimeFormat)
{
    public static AccessibilityPreferences? Reduce(WorkspaceDeleted removed, AccessibilityPreferences? current) => null;

    public static ISubject<IEnumerable<AccessibilityPreferences>> AccessibilityForWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<AccessibilityPreferences>(preferences => preferences.Id == workspaceId);

    public static AccessibilityPreferences Reduce(AccessibilityPreferencesSet set, AccessibilityPreferences? current, EventContext context) =>
        new(new(Guid.Parse(context.EventSourceId.Value)), set.ReducedMotion, set.Contrast, set.TextScalePercent, set.TimeFormat);
}
