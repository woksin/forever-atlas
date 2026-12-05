using ForeverAtlas.Market.Analytics;

namespace ForeverAtlas.Market.Opportunities.History;

/// <summary>The workspace-owned opportunity extension to market.db (ADR 0233).</summary>
internal static class OpportunityTables
{
    internal const string Observation = "market_observation";
    internal const string Level = "book_level";
    internal const string Lot = "auction_lot";
    internal const string Feature = "market_feature";
    internal const string Regime = "market_regime";
    internal const string Candidate = "opportunity_candidate";
    internal const string ModelRun = "model_run";
    internal const string BacktestOutcome = "backtest_outcome";
    internal const string SellingEvidence = "opportunity_selling_evidence";
    internal const string RemovedWorkspace = "opportunity_removed_workspace";

    internal static IReadOnlyList<string> BookTables { get; } = Array.AsReadOnly(new[] { Observation, Level, Lot });

    internal static AnalyticsTableSet TableSet { get; } = new(
        [Observation, Level, Lot, Feature, Regime, Candidate, RemovedWorkspace, ModelRun, BacktestOutcome, SellingEvidence],
        BookSchema + DerivedSchema + BacktestSchema + DeletionGuards());

    const string ObservationIdentity = "workspace_id, market_key, item_id, source_id, snapshot_id";
    const string ItemIdentity = "workspace_id, market_key, item_id";

    const string BookSchema = $"""
        CREATE TABLE IF NOT EXISTS {RemovedWorkspace} (
            workspace_id TEXT PRIMARY KEY NOT NULL
        ) WITHOUT ROWID;
        CREATE TABLE IF NOT EXISTS {Observation} (
            workspace_id TEXT NOT NULL,
            market_key TEXT NOT NULL,
            item_id TEXT NOT NULL,
            source_id TEXT NOT NULL,
            snapshot_id TEXT NOT NULL,
            observed_at INTEGER NOT NULL,
            retrieved_at INTEGER NOT NULL,
            valid_until INTEGER NOT NULL,
            game_build TEXT NOT NULL,
            provider_market_key TEXT NOT NULL,
            schema_version TEXT NOT NULL,
            fact_type TEXT NOT NULL,
            is_fixture INTEGER NOT NULL,
            coverage INTEGER NOT NULL,
            execution_mode INTEGER NOT NULL,
            divisible_ownership_verified INTEGER NOT NULL,
            summary_lowest_unit_copper INTEGER NULL,
            summary_median_unit_copper INTEGER NULL,
            summary_quantity INTEGER NULL,
            PRIMARY KEY ({ObservationIdentity})
        ) WITHOUT ROWID;
        CREATE INDEX IF NOT EXISTS market_observation_item_time ON {Observation} ({ItemIdentity}, observed_at);
        CREATE INDEX IF NOT EXISTS market_observation_market_time ON {Observation} (workspace_id, market_key, observed_at, item_id);
        CREATE TABLE IF NOT EXISTS {Level} (
            workspace_id TEXT NOT NULL,
            market_key TEXT NOT NULL,
            item_id TEXT NOT NULL,
            source_id TEXT NOT NULL,
            snapshot_id TEXT NOT NULL,
            unit_copper INTEGER NOT NULL,
            quantity INTEGER NOT NULL,
            listing_count INTEGER NULL,
            PRIMARY KEY ({ObservationIdentity}, unit_copper),
            FOREIGN KEY ({ObservationIdentity}) REFERENCES {Observation} ({ObservationIdentity}) ON DELETE CASCADE
        ) WITHOUT ROWID;
        CREATE TABLE IF NOT EXISTS {Lot} (
            workspace_id TEXT NOT NULL,
            market_key TEXT NOT NULL,
            item_id TEXT NOT NULL,
            source_id TEXT NOT NULL,
            snapshot_id TEXT NOT NULL,
            ordinal INTEGER NOT NULL,
            source_auction_id TEXT NULL,
            quantity INTEGER NOT NULL,
            total_buyout_copper INTEGER NULL,
            is_owned INTEGER NULL,
            PRIMARY KEY ({ObservationIdentity}, ordinal),
            FOREIGN KEY ({ObservationIdentity}) REFERENCES {Observation} ({ObservationIdentity}) ON DELETE CASCADE
        ) WITHOUT ROWID;
        """;

