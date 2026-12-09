using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Inventory.Restock.Profile;

public record RestockTargetInput(int ItemId, string? ItemName, int TargetQuantity, string? Note)
{
    internal RestockTarget ToTarget() => new(ItemId,
        string.IsNullOrWhiteSpace(ItemName) ? $"Item #{ItemId}" : ItemName.Trim(),
        TargetQuantity, string.IsNullOrWhiteSpace(Note) ? null : Note.Trim());
}

/// <summary>
/// Saves one list of restock targets as the profile of every chosen character, replacing what each had.
/// An empty list clears the profile.
/// </summary>
[Command]
public record SaveRestockProfile(WorkspaceId WorkspaceId, CharacterId[] CharacterIds, RestockTargetInput[] Items) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<IEnumerable<EventForEventSourceId>, ValidationResult> Handle(WorkspaceContents? workspace)
    {
        if (workspace is not { IsDeleted: false })
        {
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        }

        if (CharacterIds.Any(id => !WorkspaceContents.OwnsCharacter(workspace, id)))
        {
            return ValidationResult.Error("Character not found in this workspace.", [nameof(CharacterIds)]);
        }

        var items = Items.Select(item => item.ToTarget()).ToArray();
        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success([.. CharacterIds.Distinct()
            .Select(character => new EventForEventSourceId(
                RestockProfileId.For(WorkspaceId, character), new RestockProfileSaved(WorkspaceId, character, items)))]);
    }
}

public class SaveRestockProfileValidator : CommandValidator<SaveRestockProfile>
{
    public SaveRestockProfileValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterIds)
            .Must(ids => ids is { Length: > 0 and <= 100 } && ids.All(id => id is not null && id != CharacterId.NotSet))
            .WithMessage("Choose between 1 and 100 characters.");
        RuleFor(command => command.Items)
            .Must(items => items is { Length: <= 100 } && items.All(IsValidItem) && items.Select(item => item.ItemId).Distinct().Count() == items.Length)
            .WithMessage("Use up to 100 rows, one per item, with positive item IDs and target quantities (up to 1,000,000), single-line names up to 120 characters and notes up to 160 characters.");
    }

    static bool IsValidItem(RestockTargetInput? item) =>
        item is { ItemId: > 0, TargetQuantity: > 0 and <= 1_000_000 } &&
        (item.ItemName is null || (item.ItemName.Length <= 120 && !item.ItemName.Any(char.IsControl))) &&
        (item.Note is null || (item.Note.Length <= 160 && !item.Note.Any(char.IsControl)));
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("restock-profile-saved")]
public record RestockProfileSaved(WorkspaceId WorkspaceId, CharacterId CharacterId, RestockTarget[] Items);
