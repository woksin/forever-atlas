using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Workspaces.Changes.Journal;

/// <summary>
/// A recent change on a stream of its own was undone by the event appended to that stream just before this one
/// (ADR 0202). It marks the entry in the Recent changes list, as <c>ChangeUndone</c> does on the workspace stream;
/// the authored state itself is carried by that compensating event.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("stream-change-undone")]
public record StreamChangeUndone(long ChangeId);
