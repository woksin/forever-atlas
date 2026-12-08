using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Settings.Accessibility.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Settings.Accessibility.Resetting;

/// <summary>Returns the workspace layer to the application and operating-system defaults.</summary>
[Command]
public record ResetAccessibilityPreferences(WorkspaceId WorkspaceId)
{
    public Result<IEnumerable<AccessibilityPreferencesReset>, ValidationResult> Handle(WorkspaceContents? workspace, AccessibilityPreferences? current)
    {
        if (workspace is not { IsDeleted: false })
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);

        return Result<IEnumerable<AccessibilityPreferencesReset>, ValidationResult>.Success(current is null ? [] : [new()]);
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("accessibility-preferences-reset")]
public record AccessibilityPreferencesReset;
