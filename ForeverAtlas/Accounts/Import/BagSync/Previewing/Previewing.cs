using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Accounts.Import.BagSync.Previewing;

/// <summary>
/// Shows what a BagSync file holds and which workspace characters it could be added to, without adding anything.
/// </summary>
[Command]
public record PreviewBagSyncInventory(WorkspaceId WorkspaceId, [property: NotAudited] string Content)
{
    [Unprotected("Preview appends nothing; import rereads the workspace and its characters under Chronicle protection.")]
    public async Task<Result<BagSyncInventoryPreview, ValidationResult>> Provide(IReadModels readModels, TimeProvider clock, CancellationToken cancellationToken)
    {
        var workspace = await readModels.GetInstanceById<WorkspaceContents>(WorkspaceId.Value, ReadModelSessionId.New()).WaitAsync(cancellationToken);
        if (workspace is not { IsDeleted: false, IsDemo: false })
        {
            return ValidationResult.Error("Choose an existing non-demo workspace.", [nameof(WorkspaceId)]);
        }

        var result = BagSyncFile.Parse(Content, clock.GetUtcNow());
        if (!result.TryGetResult(out var file))
        {
            return result.GetError();
        }

        var known = (await CharacterDirectoryEntry.CharactersInWorkspace(WorkspaceId, readModels).FirstAsync().ToTask(cancellationToken))
            .Where(character => !character.IsDemo).OrderBy(character => character.Name.Value, StringComparer.OrdinalIgnoreCase).ToArray();
        var targets = known.Select(character => new BagSyncTarget(
            character.Id, character.Name, character.Class, character.Level, character.Region, character.Ruleset,
            character.BagsCompleteness != SectionCompleteness.Unknown,
            character.BankCompleteness != SectionCompleteness.Unknown,
            character.CurrencyCompleteness != SectionCompleteness.Unknown)).ToArray();

        var characters = file.Characters.Select(character =>
        {
            // A suggestion only: exactly one workspace character with this name. The importer still confirms it.
            var sameName = known.Where(candidate => candidate.Name.Value.Equals(character.Name, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
            return new BagSyncPreviewCharacter(character.Key, character.Name, character.RealmLabel, character.Class, character.Faction,
                character.Sections.Bags?.Items?.Count(), character.Sections.Bank?.Items?.Count(), character.Sections.Mail?.Items?.Count(),
                character.Sections.Auctions?.Listings?.Count(), character.Sections.Auctions?.ObservedAt, character.Sections.Currency?.Copper,
                character.Sections.Currency?.Currencies?.Count(),
                sameName.Length == 1 ? sameName[0].Id : null);
        }).ToArray();

        return new BagSyncInventoryPreview("BagSync", file.SchemaLabel, characters, targets, file.Skipped, file.Warnings);
    }

    public BagSyncInventoryPreview Handle(BagSyncInventoryPreview preview) => preview;
}

public class PreviewBagSyncInventoryValidator : CommandValidator<PreviewBagSyncInventory>
{
    public PreviewBagSyncInventoryValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Content).NotEmpty().MaximumLength(LuaParseLimits.Default.MaxInputBytes);
    }
}

public sealed record BagSyncInventoryPreview(
    string Format,
    string SchemaVersion,
    IReadOnlyList<BagSyncPreviewCharacter> Characters,
    IReadOnlyList<BagSyncTarget> Targets,
    IReadOnlyList<BagSyncSkipped> Skipped,
    IReadOnlyList<string> Warnings);

/// <summary>
/// One BagSync character and the stacks it holds per container. A null count means the file has nothing importable for that container.
/// <paramref name="AuctionsScannedAt"/> is BagSync's own auction scan time, when it stored a believable one.
/// </summary>
public sealed record BagSyncPreviewCharacter(
    string Key,
    string Name,
    string? RealmLabel,
    string? Class,
    string? Faction,
    int? BagStacks,
    int? BankStacks,
    int? MailStacks,
    int? AuctionListings,
    DateTimeOffset? AuctionsScannedAt,
    Copper? Money,
    int? Currencies,
    CharacterId? SuggestedCharacterId);

/// <summary>
/// A workspace character the importer can choose, and which containers it already has an observation for.
/// BagSync bags, bank and money are undated, so they never replace a container that is already known.
/// </summary>
public sealed record BagSyncTarget(
    CharacterId Id,
    CharacterName Name,
    string? Class,
    int? Level,
    GameRegion Region,
    GameRuleset Ruleset,
    bool BagsKnown,
    bool BankKnown,
    bool MoneyKnown);
