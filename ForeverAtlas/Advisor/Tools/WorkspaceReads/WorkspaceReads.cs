using System.Globalization;
using System.Text;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Content.Impact;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Today.Overview;
using ForeverAtlas.Workspaces;
using Workspace = ForeverAtlas.Workspaces.Workspace.Listing.Workspace;

namespace ForeverAtlas.Advisor.Tools.WorkspaceReads;

internal sealed record WorkspaceToolScope(WorkspaceId WorkspaceId);

internal static class WorkspaceToolAccess
{
    public static async Task<WorkspaceToolScope?> AuthorizeLocalWorkspace(WorkspaceId workspaceId, IReadModels readModels) =>
        workspaceId != WorkspaceId.NotSet && await readModels.GetInstanceById<Workspace>(workspaceId.Value) is { } workspace && workspace.Id == workspaceId
            ? new(workspaceId) : null;
}

// Only the tool read contracts below feed advisor or MCP context. Never read the separate players-met store here.
internal sealed partial class WorkspaceReads(TimeProvider clock, IReadModels models, IVendorPriceLookup vendorPrices,
    IEnumerable<IItemPriceLookup> prices, IContentImpactCatalog contentCatalog, AccountSnapshots? snapshots = null)
{
    readonly IReadModels _models = models;
    readonly TimeProvider _clock = clock;
    readonly IVendorPriceLookup _vendorPrices = vendorPrices;
    readonly IEnumerable<IItemPriceLookup> _prices = prices;
    readonly IContentImpactCatalog _contentCatalog = contentCatalog;
    readonly AccountSnapshots? _snapshots = snapshots;

    public const int PageSize = 20;
    public const int MaxPage = 99;
    public const string RosterSource = "Forever Atlas character observations";
    public const string ImportSource = "Forever Atlas import history";

    public async Task<ToolPage<CharacterObservation>> Characters(WorkspaceToolScope scope, int page, CancellationToken token)
    {
        var characters = await ReadCharacterPage(scope, page, token);
        return Page(characters.Select(character => Character(character)).ToArray(), page, RosterSource);
    }

    public async Task<CharacterObservation?> Character(WorkspaceToolScope scope, Guid characterId, CancellationToken token) =>
        (await Roster(scope, token)).SingleOrDefault(character => character.Id == new CharacterId(characterId)) is { } character
            ? Character((await PinnedSections.Apply([character], scope.WorkspaceId, _models))[0]) : null;

    public async Task<InventoryObservationPage> Inventory(WorkspaceToolScope scope, int page, CancellationToken token)
    {
        var roster = await Roster(scope, token);
        var characters = await CharacterPage(roster, scope, page);
        var total = roster.Length;
        var result = Page(characters.Select(character => new InventoryObservation(character.Id.Value, Clip(character.Name.Value),
            Section(character.BagsCompleteness, character.BagsObservedAt), Section(character.BankCompleteness, character.BankObservedAt),
            character.IsDemo)).ToArray(), page, RosterSource);
        return new(result, total);
    }

    public async Task<AccountSummaryObservation> Today(WorkspaceToolScope scope, CancellationToken token)
    {
        // Reuse Today's accounting rules. Refuse outsized workspaces instead of silently summarizing a subset.
        const int maxSummaryRows = 2_000;
        var characters = (await Roster(scope, token)).Take(maxSummaryRows + 1).ToArray();
        if (characters.Length > maxSummaryRows)
            throw new InvalidOperationException("Workspace is too large for an advisor summary.");
        token.ThrowIfCancellationRequested();
        var summary = AccountSummary.FromCharacters(await PinnedSections.Apply(characters, scope.WorkspaceId, _models), _clock.GetUtcNow());
        return new(summary.CharacterCount, summary.StaleCount, summary.ObservedLiquidCopper?.Value,
            summary.CharactersWithUnknownCurrency, summary.CharactersWithUnknownBank, summary.IsDemo, summary.LatestObservationAt);
    }

    public async Task<ToolPage<ImportObservation>> Imports(WorkspaceToolScope scope, int page, CancellationToken token)
    {
        var batches = (await _models.Current<ImportBatch>(batch => batch.WorkspaceId == scope.WorkspaceId).WaitAsync(token))
            .OrderBy(batch => batch.Id.Value).Skip(page * PageSize).Take(PageSize + 1).ToArray();
        return Page(batches.Select(batch => new ImportObservation(batch.Id.Value, Clip(batch.SourceName.Value), batch.ExportedAt,
            batch.ImportedAt, batch.CharacterCount, batch.IsDemo)).ToArray(), page, ImportSource);
    }

    async Task<CharacterDirectoryEntry[]> Roster(WorkspaceToolScope scope, CancellationToken token) =>
        [.. await _models.Current<CharacterDirectoryEntry>(character => character.WorkspaceId == scope.WorkspaceId && character.RetiredAt == null)
            .WaitAsync(token)];

    async Task<CharacterDirectoryEntry[]> ReadCharacterPage(WorkspaceToolScope scope, int page, CancellationToken token) =>
        await CharacterPage(await Roster(scope, token), scope, page);

    async Task<CharacterDirectoryEntry[]> CharacterPage(CharacterDirectoryEntry[] roster, WorkspaceToolScope scope, int page) =>
        await PinnedSections.Apply(
            roster.OrderBy(character => character.Id.Value).Skip(page * PageSize).Take(PageSize + 1).ToArray(),
            scope.WorkspaceId, _models);

    static CharacterObservation Character(CharacterDirectoryEntry character) => new(character.Id.Value,
        Clip(character.Name.Value), character.Level, character.LastObservedAt, character.IsDemo,
        Section(character.BagsCompleteness, character.BagsObservedAt), Section(character.BankCompleteness, character.BankObservedAt),
        Section(character.CurrencyCompleteness, character.CurrencyObservedAt));

    static SectionObservation Section(SectionCompleteness completeness, DateTimeOffset? observedAt) => new(completeness.ToString(), observedAt);

    static ToolPage<T> Page<T>(T[] rows, int page, string source) => new(source, rows.Take(PageSize).ToArray(),
        rows.Length > PageSize && page < MaxPage ? page + 1 : null, rows.Length > PageSize);

    static string Clip(string value)
    {
        Span<char> clipped = stackalloc char[80];
        var length = 0;
        foreach (var rune in value.EnumerateRunes())
        {
            if (Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format or
                UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator) continue;
            if (!rune.TryEncodeToUtf16(clipped[length..], out var written)) break;
            length += written;
            if (length == clipped.Length) break;
        }
        return new(clipped[..length]);
    }
}

