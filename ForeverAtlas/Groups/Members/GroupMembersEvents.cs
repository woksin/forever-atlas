using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Groups.Members;

// These facts deliberately contain no label. The identity is opaque and only marks an erasure cutoff.
[OwnedBy(EventOwnership.ViaSource)]
[EventType("group-member-forgotten")]
public record GroupMemberForgotten(GroupMemberId MemberId, DateTimeOffset At);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("group-members-pruned")]
public record GroupMembersPruned(DateTimeOffset At, int RemovedCount);
