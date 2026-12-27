using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Groups.NightPicker.Listing;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Groups.NightPicker.Choosing;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record ChooseRaidNight(WorkspaceId WorkspaceId, RaidNightPollId PollId, DateOnly Date) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<RaidNightChosen[], ValidationResult> Handle(WorkspaceContents? workspace, RaidNightPollBook? book)
    {
        if (NightPickerInput.Find(workspace, WorkspaceId, book, PollId, Date, out var poll) is { } refusal) return refusal;
        return poll.ChosenDate == Date ? Array.Empty<RaidNightChosen>() : new[] { new RaidNightChosen(WorkspaceId, PollId, Date) };
    }
}

public class ChooseRaidNightValidator : CommandValidator<ChooseRaidNight>
{
    public ChooseRaidNightValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.PollId).NotNull().NotEqual(RaidNightPollId.NotSet);
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("raid-night-chosen")]
public record RaidNightChosen(WorkspaceId WorkspaceId, RaidNightPollId PollId, DateOnly Date);
