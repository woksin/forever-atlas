using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Exporting;
using ForeverAtlas.Farming.Pricing;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Gdkp;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Economy.Reporting.Exporting;

/// <summary>Read-only CSV downloads from the same workspace evidence used by Ledger and Farming.</summary>
[ApiController]
[Route("api/workspaces/{workspaceId:guid}/reports")]
[Cratis.Arc.AspNetResult]
[ExportAudienceAttribute(ExportAudience.Private)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AccountingCsvController(IReadModels models, TimeProvider clock) : ControllerBase
{
    static readonly TimeSpan _snapshotTimeout = TimeSpan.FromSeconds(15);

    [HttpGet("ledger.csv")]
    public async Task<IActionResult> Ledger(Guid workspaceId, [FromQuery] Guid? characterId, CancellationToken cancellationToken, [FromQuery] string? ruleset = null)
    {
        if (await FindWorkspace(workspaceId, cancellationToken) is not { IsDeleted: false } contents) return NotFound();
        CharacterId? character = characterId is { } id ? new(id) : null;
        if (character is not null && !WorkspaceContents.OwnsCharacter(contents, character)) return NotFound();
        WorkspaceId workspace = workspaceId;
        var members = character is null ? null : (await LinkedObservations.Members(character, models).WaitAsync(cancellationToken)).ToHashSet();
        var lines = await LedgerStatement.ObserveWorkspaceWithTransfers(workspace, models,
                (entries, sessions, trades, reconciliation, invoices, journalator, transfers) =>
                    LedgerMath.Lines(entries, sessions, trades, reconciliation, invoices, journalator, transfers))
            .CombineLatest(LedgerStatement.ObserveRulesetCharacters(workspace, models, ruleset is null ? null : new GameRuleset(ruleset)),
                (rows, scope) => rows.Where(line => LedgerMath.InRuleset(line.CharacterId, scope)))
            .FirstAsync().Timeout(_snapshotTimeout).ToTask(cancellationToken);

        var now = clock.GetUtcNow();
        var csv = new AccountingCsv("line_key", "linked_line_key", "character_id", "source", "category", "direction", "status",
            "demo_workspace", "sample", "included_in_totals", "evidence_at_utc", "evidence_date_utc", "evidence_age_seconds", "evidence_age_days",
            "reported_copper", "reported_gold", "cash_range_low_copper", "cash_range_high_copper");
        foreach (var line in lines.Where(line => members is null || line.CharacterId is { } owner && members.Contains(owner))
                     .OrderByDescending(line => line.At).ThenBy(line => line.Key, StringComparer.Ordinal))
            WriteLedgerRow(csv, line, contents.IsDemo, now);

        return await Download(workspaceId, csv, "forever-atlas-ledger.csv", cancellationToken);
    }

    [HttpGet("farm-sessions.csv")]
    public async Task<IActionResult> FarmSessions(Guid workspaceId, CancellationToken cancellationToken)
    {
        if (await FindWorkspace(workspaceId, cancellationToken) is not { IsDeleted: false } contents) return NotFound();
        WorkspaceId workspace = workspaceId;
        var sessions = await models.Observe<FarmSession>(session => session.WorkspaceId == workspace && session.State == FarmSessionState.Ended)
            .FirstAsync().Timeout(_snapshotTimeout).ToTask(cancellationToken);

        var now = clock.GetUtcNow();
        var csv = new AccountingCsv("session_id", "character_id", "source", "demo_workspace", "sample", "started_at_utc", "ended_at_utc",
            "active_seconds", "session_evidence_age_seconds", "cash_evidence_from_utc", "cash_evidence_through_utc", "cash_evidence_max_age_seconds",
            "raw_gold_copper", "sales_copper", "costs_copper", "recorded_net_copper",
            "recorded_net_gold", "recorded_net_range_low_copper", "recorded_net_range_high_copper", "priced_unsold_loot_estimate_copper",
            "priced_unsold_loot_estimate_gold", "unpriced_loot_lines", "price_table_as_of_utc", "price_table_age_seconds", "price_basis");
        foreach (var session in sessions.OrderByDescending(session => session.StartedAt).ThenBy(session => session.Id.Value))
            WriteSessionRow(csv, session, contents.IsDemo, now);

        return await Download(workspaceId, csv, "forever-atlas-farm-sessions.csv", cancellationToken);
    }

    static void WriteLedgerRow(AccountingCsv csv, LedgerLine line, bool demoWorkspace, DateTimeOffset now)
    {
        // Descriptions and source free text can contain names even when the underlying observation has no name field.
        var dateOnly = line.Origin == LedgerOrigin.Gdkp;
        var evidenceInstant = dateOnly ? (DateTimeOffset?)null : line.At;
        var evidenceDay = dateOnly ? GdkpRaidDate.FromLedgerDate(line.At) : null;
        long? exactCash = line.Status == LedgerLineStatus.Pending ? null : line.SignedCopper;
        csv.Row(line.Key, line.LinkedKey, line.CharacterId?.Value, line.Origin, line.Category, line.Direction, line.Status,
            demoWorkspace, line.IsSample, LedgerMath.IsCounted(line), evidenceInstant, evidenceDay,
            AccountingCsv.AgeSeconds(evidenceInstant, now), dateOnly ? AgeDays(line.At, now) : null,
            line.SignedCopper, AccountingCsv.Gold(line.SignedCopper), exactCash, exactCash);
    }

    static void WriteSessionRow(AccountingCsv csv, FarmSession session, bool demoWorkspace, DateTimeOffset now)
    {
        var view = FarmSessionMath.ToView(session);
        var priceTable = session.LatestValuation?.Valuation;
        var tableAt = priceTable?.PriceTableAsOf;
        var cashDates = view.Cash.Select(line => (DateTimeOffset?)line.At).ToArray();
        var firstCashAt = cashDates.Min();
        var cashKnown = firstCashAt is not null;
        long? exactNet = cashKnown ? view.RealizedNetCopper : null;
        csv.Row(view.Id.Value, view.CharacterId?.Value, view.Source, demoWorkspace, view.IsSample, view.StartedAt, view.EndedAt,
            view.ActiveSeconds, AccountingCsv.AgeSeconds(view.EndedAt, now), firstCashAt, cashDates.Max(), AccountingCsv.AgeSeconds(firstCashAt, now),
            cashKnown ? view.RawGoldCopper : null, cashKnown ? view.SalesCopper : null, cashKnown ? view.CostsCopper : null,
            exactNet, AccountingCsv.Gold(exactNet), exactNet, exactNet, view.ProvisionalLootCopper, AccountingCsv.Gold(view.ProvisionalLootCopper),
            view.UnpricedLootLines, tableAt, AccountingCsv.AgeSeconds(tableAt, now), PriceBasis(priceTable));
    }

    static string? PriceBasis(LootValuation? table) => table?.PriceTableVersion switch
    {
        null => null,
        ReferencePriceTable.Version => "synthetic_reference_table",
        _ => "recorded_price_table"
    };

    async Task<IActionResult> Download(Guid workspaceId, AccountingCsv csv, string fileName, CancellationToken cancellationToken) =>
        await FindWorkspace(workspaceId, cancellationToken) is { IsDeleted: false }
            ? File(csv.Bytes(), "text/csv; charset=utf-8", fileName)
            : NotFound();

    async Task<WorkspaceContents?> FindWorkspace(Guid workspaceId, CancellationToken cancellationToken) =>
        workspaceId == Guid.Empty ? null : await models.GetInstanceById<WorkspaceContents>(workspaceId).WaitAsync(cancellationToken);

    static int? AgeDays(DateTimeOffset date, DateTimeOffset now) =>
        date.UtcDateTime.Date <= now.UtcDateTime.Date ? (now.UtcDateTime.Date - date.UtcDateTime.Date).Days : null;
}
