using ForeverAtlas.Farming.DropAttempts.Tracking;

namespace ForeverAtlas.Farming.DropAttempts;

/// <summary>
/// A drop target as the player entered it, for the workspace export. Character ids are workspace identities.
/// The estimated chance is the player's own; null means unknown.
/// </summary>
public record DropTargetExport(
    Guid Id,
    int ItemId,
    string Name,
    AttemptBasis Basis,
    string? InstanceName,
    string? RouteId,
    string? Area,
    double? EstimatedChance,
    DateTimeOffset? CountFrom,
    DateTimeOffset DefinedAt,
    DropTargetManualAttemptsExport[] ManualAttempts,
    DateTimeOffset? ManuallyObtainedAt,
    Guid? ManuallyObtainedBy)
{
    internal static DropTargetExport From(DropTarget target) => new(
        target.Id.Value, target.ItemId?.Value ?? 0, target.Name, target.Basis, target.InstanceName, target.RouteId?.Value, target.Area?.Value,
        target.EstimatedChance, target.CountFrom, target.DefinedAt,
        [.. target.ManualAttempts.OrderBy(entry => entry.At).Select(entry => new DropTargetManualAttemptsExport(entry.CharacterId?.Value, entry.At, entry.Count))],
        target.ManuallyObtained?.At, target.ManuallyObtained?.CharacterId?.Value);
}

public record DropTargetManualAttemptsExport(Guid? CharacterId, DateTimeOffset At, int Count);
