using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Chronicle.Events;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Groups.Members.Adding;

// The label is private: it is not audited and no event carries it. Only the private store keeps it (ADR 0360).
[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record AddGroupMember(WorkspaceId WorkspaceId, GroupMemberId MemberId, [property: NotAudited] string Label) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => new(WorkspaceId.Value);

    public Task<IEnumerable<object>> Handle(
        WorkspaceContents? workspace, GroupMembersStore store, TimeProvider clock, ICommandContextAccessor context) =>
        GroupMembersCommandScope.Change(context.Current, workspace, () =>
        {
            store.Add(WorkspaceId.Value, MemberId, Label.Trim(), clock.GetUtcNow());
            return (null, null);
        });
}

public class AddGroupMemberValidator : CommandValidator<AddGroupMember>
{
    public AddGroupMemberValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.MemberId).NotNull().NotEqual(GroupMemberId.NotSet);
        RuleFor(command => command.Label).NotEmpty().MaximumLength(GroupMembersStore.MaxLabelLength)
            .Must(label => !string.IsNullOrWhiteSpace(label) && !label.Any(char.IsControl))
            .WithMessage("Use a short label without control characters.");
    }
}
