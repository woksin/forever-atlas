using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Providers.Auctionator;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Market.Sources.Refreshing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Market.Sources.ScanImporting;

/// <summary>
/// Stores the minimum buyouts of an Auctionator SavedVariables file the player chose, for the realm and faction keys they mapped to a market.
/// A key without a mapping is not imported: nothing about a market scope is derived from the addon's key.
/// </summary>
/// <param name="Content">The file's text. Not kept and not written to the audit trail.</param>
/// <param name="FileModifiedAt">The file's modified time as the player's computer reports it. The latest any scan in it can have happened.</param>
/// <param name="Mappings">The player's explicit choice of market scope for each key to import.</param>
/// <param name="ConnectorWorkspaceId">The paired workspace for Connector coverage, omitted by manual imports.</param>
/// <param name="DryRun">Return the same outcome without recording market, ownership or coverage events.</param>
/// <param name="WorkspaceId">The active workspace for a manual import. The Connector uses its paired workspace instead.</param>
[Command]
public record ImportAuctionatorScan(
    [property: NotAudited] string Content,
    DateTimeOffset FileModifiedAt,
    IEnumerable<AuctionatorMarketMapping> Mappings,
    WorkspaceId? ConnectorWorkspaceId = null,
    bool DryRun = false,
    WorkspaceId? WorkspaceId = null)
{
    const int MaxScopePartLength = 40;

    // Every priced item appends a market observation and a workspace observation. A larger import is refused whole.
    const int MaxItemsPerImport = 25_000;

    // The same allowance the batch validation gives a provider clock.
    static readonly TimeSpan _clockSkew = TimeSpan.FromMinutes(10);

    public async Task<Result<AuctionatorScanImport, ValidationResult>> Provide(MarketProviderRegistry registry, TimeProvider clock,
        ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        var workspaceId = ConnectorWorkspaceId ?? WorkspaceId;
        var workspace = workspaceId is { Value: var id } && id != Guid.Empty
            ? await new ReadScanImportWorkspace(workspaceId).Read(pipeline, cancellationToken) : null;
        if (ConnectorWorkspaceId is not null && !AcceptsConnectorWorkspace(workspace))
        {
            return ValidationResult.Error("Pair the connector with an existing non-demo workspace.", [nameof(ConnectorWorkspaceId)]);
        }

        if (workspace is not { IsDeleted: false })
        {
            return ValidationResult.Error("Choose an existing workspace to import this scan.", [nameof(WorkspaceId)]);
        }

        return PrepareImport(registry, clock.GetUtcNow(), workspace.Id);
    }

    bool AcceptsConnectorWorkspace(WorkspaceContents? workspace) =>
        workspace is { IsDeleted: false, IsDemo: false } && (WorkspaceId is null || WorkspaceId == workspace.Id);

    Result<AuctionatorScanImport, ValidationResult> PrepareImport(MarketProviderRegistry registry, DateTimeOffset now, WorkspaceId workspaceId)
    {
        if (registry.Find(AuctionatorScanProvider.Id) is not { Descriptor: { Policy.Enabled: true } source })
        {
            return ValidationResult.Error("The Auctionator scan source is not enabled.", [nameof(Mappings)]);
        }

        if (FileModifiedAt > now + _clockSkew)
        {
            return ValidationResult.Error("The file's modified time is missing or in the future, so its prices cannot be dated.", [nameof(FileModifiedAt)]);
        }

        var read = AuctionatorPriceDatabaseReader.Read(Content);
        if (read.Database is not { } database)
        {
            return ValidationResult.Error(read.Rejection!, [nameof(Content)]);
        }

        var mappings = Mappings.ToArray();
        if (MappingProblem(mappings, database) is { } problem)
        {
            return ValidationResult.Error(problem, [nameof(Mappings)]);
        }

        var mappedKeys = mappings.Select(mapping => mapping.ProviderMarketKey).ToHashSet(StringComparer.Ordinal);
        if (database.Markets.Where(market => mappedKeys.Contains(market.ProviderMarketKey)).Sum(market => market.Rows.Count) > MaxItemsPerImport)
        {
            return ValidationResult.Error($"The mapped keys hold more than {MaxItemsPerImport} priced items. One import does not accept more; map fewer keys at a time.", [nameof(Mappings)]);
        }

        var determinable = AuctionatorScanTime.IsDeterminable(database.NewestScanDay, FileModifiedAt);
        var tables = database.Markets.ToDictionary(market => market.ProviderMarketKey, StringComparer.Ordinal);
        var batches = mappings
            .Select(mapping => (Table: tables[mapping.ProviderMarketKey], Batch: AuctionatorScanBatches.For(
                tables[mapping.ProviderMarketKey], ScopeOf(mapping), database.SchemaVersion, determinable, FileModifiedAt, now)))
            .Select(mapped => new AuctionatorMappedMarket(mapped.Table, mapped.Batch, MarketBatchValidation.Validate(mapped.Batch.Batch, now)))
            .ToArray();
        return new AuctionatorScanImport(workspaceId, source, database.SchemaVersion, database.Markets.Count(market => market.IsReadable) - batches.Length, batches);
    }

    public (AuctionatorImportOutcome, IEnumerable<EventForEventSourceId>) Handle(AuctionatorScanImport import)
    {
        var events = new List<EventForEventSourceId>();
        var outcome = new AuctionatorImportOutcome(0, 0, 0, 0, 0, 0, import.UnmappedMarkets, import.SchemaVersion);
        foreach (var market in import.Markets)
        {
            // Entries the reader could not use count as rejected rows of the batch, beside those the shared validation dropped.
            var validated = market.Validated with { RejectedRows = market.Validated.RejectedRows + market.Table.InvalidRows };
            if (!DryRun)
            {
                events.AddRange(MarketBatchTranslation.TranslateImport(
                    import.Source, validated, import.WorkspaceId, item => AuctionatorScanBatches.FactTypeOf(market.Batch, item)));
            }
            var datedByFileTime = validated.Batch.Items.Count(item => market.Batch.ItemsDatedByFileTime.Contains(item.ItemId));
            outcome = outcome with
            {
                Markets = outcome.Markets + 1,
                Items = outcome.Items + validated.Batch.Items.Count,
                ItemsDatedByScanDay = outcome.ItemsDatedByScanDay + validated.Batch.Items.Count - datedByFileTime,
                ItemsDatedByFileTime = outcome.ItemsDatedByFileTime + datedByFileTime,
                RejectedRows = outcome.RejectedRows + validated.RejectedRows,
                SkippedItemKeys = outcome.SkippedItemKeys + market.Table.SkippedItemKeys
            };
        }

        if (!DryRun && outcome.Items > 0 && ConnectorWorkspaceId is not null)
        {
            events.Add(new(import.WorkspaceId, new AuctionatorScanImportedByConnector()));
        }

        return (outcome, events);
    }

    static string? MappingProblem(AuctionatorMarketMapping[] mappings, AuctionatorPriceDatabase database)
    {
        if (mappings.Length == 0)
        {
            return "Map at least one realm and faction key to a market.";
        }

        if (!mappings.All(IsFilled))
        {
            return "Every mapping needs a key, a region, a ruleset and a house.";
        }

        if (!mappings.All(mapping => new[] { mapping.Region, mapping.Ruleset, mapping.House }.All(IsScopePart)))
        {
            return $"Region, ruleset and house must each be 1 to {MaxScopePartLength} letters, digits, spaces or hyphens.";
        }

        if (mappings.Any(mapping => !GameRuleset.Known.Contains(mapping.Ruleset.Trim(), StringComparer.OrdinalIgnoreCase)))
        {
            return GameRuleset.ChoiceError;
        }

        if (mappings.Select(mapping => mapping.ProviderMarketKey).Distinct(StringComparer.Ordinal).Count() != mappings.Length)
        {
            return "A realm and faction key can be mapped only once.";
        }

        var readable = database.Markets.Where(market => market.IsReadable).Select(market => market.ProviderMarketKey).ToHashSet(StringComparer.Ordinal);
        if (mappings.Any(mapping => !readable.Contains(mapping.ProviderMarketKey)))
        {
            return "A mapped key is not a readable realm and faction key of this file.";
        }

        return ScopeProblem(mappings.Select(mapping => ScopeOf(mapping).Key).ToArray());
    }

    static string? ScopeProblem(MarketKey[] keys)
    {
        if (keys.Distinct().Count() != keys.Length)
        {
            return "Two keys are mapped to the same market. Prices of different realm and faction keys are never merged.";
        }

        return keys.Intersect([FixtureMarketProvider.AllianceMarketKey, FixtureMarketProvider.HordeMarketKey]).Any()
            ? "That market is reserved for the synthetic fixture data. Choose the region, ruleset and house of your own realm."
            : null;
    }

    static bool IsFilled(AuctionatorMarketMapping? mapping) =>
        mapping is { ProviderMarketKey: not null, Region: not null, Ruleset: not null, House: not null };

    static MarketScope ScopeOf(AuctionatorMarketMapping mapping) => new(mapping.Region.Trim(), mapping.Ruleset.Trim(), mapping.House.Trim());

    static bool IsScopePart(string part) =>
        part.Trim() is { Length: >= 1 and <= MaxScopePartLength } text
        && char.IsAsciiLetterOrDigit(text[0])
        && text.All(character => char.IsAsciiLetterOrDigit(character) || character is ' ' or '-');
}

