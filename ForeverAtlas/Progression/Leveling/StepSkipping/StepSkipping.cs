using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling.Route;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Leveling.StepSkipping;

/// <summary>
/// Removes a step from the route for good. The graph is untouched; the route recomputes from state.
/// </summary>
[Command]
public record SkipLevelingStep(CharacterId CharacterId, LevelingStepKey? StepKey)
{
    public LevelingStepSkipped Handle() => new(StepKey?.Value ?? string.Empty);
}

public class SkipLevelingStepValidator : CommandValidator<SkipLevelingStep>
{
    public SkipLevelingStepValidator()
    {
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.StepKey == null ? null : command.StepKey.Value)
            .NotEmpty().MaximumLength(80).OverridePropertyName(nameof(SkipLevelingStep.StepKey)).WithName("Step Key");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("leveling-step-skipped")]
public record LevelingStepSkipped(string StepKey);
