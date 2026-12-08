using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.AdapterDrift.Reporting;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Gear.GearSets.Importing;

/// <summary>
/// Replaces a character's gear sets from one addon with the sets in a chosen ItemRack or Outfitter file. The file
/// does not name its character, so the importer picks it: no character is matched by name.
/// </summary>
[Command]
public record ImportGearSets(WorkspaceId WorkspaceId, CharacterId CharacterId, [property: NotAudited] string Content)
    : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => CharacterId is not null ? CharacterId : EventSourceId.Unspecified;

    public Result<GearSetFile, ValidationResult> Provide(
        [LookUpBy(nameof(CharacterId))] CharacterDetail? character,
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false })
        {
            return ValidationResult.Error("Choose an existing non-demo workspace.", [nameof(WorkspaceId)]);
        }
        if (character is not { IsDemo: false } || character.WorkspaceId != WorkspaceId)
        {
            return ValidationResult.Error("Choose a character in this workspace.", [nameof(CharacterId)]);
        }

        return GearSetFile.Parse(Content);
    }

    public IEnumerable<EventForEventSourceId> Handle(GearSetFile file) =>
    [
        new(CharacterId, new GearSetsObserved(WorkspaceId, file.Source, null, [.. file.Sets])),
        new(WorkspaceId, new PinnedAdapterImportAccepted(file.Source == GearSetAddon.ItemRack ? "itemrack" : "outfitter"))
    ];
}

public class ImportGearSetsValidator : CommandValidator<ImportGearSets>
{
    public ImportGearSetsValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.Content).NotEmpty().MaximumLength(LuaParseLimits.Default.MaxInputBytes);
    }
}

/// <summary>
/// The full list of gear sets one addon holds for a character was read from its SavedVariables file. It replaces
/// what was known from that addon.
/// </summary>
/// <param name="WorkspaceId">The workspace the character belongs to.</param>
/// <param name="Source">The addon the sets came from.</param>
/// <param name="ObservedAt">When the addon saved the sets. Null when the file does not say, which is the case for ItemRack and Outfitter.</param>
/// <param name="Sets">Every set in the file.</param>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("character-gear-sets-observed")]
public record GearSetsObserved(WorkspaceId WorkspaceId, GearSetAddon Source, DateTimeOffset? ObservedAt, ObservedGearSet[] Sets);
