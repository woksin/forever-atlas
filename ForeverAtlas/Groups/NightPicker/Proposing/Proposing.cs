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

namespace ForeverAtlas.Groups.NightPicker.Proposing;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record ProposeRaidNights(WorkspaceId WorkspaceId, RaidNightPollId PollId, DateOnly[] Dates) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<RaidNightsProposed[], ValidationResult> Handle(WorkspaceContents? workspace, RaidNightPollBook? book)
    {
        if (!LootRulesInput.Active(workspace, WorkspaceId)) return LootRulesInput.Inactive();
        var dates = Dates.Order().ToArray();
        if (book?.Polls.FirstOrDefault(poll => poll.Id == PollId) is { } proposed)
            return dates.SequenceEqual(proposed.Dates.Order()) ? Array.Empty<RaidNightsProposed>()
                : ValidationResult.Error("This id was already used with other dates.", [nameof(PollId)]);
        if (book?.WasRemoved(PollId) == true)
            return ValidationResult.Error("This raid night poll was removed. Start a new one.", [nameof(PollId)]);
        if (book?.Polls.Length >= NightPickerInput.MaxPolls)
            return ValidationResult.Error("This workspace has reached its raid night poll limit.", [nameof(WorkspaceId)]);
        return new[] { new RaidNightsProposed(WorkspaceId, PollId, dates) };
    }
}

public class ProposeRaidNightsValidator : CommandValidator<ProposeRaidNights>
{
    public ProposeRaidNightsValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.PollId).NotNull().NotEqual(RaidNightPollId.NotSet);
        RuleFor(command => command.Dates).Must(NightPickerInput.ValidDates).WithMessage("Choose two to seven distinct dates.");
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("raid-nights-proposed")]
public record RaidNightsProposed(WorkspaceId WorkspaceId, RaidNightPollId PollId, DateOnly[] Dates);
