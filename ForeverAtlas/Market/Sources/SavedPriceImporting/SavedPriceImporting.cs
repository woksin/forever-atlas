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
    ProviderId SourceId,
    [property: NotAudited] string Content,
    SavedPriceBoardKey BoardKey,
    GameRegion Region,
    GameRuleset Ruleset,
    SavedPriceHouse House,
    bool Confirmed,
    WorkspaceId WorkspaceId)
{
    const int MaxItems = 25_000;

    public Result<SavedPriceImport, ValidationResult> Provide(MarketProviderRegistry registry, TimeProvider clock,
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace)
    {
        if (workspace is not { IsDeleted: false })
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

        var scope = Scope();
        if (!source.Accepts(scope))
        {
            return ValidationResult.Error("Choose a real market of the supported client, not a demo market or a different game flavour.", [nameof(Ruleset)]);
        }

        var board = source.Read(Content, now)?.FirstOrDefault(board => board.Key == BoardKey.Value);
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

    internal MarketScope Scope() => new(Region.Value.Trim(), Ruleset.Value.Trim(), House.Value.Trim());

    public (SavedPriceImportOutcome, IEnumerable<EventForEventSourceId>) Handle(SavedPriceImport import) => (
        new(import.Batch.Batch.Items.Count, import.Batch.RejectedRows),
        MarketBatchTranslation.TranslateImport(import.Source, import.Batch, WorkspaceId)
            .Append(new(WorkspaceId, new PinnedAdapterImportAccepted(SourceId.Value == AuctioneerScanProvider.Id ? "auctioneer" : "auction-house-database"))).ToArray());
}

public class ImportSavedPricesValidator : CommandValidator<ImportSavedPrices>
{
    public ImportSavedPricesValidator()
    {
        RuleFor(command => command.SourceId == null ? null : command.SourceId.Value)
            .NotEmpty().MaximumLength(64)
            .OverridePropertyName(nameof(ImportSavedPrices.SourceId));
        RuleFor(command => command.Content).NotEmpty().MaximumLength(LuaParseLimits.Default.MaxInputBytes);
        RuleFor(command => command.BoardKey == null ? null : command.BoardKey.Value)
            .NotEmpty().MaximumLength(128)
            .OverridePropertyName(nameof(ImportSavedPrices.BoardKey));
        RuleFor<GameRegion>(command => command.Region).Must(region => IsScopePart(region?.Value));
        RuleFor<GameRuleset>(command => command.Ruleset).Must(ruleset => IsScopePart(ruleset?.Value));
        RuleFor<GameRuleset>(command => command.Ruleset).Must(ruleset => ruleset?.Value is { } value && GameRuleset.Known.Contains(value.Trim(), StringComparer.OrdinalIgnoreCase))
            .WithMessage(GameRuleset.ChoiceError)
            .When(command => command.SourceId?.Value == AuctionHouseDatabaseScanProvider.Id);
        RuleFor<SavedPriceHouse>(command => command.House).Must(house => IsScopePart(house?.Value));
        RuleFor<WorkspaceId>(command => command.WorkspaceId).Must(id => id is not null && id.Value != Guid.Empty)
            .WithMessage("Choose an existing workspace to import this scan.");
        RuleFor(command => command.Confirmed).Equal(true)
            .WithMessage("Confirm the file version and market mapping before importing.")
            .When(command => command.WorkspaceId is { Value: var id } && id != Guid.Empty);
        RuleFor(command => command.Ruleset).Must((command, _) =>
        {
            var key = command.Scope().Key;
            return key != FixtureMarketProvider.AllianceMarketKey && key != FixtureMarketProvider.HordeMarketKey;
        })
            .WithMessage("Choose a real market of the supported client, not a demo market or a different game flavour.")
            .When(command => command.Confirmed && IsScopePart(command.Region?.Value) &&
                IsScopePart(command.Ruleset?.Value) && IsScopePart(command.House?.Value));
    }

    static bool IsScopePart(string? part) =>
        part?.Trim() is { Length: >= 1 and <= 40 } text
        && char.IsAsciiLetterOrDigit(text[0])
        && text.All(character => char.IsAsciiLetterOrDigit(character) || character is ' ' or '-');
}

public record SavedPriceImport(SourceDescriptor Source, ValidatedBatch Batch);

public record SavedPriceImportOutcome(int Items, int SkippedRows);
