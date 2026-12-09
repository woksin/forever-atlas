using System.Globalization;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Opportunities;
using ForeverAtlas.Market.Opportunities.Candidates;
using ForeverAtlas.Market.Opportunities.Fixture;
using ForeverAtlas.Market.Opportunities.History;
using ForeverAtlas.Market.Opportunities.Sources;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Advisor.Tools.WorkspaceReads;

internal sealed partial class WorkspaceReads
{
    internal OpportunityReads Opportunities(IServiceProvider services) => new(services.GetRequiredService<MarketAnalyticsStore>(),
        services.GetRequiredService<IBookHistory>(), services.GetRequiredService<CandidateStore>(),
        services.GetRequiredService<OpportunityFixtureSource>(), _models, _clock);

    internal sealed class OpportunityReads(MarketAnalyticsStore analytics, IBookHistory history, CandidateStore candidates,
        OpportunityFixtureSource fixture, IReadModels models, TimeProvider clock)
    {
        internal const int HistoryDays = 30;
        const string EvidenceSource = "Forever Atlas workspace market evidence";
        const string CandidateSource = "Forever Atlas opportunity candidate projection";

        internal async Task<ObservationPage<DiscoveredMarketObservation>> Discover(WorkspaceToolScope scope, int page, CancellationToken token)
        {
            var context = await Context(scope, token);
            var rows = await MarketMetadata(context, null, page, token);
            return Window(rows.Select(row => new DiscoveredMarketObservation(row.Market, row.ObservedAt,
                ScanAge(context.AsOf, row.ObservedAt))), page, context);
        }

        internal async Task<MarketOverviewObservation> Overview(WorkspaceToolScope scope, MarketKey market, int page, CancellationToken token)
        {
            var context = await Context(scope, token);
            var rows = await MarketMetadata(context, market, page, token);
            return new(market.Value, Window(rows.Select(row => new MarketSourceObservation(Clip(row.Source!), row.ObservedAt,
                ScanAge(context.AsOf, row.ObservedAt))), page, context));
        }

        internal async Task<ObservationPage<MarketSourceHealthObservation>> SourceHealth(WorkspaceToolScope scope, MarketKey market, int page,
            CancellationToken token)
        {
            var context = await Context(scope, token);
            var rows = await MarketMetadata(context, market, page, token);
            return Window(rows.Select(row => new MarketSourceHealthObservation(Clip(row.Source!), row.ObservedAt,
                ScanAge(context.AsOf, row.ObservedAt), SourceCapabilities.Matrix
                    .Where(capability => SourceRights.CanShowToAi(new(row.Source!), capability)).ToArray())), page, context);
        }

        internal async Task<ItemHistoryObservations> History(WorkspaceToolScope scope, MarketKey market, MarketItemId item, int days, int page,
            CancellationToken token)
        {
            var context = await Context(scope, token);
            var since = context.AsOf.AddDays(-days);
            var books = await Books(context, market, item, since, token);
            var rows = books.Where(book => SourceRights.CanShowToAi(book.Evidence.Source, SourceCapabilities.PriceHistory))
                .Select(book => new ItemHistoryObservation(Evidence(book, context.AsOf), book.SummaryLowestUnitCopper,
                    book.SummaryMedianUnitCopper, book.SummaryQuantity));
            return new(market.Value, item.Value, since, Observations(rows, page, new(EvidenceSource, context.AsOf, context.IsDemo)));
        }

        internal async Task<MarketDepthObservation> Depth(WorkspaceToolScope scope, MarketKey market, MarketItemId item, int quantity,
            CancellationToken token)
        {
            var context = await Context(scope, token);
            var books = await Books(context, market, item, context.AsOf.AddDays(-HistoryDays), token);
            if (books.FirstOrDefault() is not { } book)
                return new(market.Value, item.Value, context.AsOf, context.IsDemo, quantity, "unknown", nameof(OpportunityReason.BookUnavailable));

            var evidence = Evidence(book, context.AsOf);
            if (book.Coverage != BookCoverage.Complete)
                return new(market.Value, item.Value, context.AsOf, context.IsDemo, quantity, "unknown", nameof(OpportunityReason.DepthUnavailable), evidence);

            var result = AcquisitionWalker.Walk(book, AcquisitionStrategy.FixedQuantity, quantity, context.AsOf);
            return new(market.Value, item.Value, context.AsOf, context.IsDemo, quantity, result.Status.ToString().ToLowerInvariant(), result.Reason.ToString(),
                evidence, book.ExecutionMode.ToString(), result.Fill is { } fill
                    ? new(fill.Units, fill.CostCopper, fill.UnfilledUnits, fill.ExcessUnits, fill.MarginalAsk.TotalCopper, fill.MarginalAsk.Units)
                    : null);
        }

        internal async Task<ObservationPage<OpportunityObservation>> Find(WorkspaceToolScope scope, MarketKey market, int page, CancellationToken token)
        {
            var context = await Context(scope, token);
            OpportunityCandidate[] rows = context.Workspace switch
            {
                null => [],
                { IsDemo: true } => DemoCandidates(context, market, page),
                _ => await candidates.ReadForAi(scope.WorkspaceId, market, page * PageSize, PageSize + 1, token)
            };
            return Window(rows.Select(row => Candidate(row, context.AsOf)), page, context, CandidateSource);
        }

        static OpportunityCandidate[] DemoCandidates(MarketReadContext context, MarketKey market, int page) => context.Fixtures
            .Where(entry => entry.Book.Market == market && entry.Book.Evidence.ValidUntil > context.AsOf)
            .SelectMany(entry => CandidateGenerator.Generate(context.Workspace!.Id, entry.Book, null, entry.AsOf, isFixture: true))
            .Where(row => CandidateStore.CanShowToAi(row.Evidence))
            .OrderByDescending(row => row.EvaluatedAt).ThenBy(row => row.Id, StringComparer.Ordinal)
            .Skip(page * PageSize).Take(PageSize + 1).ToArray();

        async Task<MarketReadContext> Context(WorkspaceToolScope scope, CancellationToken token)
        {
            var contents = await models.GetInstanceById<WorkspaceContents>(scope.WorkspaceId.Value).WaitAsync(token);
            var workspace = contents is { IsDeleted: false } && contents.Id == scope.WorkspaceId ? contents : null;
            FixtureBook[] fixtures = workspace is { IsDemo: true } ? fixture.Books.Where(entry => CanReveal(entry.Book)).ToArray() : [];
            return new(workspace, fixtures.Length > 0 ? fixtures.Max(entry => entry.AsOf) : clock.GetUtcNow(), fixtures);
        }

        async Task<IEnumerable<OrderBookObservation>> Books(MarketReadContext context, MarketKey market, MarketItemId item,
            DateTimeOffset since, CancellationToken token)
        {
            if (context.Workspace is not { } workspace) return [];
            var books = workspace.IsDemo ? ReplayBooks(context, market, item) :
                (await history.ForItem(workspace.Id, market, item, since, token)).Where(IsRealBook);
            return books.Where(book => IsInWindow(book, context.AsOf, since) && CanReveal(book))
                .OrderByDescending(book => book.Evidence.ObservedAt).ThenByDescending(book => book.Evidence.RetrievedAt)
                .ThenBy(book => book.Evidence.Source.Value, StringComparer.Ordinal).ThenBy(book => book.Evidence.SnapshotId, StringComparer.Ordinal);
        }

        static IEnumerable<OrderBookObservation> ReplayBooks(MarketReadContext context, MarketKey market, MarketItemId item) =>
            context.Fixtures.Select(entry => entry.Book).Where(book => book.Market == market && book.Item == item);

        bool IsRealBook(OrderBookObservation book) => book.Evidence.Source.Value != FixtureMarketProvider.Id && book.Evidence.Source != fixture.Descriptor.Id;

        static bool IsInWindow(OrderBookObservation book, DateTimeOffset asOf, DateTimeOffset since) =>
            book.Evidence.ObservedAt >= since && book.Evidence.RetrievedAt <= asOf;

        Task<MarketMetadataRow[]> MarketMetadata(MarketReadContext context, MarketKey? market, int page, CancellationToken token) =>
            context.Workspace switch
            {
                null => Task.FromResult(Array.Empty<MarketMetadataRow>()),
                { IsDemo: true } => Task.FromResult(DemoMetadata(context, market, page * PageSize)),
                _ => StoredMetadata(context, market, page * PageSize, token)
            };

        static MarketMetadataRow[] DemoMetadata(MarketReadContext context, MarketKey? market, int offset) => context.Fixtures.Select(entry => entry.Book)
            .Where(book => (market is null || book.Market == market) && IsInWindow(book, context.AsOf, context.AsOf.AddDays(-HistoryDays)))
            .GroupBy(book => new { Market = book.Market.Value, Source = market is null ? null : book.Evidence.Source.Value })
            .OrderBy(group => group.Key.Market, StringComparer.Ordinal).ThenBy(group => group.Key.Source, StringComparer.Ordinal)
            .Skip(offset).Take(PageSize + 1)
            .Select(group => new MarketMetadataRow(group.Key.Market, group.Key.Source, group.Max(book => book.Evidence.ObservedAt))).ToArray();

        async Task<MarketMetadataRow[]> StoredMetadata(MarketReadContext context, MarketKey? market, int offset, CancellationToken token)
        {
            await using var connection = await analytics.OpenExisting(token, [OpportunityTables.Observation]);
            if (connection is null) return [];
            connection.CreateFunction<string, int, int, bool>("market_book_may_be_shown", (source, coverage, mode) =>
            {
                token.ThrowIfCancellationRequested();
                return CanReveal(new(source), (BookCoverage)coverage, (LotExecutionMode)mode);
            }, isDeterministic: true);
            using var query = connection.CreateCommand();
            query.CommandText = $"""
                SELECT market_key, CASE WHEN $market IS NULL THEN NULL ELSE source_id END AS shown_source, MAX(observed_at)
                FROM {OpportunityTables.Observation}
                WHERE workspace_id = $workspace AND ($market IS NULL OR market_key = $market) AND is_fixture = 0
                    AND source_id NOT IN ($fixture, $replay) AND length(market_key) BETWEEN 1 AND 120
                    AND observed_at >= $since AND retrieved_at <= $asOf
                    AND market_book_may_be_shown(source_id, coverage, execution_mode)
                GROUP BY market_key, shown_source
                ORDER BY market_key, shown_source
                LIMIT $limit OFFSET $offset
                """;
            query.Parameters.AddWithValue("$workspace", context.Workspace!.Id.Value.ToString("D"));
            query.Parameters.AddWithValue("$market", (object?)market?.Value ?? DBNull.Value);
            query.Parameters.AddWithValue("$fixture", FixtureMarketProvider.Id);
            query.Parameters.AddWithValue("$replay", fixture.Descriptor.Id.Value);
            query.Parameters.AddWithValue("$since", context.AsOf.AddDays(-HistoryDays).ToUnixTimeMilliseconds());
            query.Parameters.AddWithValue("$asOf", context.AsOf.ToUnixTimeMilliseconds());
            query.Parameters.AddWithValue("$limit", PageSize + 1);
            query.Parameters.AddWithValue("$offset", offset);
            using var reader = await query.ExecuteReaderAsync(token);
            var result = new List<MarketMetadataRow>(PageSize + 1);
            while (await reader.ReadAsync(token))
                result.Add(new(reader.GetString(0), reader.IsDBNull(1) ? null : reader.GetString(1), DateTimeOffset.FromUnixTimeMilliseconds(reader.GetInt64(2))));
            return result.ToArray();
        }

        static bool CanReveal(OrderBookObservation book) => CanReveal(book.Evidence.Source, book.Coverage, book.ExecutionMode);

        static bool CanReveal(ProviderId source, BookCoverage coverage, LotExecutionMode mode) =>
            SourceRights.CanShowToAi(source, SourceCapabilities.ObservedAt) && (coverage switch
            {
                BookCoverage.SummaryOnly => SourceRights.CanShowToAi(source, SourceCapabilities.ItemSummary),
                BookCoverage.Complete or BookCoverage.Partial when mode == LotExecutionMode.DivisibleUnits =>
                    SourceRights.CanShowToAi(source, SourceCapabilities.AggregateDepth),
                BookCoverage.Complete or BookCoverage.Partial when mode == LotExecutionMode.WholeLotOnly =>
                    SourceRights.CanShowToAi(source, SourceCapabilities.ExecutableLots),
                _ => false
            });

        static MarketBookEvidenceObservation Evidence(OrderBookObservation book, DateTimeOffset asOf) =>
            Evidence(book.Evidence.Source.Value, book.Evidence.SnapshotId, book.Evidence.GameBuild, book.Coverage.ToString(),
                book.Evidence.ObservedAt, book.Evidence.ValidUntil, asOf);

        static MarketBookEvidenceObservation Evidence(string source, string snapshot, string build, string coverage, DateTimeOffset observedAt,
            DateTimeOffset validUntil, DateTimeOffset asOf) => new(Clip(source), Clip(snapshot), Clip(build), Clip(coverage), observedAt, validUntil,
                ScanAge(asOf, observedAt), validUntil <= asOf);

        static OpportunityObservation Candidate(OpportunityCandidate row, DateTimeOffset asOf) => new(
            Clip(row.Id), Clip(row.Version), row.ItemId.Value, Clip(row.Strategy), Clip(row.Status), Clip(row.Reason),
            row.EvaluatedAt, Clip(row.ModelVersion), Evidence(row.Evidence.Source, row.Evidence.SnapshotId, row.Evidence.GameBuild,
                row.Evidence.Coverage, row.Evidence.ObservedAt, row.Evidence.ValidUntil, asOf),
            row.Evidence.Sources.Take(PageSize).Select(Clip).ToArray(), row.Evidence.Sources.Length, row.Evidence.OldestObservedAt,
            row.ObservedAsk is { } ask ? Ask(ask) : null, Copper(row.ReferenceCopper), row.ObservationCount, row.WarmingUp,
            row.Acquisition is { } fill && Copper(fill.BuyoutCopper) is { } cost
                ? new(cost, fill.Units, fill.PrefixTiers, Ask(fill.MarginalAsk), fill.NextAsk is { } next ? Ask(next) : null, fill.GapPercent) : null);

        static MarketAskObservation Ask(CandidateAsk ask) => new(Copper(ask.TotalCopper), ask.Units);

        static long? Copper(string? value) => long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var amount) ? amount : null;

