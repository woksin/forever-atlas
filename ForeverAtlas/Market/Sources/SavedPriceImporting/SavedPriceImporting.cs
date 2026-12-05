using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.AdapterDrift.Reporting;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Market.Providers.SavedPrices;
using ForeverAtlas.Market.Sources.Refreshing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Sources.SavedPriceImporting;

/// <summary>Records dated asks for one file key and the exact market scope the player confirms.</summary>
[Command]
public record ImportSavedPrices(
    string SourceId,
    [property: NotAudited] string Content,
    string BoardKey,
    string Region,
    string Ruleset,
    string House,
    bool Confirmed,
    WorkspaceId WorkspaceId)
{
    const int MaxItems = 25_000;

    public async Task<Result<SavedPriceImport, ValidationResult>> Provide(MarketProviderRegistry registry, TimeProvider clock, IReadModels readModels)
    {
        if (WorkspaceId is null || WorkspaceId.Value == Guid.Empty ||
            await readModels.GetInstanceById<WorkspaceContents>(WorkspaceId.Value) is not { IsDeleted: false })
        {
            return ValidationResult.Error("Choose an existing workspace to import this scan.", [nameof(WorkspaceId)]);
        }

        return PrepareImport(registry, clock.GetUtcNow());
    }

    Result<SavedPriceImport, ValidationResult> PrepareImport(MarketProviderRegistry registry, DateTimeOffset now)
    {
        if (registry.Find(SourceId) is not ISavedPriceSource { Descriptor.Policy.Enabled: true } source)
        {
            return ValidationResult.Error("That saved price source is not enabled.", [nameof(SourceId)]);
        }

        if (!Confirmed)
        {
            return ValidationResult.Error("Confirm the file version and market mapping before importing.", [nameof(Confirmed)]);
        }

        var scope = new MarketScope(Region.Trim(), Ruleset.Trim(), House.Trim());
        if (scope.Key == FixtureMarketProvider.AllianceMarketKey || scope.Key == FixtureMarketProvider.HordeMarketKey || !source.Accepts(scope))
        {
            return ValidationResult.Error("Choose a real market of the supported client, not a demo market or a different game flavour.", [nameof(Ruleset)]);
        }

        var board = source.Read(Content, now)?.FirstOrDefault(board => board.Key == BoardKey);
        if (board is not { Items.Count: > 0 and <= MaxItems })
        {
            return ValidationResult.Error($"The selected file key must contain 1 to {MaxItems} dated item asks from the supported format.", [nameof(BoardKey)]);
        }

        var market = new DiscoveredMarket(board.Key, scope, $"{scope.Region} · {scope.Ruleset} · {scope.House}");
        var validated = MarketBatchValidation.Validate(new(market, now, source.Descriptor.SchemaVersion, board.Items), now);
        if (validated.Batch.Items.Count == 0)
        {
            return ValidationResult.Error("No plausible asks were found in that market.", [nameof(BoardKey)]);
        }

        return new SavedPriceImport(source.Descriptor, validated with { RejectedRows = validated.RejectedRows + board.SkippedRows });
    }

    public (SavedPriceImportOutcome, IEnumerable<EventForEventSourceId>) Handle(SavedPriceImport import) => (
        new(import.Batch.Batch.Items.Count, import.Batch.RejectedRows),
        MarketBatchTranslation.TranslateImport(import.Source, import.Batch, WorkspaceId)
            .Append(new(WorkspaceId, new PinnedAdapterImportAccepted(SourceId == AuctioneerScanProvider.Id ? "auctioneer" : "auction-house-database"))).ToArray());
}

public class ImportSavedPricesValidator : CommandValidator<ImportSavedPrices>
{
    public ImportSavedPricesValidator()
    {
        RuleFor(command => command.SourceId).NotEmpty().MaximumLength(64);
        RuleFor(command => command.Content).NotEmpty().MaximumLength(LuaParseLimits.Default.MaxInputBytes);
        RuleFor(command => command.BoardKey).NotEmpty().MaximumLength(128);
        RuleFor(command => command.Region).Must(IsScopePart);
        RuleFor(command => command.Ruleset).Must(IsScopePart);
        RuleFor(command => command.Ruleset).Must(ruleset => ruleset is not null && GameRuleset.Known.Contains(ruleset.Trim(), StringComparer.OrdinalIgnoreCase))
            .WithMessage(GameRuleset.ChoiceError)
            .When(command => command.SourceId == AuctionHouseDatabaseScanProvider.Id);
        RuleFor(command => command.House).Must(IsScopePart);
    }

    static bool IsScopePart(string? part) =>
        part?.Trim() is { Length: >= 1 and <= 40 } text
        && char.IsAsciiLetterOrDigit(text[0])
        && text.All(character => char.IsAsciiLetterOrDigit(character) || character is ' ' or '-');
}

public record SavedPriceImport(SourceDescriptor Source, ValidatedBatch Batch);

public record SavedPriceImportOutcome(int Items, int SkippedRows);
