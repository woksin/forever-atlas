using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Progression.Leveling.StepSkipping;

/// <summary>
/// Removes a step from the route for good. The graph is untouched; the route recomputes from state.
/// </summary>
[Command]
public record SkipLevelingStep(CharacterId CharacterId, string StepKey)
{
    public LevelingStepSkipped Handle() => new(StepKey);
}

public class SkipLevelingStepValidator : CommandValidator<SkipLevelingStep>
{
    public SkipLevelingStepValidator()
    {
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.StepKey).NotEmpty().MaximumLength(80);
    }
}

[EventType("leveling-step-skipped")]
public record LevelingStepSkipped(string StepKey);