public class ImportAuctionatorScanValidator : CommandValidator<ImportAuctionatorScan>
{
    public ImportAuctionatorScanValidator()
    {
        RuleFor(command => command.Content).NotEmpty().MaximumLength(LuaParseLimits.Default.MaxInputBytes);
        RuleFor(command => command.Mappings).NotEmpty();
        RuleFor<WorkspaceId?>(command => command.ConnectorWorkspaceId)
            .Must((command, paired) => paired is null || command.WorkspaceId is null || paired == command.WorkspaceId)
            .WithMessage("Pair the connector with an existing non-demo workspace.");
        RuleFor(command => command.FileModifiedAt).GreaterThan(DateTimeOffset.UnixEpoch)
            .WithMessage("The file's modified time is missing or in the future, so its prices cannot be dated.")
            .When(command => command.ConnectorWorkspaceId is null || command.WorkspaceId is null || command.ConnectorWorkspaceId == command.WorkspaceId);
    }
}

/// <summary>
/// The paired workspace received usable Auctionator asks from the Connector. The time is the event's occurrence, not the scan time.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("auctionator-scan-imported-by-connector")]
public record AuctionatorScanImportedByConnector;

/// <summary>
/// The player's explicit statement that one realm and faction key of their file is one market scope.
/// </summary>
/// <param name="ProviderMarketKey">The key exactly as it appears in the file.</param>
/// <param name="Region">The region of that market, as the player names it.</param>
/// <param name="Ruleset">The ruleset of that market.</param>
/// <param name="House">The auction house (faction) of that market.</param>
public record AuctionatorMarketMapping(string ProviderMarketKey, string Region, string Ruleset, string House);

