using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Groups.Members;

// These facts deliberately contain no label. The ids are opaque. The private store deletes those rows only after Chronicle recorded the fact.
[OwnedBy(EventOwnership.ViaSource)]
[EventType("group-member-forgotten")]
public record GroupMemberForgotten(GroupMemberId MemberId, DateTimeOffset At);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("group-members-pruned")]
public record GroupMembersPruned(DateTimeOffset At, GroupMemberId[] MemberIds);
