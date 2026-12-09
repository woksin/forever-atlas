using System.Text;
using System.Text.Json.Serialization;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Accounts.Import;

/// <summary>The realm's wall-clock minute and the server epoch sampled together by the addon.</summary>
public record ExportedRealmClock(DateTimeOffset ObservedAt, string Realm, [property: JsonRequired] int MinuteOfDay)
{
    internal bool IsValid() => ObservedAt > DateTimeOffset.UnixEpoch && MinuteOfDay is >= 0 and < 1440 &&
        !string.IsNullOrWhiteSpace(Realm) && Encoding.UTF8.GetByteCount(Realm) <= 128 &&
        !Realm.Contains('|') && !Realm.Any(char.IsControl);
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("realm-clock-observed")]
public record RealmClockObserved(WorkspaceId WorkspaceId, ImportBatchId ImportBatchId, GameRegion Region, ExportedRealmClock Reading);
