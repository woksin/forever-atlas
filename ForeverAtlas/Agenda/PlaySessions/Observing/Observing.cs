using System.Text.Json.Serialization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.PlaySessions.Observing;

/// <summary>Signed client-reported changes for one faction; neither a cause nor a goal completion.</summary>
public record SessionReputationChange(int FactionId, string? Name, long? Points, int? Standing);

/// <summary>Paired readings of the client's cumulative /played counter within the session.</summary>
public record SessionPlayedTime(DateTimeOffset From, DateTimeOffset To, long Seconds);

/// <summary>One closed UI session. Null is not a zero reading.</summary>
public record PlaySessionReceipt(
    string ReceiptId, DateTimeOffset StartedAt, DateTimeOffset EndedAt, long? CoinCopper, long? XpDelta,
    int? LevelDelta, int? BagItemDelta, int? DurabilityDelta, int? Deaths, SessionPlayedTime? PlayedTime,
    SessionReputationChange[]? Reputation);

/// <summary>An optional, bounded observation section in a canonical account export.</summary>
public record ExportedPlaySessions(int Version,
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset ObservedAt,
    PlaySessionReceipt[] Receipts)
{
    public const int CurrentVersion = 1;
    public const int MaximumReceipts = 20;
    public const int MaximumFactions = 20;

    internal static PlaySessionReceipt[] Retain(IEnumerable<PlaySessionReceipt> receipts) =>
    [
        .. receipts.DistinctBy(row => row.ReceiptId, StringComparer.Ordinal)
            .OrderByDescending(row => row.EndedAt).ThenBy(row => row.ReceiptId, StringComparer.Ordinal).Take(MaximumReceipts)
    ];
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("play-sessions-observed")]
public record PlaySessionsObserved(WorkspaceId WorkspaceId, CharacterId CharacterId, ImportBatchId ImportBatchId, PlaySessionReceipt[] Receipts)
{
    internal static EventSourceId Stream(WorkspaceId workspaceId, CharacterId characterId) =>
        new(ObservationIdentifier.For("play-sessions", workspaceId, characterId.Value.ToString("N")).ToString());
}