    const string DerivedSchema = $"""
        CREATE TABLE IF NOT EXISTS {Feature} (
            workspace_id TEXT NOT NULL,
            market_key TEXT NOT NULL,
            item_id TEXT NOT NULL,
            as_of INTEGER NOT NULL,
            reference_unit_copper INTEGER NULL,
            observation_count INTEGER NOT NULL,
            distinct_days INTEGER NOT NULL,
            warming_up INTEGER NOT NULL,
            regime INTEGER NOT NULL,
            current_lowest_unit_copper INTEGER NULL,
            discount_to_reference_percent TEXT NULL,
            refill_units_per_hour TEXT NULL,
            regime_reason TEXT NULL,
            lineage_json TEXT NOT NULL,
            PRIMARY KEY ({ItemIdentity})
        ) WITHOUT ROWID;
        CREATE TABLE IF NOT EXISTS {Regime} (
            workspace_id TEXT NOT NULL,
            market_key TEXT NOT NULL,
            item_id TEXT NOT NULL,
            as_of INTEGER NOT NULL,
            regime INTEGER NOT NULL,
            regime_reason TEXT NULL,
            lineage_json TEXT NOT NULL,
            PRIMARY KEY ({ItemIdentity}, as_of)
        ) WITHOUT ROWID;
        CREATE TABLE IF NOT EXISTS {Candidate} (
            workspace_id TEXT NOT NULL,
            market_key TEXT NOT NULL,
            item_id TEXT NOT NULL,
            strategy TEXT NOT NULL,
            status TEXT NOT NULL,
            reason TEXT NULL,
            generated_at INTEGER NOT NULL,
            expires_at INTEGER NOT NULL,
            payload_json TEXT NOT NULL,
            lineage_json TEXT NOT NULL,
            PRIMARY KEY ({ItemIdentity}, strategy)
        ) WITHOUT ROWID;
        CREATE INDEX IF NOT EXISTS opportunity_candidate_expiry ON {Candidate} (workspace_id, market_key, expires_at);
        """;

    const string BacktestSchema = $"""
        CREATE TABLE IF NOT EXISTS {ModelRun} (
            run_key TEXT PRIMARY KEY NOT NULL,
            workspace_id TEXT NOT NULL,
            market_key TEXT NOT NULL,
            item_id TEXT NOT NULL,
            model_version TEXT NOT NULL,
            source_id TEXT NOT NULL,
            fixture_version TEXT NOT NULL,
            scorecard_json TEXT NOT NULL
        ) WITHOUT ROWID;
        CREATE INDEX IF NOT EXISTS model_run_workspace ON {ModelRun} (workspace_id);
        CREATE TABLE IF NOT EXISTS {BacktestOutcome} (
            run_key TEXT NOT NULL REFERENCES {ModelRun} (run_key) ON DELETE CASCADE,
            cutoff INTEGER NOT NULL,
            snapshot_id TEXT NOT NULL,
            status TEXT NOT NULL,
            result_json TEXT NOT NULL,
            PRIMARY KEY (run_key, cutoff)
        ) WITHOUT ROWID;
        CREATE TABLE IF NOT EXISTS {SellingEvidence} (
            workspace_id TEXT NOT NULL,
            source_id TEXT NOT NULL,
            evidence_id TEXT NOT NULL,
            ingested_at INTEGER NOT NULL,
            PRIMARY KEY (workspace_id, source_id, evidence_id)
        ) WITHOUT ROWID;
        CREATE INDEX IF NOT EXISTS opportunity_selling_evidence_cutoff ON {SellingEvidence} (workspace_id, ingested_at);
        """;

    static string DeletionGuards() => string.Join("\n", new[] { Observation, Feature, Regime, Candidate, ModelRun, SellingEvidence }.Select(table => $"""
        CREATE TRIGGER IF NOT EXISTS {table}_skip_removed_workspace BEFORE INSERT ON {table}
        WHEN EXISTS (SELECT 1 FROM {RemovedWorkspace} WHERE workspace_id = NEW.workspace_id)
        BEGIN SELECT RAISE(IGNORE); END;
        """));
}
