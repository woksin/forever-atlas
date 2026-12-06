using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Ending;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Farming.Sessions.Logging;
using ForeverAtlas.Farming.Sessions.Noting;
using ForeverAtlas.Farming.Sessions.Pausing;
using ForeverAtlas.Farming.Sessions.RecordingCost;
using ForeverAtlas.Farming.Sessions.RecordingGold;
using ForeverAtlas.Farming.Sessions.RecordingLoot;
using ForeverAtlas.Farming.Sessions.RecordingSale;
using ForeverAtlas.Farming.Sessions.Repricing;
using ForeverAtlas.Farming.Sessions.Resuming;
using ForeverAtlas.Farming.Sessions.Starting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

/// <summary>Own-character journal facts in append order, not calculated yield or a raw addon file.</summary>
public record FarmSessionExport(Guid Id, Guid CharacterId, DateTimeOffset StartedAt,
    [property: JsonRequired] FarmSessionSource Source,
    FarmSessionExportFact[] Facts, string? RouteId = null, string? SourceSessionKey = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? AuthoredRouteVersionId { get; init; }

    internal bool IsValid() => AuthoredRouteVersionId != Guid.Empty && Id != Guid.Empty && StartedAt != default && Enum.IsDefined(Source) &&
        (RouteId is null || BoundedText(RouteId, SessionLimits.MaxTextLength)) &&
        (SourceSessionKey is null ? Source == FarmSessionSource.Manual : BoundedText(SourceSessionKey, SessionLimits.MaxTextLength)) &&
        Facts is { Length: <= WorkspaceImportLimits.MaxFarmSessionFacts } &&
        Facts.All(fact => fact is not null && fact.At != default && ValidPayload(fact.Data)) &&
        ValidTimeline() && ValidSales();

    const long MaxCoinMovementCopper = 9_007_199_254_740_991;
    // With up to 2,000 loot facts of a million units each, this also bounds the derived estimate.
    const long MaxUnitEstimateCopper = 1_000_000_000;

    bool ValidTimeline()
    {
        FarmSessionState? state = FarmSessionState.Active;
        foreach (var fact in Facts)
        {
            state = fact.Data switch
            {
                FarmSessionPaused when state == FarmSessionState.Active => FarmSessionState.Paused,
                FarmSessionResumed when state == FarmSessionState.Paused => FarmSessionState.Active,
                FarmSessionEnded or FarmSessionEndedWithoutValuation when state != FarmSessionState.Ended => FarmSessionState.Ended,
                FarmSessionPaused or FarmSessionResumed or FarmSessionEnded or FarmSessionEndedWithoutValuation => null,
                FarmSessionLootRepriced or FarmSessionCoinMovementObserved when state != FarmSessionState.Ended => null,
                FarmSessionInactiveTimeReported when state == FarmSessionState.Ended => null,
                _ => state
            };
            if (state is null) return false;
        }
        return Facts.Count(fact => fact.Data is FarmSessionCoinMovementObserved) <= 1;
    }

    bool ValidSales()
    {
        var remaining = new Dictionary<int, int>();
        foreach (var fact in Facts)
        {
            if (fact.Data is FarmLootRecorded loot)
                remaining[loot.ItemId] = remaining.GetValueOrDefault(loot.ItemId) + loot.Quantity;
            if (fact.Data is not FarmLootSold sale) continue;
            if (sale.Quantity > remaining.GetValueOrDefault(sale.ItemId)) return false;
            remaining[sale.ItemId] -= sale.Quantity;
        }
        return true;
    }

    static bool ValidPayload(object data) => data switch
    {
        FarmSessionPaused or FarmSessionResumed or FarmSessionEndedWithoutValuation => true,
        FarmSessionEnded ended => Valid(ended.Valuation),
        FarmSessionInactiveTimeReported inactive => inactive.Seconds is > 0 and <= 86_400,
        FarmLootRecorded loot => loot.ItemId > 0 && ValidQuantity(loot.Quantity) && BoundedText(loot.ItemName, SessionLimits.MaxItemNameLength) &&
            (loot.SourceKind?.Length ?? 0) <= LootSourceKind.MaxTextLength,
        FarmLootSold sale => ValidQuantity(sale.Quantity) && Enum.IsDefined(sale.Channel) &&
            sale.NetProceeds is { Value: >= 0 and <= SessionLimits.MaxCopperPerEntry },
        FarmRawGoldRecorded raw => raw.Amount is { Value: > 0 and <= SessionLimits.MaxCopperPerEntry },
        FarmCostRecorded cost => cost.Amount is { Value: > 0 and <= SessionLimits.MaxCopperPerEntry } &&
            Enum.IsDefined(cost.Category) && (cost.Description?.Length ?? 0) <= SessionLimits.MaxTextLength,
        FarmSessionNoteAdded note => BoundedText(note.Text, SessionLimits.MaxTextLength),
        FarmSessionLootRepriced repriced => Valid(repriced.Valuation),
        FarmSessionCoinMovementObserved observed => Valid(observed.Movement),
        _ => false
    };

    static bool BoundedText(string? text, int length) => !string.IsNullOrWhiteSpace(text) && text.Length <= length;

    static bool ValidQuantity(int quantity) => quantity is >= 1 and <= SessionLimits.MaxQuantityPerEntry;

    static bool Valid(LootValuation? valuation) => valuation is not null && valuation.PriceTableAsOf != default &&
        BoundedText(valuation.PriceTableVersion, SessionLimits.MaxTextLength) && valuation.Prices is { } prices &&
        prices.Count() <= WorkspaceImportLimits.MaxFarmSessionFacts && prices.All(price => price is { ItemId: > 0 } &&
            price.VendorUnit is null or { Value: >= 0 and <= MaxUnitEstimateCopper } &&
            price.ReferenceUnit is null or { Value: >= 0 and <= MaxUnitEstimateCopper }) &&
        prices.Select(price => price.ItemId).Distinct().Count() == prices.Count();

    static bool Valid(ObservedCoinMovement? movement) => movement?.Rows is { Length: <= 7 } rows &&
        rows.All(row => row is { InCopper: >= 0 and <= MaxCoinMovementCopper, OutCopper: >= 0 and <= MaxCoinMovementCopper } &&
            Enum.IsDefined(row.Kind) && ValidLootSources(row)) && rows.Select(row => row.Kind).Distinct().Count() == rows.Length;

    static bool ValidLootSources(CoinWindowTotal row) => row.Kind == CoinWindowKind.Loot
        ? row.OutCopper == 0 && (row.LootSources is null || (row.LootSources.Length <= LootSourceKind.Count &&
            row.LootSources.All(source => source is { InCopper: > 0 and <= MaxCoinMovementCopper, SourceKind.Length: <= LootSourceKind.MaxTextLength }) &&
            row.LootSources.Sum(source => source.InCopper) <= row.InCopper))
        : row.LootSources is null;
}

