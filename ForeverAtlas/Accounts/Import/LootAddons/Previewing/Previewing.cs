using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.LootAddons.Importing;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Accounts.Import.LootAddons.Previewing;

[Command]
public sealed record PreviewLootAddon(WorkspaceId WorkspaceId, ImportAdapterId AdapterId, [property: NotAudited] string Content)
{
    [Unprotected("Preview is advisory; the import reads the active workspace again before writing.")]
    public async Task<Result<LootAddonPreview, ValidationResult>> Provide(IReadModels models, CancellationToken cancellationToken)
    {
        var workspace = await models.GetInstanceById<WorkspaceContents>(WorkspaceId.Value, ReadModelSessionId.New()).WaitAsync(cancellationToken);
        var selection = await LootAddonSelection.Read(WorkspaceId, workspace, AdapterId.Value, Content, models, cancellationToken);
        if (!selection.TryGetResult(out var matched)) return selection.GetError();
        return new LootAddonPreview(LootAddonFile.Version(AdapterId.Value), LuaDataParser.Utf8.GetByteCount(Content),
            matched.UnmatchedReserveRows, [.. matched.Targets.Select(target => new LootAddonPreviewCharacter(target.Name, target.Entries.Count(entry => !entry.IsSoftReserve),
                target.Entries.Count(entry => entry.IsSoftReserve)))]);
    }

    public LootAddonPreview Handle(LootAddonPreview preview) => preview;
}

public sealed record LootAddonPreview(string SchemaVersion, int FileBytes, int UnmatchedReserveRows, LootAddonPreviewCharacter[] Characters);
public sealed record LootAddonPreviewCharacter(CharacterName Name, int Awards, int SoftReserves);

public sealed class PreviewLootAddonValidator : CommandValidator<PreviewLootAddon>
{
    public PreviewLootAddonValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.AdapterId == null ? null : command.AdapterId.Value)
            .Must(LootAddonFile.IsSupported)
            .OverridePropertyName(nameof(PreviewLootAddon.AdapterId));
        RuleFor(command => command.Content).NotEmpty().MaximumLength(LootAddonFile.MaxBytes);
    }
}
