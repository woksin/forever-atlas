using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Accounts.Import.DataStore.Previewing;

/// <summary>Shows the DataStore identity records and what supported inventory each one holds; no data is added.</summary>
[Command]
public record PreviewDataStoreInventory(WorkspaceId WorkspaceId, [property: NotAudited] string[] Files)
{
    [Unprotected("Preview appends nothing; import rereads the workspace and validates the mapping under Chronicle protection.")]
    public async Task<Result<DataStoreInventoryPreview, ValidationResult>> Provide(IReadModels readModels, CancellationToken cancellationToken)
    {
        var workspace = await readModels.GetInstanceById<WorkspaceContents>(WorkspaceId.Value, ReadModelSessionId.New()).WaitAsync(cancellationToken);
        if (workspace is not { IsDeleted: false, IsDemo: false })
        {
            return ValidationResult.Error("Choose an existing non-demo workspace.", [nameof(WorkspaceId)]);
        }

        var result = DataStoreFiles.Parse(Files);
        if (!result.TryGetResult(out var file)) return result.GetError();

        var known = await CharacterDirectoryEntry.CharactersInWorkspace(WorkspaceId, readModels).FirstAsync().ToTask(cancellationToken);
        var targets = known.Where(character => !character.IsDemo).OrderBy(character => character.Name.Value, StringComparer.OrdinalIgnoreCase)
            .Select(character => new DataStoreTarget(character.Id, character.Name, character.Class, character.Level, character.Region, character.Ruleset))
            .ToArray();
        var characters = file.Characters.Select(character => new DataStorePreviewCharacter(character.Id, character.Name, character.Realm,
            character.HasInventory, character.Sections.Bags?.Items?.Count(), character.Sections.Bank?.Items?.Count(),
            character.Sections.Mail?.Items?.Count(), character.Sections.Auctions?.Listings?.Count(), character.Sections.Currency?.Copper,
            character.Sections.Currency?.Currencies?.Count())).ToArray();
        return new DataStoreInventoryPreview(characters, targets);
    }

    public DataStoreInventoryPreview Handle(DataStoreInventoryPreview preview) => preview;
}

public class PreviewDataStoreInventoryValidator : CommandValidator<PreviewDataStoreInventory>
{
    public PreviewDataStoreInventoryValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Files).Must(DataStoreFiles.WithinSize)
            .WithMessage("Choose DataStore.lua and one to five supported module files (8 MiB total).");
    }
}

public sealed record DataStoreInventoryPreview(IReadOnlyList<DataStorePreviewCharacter> Characters, IReadOnlyList<DataStoreTarget> Targets);

public sealed record DataStorePreviewCharacter(
    int DataStoreId,
    string Name,
    string Realm,
    bool HasInventory,
    int? BagStacks,
    int? BankStacks,
    int? MailStacks,
    int? AuctionListings,
    Copper? Money,
    int? Currencies);

public sealed record DataStoreTarget(CharacterId Id, CharacterName Name, string? Class, int? Level, GameRegion Region, GameRuleset Ruleset);
