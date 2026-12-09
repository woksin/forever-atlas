using System.Globalization;
using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Staleness;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Ledger.GoldHistory;

public record DatedCoinObservation(DateTimeOffset At, long? Copper, SectionCompleteness Completeness);

/// <summary>Recent dated liquid-coin observations on one character stream. Rebuilt from import events.</summary>
[ReadModel]
public record CharacterCoinLog(CharacterId Id, WorkspaceId WorkspaceId, DatedCoinObservation[] Observations)
{
    internal const int MaximumObservations = 90;

    public static CharacterCoinLog Reduce(CharacterObserved observed, CharacterCoinLog? current, EventContext context) =>
        current ?? new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, []);

    public static CharacterCoinLog? Reduce(CurrencyObserved observed, CharacterCoinLog? current)
    {
        if (current is null || observed.ObservedAt is not { } at) return current;
        var amount = observed.Completeness != SectionCompleteness.Unknown && observed.Copper is { Value: >= 0 } copper
            ? (long?)copper.Value : null;
        var incoming = new DatedCoinObservation(at.ToUniversalTime(), amount, observed.Completeness);
        // Reimports often repeat the very same observation. An empty report does not erase known coin at that instant.
        var latest = current.Observations.FirstOrDefault(point => point.At == at);
        if (latest == incoming || (latest is { Copper: not null } && (amount is null || latest.Completeness.CompareTo(incoming.Completeness) > 0))) return current;
        return current with
        {
            Observations = [.. current.Observations.Where(point => point.At != at).Append(incoming)
                .OrderByDescending(point => point.At).Take(MaximumObservations)]
        };
    }

    public static CharacterCoinLog? Reduce(WorkspaceItemRemoved removed, CharacterCoinLog? current) => null;
    public static CharacterCoinLog? Reduce(CharacterRemovedWithWorkspace removed, CharacterCoinLog? current) => null;
}

/// <summary>Exact decimal digits of integer copper on the wire, including beyond JavaScript's safe integer range.</summary>
public record GoldHistoryPoint(DateTimeOffset At, string? Copper, int CharactersObserved, SectionCompleteness Completeness, bool IsGap = false);

/// <summary>Independent evidence on a UTC day. Movements are never applied to the balances.</summary>
public record GoldHistoryAnnotation(DateTimeOffset Day, int Imports, int LedgerEntries, string LedgerNetCopper);

