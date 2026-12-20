using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Ledger.Flow;

public enum LedgerFlowNodeKind
{
    Income,
    Character,
    Expense,
    Unknown,
    Other
}

public record LedgerFlowNode(string Key, LedgerFlowNodeKind Kind, LedgerCategory? Category = null, CharacterId? CharacterId = null);

public record LedgerFlowEdge(string Key, LedgerFlowNode From, LedgerFlowNode To, long Copper, int LineCount);

/// <summary>Realized flows over browser calendar dates, inclusive of From and exclusive of Until.</summary>
[ReadModel]
public record LedgerFlow(DateOnly From, DateOnly Until, LedgerFlowEdge[] Bands)
{
    public static ISubject<LedgerFlow> LedgerFlowForWorkspace(
        WorkspaceId workspaceId, DateOnly from, DateOnly until, string timeZoneId, IReadModels models, TimeProvider clock) =>
        Flow.ObservePeriod(workspaceId, from, until, timeZoneId, models, clock)
            .Select(lines => new LedgerFlow(from, until, Flow.Edges(lines))).AsLiveQuery();
}

internal static class Flow
{
    static readonly LedgerFlowNode _other = new("other", LedgerFlowNodeKind.Other);

    internal static LedgerFlowEdge[] Edges(IEnumerable<LedgerLine> lines) =>
        [.. GroupMovements(lines).Select(group => new LedgerFlowEdge(Key(group.Key), group.Key.From, group.Key.To,
            group.Sum(move => move.Copper), group.Sum(move => move.Lines.Length)))
            .OrderByDescending(edge => edge.Copper).ThenBy(edge => edge.Key, StringComparer.Ordinal)];

    internal static LedgerLine[] LinesForEdge(IEnumerable<LedgerLine> lines, string edgeKey) =>
        [.. GroupMovements(lines).Where(group => Key(group.Key) == edgeKey).SelectMany(group => group).SelectMany(move => move.Lines)];

    internal static IObservable<LedgerLine[]> ObservePeriod(
        WorkspaceId workspaceId, DateOnly from, DateOnly until, string timeZoneId, IReadModels models, TimeProvider clock)
    {
        if (until.DayNumber - from.DayNumber is < 1 or > 90 || string.IsNullOrWhiteSpace(timeZoneId) ||
            !TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone))
        {
            return Observable.Return<LedgerLine[]>([]);
        }