public record ToolPage<T>(string Source, T[] Items, int? NextPage, bool HasMore);
public sealed record AccountSummaryObservation(int CharacterCount, int StaleCount, long? ObservedLiquidCopper,
    int CharactersWithUnknownCurrency, int CharactersWithUnknownBank, bool IsDemo, DateTimeOffset? LatestObservationAt);

public sealed record SectionObservation(string Completeness, DateTimeOffset? ObservedAt);
public sealed record CharacterObservation(Guid CharacterId, string Name, int? Level, DateTimeOffset ObservedAt, bool IsDemo,
    SectionObservation Bags, SectionObservation Bank, SectionObservation Currency);
public sealed record InventoryObservationPage : ToolPage<InventoryObservation>
{
    internal InventoryObservationPage(ToolPage<InventoryObservation> page, int totalRowCount)
        : base(page.Source, page.Items, page.NextPage, page.HasMore) => TotalRowCount = totalRowCount;

    public int TotalRowCount { get; }
}

public sealed record InventoryObservation(Guid CharacterId, string Name, SectionObservation Bags, SectionObservation Bank, bool IsDemo);
public sealed record ImportObservation(Guid BatchId, string Source, DateTimeOffset ExportedAt, DateTimeOffset ImportedAt, int CharacterCount, bool IsDemo);
