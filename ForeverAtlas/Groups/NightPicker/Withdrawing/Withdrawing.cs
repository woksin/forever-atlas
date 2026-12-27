using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.NightPicker.Listing;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Groups.NightPicker.Withdrawing;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record WithdrawRaidNightAnswer(WorkspaceId WorkspaceId, RaidNightPollId PollId, GroupMemberId MemberId, DateOnly Date) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<RaidNightAnswerWithdrawn[], ValidationResult> Handle(WorkspaceContents? workspace, RaidNightPollBook? book)
    {
        if (NightPickerInput.Find(workspace, WorkspaceId, book, PollId, Date, out var poll) is { } refusal) return refusal;
        return poll.Answers.Any(answer => answer.MemberId == MemberId && answer.Date == Date)
            ? new[] { new RaidNightAnswerWithdrawn(WorkspaceId, PollId, MemberId, Date) }
            : Array.Empty<RaidNightAnswerWithdrawn>();
    }
}

public class WithdrawRaidNightAnswerValidator : CommandValidator<WithdrawRaidNightAnswer>
{
    public WithdrawRaidNightAnswerValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.PollId).NotNull().NotEqual(RaidNightPollId.NotSet);
        RuleFor(command => command.MemberId).NotNull().NotEqual(GroupMemberId.NotSet);
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("raid-night-answer-withdrawn")]
public record RaidNightAnswerWithdrawn(WorkspaceId WorkspaceId, RaidNightPollId PollId, GroupMemberId MemberId, DateOnly Date);