        return LedgerStatement.ObserveWorkspaceWithTransfers<LedgerLine[]>(workspaceId, models, LedgerMath.Lines)
            .CombineLatest(models.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId && row.LinkedInto != null), (lines, aliases) =>
            {
                var linked = aliases.ToDictionary(row => row.Id);
                return InPeriod(lines, from, until, zone, clock.GetUtcNow()).Select(line => LedgerMath.RemapAlias(line, linked)).ToArray();
            });
    }

    internal static IEnumerable<LedgerLine> InPeriod(IEnumerable<LedgerLine> lines, DateOnly from, DateOnly until, TimeZoneInfo zone, DateTimeOffset now)
    {
        var today = Day(TimeZoneInfo.ConvertTime(now, zone));
        return lines.Where(line =>
        {
            // GDKP stores the chosen calendar date at UTC midnight, not an observation instant.
            var isRaidDate = line.Origin == LedgerOrigin.Gdkp;
            var day = Day(isRaidDate ? line.At.ToUniversalTime() : TimeZoneInfo.ConvertTime(line.At, zone));
            return day >= from && day < until && (isRaidDate ? day <= today : line.At <= now);
        });
    }

    static DateOnly Day(DateTimeOffset instant) => DateOnly.FromDateTime(instant.DateTime);

    static string Key((LedgerFlowNode From, LedgerFlowNode To) pair) => $"{pair.From.Key}:{pair.To.Key}";

    static IEnumerable<IGrouping<(LedgerFlowNode From, LedgerFlowNode To), Movement>> GroupMovements(IEnumerable<LedgerLine> lines)
    {
        var actual = lines.Where(line => !line.IsSample).ToArray();
        var moves = actual.Where(LedgerMath.IsCounted).Select(CashMovement).Concat(Transfers(actual)).ToArray();
        var volumes = moves.SelectMany(move => new[] { (Node: move.From, move.Copper), (Node: move.To, move.Copper) })
            .Where(item => item.Node.Kind is LedgerFlowNodeKind.Character or LedgerFlowNodeKind.Unknown)
            .GroupBy(item => item.Node).ToDictionary(group => group.Key, group => group.Sum(item => (decimal)item.Copper));
        var threshold = volumes.Values.Sum() * 0.03m;
        LedgerFlowNode Display(LedgerFlowNode node) =>
            node.Kind == LedgerFlowNodeKind.Character && volumes[node] < threshold ? _other : node;
        return moves.GroupBy(move => (From: Display(move.From), To: Display(move.To)));
    }

    static Movement CashMovement(LedgerLine line)
    {
        var character = Character(line.CharacterId);
        var income = line.Direction == CashDirection.Income;
        var kind = income ? LedgerFlowNodeKind.Income : LedgerFlowNodeKind.Expense;
        var category = new LedgerFlowNode($"{kind}-{line.Category}", kind, line.Category);
        return income ? new(category, character, Math.Abs(line.SignedCopper), [line]) : new(character, category, Math.Abs(line.SignedCopper), [line]);
    }

    static IEnumerable<Movement> Transfers(IEnumerable<LedgerLine> lines)
    {
        // Only the observed own-mail evidence has a known pair. A manual reconciliation mark names no counterparty.
        var receipts = lines.Where(line => line.Status == LedgerLineStatus.InternalTransfer && line.Origin == LedgerOrigin.OwnMailTransfer)
            .GroupBy(line => line.OriginId);
        foreach (var receipt in receipts)
        {
            var sent = receipt.FirstOrDefault(line => line.Direction == CashDirection.Expense);
            var received = receipt.FirstOrDefault(line => line.Direction == CashDirection.Income);
            if (sent is not null && received is not null)
            {
                yield return new(Character(sent.CharacterId), Character(received.CharacterId), received.SignedCopper, [sent, received]);
            }
        }
    }

    static LedgerFlowNode Character(CharacterId? id) => id is null
        ? new("unknown", LedgerFlowNodeKind.Unknown)
        : new($"character-{id.Value:D}", LedgerFlowNodeKind.Character, CharacterId: id);

    sealed record Movement(LedgerFlowNode From, LedgerFlowNode To, long Copper, LedgerLine[] Lines);
}

/// <summary>The rows behind a single displayed band, using the same period and grouping as the map.</summary>
[ReadModel]
public record LedgerFlowStatement(string EdgeKey, int Offset, LedgerLine[] Lines, int TotalLines, int PageSize)
{
    const int LineLimit = 50;

    public static ISubject<LedgerFlowStatement> LedgerFlowStatementForEdge(
        WorkspaceId workspaceId, DateOnly from, DateOnly until, string timeZoneId, string edgeKey, int offset, IReadModels models, TimeProvider clock) =>
        Flow.ObservePeriod(workspaceId, from, until, timeZoneId, models, clock)
            .Select(lines => Page(lines, edgeKey, Math.Max(0, offset))).AsLiveQuery();

    static LedgerFlowStatement Page(IEnumerable<LedgerLine> lines, string edgeKey, int offset)
    {
        var matches = Flow.LinesForEdge(lines, edgeKey);
        return new(edgeKey, offset, [.. matches.OrderByDescending(line => line.At).ThenBy(line => line.Key, StringComparer.Ordinal)
            .Skip(offset).Take(LineLimit)], matches.Length, LineLimit);
    }
}
