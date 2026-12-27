using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Groups.LootRules;
using ForeverAtlas.Groups.NightPicker.Listing;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Groups.NightPicker.Removing;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record RemoveRaidNightPoll(WorkspaceId WorkspaceId, RaidNightPollId PollId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<RaidNightPollRemoved[], ValidationResult> Handle(WorkspaceContents? workspace, RaidNightPollBook? book)
    {
        if (!LootRulesInput.Active(workspace, WorkspaceId)) return LootRulesInput.Inactive();

        // A repeated request finds nothing left to remove.
        return book?.Polls.Any(poll => poll.Id == PollId) == true
            ? new[] { new RaidNightPollRemoved(WorkspaceId, PollId) }
            : Array.Empty<RaidNightPollRemoved>();
    }
}

public class RemoveRaidNightPollValidator : CommandValidator<RemoveRaidNightPoll>
{
    public RemoveRaidNightPollValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.PollId).NotNull().NotEqual(RaidNightPollId.NotSet);
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("raid-night-poll-removed")]
public record RaidNightPollRemoved(WorkspaceId WorkspaceId, RaidNightPollId PollId);
