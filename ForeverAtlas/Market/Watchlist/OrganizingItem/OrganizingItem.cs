using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Market.Watchlist.OrganizingItem;

/// <summary>Classify a watched item, or explicitly start watching it as part of confirming a suggestion.</summary>
[Command]
public record OrganizeWatchlistItem(
    WorkspaceId WorkspaceId, MarketKey MarketKey, ItemKey ItemId, WatchlistOrganization Organization, bool ConfirmSuggestion) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> Handle(
        WorkspaceContents? workspace, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        if (workspace is not { IsDeleted: false }) return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        var snapshot = await WatchlistDecisionChecks.Execute<WatchlistGroupsMergeSnapshot>(pipeline,
            new CaptureWatchlistGroupsMergeSnapshot(WatchlistGroupsId.For(WorkspaceId)), cancellationToken);
        var groups = snapshot.Groups;
        if (Organization.GroupIds.Any(id => !groups.Any(group => group.Id == id)))
            return ValidationResult.Error("Choose groups that still exist in this workspace.", [nameof(Organization)]);

        var itemNumber = ItemId?.Value ?? 0;
        var id = WatchlistEntryId.For(WorkspaceId, MarketKey, itemNumber);
        var existing = await WatchlistDecisionChecks.Execute<WatchlistEntryMergeStatus>(pipeline,
            new CheckWatchlistEntryMergeEligibility(id), cancellationToken);
        var organization = Organization.Canonical();
        if (ConfirmSuggestion)
        {
            if (organization.GroupIds.Length != 1 || organization.Tags.Length != 0)
                return ValidationResult.Error("Confirm one suggested item for one group.", [nameof(Organization)]);
            var prior = existing.Organization ?? WatchlistOrganization.Empty;
            var active = groups.Select(group => group.Id).ToHashSet();
            organization = (prior with { GroupIds = [.. prior.GroupIds.Where(active.Contains).Union(organization.GroupIds)] }).Canonical();
            if (!organization.IsValid)
                return ValidationResult.Error("The item is already in the maximum number of groups.", [nameof(Organization)]);
        }
        else if (!existing.Exists)
            return ValidationResult.Error("Watch the item first or confirm it for a group.", [nameof(ItemId)]);
        if (existing.Exists && (existing.Organization ?? WatchlistOrganization.Empty).SameAs(organization))
            return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success([]);

        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success([new(id, new WatchlistItemOrganized(WorkspaceId, MarketKey, itemNumber, organization))]);
    }
}

public class OrganizeWatchlistItemValidator : CommandValidator<OrganizeWatchlistItem>
{
    public OrganizeWatchlistItemValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor<MarketKey>(command => command.MarketKey).Must(key => key?.Value is { Length: > 0 and <= 200 } scope &&
            scope.Split('/') is { Length: 3 } parts && parts.All(part => part.Length > 0 && !part.Any(character => char.IsWhiteSpace(character) || char.IsControl(character))) &&
            scope == scope.ToLowerInvariant());
        RuleFor(command => command.ItemId == null ? 0 : command.ItemId.Value)
            .GreaterThan(0)
            .OverridePropertyName(nameof(OrganizeWatchlistItem.ItemId));
        RuleFor(command => command.Organization).Must(organization => organization is { IsValid: true })
            .WithMessage("Choose up to eight groups and enter up to eight distinct tags of up to 32 characters each.");
    }
}

/// <summary>Null organization removes a watch created by a suggestion when undoing it. Empty keeps the entry watched.</summary>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("watchlist-item-organized")]
public record WatchlistItemOrganized(WorkspaceId WorkspaceId, MarketKey MarketKey, int ItemId, WatchlistOrganization? Organization);
