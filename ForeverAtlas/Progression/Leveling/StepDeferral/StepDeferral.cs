using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling.Route;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Leveling.StepDeferral;

/// <summary>
/// Hides a step from the route until a later time.
/// </summary>
[Command]
public record DeferLevelingStep(CharacterId CharacterId, LevelingStepKey? StepKey, LevelingDeferralHours Hours)
{
    public LevelingStepDeferred Handle(TimeProvider clock) => new(StepKey?.Value ?? string.Empty, clock.GetUtcNow().AddHours(Hours.Value));
}

public class DeferLevelingStepValidator : CommandValidator<DeferLevelingStep>
{
    public DeferLevelingStepValidator()
    {
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.StepKey == null ? null : command.StepKey.Value)
            .NotEmpty().MaximumLength(80).OverridePropertyName(nameof(DeferLevelingStep.StepKey)).WithName("Step Key");
        RuleFor(command => command.Hours == null ? 0 : command.Hours.Value)
            .InclusiveBetween(1, 24 * 60).OverridePropertyName(nameof(DeferLevelingStep.Hours)).WithName("Hours");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("leveling-step-deferred")]
public record LevelingStepDeferred(string StepKey, DateTimeOffset Until);
