using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Settings.Evidence.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Today.WelcomeBack.Preferences;

public static class WelcomeBackThreshold
{
    public const int DefaultDays = 14;
    public const int MaximumDays = 365;
}

/// <summary>Changes the absence threshold without overwriting the workspace's other evidence preferences.</summary>
[Command]
public record SetWelcomeBackThreshold(WorkspaceId WorkspaceId, WelcomeBackDays Days) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<IEnumerable<EvidenceAgeLimitsSet>, ValidationResult> Handle([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, [LookUpBy(nameof(WorkspaceId))] EvidenceAgeLimits? current)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false })
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);

        var limits = (current?.Limits ?? EvidenceAgeLimitsSet.Defaults).Clamped();
        return Result<IEnumerable<EvidenceAgeLimitsSet>, ValidationResult>.Success(
            limits.WelcomeBackDays == Days.Value ? [] : [limits with { WelcomeBackDays = Days.Value }]);
    }
}

public class SetWelcomeBackThresholdValidator : CommandValidator<SetWelcomeBackThreshold>
{
    public SetWelcomeBackThresholdValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Days == null ? 0 : command.Days.Value)
            .InclusiveBetween(1, WelcomeBackThreshold.MaximumDays)
            .OverridePropertyName(nameof(SetWelcomeBackThreshold.Days));
    }
}
