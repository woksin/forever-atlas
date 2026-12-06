using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Watchlist.SettingGroup;

/// <summary>Save a group name, or delete the group when the name is null.</summary>
[Command]
public record SetWatchlistGroup(WorkspaceId WorkspaceId, Guid GroupId, string? Name = null) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> Handle(WorkspaceContents? workspace, IDecisionReads reads)
    {
        if (workspace is not { IsDeleted: false }) return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        var id = WatchlistGroupsId.For(WorkspaceId);
        var groups = (await reads.Get<WatchlistGroups>(id.Value)).Instance?.Groups ?? [];
        var name = Name?.Trim();
        if (groups.FirstOrDefault(group => group.Id == GroupId)?.Name == name) return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success([]);
        if (name is not null && !WatchlistGroups.CanSet(groups, GroupId, name))
            return ValidationResult.Error($"Group names must be unique. At most {WatchlistGroups.MaximumGroups} groups can be saved.", [nameof(Name)]);
        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success([new(id, new WatchlistGroupChanged(WorkspaceId, GroupId, name))]);
    }
}

public class SetWatchlistGroupValidator : CommandValidator<SetWatchlistGroup>
{
    public SetWatchlistGroupValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.GroupId).NotEmpty();
        RuleFor(command => command.Name).Must(name => name is null || WatchlistGroup.ValidName(name, WatchlistGroup.MaximumNameLength))
            .WithMessage($"Enter a group name of up to {WatchlistGroup.MaximumNameLength} characters.");
    }
}

[EventType("watchlist-group-changed")]
public record WatchlistGroupChanged(WorkspaceId WorkspaceId, Guid GroupId, string? Name);
