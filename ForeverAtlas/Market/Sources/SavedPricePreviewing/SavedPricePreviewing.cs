using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Providers.SavedPrices;

namespace ForeverAtlas.Market.Sources.SavedPricePreviewing;

/// <summary>Shows the recognized auction-house keys and observation times without recording prices.</summary>
[Command]
public record PreviewSavedPrices(ProviderId SourceId, [property: NotAudited] string Content)
{
    public Result<SavedPricesPreview, ValidationResult> Provide(MarketProviderRegistry registry, TimeProvider clock)
    {
        if (registry.Find(SourceId) is not ISavedPriceSource { Descriptor.Policy.Enabled: true } source)
        {
            return ValidationResult.Error("That saved price source is not enabled.", [nameof(SourceId)]);
        }

        var boards = source.Read(Content, clock.GetUtcNow());
        if (boards is null || !boards.Any(board => board.Items.Count > 0))
        {
            return ValidationResult.Error("No dated asks from the supported file format were found. Check the addon version and save an in-game scan first.", [nameof(Content)]);
        }

        return new SavedPricesPreview(source.Descriptor.Name, source.Descriptor.SchemaVersion, boards.Where(board => board.Items.Count > 0).Select(Describe).ToArray());
    }

    public SavedPricesPreview Handle(SavedPricesPreview preview) => preview;

    static SavedPriceBoardPreview Describe(SavedPriceBoard board) => new(
        board.Key,
        board.Items.Count,
        board.SkippedRows,
        board.Items.Min(item => item.Snapshots[0].ObservedAt),
        board.Items.Max(item => item.Snapshots[0].ObservedAt));
}

public class PreviewSavedPricesValidator : CommandValidator<PreviewSavedPrices>
{
    public PreviewSavedPricesValidator()
    {
        RuleFor(command => command.SourceId == null ? null : command.SourceId.Value)
            .NotEmpty().MaximumLength(64)
            .OverridePropertyName(nameof(PreviewSavedPrices.SourceId));
        RuleFor(command => command.Content).NotEmpty().MaximumLength(LuaParseLimits.Default.MaxInputBytes);
    }
}

public record SavedPricesPreview(string Label, string Schema, IEnumerable<SavedPriceBoardPreview> Boards);

public record SavedPriceBoardPreview(string Key, int Items, int SkippedRows, DateTimeOffset OldestObservedAt, DateTimeOffset NewestObservedAt);
