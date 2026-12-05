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

namespace ForeverAtlas.Accounts.Import.Syndicator.Previewing;

/// <summary>
/// Shows what a Syndicator file holds and which workspace characters it could be added to, without adding anything.
/// </summary>
[Command]
public record PreviewSyndicatorInventory(WorkspaceId WorkspaceId, [property: NotAudited] string Content)
{
    [Unprotected("Preview appends nothing; import rereads the workspace and its characters under Chronicle protection.")]
    public async Task<Result<SyndicatorInventoryPreview, ValidationResult>> Provide(IReadModels readModels, CancellationToken cancellationToken)
    {
        var workspace = await readModels.GetInstanceById<WorkspaceContents>(WorkspaceId.Value, ReadModelSessionId.New()).WaitAsync(cancellationToken);
        if (workspace is not { IsDeleted: false, IsDemo: false })
        {
            return ValidationResult.Error("Choose an existing non-demo workspace.", [nameof(WorkspaceId)]);
        }

        var result = SyndicatorFile.Parse(Content);
        if (!result.TryGetResult(out var file))
        {
            return result.GetError();
        }

        var known = (await CharacterDirectoryEntry.CharactersInWorkspace(WorkspaceId, readModels).FirstAsync().ToTask(cancellationToken))
            .Where(character => !character.IsDemo).OrderBy(character => character.Name.Value, StringComparer.OrdinalIgnoreCase).ToArray();
        var targets = known.Select(character => new SyndicatorTarget(
            character.Id, character.Name, character.Class, character.Level, character.Region, character.Ruleset,
            character.BagsCompleteness != SectionCompleteness.Unknown,
            character.BankCompleteness != SectionCompleteness.Unknown,
            character.CurrencyCompleteness != SectionCompleteness.Unknown)).ToArray();

        var characters = file.Characters.Select(character =>
        {
            // A suggestion only: exactly one workspace character with this name. The importer still confirms it.
            var sameName = known.Where(candidate => candidate.Name.Value.Equals(character.Name, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
            return new SyndicatorPreviewCharacter(character.Key, character.Name, character.RealmLabel, character.Class, character.Faction,
                character.Sections.Bags?.Items?.Count(), character.Sections.Bank?.Items?.Count(), character.Sections.Mail?.Items?.Count(),
                character.Sections.Auctions?.Listings?.Count(), character.Sections.Currency?.Copper,
                sameName.Length == 1 ? sameName[0].Id : null);
        }).ToArray();

        return new SyndicatorInventoryPreview("Syndicator", file.SchemaLabel, characters, targets, file.Skipped, file.Warnings);
    }

    public SyndicatorInventoryPreview Handle(SyndicatorInventoryPreview preview) => preview;
}

public class PreviewSyndicatorInventoryValidator : CommandValidator<PreviewSyndicatorInventory>
{
    public PreviewSyndicatorInventoryValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Content).NotEmpty().MaximumLength(LuaParseLimits.Default.MaxInputBytes);
    }
}

public sealed record SyndicatorInventoryPreview(
    string Format,
    string SchemaVersion,
    IReadOnlyList<SyndicatorPreviewCharacter> Characters,
    IReadOnlyList<SyndicatorTarget> Targets,
    IReadOnlyList<SyndicatorSkipped> Skipped,
    IReadOnlyList<string> Warnings);

/// <summary>
/// One Syndicator character and the stacks it holds per container. A null count means the file has nothing importable for that container.
/// </summary>
public sealed record SyndicatorPreviewCharacter(
    string Key,
    string Name,
    string? RealmLabel,
    string? Class,
    string? Faction,
    int? BagStacks,
    int? BankStacks,
    int? MailStacks,
    int? AuctionListings,
    Copper? Money,
    CharacterId? SuggestedCharacterId);

/// <summary>
/// A workspace character the importer can choose, and which containers it already has an observation for.
/// Syndicator sections are undated, so they never replace a container that is already known.
/// </summary>
public sealed record SyndicatorTarget(
    CharacterId Id,
    CharacterName Name,
    string? Class,
    int? Level,
    GameRegion Region,
    GameRuleset Ruleset,
    bool BagsKnown,
    bool BankKnown,
    bool MoneyKnown);
