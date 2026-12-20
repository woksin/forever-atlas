using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Today.Challenges.Progress;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Today.Challenges.Abandoning;

[Command]
public record AbandonWeeklyChallenge(WorkspaceId WorkspaceId, ChallengeId ChallengeId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<WeeklyChallengeAbandoned, ValidationResult> Handle(WorkspaceContents? workspace, AcceptedChallenges? challenges, TimeProvider clock)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false } || workspace.Id != WorkspaceId ||
            challenges?.Id != WorkspaceId || !challenges.Entries.Any(challenge => challenge.ChallengeId == ChallengeId))
            return ValidationResult.Error("The challenge is not available in this workspace.", [nameof(ChallengeId)]);
        return new WeeklyChallengeAbandoned(WorkspaceId, ChallengeId, clock.GetUtcNow());
    }
}

public class AbandonWeeklyChallengeValidator : CommandValidator<AbandonWeeklyChallenge>
{
    public AbandonWeeklyChallengeValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.ChallengeId).NotNull().NotEqual(new ChallengeId(Guid.Empty));
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("weekly-challenge-abandoned")]
public record WeeklyChallengeAbandoned(WorkspaceId WorkspaceId, ChallengeId ChallengeId, DateTimeOffset At);
