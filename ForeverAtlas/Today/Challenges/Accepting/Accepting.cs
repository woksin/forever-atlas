using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Recap.WeeklyReview;
using ForeverAtlas.Today.Challenges.Progress;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Today.Challenges.Accepting;

[Command]
public record AcceptWeeklyChallenge(WorkspaceId WorkspaceId, ReviewWeekStart WeekStart, string TimeZoneId,
    ChallengeKind Kind, long Target, CharacterId? CharacterId, string? RouteName) : ICanProvideEventSourceId
{
    public const int MaximumPerWeek = 3;

    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    // Both models are keyed by the workspace source and enroll in Arc's configured append-time read protection.
    public Result<WeeklyChallengeAccepted, ValidationResult> Handle(WorkspaceContents? workspace, AcceptedChallenges? challenges, TimeProvider clock)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false } || workspace.Id != WorkspaceId)
            return ValidationResult.Error("The workspace is not available.", [nameof(WorkspaceId)]);
        if (ChallengeWeek.FindZone(TimeZoneId) is not { } zone || WeekStart != ChallengeWeek.Current(clock.GetUtcNow(), zone).Key)
            return ValidationResult.Error("Choose a challenge for the current week.", [nameof(WeekStart)]);
        if (!ChallengeKind.Valid(Kind, Target, CharacterId, RouteName) ||
            (CharacterId is { } character && !WorkspaceContents.OwnsCharacter(workspace, character)))
            return ValidationResult.Error("Choose a valid challenge for this workspace.", [nameof(Kind)]);

        var thisWeek = challenges?.ForWeek(WeekStart) ?? [];
        if (thisWeek.Any(challenge => challenge.Kind == Kind))
            return ValidationResult.Error("This kind of challenge is already accepted this week.", [nameof(Kind)]);
        if (thisWeek.Length >= MaximumPerWeek)
            return ValidationResult.Error("You can accept up to three challenges per week.", [nameof(WeekStart)]);

        return new WeeklyChallengeAccepted(WorkspaceId, new(Guid.NewGuid()), WeekStart, Kind, Target, CharacterId, RouteName);
    }
}

public class AcceptWeeklyChallengeValidator : CommandValidator<AcceptWeeklyChallenge>
{
    public AcceptWeeklyChallengeValidator() => RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
}

// The optional scope is part of the accepted decision; it is not a separate event.
#pragma warning disable CHR0012
[OwnedBy(EventOwnership.ViaSource)]
[EventType("weekly-challenge-accepted")]
public record WeeklyChallengeAccepted(WorkspaceId WorkspaceId, ChallengeId ChallengeId, ReviewWeekStart WeekStart,
    ChallengeKind Kind, long Target, CharacterId? CharacterId, string? RouteName);
#pragma warning restore CHR0012
