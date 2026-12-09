using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.RaidPrep.Templates;

public record RaidPrepItemInput(int ItemId, string? ItemName, int RequiredQuantity, CharacterId? CharacterId, string? Role)
{
    internal RaidPrepItem ToItem() => new(ItemId,
        string.IsNullOrWhiteSpace(ItemName) ? SyntheticCatalog.ItemLabel(ItemId) : ItemName.Trim(),
        RequiredQuantity, CharacterId, string.IsNullOrWhiteSpace(Role) ? null : Role.Trim());
}

[Command]
public record SaveRaidPrepTemplate(WorkspaceId WorkspaceId, RaidPrepTemplateId TemplateId, RaidPrepTemplateName Name, RaidPrepItemInput[] Items, RaidPrepManualItem[] ManualItems) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<RaidPrepTemplateSaved, ValidationResult> Handle(WorkspaceContents? workspace)
    {
        if (workspace is not { IsDeleted: false })
        {
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        }
        if (Items.Any(item => item.CharacterId is { } character && !WorkspaceContents.OwnsCharacter(workspace, character)))
            return ValidationResult.Error("Character not found in this workspace.", [nameof(Items)]);

        return new RaidPrepTemplateSaved(new(TemplateId, Name.Value.Trim(), [.. Items.Select(item => item.ToItem())], [.. ManualItems.Select(item => item.Value.Trim())]));
    }
}

public class SaveRaidPrepTemplateValidator : CommandValidator<SaveRaidPrepTemplate>
{
    public SaveRaidPrepTemplateValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor<RaidPrepTemplateId>(command => command.TemplateId).NotNull().Must(id => id is { Value: var value } && value != Guid.Empty);
        RuleFor(command => command.Name == null ? null : command.Name.Value)
            .NotEmpty().MaximumLength(80)
            .OverridePropertyName(nameof(SaveRaidPrepTemplate.Name));
        RuleFor(command => command.Items)
            .Must(items => items is { Length: <= 50 } && items.All(IsValidItem))
            .WithMessage("Use up to 50 item rows with positive item IDs and quantities (up to 1,000,000), single-line names up to 120 characters and roles up to 60 characters.");
        RuleFor(command => command.ManualItems)
            .Must(items => items is { Length: <= 50 } && items.All(item => item is { Value.Length: <= 160 } && !string.IsNullOrWhiteSpace(item.Value)))
            .WithMessage("Use up to 50 manual checks of 1 to 160 characters each.");
        RuleFor(command => command.Items).Must((command, items) => items is not { Length: 0 } || command.ManualItems is not { Length: 0 })
            .WithMessage("Add at least one item or manual check.");
    }

    static bool IsValidItem(RaidPrepItemInput? item) =>
        item is { ItemId: > 0, RequiredQuantity: > 0 and <= 1_000_000 } &&
        item.CharacterId != CharacterId.NotSet &&
        (item.ItemName is null || (item.ItemName.Length <= 120 && !item.ItemName.Any(char.IsControl))) &&
        (item.Role?.Length ?? 0) <= 60;
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("raid-prep-template-saved")]
public record RaidPrepTemplateSaved(RaidPrepTemplate Template);
