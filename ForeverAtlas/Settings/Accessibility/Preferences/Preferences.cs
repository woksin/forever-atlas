using ForeverAtlas.Settings.Accessibility.Resetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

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
    TextScalePercent TextScalePercent,
    TimeFormat TimeFormat,
    RowDensity? RowDensity = null,
    bool? ChipIcons = null)
{
    public static readonly int[] TextScaleSteps = [100, 125, 150, 175, 200];

    public AccessibilityPreferencesSet Handle() => new(ReducedMotion, Contrast, TextScalePercent.Value, TimeFormat, RowDensity: RowDensity, ChipIcons: ChipIcons);
}

public class SetAccessibilityPreferencesValidator : CommandValidator<SetAccessibilityPreferences>
{
    public SetAccessibilityPreferencesValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.ReducedMotion).IsInEnum();
        RuleFor(command => command.Contrast).IsInEnum();
        RuleFor(command => command.TextScalePercent == null ? 0 : command.TextScalePercent.Value)
            .Must(percent => SetAccessibilityPreferences.TextScaleSteps.Contains(percent))
            .WithMessage("Choose a text scale of 100, 125, 150, 175 or 200 percent.")
            .OverridePropertyName(nameof(SetAccessibilityPreferences.TextScalePercent));
        RuleFor(command => command.TimeFormat).IsInEnum();
        RuleFor(command => command.RowDensity).IsInEnum();
    }
}

/// <summary>
/// A workspace's accessibility display preferences were set.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("accessibility-preferences-set")]
public record AccessibilityPreferencesSet(ReducedMotion ReducedMotion, ContrastLevel Contrast, int TextScalePercent, TimeFormat TimeFormat,
    RowDensity? RowDensity = null, bool? ChipIcons = null);

/// <summary>
/// The current accessibility preferences of a workspace. A workspace that never set them has no row; the
/// interface then follows the operating system.
/// </summary>
[ReadModel]
public record AccessibilityPreferences(WorkspaceId Id, ReducedMotion ReducedMotion, ContrastLevel Contrast, int TextScalePercent, TimeFormat TimeFormat,
    RowDensity? RowDensity = null, bool? ChipIcons = null)
{
    public static AccessibilityPreferences? Reduce(WorkspaceDeleted removed, AccessibilityPreferences? current) => null;

    public static AccessibilityPreferences? Reduce(AccessibilityPreferencesReset reset, AccessibilityPreferences? current) => null;

    public static ISubject<IEnumerable<AccessibilityPreferences>> AccessibilityForWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<AccessibilityPreferences>(preferences => preferences.Id == workspaceId);

    public static AccessibilityPreferences Reduce(AccessibilityPreferencesSet set, AccessibilityPreferences? current, EventContext context) =>
        new(new(Guid.Parse(context.EventSourceId.Value)), set.ReducedMotion, set.Contrast, set.TextScalePercent, set.TimeFormat, RowDensity: set.RowDensity, ChipIcons: set.ChipIcons);
}