[JsonConverter(typeof(FarmSessionExportFactConverter))]
public record FarmSessionExportFact(DateTimeOffset At, object Data);

// Restrict the kinds a backup can append without freezing the fields of each fact (e.g. loot can gain provenance).
sealed class FarmSessionExportFactConverter : JsonConverter<FarmSessionExportFact>
{
    public FarmSessionExportFactConverter() { }

    internal static readonly IReadOnlyDictionary<string, Type> FactTypes = new Dictionary<string, Type>(StringComparer.Ordinal)
    {
        ["paused"] = typeof(FarmSessionPaused),
        ["resumed"] = typeof(FarmSessionResumed),
        ["inactiveTime"] = typeof(FarmSessionInactiveTimeReported),
        ["ended"] = typeof(FarmSessionEnded),
        ["endedWithoutValuation"] = typeof(FarmSessionEndedWithoutValuation),
        ["loot"] = typeof(FarmLootRecorded),
        ["sale"] = typeof(FarmLootSold),
        ["rawGold"] = typeof(FarmRawGoldRecorded),
        ["cost"] = typeof(FarmCostRecorded),
        ["note"] = typeof(FarmSessionNoteAdded),
        ["repriced"] = typeof(FarmSessionLootRepriced),
        ["coinMovement"] = typeof(FarmSessionCoinMovementObserved)
    };

    public override FarmSessionExportFact Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var root = document.RootElement;
        var kind = WorkspaceImportFile.Section(root, "kind")?.GetString();
        var at = WorkspaceImportFile.Section(root, "at");
        var data = WorkspaceImportFile.Section(root, "data");
        if (kind is null || !FactTypes.TryGetValue(kind, out var type) || at is not { ValueKind: JsonValueKind.String } time ||
            data is not { ValueKind: JsonValueKind.Object } payload || payload.Deserialize(type, options) is not { } fact)
            throw new JsonException("Invalid farm session fact.");
        return new(time.GetDateTimeOffset(), NormalizeSourceKinds(fact));
    }

    static object NormalizeSourceKinds(object fact) => fact switch
    {
        FarmLootRecorded { SourceKind: { } kind } loot => loot with { SourceKind = LootSourceKind.Normalize(kind) },
        FarmSessionCoinMovementObserved { Movement.Rows: { } rows } observed => observed with
        {
            Movement = observed.Movement with { Rows = [.. rows.Select(NormalizeSourceKinds)] }
        },
        _ => fact
    };

    static CoinWindowTotal NormalizeSourceKinds(CoinWindowTotal row) => row?.LootSources is { } sources
        ? row with { LootSources = [.. sources.Select(source => source is not { SourceKind: { } kind }
            ? source : source with { SourceKind = LootSourceKind.Normalize(kind) })] }
        : row!;

    public override void Write(Utf8JsonWriter writer, FarmSessionExportFact value, JsonSerializerOptions options)
    {
        var type = value.Data.GetType();
        writer.WriteStartObject();
        writer.WriteString("kind", FactTypes.Single(entry => entry.Value == type).Key);
        writer.WriteString("at", value.At);
        writer.WritePropertyName("data");
        JsonSerializer.Serialize(writer, value.Data, type, options);
        writer.WriteEndObject();
    }
}

