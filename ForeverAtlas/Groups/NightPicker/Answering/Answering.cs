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

namespace ForeverAtlas.Groups.NightPicker.Answering;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record AnswerRaidNight(WorkspaceId WorkspaceId, RaidNightPollId PollId, GroupMemberId MemberId, DateOnly Date, RaidNightAnswer Answer) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Task<Result<RaidNightAnswered[], ValidationResult>> Handle(WorkspaceContents? workspace, RaidNightPollBook? book,
        GroupMembersStore members, TimeProvider clock, ICommandContextAccessor context)
    {
        if (NightPickerInput.Find(workspace, WorkspaceId, book, PollId, Date, out var poll) is { } refusal)
            return Task.FromResult<Result<RaidNightAnswered[], ValidationResult>>(refusal);
        return GroupMembersCommandScope.Decide<Result<RaidNightAnswered[], ValidationResult>>(context.Current, workspace, () =>
        {
            if (poll.Answers.Any(answer => answer.MemberId == MemberId && answer.Date == Date && answer.Answer == Answer))
                return Array.Empty<RaidNightAnswered>();
            if (members.Read(WorkspaceId.Value, includeRetired: false).All(member => member.Id != MemberId))
                return ValidationResult.Error("Choose a group member from this workspace.", [nameof(MemberId)]);
            members.Use(WorkspaceId.Value, [MemberId], clock.GetUtcNow());
            return new[] { new RaidNightAnswered(WorkspaceId, PollId, MemberId, Date, Answer) };
        });
    }
}

public class AnswerRaidNightValidator : CommandValidator<AnswerRaidNight>
{
    public AnswerRaidNightValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.PollId).NotNull().NotEqual(RaidNightPollId.NotSet);
        RuleFor(command => command.MemberId).NotNull().NotEqual(GroupMemberId.NotSet);
        RuleFor(command => command.Answer).IsInEnum();
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("raid-night-answered")]
public record RaidNightAnswered(WorkspaceId WorkspaceId, RaidNightPollId PollId, GroupMemberId MemberId, DateOnly Date, RaidNightAnswer Answer);
