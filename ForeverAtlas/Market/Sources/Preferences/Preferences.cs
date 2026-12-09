using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Market.Sources.Preferences;

public record PriceSourcePreferenceId(Guid Value) : EventSourceId<Guid>(Value)
{
    public static PriceSourcePreferenceId For(WorkspaceId workspaceId) => new(ObservationIdentifier.For("price-source-preference", workspaceId));
}

public record PriceSourceRule(ProviderId ProviderId, int MaxAgeHours);

[Command]
public record SetPriceSourcePreference(WorkspaceId WorkspaceId, bool UseDefault, PriceSourceRule[] Sources)
{
    public Result<PriceSourcePreferenceId, ValidationResult> Provide(WorkspaceContents? workspace, MarketProviderRegistry registry)
    {
        if (workspace is not { IsDeleted: false })
        {
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        }

        if (!UseDefault && !HasValidOrder(registry))
        {
            return ValidationResult.Error("Rank distinct auction sources and give each a maximum age of 1 to 8760 hours.", [nameof(Sources)]);
        }

        return PriceSourcePreferenceId.For(WorkspaceId);
    }

    bool HasValidOrder(MarketProviderRegistry registry)
    {
        var supported = PriceSourceOption.PriceSourceOptions(registry).Select(option => option.ProviderId).ToHashSet();
        return Sources.All(rule => supported.Contains(rule.ProviderId));
    }

    public EventForEventSourceId Handle(PriceSourcePreferenceId id) => new(id, new PriceSourcePreferenceChanged(UseDefault, UseDefault ? [] : Sources));
}

public class SetPriceSourcePreferenceValidator : CommandValidator<SetPriceSourcePreference>
{
    public SetPriceSourcePreferenceValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;
        RuleFor<WorkspaceId>(command => command.WorkspaceId).Must(id => id is not null && id.Value != Guid.Empty)
            .WithMessage("Choose an active workspace.");
        RuleFor(command => command.Sources).Must(sources => sources is { Length: > 0 } &&
            sources.All(rule => rule is { MaxAgeHours: >= 1 and <= PriceSourcePreference.MaxAgeHours }) &&
            sources.DistinctBy(rule => rule.ProviderId).Count() == sources.Length)
            .WithMessage("Rank distinct auction sources and give each a maximum age of 1 to 8760 hours.")
            .When(command => !command.UseDefault);
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("price-source-preference-changed")]
public record PriceSourcePreferenceChanged(bool UseDefault, PriceSourceRule[] Sources);

[ReadModel]
public record PriceSourcePreference(PriceSourcePreferenceId Id, PriceSourceRule[] Sources)
{
    internal const int MaxAgeHours = 8760;

    public static ISubject<IEnumerable<PriceSourcePreference>> PriceSourcePreferenceForWorkspace(WorkspaceId workspaceId, IReadModels rm)
    {
        var id = PriceSourcePreferenceId.For(workspaceId);
        return rm.Observe<PriceSourcePreference>(preferences => preferences.Id == id);
    }

    public static PriceSourcePreference? Reduce(PriceSourcePreferenceChanged changed, PriceSourcePreference? current, EventContext context) =>
        changed.UseDefault ? null : new(new(Guid.Parse(context.EventSourceId.Value)), changed.Sources);

    public static PriceSourcePreference? Reduce(WorkspaceItemRemoved removed, PriceSourcePreference? current) => null;
    public static PriceSourcePreference? Reduce(PriceSourcePreferenceRemovedWithWorkspace removed, PriceSourcePreference? current) => null;
}

[ReadModel]
public record PriceSourceOption(ProviderId ProviderId, string Name, bool IsFixture)
{
    // This is a ranking of retained data, not a means to enable ingestion for a provider.
    public static IEnumerable<PriceSourceOption> PriceSourceOptions(MarketProviderRegistry registry) => registry.Descriptors
        .Where(source => source.HasAdapter && source.Capabilities.Any(capability => capability.Implemented &&
            capability.Name is SourceCapabilities.MarketSnapshots or SourceCapabilities.LocalScanImport or SourceCapabilities.PriceHistory))
        .OrderBy(source => source.IsFixture).ThenBy(source => source.Name, StringComparer.Ordinal)
        .Select(source => new PriceSourceOption(source.Id, source.Name, source.IsFixture));
}