        static ObservationPage<T> Window<T>(IEnumerable<T> rows, int page, MarketReadContext context, string source = EvidenceSource)
        {
            var window = Page(rows.Take(PageSize + 1).ToArray(), page, source);
            return new(window.Source, context.AsOf, window.Items, window.NextPage, window.HasMore, context.IsDemo);
        }

        sealed record MarketReadContext(WorkspaceContents? Workspace, DateTimeOffset AsOf, FixtureBook[] Fixtures)
        {
            internal bool? IsDemo => Workspace?.IsDemo;
        }

        sealed record MarketMetadataRow(string Market, string? Source, DateTimeOffset ObservedAt);
    }
}

public sealed record DiscoveredMarketObservation(string MarketKey, DateTimeOffset LatestObservedAt, long ObservationAgeSeconds);
public sealed record MarketOverviewObservation(string MarketKey, ObservationPage<MarketSourceObservation> Sources);
public sealed record MarketSourceObservation(string Source, DateTimeOffset LatestObservedAt, long ObservationAgeSeconds);
public sealed record MarketSourceHealthObservation(string Source, DateTimeOffset LatestObservedAt, long ObservationAgeSeconds, string[] AiCapabilities);
public sealed record ItemHistoryObservations(string MarketKey, Guid ItemId, DateTimeOffset Since, ObservationPage<ItemHistoryObservation> Observations);
public sealed record ItemHistoryObservation(MarketBookEvidenceObservation Evidence, long? SummaryLowestUnitCopper, long? SummaryMedianUnitCopper,
    long? SummaryQuantity);