internal sealed class FarmSessionBackupReader(IEventLog eventLog, IEventTypes eventTypes)
{
    internal async Task<FarmSessionBackupRead> ReadAsync(FarmSession[] sessions, FarmSessionBackupIndex? index, CancellationToken cancellationToken)
    {
        if (sessions.Length > WorkspaceImportLimits.MaxFarmSessions)
            return new(null, new(WorkspaceImportSections.FarmSessions, sessions.Length, WorkspaceImportLimits.MaxFarmSessions));

        var originals = (index?.Entries ?? []).ToDictionary(entry => entry.StreamId, entry => entry.SessionId);
        var types = FarmSessionExportFactConverter.FactTypes.Values.Append(typeof(FarmSessionStarted)).Append(typeof(FarmSessionNoteRemoved))
            .Select(eventTypes.GetEventTypeFor).ToArray();
        var exports = new List<FarmSessionExport>();
        var eventCount = 0;
        foreach (var session in sessions)
        {
            var (start, facts, overLimit) = await ReadHistory(session, types, cancellationToken);
            if (overLimit is not null) return new(null, overLimit);
            if (start is not { CharacterId: { } owner, IsSample: false } || start.WorkspaceId != session.WorkspaceId || owner != session.CharacterId)
                continue;
            eventCount += facts.Length + 2 + (session.AuthoredRouteVersionId is null ? 0 : 1); // Start, index and optional link.
            if (eventCount > WorkspaceImportLimits.MaxEvents)
                return new(null, new(WorkspaceImportSections.FarmSessionFacts, eventCount, WorkspaceImportLimits.MaxEvents));
            var id = originals.GetValueOrDefault(session.Id.Value, session.Id.Value);
            exports.Add(new(id, owner.Value, session.StartedAt, start.Source, facts, start.RouteId?.Value, start.SourceSessionKey) { AuthoredRouteVersionId = session.AuthoredRouteVersionId });
        }
        return new(exports.Count == 0 ? null : [.. exports], null);
    }

    async Task<(FarmSessionStarted? Start, FarmSessionExportFact[] Facts, ExportOverLimit? OverLimit)> ReadHistory(
        FarmSession session, EventType[] types, CancellationToken cancellationToken)
    {
        var request = EventSequencePageRequest.Forward(null, 500, new(EventSourceId: session.Id, EventTypes: types));
        FarmSessionStarted? start = null;
        var facts = new List<FarmSessionExportFact?>();
        var notes = new List<int>();
        do
        {
            var page = await eventLog.GetPage(request, cancellationToken);
            start ??= page.Events.Select(appended => appended.Content).OfType<FarmSessionStarted>().FirstOrDefault();
            foreach (var appended in page.Events)
            {
                if (appended.Content is FarmSessionStarted) continue;
                if (appended.Content is FarmSessionNoteRemoved removed)
                {
                    if (removed.Index >= 0 && removed.Index < notes.Count)
                    {
                        facts[notes[removed.Index]] = null;
                        notes.RemoveAt(removed.Index);
                    }
                    continue;
                }
                if (appended.Content is FarmSessionNoteAdded) notes.Add(facts.Count);
                facts.Add(new(appended.Context.Occurred, appended.Content));
            }
            if (facts.Count > WorkspaceImportLimits.MaxFarmSessionFacts)
                return (null, [], new(WorkspaceImportSections.FarmSessionFacts, facts.Count, WorkspaceImportLimits.MaxFarmSessionFacts));
            if (!page.HasMore) break;
            request = request with { From = page.Next };
        } while (true);
        return (start, [.. facts.OfType<FarmSessionExportFact>()], null);
    }
}

internal record FarmSessionBackupRead(FarmSessionExport[]? Sessions, ExportOverLimit? OverLimit);
