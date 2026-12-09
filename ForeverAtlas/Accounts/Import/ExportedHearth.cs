using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Accounts.Import;

/// <summary>Last unverified client reading. Zero means the client reported no remaining cooldown.</summary>
public record ExportedHearth(DateTimeOffset ObservedAt, string? BindLocation, int? RemainingSeconds)
{
    internal const int MaximumRemainingSeconds = 86_400;

    internal bool IsValid() => ObservedAt > DateTimeOffset.UnixEpoch &&
        RemainingSeconds is null or (>= 0 and <= MaximumRemainingSeconds) &&
        (BindLocation is null || ValidClientText(BindLocation)) && (BindLocation is not null || RemainingSeconds.HasValue);

    internal static bool ValidClientText(string? text) => text is { Length: > 0 and <= 128 } &&
        !string.IsNullOrWhiteSpace(text) && !text.Any(character => char.IsControl(character) || character == '|');
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("character-hearth-observed")]
public record CharacterHearthObserved(WorkspaceId WorkspaceId, ImportBatchId ImportBatchId, ExportedHearth Reading);