[ReadModel]
public record GoldBalanceHistory(
    Guid Id,
    WorkspaceId WorkspaceId,
    string Name,
    string Region,
    string Ruleset,
    bool IsAccount,
    bool IsDemo,
    int CharactersInScope,
    GoldHistoryPoint[] Points,
    GoldHistoryAnnotation[] Annotations)
{
    internal const int WindowDays = 90;

    public static ISubject<IEnumerable<GoldBalanceHistory>> GoldHistoriesInWorkspace(
        WorkspaceId workspaceId, IReadModels rm, TimeProvider clock, CharacterId? characterId = null, GameRuleset? ruleset = null) =>
        Observable.CombineLatest(
            rm.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId),
            rm.Observe<CharacterCoinLog>(row => row.WorkspaceId == workspaceId),
            rm.Observe<ImportBatch>(batch => batch.WorkspaceId == workspaceId),
            LedgerStatement.ObserveLines(workspaceId, rm),
            (roster, logs, imports, ledger) => Build(workspaceId, roster, logs, imports, ledger, clock.GetUtcNow(), characterId, ruleset))
            .AsLiveQuery();

    internal static IEnumerable<GoldBalanceHistory> Build(
        WorkspaceId workspaceId, IEnumerable<CharacterDetail> roster, IEnumerable<CharacterCoinLog> logs,
        IEnumerable<ImportBatch> imports, IEnumerable<LedgerLine> ledger, DateTimeOffset now,
        CharacterId? characterId, GameRuleset? ruleset)
    {
        var start = DayOf(now).AddDays(1 - WindowDays);
        var characters = roster.ToArray();
        var aliases = characters.Where(row => row.LinkedInto is not null).ToLookup(row => row.LinkedInto!);
        var observations = logs.ToLookup(log => log.Id);
        var batches = imports.Where(batch => batch.ImportedAt >= start && batch.ImportedAt <= now).ToDictionary(batch => batch.Id);
        var cash = ledger.Where(line => line.CharacterId is not null && line.At >= start && line.At <= now && line.Status == LedgerLineStatus.Counted)
            .ToLookup(line => line.CharacterId!);

        var scope = characters.Where(row => row.RetiredAt is null &&
            (characterId is null || row.Id == characterId) &&
            (ruleset is null || string.Equals(row.Ruleset.Value, ruleset.Value, StringComparison.OrdinalIgnoreCase)))
            .Select(row => EvidenceFor(row, aliases[row.Id], observations, batches, cash, start, now)).ToArray();

        IEnumerable<GoldBalanceHistory> accounts = characterId is null
            ? scope.Where(evidence => evidence.Character.AccountAlias is { Value.Length: > 0 } alias && alias != AccountAlias.Unknown)
                .GroupBy(evidence => (Alias: evidence.Character.AccountAlias!.Value, Region: evidence.Character.Region.Value,
                    Ruleset: evidence.Character.Ruleset.Value, evidence.Character.IsDemo))
                .Select(group => ForAccount(workspaceId, group.Key.Alias, group.Key.Region, group.Key.Ruleset, group.Key.IsDemo, group.ToArray(), now))
            : [];
        return [.. accounts, .. scope.Select(evidence => ForCharacter(workspaceId, evidence, now))];
    }

    static CharacterEvidence EvidenceFor(CharacterDetail character, IEnumerable<CharacterDetail> aliases,
        ILookup<CharacterId, CharacterCoinLog> logs, IReadOnlyDictionary<ImportBatchId, ImportBatch> imports,
        ILookup<CharacterId, LedgerLine> ledger, DateTimeOffset start, DateTimeOffset now)
    {
        var members = new[] { character }.Concat(aliases.Where(alias => alias.IsDemo == character.IsDemo).OrderBy(alias => alias.Id.Value)).ToArray();
        var points = members.SelectMany(member => logs[member.Id]).SelectMany(log => log.Observations)
            .Where(point => point.At >= start && point.At <= now)
            .GroupBy(point => point.At)
            .Select(group => group.OrderByDescending(point => point.Copper.HasValue).ThenByDescending(point => point.Completeness).First())
            .OrderBy(point => point.At).TakeLast(CharacterCoinLog.MaximumObservations).ToArray();
        var batches = members.SelectMany(member => member.Batches).Distinct()
            .Select(id => imports.GetValueOrDefault(id)).OfType<ImportBatch>().Where(batch => batch.IsDemo == character.IsDemo).ToArray();
        var lines = members.SelectMany(member => ledger[member.Id]).Where(line => !line.IsSample || character.IsDemo).ToArray();
        return new(character, points, batches, lines);
    }

    static GoldBalanceHistory ForCharacter(WorkspaceId workspace, CharacterEvidence evidence, DateTimeOffset now)
    {
        var character = evidence.Character;
        var points = evidence.Points.Select(point => new GoldHistoryPoint(point.At, point.Copper?.ToString(CultureInfo.InvariantCulture),
            point.Copper.HasValue ? 1 : 0, point.Completeness));
        return new(character.Id.Value, workspace, character.Name.Value, character.Region.Value, character.Ruleset.Value, false, character.IsDemo,
            1, [.. WithGaps(points, now)], Annotate(evidence.Imports, evidence.Ledger));
    }

    static GoldBalanceHistory ForAccount(WorkspaceId workspace, string alias, string region, string ruleset, bool demo, CharacterEvidence[] members, DateTimeOffset now)
    {
        // Take each member's last observation of the UTC day. No earlier balance is carried into a missing day.
        var points = members.SelectMany(member => member.Points.GroupBy(point => DayOf(point.At)).Select(day => day.Last()))
            .GroupBy(point => DayOf(point.At)).OrderBy(day => day.Key)
            .Select(day => AccountPoint(day, members.Length));
        var id = ObservationIdentifier.For("account-gold-history", workspace, alias, region, ruleset, demo ? "sample" : "observed");
        return new(id, workspace, alias, region, ruleset, true, demo, members.Length, [.. WithGaps(points, now)],
            Annotate(members.SelectMany(member => member.Imports).DistinctBy(batch => batch.Id), members.SelectMany(member => member.Ledger)));
    }

    static GoldHistoryPoint AccountPoint(IEnumerable<DatedCoinObservation> day, int members)
    {
        var observations = day.ToArray();
        var known = observations.Where(point => point.Copper.HasValue).ToArray();
        if (known.Length != members) return new(observations.Max(point => point.At), null, known.Length, SectionCompleteness.Unknown);
        var copper = SumCopper(known.Select(point => point.Copper!.Value));
        var completeness = known.All(point => point.Completeness == SectionCompleteness.Complete) ? SectionCompleteness.Complete : SectionCompleteness.Partial;
        return new(observations.Max(point => point.At), copper, known.Length, completeness);
    }

    static IEnumerable<GoldHistoryPoint> WithGaps(IEnumerable<GoldHistoryPoint> points, DateTimeOffset now)
    {
        GoldHistoryPoint? previous = null;
        foreach (var point in points)
        {
            if (GapBefore(previous, point.At) is { } gap) yield return gap;
            yield return point;
            previous = point;
        }
        if (GapBefore(previous, now) is { } trailing) yield return trailing;
    }

    static GoldHistoryPoint? GapBefore(GoldHistoryPoint? previous, DateTimeOffset at) =>
        previous is { Copper: not null } && at - previous.At > TimeSpan.FromDays(StalenessLimits.CharacterSectionDays)
            ? new(previous.At.AddDays(StalenessLimits.CharacterSectionDays), null, 0, SectionCompleteness.Unknown, IsGap: true)
            : null;

    static GoldHistoryAnnotation[] Annotate(IEnumerable<ImportBatch> imports, IEnumerable<LedgerLine> ledger)
    {
        var batches = imports.ToLookup(batch => DayOf(batch.ImportedAt));
        var lines = ledger.ToLookup(line => DayOf(line.At));
        var days = batches.Select(day => day.Key).Union(lines.Select(day => day.Key)).Order();
        return [.. days.Select(day => new GoldHistoryAnnotation(day, batches[day].Count(), lines[day].Count(),
            SumCopper(lines[day].Select(line => line.SignedCopper))))];
    }

    static DateTimeOffset DayOf(DateTimeOffset at) => new(at.UtcDateTime.Date, TimeSpan.Zero);

    // A roster or a day's cash movements can sum beyond a single Int64 amount.
    static string SumCopper(IEnumerable<long> amounts) =>
        amounts.Aggregate((Int128)0, (total, amount) => checked(total + amount)).ToString(CultureInfo.InvariantCulture);

    sealed record CharacterEvidence(CharacterDetail Character, DatedCoinObservation[] Points, ImportBatch[] Imports, LedgerLine[] Ledger);
}
