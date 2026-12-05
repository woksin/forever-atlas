using Cratis.Arc.Chronicle.Commands;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Today.Actions.Bookmarking;

/// <summary>
/// Bookmarks an activity or removes the bookmark. A bookmarked activity is pinned: it is planned first.
/// </summary>
[Command]
public record SetActivityBookmark(WorkspaceId WorkspaceId, string ActivityKey, bool IsBookmarked) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => ActivityStateId.SourceFor(WorkspaceId, ActivityKey);

    public ActivityBookmarkSet Handle() => new(WorkspaceId, ActivityKey, IsBookmarked);
}

public class SetActivityBookmarkValidator : CommandValidator<SetActivityBookmark>
{
    public SetActivityBookmarkValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.ActivityKey).NotEmpty().MaximumLength(ActivityStateId.MaximumKeyLength);
    }
}

[EventType("activity-bookmark-set")]
public record ActivityBookmarkSet(WorkspaceId WorkspaceId, string ActivityKey, bool IsBookmarked);
