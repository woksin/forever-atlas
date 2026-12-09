using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.CombatLogs.Importing;

/// <summary>The streaming endpoint is the only caller; raw input never enters the command pipeline.</summary>
[Command]
[ProtocolOnly]
public record ImportCombatLog(WorkspaceId WorkspaceId, CombatLogCapture Capture)
{
    public Result<IEnumerable<EventForEventSourceId>, ValidationResult> Handle([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? contents)
    {
        if (contents is not { IsDeleted: false, IsDemo: false } || !Capture.IsValid())
            return ValidationResult.Error("Choose an existing non-demo workspace and a valid combat log.");
        var id = CombatLogId.For(WorkspaceId, Capture.Hash);
        var receipts = contents.CombatLogIds ?? [];
        if (receipts.Contains(id)) return Accepted([]);
        if (receipts.Length >= CombatLogCapture.MaximumFiles)
            return ValidationResult.Error("This workspace cannot retain another combat log.");
        if (Capture.Raids.SelectMany(raid => raid.CharacterIds).Concat(Capture.Deaths.Select(death => death.CharacterId))
            .Any(character => !contents.CharacterIds.Contains(character.Value)))
            return ValidationResult.Error("This combat log no longer matches the workspace roster.");
        return Accepted(CombatLogImported.Events(WorkspaceId, Capture));
    }

    static Result<IEnumerable<EventForEventSourceId>, ValidationResult> Accepted(IEnumerable<EventForEventSourceId> events) =>
        Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(events);
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("combat-log-imported")]
public record CombatLogImported(WorkspaceId WorkspaceId, CombatLogCapture Capture)
{
    internal static EventForEventSourceId[] Events(WorkspaceId workspace, CombatLogCapture capture)
    {
        var id = CombatLogId.For(workspace, capture.Hash);
        return [new(id, new CombatLogImported(workspace, capture)), new(workspace, new WorkspaceCombatLogIndexed(id.Value))];
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("workspace-combat-log-indexed")]
public record WorkspaceCombatLogIndexed(Guid ReceiptId);
