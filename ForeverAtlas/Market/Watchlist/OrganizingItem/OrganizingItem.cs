using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Watchlist.OrganizingItem;

/// <summary>Classify a watched item, or explicitly start watching it as part of confirming a suggestion.</summary>
[Command]
public record OrganizeWatchlistItem(
    WorkspaceId WorkspaceId, MarketKey MarketKey, int ItemId, WatchlistOrganization Organization, bool ConfirmSuggestion) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> Handle(WorkspaceContents? workspace, IDecisionReads reads)
    {
        if (workspace is not { IsDeleted: false }) return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        var groups = (await reads.Get<WatchlistGroups>(WatchlistGroupsId.For(WorkspaceId).Value)).Instance?.Groups ?? [];
        if (Organization.GroupIds.Any(id => !groups.Any(group => group.Id == id)))
            return ValidationResult.Error("Choose groups that still exist in this workspace.", [nameof(Organization)]);

        var id = WatchlistEntryId.For(WorkspaceId, MarketKey, ItemId);
        var existing = (await reads.Get<WatchlistEntry>(id.Value)).Instance;
        var organization = Organization.Canonical();
        if (ConfirmSuggestion)
        {
            if (organization.GroupIds.Length != 1 || organization.Tags.Length != 0)
                return ValidationResult.Error("Confirm one suggested item for one group.", [nameof(Organization)]);
            var prior = existing?.Organization ?? WatchlistOrganization.Empty;
            var active = groups.Select(group => group.Id).ToHashSet();
            organization = (prior with { GroupIds = [.. prior.GroupIds.Where(active.Contains).Union(organization.GroupIds)] }).Canonical();
            if (!organization.IsValid)
                return ValidationResult.Error("The item is already in the maximum number of groups.", [nameof(Organization)]);
        }
        else if (existing is null)
            return ValidationResult.Error("Watch the item first or confirm it for a group.", [nameof(ItemId)]);
        if (existing is not null && (existing.Organization ?? WatchlistOrganization.Empty).SameAs(organization))
            return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success([]);

        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success([new(id, new WatchlistItemOrganized(WorkspaceId, MarketKey, ItemId, organization))]);
    }
}

public class OrganizeWatchlistItemValidator : CommandValidator<OrganizeWatchlistItem>
{
    public OrganizeWatchlistItemValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.MarketKey).Must(key => key?.Value is { Length: > 0 and <= 200 } scope &&
            scope.Split('/') is { Length: 3 } parts && parts.All(part => part.Length > 0 && !part.Any(character => char.IsWhiteSpace(character) || char.IsControl(character))) &&
            scope == scope.ToLowerInvariant());
        RuleFor(command => command.ItemId).GreaterThan(0);
        RuleFor(command => command.Organization).Must(organization => organization is { IsValid: true })
            .WithMessage("Choose up to eight groups and enter up to eight distinct tags of up to 32 characters each.");
    }
}

/// <summary>Null organization removes a watch created by a suggestion when undoing it. Empty keeps the entry watched.</summary>
[EventType("watchlist-item-organized")]
public record WatchlistItemOrganized(WorkspaceId WorkspaceId, MarketKey MarketKey, int ItemId, WatchlistOrganization? Organization);