/// <summary>
/// What an import stored. Counts are of what was kept; nothing rejected or skipped is reported as imported.
/// </summary>
/// <param name="Markets">Markets stored.</param>
/// <param name="Items">Items stored, each with one minimum buyout.</param>
/// <param name="ItemsDatedByScanDay">Items whose observation time came from their scan day.</param>
/// <param name="ItemsDatedByFileTime">Items dated by the file time only; these are never shown as fresh.</param>
/// <param name="RejectedRows">Entries with an item id that had no usable price, or a price the validation refused.</param>
/// <param name="SkippedItemKeys">Entries whose key is not a plain item id.</param>
/// <param name="UnmappedMarkets">Readable keys in the file the player did not map.</param>
/// <param name="SchemaVersion">The schema label stored with the observations.</param>
public record AuctionatorImportOutcome(
    int Markets,
    int Items,
    int ItemsDatedByScanDay,
    int ItemsDatedByFileTime,
    int RejectedRows,
    int SkippedItemKeys,
    int UnmappedMarkets,
    string SchemaVersion);

/// <summary>
/// A file that passed detection and mapping checks, ready to be recorded.
/// </summary>
public record AuctionatorScanImport(WorkspaceId WorkspaceId, SourceDescriptor Source, string SchemaVersion, int UnmappedMarkets, IReadOnlyList<AuctionatorMappedMarket> Markets);

/// <summary>
/// One mapped key with its batch before and after the shared batch validation.
/// </summary>
public record AuctionatorMappedMarket(AuctionatorMarketTable Table, AuctionatorMarketBatch Batch, ValidatedBatch Validated);
