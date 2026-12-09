using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Market.Providers.Auctionator;

namespace ForeverAtlas.Market.Sources.ScanPreviewing;

/// <summary>
/// Reads an Auctionator SavedVariables file the player chose and says what was recognized, so they can map its realm and faction keys
/// to markets before anything is stored. Appends nothing.
/// </summary>
/// <param name="Content">The file's text. Not kept.</param>
/// <param name="FileModifiedAt">The file's modified time as the player's computer reports it.</param>
[Command]
public record PreviewAuctionatorScan([property: NotAudited] string Content, DateTimeOffset FileModifiedAt)
{
    public Result<AuctionatorScanPreview, ValidationResult> Provide()
    {
        var read = AuctionatorPriceDatabaseReader.Read(Content);
        if (read.Database is not { } database)
        {
            return ValidationResult.Error(read.Rejection!, [nameof(Content)]);
        }

        var determinable = AuctionatorScanTime.IsDeterminable(database.NewestScanDay, FileModifiedAt);
        return new AuctionatorScanPreview(
            AuctionatorScanProvider.Label,
            database.SchemaVersion,
            database.DatabaseVersion,
            determinable,
            database.Markets.Select(market => Describe(market, determinable)).ToArray(),
            database.Warnings);
    }

    public AuctionatorScanPreview Handle(AuctionatorScanPreview preview) => preview;

    AuctionatorMarketPreview Describe(AuctionatorMarketTable market, bool determinable)
    {
        var times = market.Rows.Select(row => AuctionatorScanTime.Resolve(row.ScanDay, determinable, FileModifiedAt)).ToArray();
        return new(
            market.ProviderMarketKey,
            market.IsReadable,
            market.UnreadableReason,
            market.Rows.Count,
            times.Count(time => time.FromScanDay),
            market.SkippedItemKeys,
            market.InvalidRows,
            times.Length == 0 ? null : times.Max(time => time.ObservedAt),
            times.Length == 0 ? null : times.Min(time => time.ObservedAt));
    }
}

public class PreviewAuctionatorScanValidator : CommandValidator<PreviewAuctionatorScan>
{
    public PreviewAuctionatorScanValidator()
    {
        RuleFor(command => command.Content).NotEmpty().MaximumLength(LuaParseLimits.Default.MaxInputBytes);
        RuleFor(command => command.FileModifiedAt).GreaterThan(DateTimeOffset.UnixEpoch)
            .WithMessage("The file's modified time is missing, so its prices cannot be dated.");
    }
}

/// <summary>
/// What the format detector found in a file. A description for review, not a stored fact.
/// </summary>
/// <param name="Label">How observations from this source are labelled.</param>
/// <param name="SchemaVersion">The schema label an import of this file would store.</param>
/// <param name="DatabaseVersion">The addon's own version marker, when the file has one.</param>
/// <param name="ScanDaysDeterminable">Whether day indexes in the file could be dated against its modified time.</param>
/// <param name="Markets">One row per realm and faction key in the file.</param>
/// <param name="Warnings">What was ignored.</param>
public record AuctionatorScanPreview(
    string Label,
    string SchemaVersion,
    long? DatabaseVersion,
    bool ScanDaysDeterminable,
    IEnumerable<AuctionatorMarketPreview> Markets,
    IEnumerable<string> Warnings);

/// <summary>
/// One realm and faction key of the file. The key is the addon's own text and implies no region, ruleset or house.
/// </summary>
public record AuctionatorMarketPreview(
    string ProviderMarketKey,
    bool IsReadable,
    string? UnreadableReason,
    int PricedItems,
    int ItemsDatedByScanDay,
    int SkippedItemKeys,
    int InvalidRows,
    DateTimeOffset? NewestObservedAt,
    DateTimeOffset? OldestObservedAt);
