using Cratis.Arc.Chronicle.Commands;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Today.Actions.Bookmarking;

/// <summary>
/// Bookmarks an activity or removes the bookmark. A bookmarked activity is pinned: it is planned first.
/// </summary>
[Command]
public record SetActivityBookmark(WorkspaceId WorkspaceId, ActivityKey? ActivityKey, bool IsBookmarked) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => ActivityStateId.SourceFor(WorkspaceId, ActivityKey?.Value);

    public ActivityBookmarkSet Handle() => new(WorkspaceId, ActivityKey!.Value, IsBookmarked);
}

public class SetActivityBookmarkValidator : CommandValidator<SetActivityBookmark>
{
    public SetActivityBookmarkValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.ActivityKey == null ? null : command.ActivityKey.Value)
            .NotEmpty().MaximumLength(ActivityStateId.MaximumKeyLength)
            .OverridePropertyName(nameof(SetActivityBookmark.ActivityKey)).WithName("Activity Key");
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("activity-bookmark-set")]
public record ActivityBookmarkSet(WorkspaceId WorkspaceId, string ActivityKey, bool IsBookmarked);
