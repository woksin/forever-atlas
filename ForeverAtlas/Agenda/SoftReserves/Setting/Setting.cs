using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.SoftReserves.Listing;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.SoftReserves.Setting;

[Command]
public record SetSoftReserve(WorkspaceId WorkspaceId, CharacterId OwnerId, [property: NotAudited] SoftReserveDetails Details) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<SoftReserveSet[], ValidationResult>> Handle(WorkspaceContents? workspace, SoftReserveBook? book,
        [LookUpBy(nameof(OwnerId))] CharacterDetail? owner, TimeProvider clock, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false })
            return ValidationResult.Error("Choose an active, non-demo workspace.", [nameof(WorkspaceId)]);
        if (owner is not { RetiredAt: null, IsDemo: false } || owner.WorkspaceId != WorkspaceId)
            return ValidationResult.Error("Choose an active character from this workspace.", [nameof(OwnerId)]);
        if (Details is null || !Details.IsValid() || Details.Key.OwnerId != OwnerId)
            return ValidationResult.Error("Enter a raid, an item and a raid date in the chosen week.", [nameof(Details)]);
        if (Details.Key.ItemId is { } itemId && !await CheckObservedItem.IsObserved(WorkspaceId, itemId, pipeline, cancellationToken))
            return ValidationResult.Error("Choose an item from the observed catalog or enter its name instead.", [nameof(Details)]);

        var details = Details.Normalized();
        var previous = book?.Find(details.Key);
        if (previous is null && book?.Entries.Length >= SoftReserveBook.MaximumEntries)
            return ValidationResult.Error("Clear a soft reserve before adding another.", [nameof(Details)]);

        return previous?.Details == details ? Array.Empty<SoftReserveSet>() : new[] { new SoftReserveSet(details, previous?.NotedAt ?? clock.GetUtcNow()) };
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("soft-reserve-set")]
public record SoftReserveSet(SoftReserveDetails Details, DateTimeOffset NotedAt);
