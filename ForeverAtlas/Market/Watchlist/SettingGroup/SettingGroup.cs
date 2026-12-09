using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Market.Watchlist.SettingGroup;

/// <summary>Save a group name, or delete the group when the name is null.</summary>
[Command]
public record SetWatchlistGroup(WorkspaceId WorkspaceId, WatchlistGroupId GroupId, WatchlistGroupName? Name = null) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> Handle(
        WorkspaceContents? workspace, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        if (workspace is not { IsDeleted: false }) return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        var id = WatchlistGroupsId.For(WorkspaceId);
        var snapshot = await WatchlistDecisionChecks.Execute<WatchlistGroupsMergeSnapshot>(pipeline,
            new CaptureWatchlistGroupsMergeSnapshot(id), cancellationToken);
        var groups = snapshot.Groups;
        var name = Name?.Value.Trim();
        var groupId = GroupId?.Value ?? Guid.Empty;
        if (groups.FirstOrDefault(group => group.Id == groupId)?.Name == name) return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success([]);
        if (name is not null && !WatchlistGroups.CanSet(groups, groupId, name))
            return ValidationResult.Error($"Group names must be unique. At most {WatchlistGroups.MaximumGroups} groups can be saved.", [nameof(Name)]);
        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success([new(id, new WatchlistGroupChanged(WorkspaceId, groupId, name))]);
    }
}

public class SetWatchlistGroupValidator : CommandValidator<SetWatchlistGroup>
{
    public SetWatchlistGroupValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.GroupId == null ? Guid.Empty : command.GroupId.Value)
            .NotEmpty()
            .OverridePropertyName(nameof(SetWatchlistGroup.GroupId));
        RuleFor<WatchlistGroupName?>(command => command.Name).Must(name => name is null || WatchlistGroup.ValidName(name.Value, WatchlistGroup.MaximumNameLength))
            .WithMessage($"Enter a group name of up to {WatchlistGroup.MaximumNameLength} characters.");
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("watchlist-group-changed")]
public record WatchlistGroupChanged(WorkspaceId WorkspaceId, Guid GroupId, string? Name);
