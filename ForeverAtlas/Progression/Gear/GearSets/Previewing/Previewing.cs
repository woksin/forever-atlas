using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Progression.Gear.GearSets.Previewing;

/// <summary>
/// Shows which gear sets an ItemRack or Outfitter file holds and what importing it would replace, without importing anything.
/// </summary>
[Command]
public record PreviewGearSets(WorkspaceId WorkspaceId, CharacterId CharacterId, [property: NotAudited] string Content)
{
    [Unprotected("Preview appends nothing; import rereads the workspace and character under Chronicle protection.")]
    public async Task<Result<GearSetsPreview, ValidationResult>> Provide(IReadModels readModels, CancellationToken cancellationToken)
    {
        var workspace = await readModels.GetInstanceById<WorkspaceContents>(WorkspaceId.Value, ReadModelSessionId.New()).WaitAsync(cancellationToken);
        if (workspace is not { IsDeleted: false, IsDemo: false })
        {
            return ValidationResult.Error("Choose an existing non-demo workspace.", [nameof(WorkspaceId)]);
        }

        var character = await readModels.GetInstanceById<CharacterDetail>(CharacterId.Value, ReadModelSessionId.New()).WaitAsync(cancellationToken);
        if (character is not { IsDemo: false } || character.WorkspaceId != WorkspaceId)
        {
            return ValidationResult.Error("Choose a character in this workspace.", [nameof(CharacterId)]);
        }

        var result = GearSetFile.Parse(Content);
        if (!result.TryGetResult(out var file))
        {
            return result.GetError();
        }

        var stored = await readModels.GetInstanceById<CharacterGearSets>(CharacterId.Value, ReadModelSessionId.New()).WaitAsync(cancellationToken);
        return new GearSetsPreview(
            character.Name,
            file.Source,
            [.. file.Sets.Select(set => new GearSetPreviewRow(set.Name, set.Slots.Count(slot => slot.ItemId is not null), set.Slots.Count(slot => slot.ItemId is null)))],
            stored?.Sets.Count(set => set.Source == file.Source) ?? 0,
            file.Skipped);
    }

    public GearSetsPreview Handle(GearSetsPreview preview) => preview;
}

public class PreviewGearSetsValidator : CommandValidator<PreviewGearSets>
{
    public PreviewGearSetsValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.Content).NotEmpty().MaximumLength(LuaParseLimits.Default.MaxInputBytes);
    }
}

/// <summary>
/// What a gear set file holds for the chosen character.
/// </summary>
/// <param name="CharacterName">The character the sets would be stored for.</param>
/// <param name="Source">The addon the file belongs to.</param>
/// <param name="Sets">The sets in the file.</param>
/// <param name="ReplacedCount">How many stored sets from the same addon the import would replace.</param>
/// <param name="Skipped">Sets or slots left out, by reason.</param>
public sealed record GearSetsPreview(
    CharacterName CharacterName,
    GearSetAddon Source,
    IReadOnlyList<GearSetPreviewRow> Sets,
    int ReplacedCount,
    IReadOnlyList<GearSetSkipped> Skipped);

public sealed record GearSetPreviewRow(string Name, int ItemSlots, int EmptySlots);