public sealed record MarketBookEvidenceObservation(string Source, string SnapshotId, string GameBuild, string Coverage, DateTimeOffset ObservedAt,
    DateTimeOffset ValidUntil, long ObservationAgeSeconds, bool IsStale);
public sealed record MarketDepthObservation(string MarketKey, Guid ItemId, DateTimeOffset AsOf, bool? IsDemo, int RequestedUnits, string Status,
    string Reason, MarketBookEvidenceObservation? Evidence = null, string? ExecutionMode = null, MarketDepthFill? Fill = null);
public sealed record MarketDepthFill(long Units, long CostCopper, long UnfilledUnits, long ExcessUnits, long MarginalAskTotalCopper, long MarginalAskUnits);
public sealed record OpportunityObservation(string Id, string Version, Guid ItemId, string Strategy, string Status, string Reason, DateTimeOffset EvaluatedAt,
    string ModelVersion, MarketBookEvidenceObservation Evidence, string[] LineageSources, int LineageSourceCount, DateTimeOffset OldestObservedAt,
    MarketAskObservation? ObservedAsk, long? ReferenceCopper, int ObservationCount, bool WarmingUp, OpportunityAcquisitionObservation? Acquisition);
public sealed record MarketAskObservation(long? TotalCopper, long Units);
public sealed record OpportunityAcquisitionObservation(long CostCopper, long Units, int? PrefixTiers, MarketAskObservation MarginalAsk,
    MarketAskObservation? NextAsk, decimal? GapPercent);
