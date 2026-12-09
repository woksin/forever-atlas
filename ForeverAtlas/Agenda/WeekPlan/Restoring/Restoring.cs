using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.WeekPlan.Restoring;

/// <summary>
/// The player undid removing a planned block (ADR 0202). It carries the block as it was placed, including the time
/// it was placed, so the block comes back exactly. Only the undo of a recent change appends this.
/// </summary>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("week-block-restored")]
public record WeekBlockRestored(
    WorkspaceId WorkspaceId, CharacterId? CharacterId, string Kind, string Title, string Day, int StartMinute, int Minutes, string Source, Guid? SourceId,
    DateTimeOffset PlacedAt);
