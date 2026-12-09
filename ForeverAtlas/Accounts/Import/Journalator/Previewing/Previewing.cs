using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Accounts.Import.Journalator.Previewing;

/// <summary>Summarizes the supported rows of a Journalator file before any are stored.</summary>
[Command]
public record PreviewJournalatorLog(WorkspaceId WorkspaceId, [property: NotAudited] string Content)
{
    [Unprotected("Preview writes nothing; the import revalidates the file and mappings under Chronicle protection.")]
    public async Task<Result<JournalatorLogPreview, ValidationResult>> Provide(IReadModels readModels, TimeProvider clock, CancellationToken cancellationToken)
    {
        var workspace = await readModels.GetInstanceById<WorkspaceContents>(WorkspaceId.Value, ReadModelSessionId.New()).WaitAsync(cancellationToken);
        if (workspace is not { IsDeleted: false, IsDemo: false })
        {
            return ValidationResult.Error("Choose an existing non-demo workspace.", [nameof(WorkspaceId)]);
        }

        var result = JournalatorFile.Parse(Content, WorkspaceId, clock.GetUtcNow());
        if (!result.TryGetResult(out var file)) return result.GetError();

        var book = await readModels.GetInstanceById<JournalatorLogBook>(WorkspaceId.Value, ReadModelSessionId.New()).WaitAsync(cancellationToken);
        var known = (await CharacterDirectoryEntry.CharactersInWorkspace(WorkspaceId, readModels).FirstAsync().ToTask(cancellationToken))
            .Where(character => !character.IsDemo && workspace.CharacterIds.Contains(character.Id.Value))
            .OrderBy(character => character.Name.Value, StringComparer.OrdinalIgnoreCase).ToArray();
        var targets = known.Select(character => new JournalatorTarget(character.Id, character.Name, character.Region, character.Ruleset)).ToArray();
        var mappings = book?.Logs ?? [];
        var characters = file.Characters.Select(character =>
        {
            var mapped = mappings.FirstOrDefault(log => log.SourceCharacterKey == character.Key);
            var eligible = targets.Where(target => mapped is not null ? target.Id == mapped.CharacterId : !mappings.Any(log => log.CharacterId == target.Id)).ToArray();
            var sameName = eligible.Where(candidate => candidate.Name.Value.Equals(character.Name, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
            return new JournalatorPreviewCharacter(character.Key, character.Name, character.Realm,
                character.Rows.Count(row => row.Kind == JournalatorRowKind.AuctionSale),
                character.Rows.Count(row => row.Kind == JournalatorRowKind.AuctionPurchase),
                character.Rows.Count(row => row.Kind == JournalatorRowKind.AuctionExpired),
                character.Rows.Count(row => row.Kind == JournalatorRowKind.AuctionCancelled),
                character.Rows.Count(row => row.Kind == JournalatorRowKind.AuctionPosted),
                character.Rows.Count(row => row.Kind == JournalatorRowKind.VendorSale),
                character.Rows.Count(row => row.Kind == JournalatorRowKind.VendorPurchase),
                character.Rows.Min(row => row.At), character.Rows.Max(row => row.At),
                mapped?.CharacterId ?? (sameName.Length == 1 ? sameName[0].Id : null), eligible);
        }).ToArray();
        return new JournalatorLogPreview(characters, file.SkippedRows, file.UnsupportedSections, file.HasArchive);
    }

    public JournalatorLogPreview Handle(JournalatorLogPreview preview) => preview;
}

public class PreviewJournalatorLogValidator : CommandValidator<PreviewJournalatorLog>
{
    public PreviewJournalatorLogValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Content).NotEmpty().MaximumLength(JournalatorFile.MaxInputBytes);
    }
}

public sealed record JournalatorLogPreview(JournalatorPreviewCharacter[] Characters, int SkippedRows, int UnsupportedSections, bool HasArchive);

public sealed record JournalatorPreviewCharacter(
    string Key, string Name, string Realm, int Sales, int Purchases, int Expirations, int Cancellations, int Postings, int VendorSales, int VendorPurchases,
    DateTimeOffset FirstAt, DateTimeOffset LastAt, CharacterId? SuggestedCharacterId, JournalatorTarget[] Targets);

public sealed record JournalatorTarget(CharacterId Id, CharacterName Name, GameRegion Region, GameRuleset Ruleset);
