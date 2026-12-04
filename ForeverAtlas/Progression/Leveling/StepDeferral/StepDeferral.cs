using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Progression.Leveling.StepDeferral;

/// <summary>
/// Hides a step from the route until a later time.
/// </summary>
[Command]
public record DeferLevelingStep(CharacterId CharacterId, string StepKey, int Hours)
{
    public LevelingStepDeferred Handle(TimeProvider clock) => new(StepKey, clock.GetUtcNow().AddHours(Hours));
}

public class DeferLevelingStepValidator : CommandValidator<DeferLevelingStep>
{
    public DeferLevelingStepValidator()
    {
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.StepKey).NotEmpty().MaximumLength(80);
        RuleFor(command => command.Hours).InclusiveBetween(1, 24 * 60);
    }
}

[EventType("leveling-step-deferred")]
public record LevelingStepDeferred(string StepKey, DateTimeOffset Until);
