using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Content;
using ForeverAtlas.Content.Timeline.Listing;
using ForeverAtlas.Farming.Places.Listing;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Recipes.Observing;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.EncounterPrep.Listing;
using ForeverAtlas.Progression.Quests.Journal;
using ForeverAtlas.Progression.Reputation.Progress;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces.Workspace.Erasure.Barrier;
using WorkspaceEntry = ForeverAtlas.Workspaces.Workspace.Listing.Workspace;

namespace ForeverAtlas.Workspaces.Search.Finding;

/// <summary>
/// The categories a workspace search answers in, in display order.
/// </summary>
public static class SearchCategories
{
    public const string Item = "item";
    public const string Recipe = "recipe";
    public const string Goal = "goal";
    public const string Place = "place";
    public const string Encounter = "encounter";
    public const string Quest = "quest";
    public const string Reputation = "reputation";
    public const string Timeline = "timeline";
    public const string Watchlist = "watchlist";
    public const string Note = "note";
}

/// <summary>
/// One search over what a single workspace has observed or stated (ADR 0133). It is computed on read from existing read
/// models and stores nothing. Every workspace-scoped read is filtered by the workspace on the server, and per-character
/// models are read only for characters of that workspace. The content timeline and the fixture catalogs are shared
/// reference data, not workspace data. A hit is a sample when its name or the workspace itself is fixture data.
/// Characters are not a category here: the palette already holds the workspace's live character directory.
/// </summary>
/// <param name="Term">The term as searched: trimmed and cut to <see cref="LongestTerm"/>.</param>
/// <param name="IsDemo">Whether the workspace is a demo workspace.</param>
/// <param name="IsSearched">False when the term was too short or the workspace does not exist; then there are no groups.</param>
/// <param name="MinimumTermLength">The shortest term that is searched.</param>
/// <param name="Groups">The categories with at least one match, each capped.</param>
[ReadModel]
public record WorkspaceSearch(WorkspaceSearchTerm Term, bool IsDemo, bool IsSearched, int MinimumTermLength, IEnumerable<SearchGroup> Groups)
{
    public const int ShortestTerm = 2;
    public const int LongestTerm = 64;
    public const int MaximumHitsPerCategory = 8;
    public const int MaximumCharactersPerHit = 5;

    public WorkspaceId? WorkspaceId { get; init; }
    public string? Scope { get; init; }
    public int Offset { get; init; }
    public int TotalHits { get; init; }

    public static Task<WorkspaceSearch> SearchWorkspace(
        WorkspaceId workspaceId, string? term, IReadModels rm, TimeProvider clock, AccountSnapshots? snapshots = null, string? scope = null,
        int? offset = null, int? limit = null, string? orderBy = null, bool? descending = null, IHttpContextAccessor? requests = null)
    {
        var search = new SearchPage(Math.Max(0, offset ?? 0), limit is { } size ? Math.Clamp(size, 1, 200) : null,
            orderBy == "name", descending == true);
        return scope == SearchCategories.Note
            ? FindTypedText(workspaceId, term, search, rm, requests?.HttpContext)
            : Find(workspaceId, term, rm, clock, snapshots, scope, search, includeEncounterBody: true);
    }

    internal static Task<WorkspaceSearch> SearchForAdvisor(
        WorkspaceId workspaceId, string term, IReadModels rm, TimeProvider clock, AccountSnapshots? snapshots) =>
        Find(workspaceId, term, rm, clock, snapshots, null, new(0, null, false, false), includeEncounterBody: false);

    static async Task<WorkspaceSearch> FindTypedText(WorkspaceId workspaceId, string? term, SearchPage page, IReadModels rm, HttpContext? http)
    {
        var empty = EmptyAnswer(workspaceId, term, SearchCategories.Note, page.Offset);
        var text = empty.Term.Value;
        if (!AllowsTypedText(http) || text.Length < ShortestTerm) return empty;

        var workspace = (await rm.Current<WorkspaceEntry>(candidate => candidate.Id == workspaceId)).FirstOrDefault();
        if (workspace is null) return empty;

        var hits = await new TypedTextSearch(workspace, rm).Find(text, http.RequestServices.GetRequiredService<RetiredSources>());
        var groups = hits.GroupBy(hit => hit.Kind).Select(group => page.Group(group.Key, text, group.Select(hit => hit.Hit), alreadyMatched: true));
        return page.Answer(empty, workspace.IsDemo, [.. groups]);
    }

    static async Task<WorkspaceSearch> Find(WorkspaceId workspaceId, string? term, IReadModels rm, TimeProvider clock,
        AccountSnapshots? snapshots, string? scope, SearchPage search, bool includeEncounterBody)
    {
        var empty = EmptyAnswer(workspaceId, term, scope, search.Offset);
        var text = empty.Term.Value;
        if (text.Length < ShortestTerm || scope is not (null or SearchCategories.Item or SearchCategories.Goal or SearchCategories.Place or SearchCategories.Encounter)) return empty;

        var workspace = (await rm.Current<WorkspaceEntry>(candidate => candidate.Id == workspaceId)).FirstOrDefault();
        if (workspace is null) return empty;

        // Narrow scopes read only their sources. Place notes and account goals are not part of the legacy unscoped response.
        if (scope == SearchCategories.Place)
        {
            var notes = await rm.Current<PlaceNoteBook>(book => book.Id == workspaceId);
            return search.Answer(empty, workspace.IsDemo, [search.Group(scope, text, PlaceHits(notes, workspace.IsDemo))]);
        }
        if (scope == SearchCategories.Encounter)
            return search.Answer(empty, workspace.IsDemo, [await EncounterGroup(workspaceId, text, rm, workspace.IsDemo, search, includeEncounterBody)]);
        if (scope == SearchCategories.Goal)
        {
            var roster = await rm.Current<CharacterDirectoryEntry>(row => row.WorkspaceId == workspaceId && row.RetiredAt == null);
            var names = roster.ToDictionary(character => character.Id, character => character.Name.Value);
            var gold = await rm.Current<GoldGoalBook>(book => book.Id == workspaceId);
            var trees = await rm.Current<GoalTree>(tree => tree.Id == workspaceId);
            return search.Answer(empty, workspace.IsDemo, [search.Group(scope, text,
                GoalHits(gold, names, workspace.IsDemo).Concat(AccountGoalHits(trees, names, workspace.IsDemo)))]);
        }

        var snapshot = snapshots is null ? await AccountSnapshot.Load(workspaceId, rm, clock) : await snapshots.Read(workspaceId, rm);
        var isDemo = workspace.IsDemo || snapshot.IsDemo;
        var itemNames = await ItemNames(workspaceId, rm);
        var items = search.Group(SearchCategories.Item, text, ItemHits(text, snapshot, itemNames, isDemo));
        if (scope == SearchCategories.Item) return search.Answer(empty, isDemo, [items]);

        return search.Answer(empty, isDemo, await AllGroups(workspaceId, text, rm, snapshot, isDemo, itemNames, items, search, includeEncounterBody));
    }

    static WorkspaceSearch EmptyAnswer(WorkspaceId workspaceId, string? term, string? scope, int offset)
    {
        var text = (term ?? string.Empty).Trim();
        if (text.Length > LongestTerm) text = text[..LongestTerm];
        return new(new(text), false, false, ShortestTerm, []) { WorkspaceId = workspaceId, Scope = scope, Offset = offset };
    }

    static bool AllowsTypedText([NotNullWhen(true)] HttpContext? http)
    {
        if (http is not { Response.HasStarted: false }) return false;
        http.Response.Headers.CacheControl = "no-store";
        return http.Features.Get<LoopbackListenerRequest>() is not null && http.Features.Get<OwnerBrowserRequest>() is not null &&
            LocalRequest.IsDirectLoopback(http) && LoopbackBoundary.HasPrivateExportOrigin(http.Request);
    }

    internal static async Task<Dictionary<int, string>> ItemNames(WorkspaceId workspaceId, IReadModels rm) =>
        (await rm.Current<ItemInfo>(item => item.WorkspaceId == workspaceId))
            .Where(item => !string.IsNullOrWhiteSpace(item.Observation.Name))
            .GroupBy(item => item.Observation.ItemId)
            .ToDictionary(group => group.Key, group => group.MaxBy(item => item.Observation.ObservedAt)!.Observation.Name);

    static async Task<SearchGroup[]> AllGroups(
        WorkspaceId workspaceId, string text, IReadModels rm, AccountSnapshot snapshot, bool isDemo,
        Dictionary<int, string> itemNames, SearchGroup items, SearchPage search, bool includeEncounterBody)
    {
        var characters = snapshot.Characters.ToDictionary(character => character.Id, character => character.Name.Value);
        return
        [
            items,
            search.Group(SearchCategories.Recipe, text, RecipeHits(
                await rm.Current<KnownRecipeObservation>(recipe => recipe.WorkspaceId == workspaceId), characters, isDemo)),
            search.Group(SearchCategories.Goal, text, GoalHits(
                await rm.Current<GoldGoalBook>(book => book.Id == workspaceId), characters, isDemo)),
            await EncounterGroup(workspaceId, text, rm, isDemo, search, includeEncounterBody),
            search.Group(SearchCategories.Quest, text, QuestHits(text, await rm.Current<QuestJournal>(), characters, isDemo)),
            search.Group(SearchCategories.Reputation, text, ReputationHits(await rm.Current<ReputationState>(), characters, isDemo)),
            search.Group(SearchCategories.Timeline, text, TimelineHits(await rm.Current<ContentTimelineEntry>())),
            search.Group(SearchCategories.Watchlist, text, WatchlistHits(
                await rm.Current<WatchlistEntry>(entry => entry.WorkspaceId == workspaceId), itemNames, isDemo))
        ];
    }

    static async Task<SearchGroup> EncounterGroup(WorkspaceId workspaceId, string text, IReadModels models, bool isDemo, SearchPage page, bool includeBody)
    {
        if (isDemo) return page.Group(SearchCategories.Encounter, text, []);
        var books = await models.Current<EncounterPrepBook>(book => book.Id == workspaceId);
        var hits = books.SelectMany(book => book.Entries)
            .Where(note => TypedTextMatch.EncounterMatches(note, text, includeBody))
            .Select(note => new SearchHit($"encounter:{note.Key.Id()}", note.Key.Boss, $"{note.Key.Instance} · {note.Key.Build}", [], 0, false));
        return page.Group(SearchCategories.Encounter, text, hits, alreadyMatched: true);
    }

    sealed record SearchPage(int Offset, int? Limit, bool ByName, bool Descending)
    {
        public WorkspaceSearch Answer(WorkspaceSearch request, bool isDemo, SearchGroup[] groups)
        {
            var total = groups.Sum(group => group.Total);
            var nonempty = groups.Where(group => group.Total > 0);
            return request with
            {
                IsDemo = isDemo, IsSearched = true, TotalHits = total,
                Groups = Limit is { } size ? Page(nonempty, size) : [.. nonempty]
            };
        }

        SearchGroup[] Page(IEnumerable<SearchGroup> groups, int size)
        {
            var skip = Offset;
            var remaining = size;
            var page = new List<SearchGroup>();
            foreach (var group in groups)
            {
                if (remaining == 0) break;
                if (skip < group.Total)
                {
                    var hits = group.Hits.Skip(skip).Take(remaining).ToArray();
                    page.Add(group with { Hits = hits });
                    remaining -= hits.Length;
                }
                skip = Math.Max(0, skip - group.Total);
            }
            return [.. page];
        }

        // Default relevance puts prefix matches first, followed by names and a stable entity key within each category.
        public SearchGroup Group(string category, string term, IEnumerable<SearchHit> candidates, bool alreadyMatched = false)
        {
            var matches = candidates.Where(hit => alreadyMatched || Matches(term, hit.Name, hit.ItemId) ||
                (category == SearchCategories.Place && hit.Context?.Contains(term, StringComparison.OrdinalIgnoreCase) == true));
            var names = StringComparer.OrdinalIgnoreCase;
            var ordered = ByName
                ? Descending ? matches.OrderByDescending(hit => hit.Name, names) : matches.OrderBy(hit => hit.Name, names)
                : matches.OrderByDescending(hit => hit.Name.StartsWith(term, StringComparison.OrdinalIgnoreCase)).ThenBy(hit => hit.Name, names);
            var sorted = ordered.ThenBy(hit => hit.Key, StringComparer.Ordinal).ToArray();
            return new(category, Limit is null ? sorted.Take(MaximumHitsPerCategory).ToArray() : sorted, sorted.Length);
        }
    }

    static bool Matches(string term, string name, int? itemId) =>
        name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
        (itemId is { } id && term == id.ToString(CultureInfo.InvariantCulture));

    // Items the workspace has seen: the observed item catalog and everything held. The observed name wins; the synthetic
    // catalog name is a placeholder and marks the hit as a sample; an item with neither is only findable by its ID.
    // Only items that match are turned into hits: naming the holders of every item on each keystroke is the costly part.
    static IEnumerable<SearchHit> ItemHits(string term, AccountSnapshot snapshot, Dictionary<int, string> itemNames, bool isDemo)
    {
        var held = snapshot.Holdings.ToLookup(holding => holding.ItemId);
        return itemNames.Keys.Union(held.Select(group => group.Key))
            .Select(itemId => (ItemId: itemId, Label: ItemName(itemId, itemNames)))
            .Where(candidate => Matches(term, candidate.Label.Name, candidate.ItemId))
            .Select(candidate =>
            {
                var itemId = candidate.ItemId;
                var (name, isPlaceholder) = candidate.Label;
                var holders = held[itemId].Select(holding => holding.CharacterName);
                return Hit($"item:{itemId}", name, null, holders, isDemo || isPlaceholder) with
                {
                    ItemId = itemId,
                    Quantity = held[itemId].Sum(holding => holding.Quantity)
                };
            });
    }

    internal static (string Name, bool IsPlaceholder) ItemName(int itemId, Dictionary<int, string> itemNames) =>
        itemNames.TryGetValue(itemId, out var observed) ? (observed, false) :
        SyntheticCatalog.ItemName(itemId) is { } synthetic ? (synthetic, true) :
        (SyntheticCatalog.ItemLabel(itemId), false);

    // Recipes a character is recorded as knowing, with who knows them, then the synthetic fixture catalog's recipes,
    // which the Professions screens show to every workspace and which are always labelled as sample data.
    static IEnumerable<SearchHit> RecipeHits(
        IReadOnlyList<KnownRecipeObservation> observations, Dictionary<CharacterId, string> characters, bool isDemo)
    {
        var observed = observations
            .Where(row => characters.ContainsKey(row.CharacterId) && !string.IsNullOrWhiteSpace(row.Recipe.Name))
            .GroupBy(row => (row.ProfessionKey, Name: row.Recipe.Name!.Trim().ToUpperInvariant()))
            .Select(group =>
            {
                var latest = group.MaxBy(row => row.ObservedAt)!;
                return Hit(
                    $"recipe:{group.Key.ProfessionKey}:{group.Key.Name}", latest.Recipe.Name!.Trim(), latest.ProfessionName ?? latest.ProfessionKey,
                    group.Select(row => characters[row.CharacterId]), isDemo) with { ItemId = latest.Recipe.OutputItemId };
            })
            .ToArray();
        var seen = observed.Select(hit => hit.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return observed.Concat(SyntheticCatalog.Recipes
            .Where(recipe => !seen.Contains(recipe.Name))
            .Select(recipe => new SearchHit($"recipe:catalog:{recipe.RecipeId}", recipe.Name, recipe.ProfessionKey, [], 0, true)));
    }

    static IEnumerable<SearchHit> GoalHits(IReadOnlyList<GoldGoalBook> books, Dictionary<CharacterId, string> characters, bool isDemo) =>
        books.Where(book => !book.IsDeleted).SelectMany(book => book.Goals).Select(goal => Hit(
            $"goal:gold:{goal.Id.Value}", goal.Name, null,
            goal.CharacterId is { } owner && characters.TryGetValue(owner, out var name) ? [name] : [], isDemo));

    static IEnumerable<SearchHit> AccountGoalHits(IReadOnlyList<GoalTree> trees, Dictionary<CharacterId, string> characters, bool isDemo) =>
        trees.Where(tree => !tree.IsDeleted).SelectMany(tree => tree.Goals).Select(goal => Hit(
            $"goal:account:{goal.Id.Value}", goal.Name, null,
            goal.Owners.Where(characters.ContainsKey).Select(owner => characters[owner]), isDemo));

    static IEnumerable<SearchHit> PlaceHits(IReadOnlyList<PlaceNoteBook> books, bool isDemo) =>
        books.SelectMany(book => book.Notes).Select(note => new SearchHit(
            $"place:{note.Id.Value}", note.Details.Zone.Value, note.Details.Note.Value, [], 0, isDemo));

    // Quest names the client exported for this workspace's active quests, then the fixture catalog's quests, which are
    // always a sample. The characters are those of this workspace whose journal has the quest as active, completed or
    // manually marked.
    static IEnumerable<SearchHit> QuestHits(string term, IReadOnlyList<QuestJournal> journals, Dictionary<CharacterId, string> characters, bool isDemo)
    {
        var own = journals.Where(journal => characters.ContainsKey(journal.Id)).ToArray();
        var observed = own.SelectMany(journal => journal.ActiveNames ?? [])
            .Where(quest => !string.IsNullOrWhiteSpace(quest.Name))
            .GroupBy(quest => quest.QuestId)
            .ToDictionary(group => group.Key, group => group.First().Name!.Trim());
        var catalogued = FixtureCatalog.Quests.Where(quest => !observed.ContainsKey(quest.Key.Value)).ToArray();
        return observed.Select(quest => (Id: quest.Key, Name: quest.Value, Zone: (string?)null, IsSample: isDemo))
            .Concat(catalogued.Select(quest => (Id: quest.Key.Value, quest.Name, Zone: (string?)quest.Zone, IsSample: true)))
            .Where(quest => Matches(term, quest.Name, null))
            .Select(quest => Hit(
                $"quest:{quest.Id}", quest.Name, quest.Zone,
                own.Where(journal => journal.ObservedActive.Contains(quest.Id) || journal.ObservedCompleted.Contains(quest.Id) ||
                        journal.Manual.Any(manual => manual.Quest.Value == quest.Id))
                    .Select(journal => characters[journal.Id]),
                quest.IsSample));
    }

    // Faction names as the client showed them, plus the fixture catalog's factions for standings and goals that carry
    // only an ID. A faction known only from the fixture catalog is a sample.
    static IEnumerable<SearchHit> ReputationHits(IReadOnlyList<ReputationState> states, Dictionary<CharacterId, string> characters, bool isDemo)
    {
        var own = states.Where(state => characters.ContainsKey(state.Id)).ToArray();
        var observed = own.SelectMany(state => (state.Standings ?? [])
            .Where(standing => standing.IsHeader != true && !string.IsNullOrWhiteSpace(standing.Name))
            .Select(standing => (Name: standing.Name!.Trim(), Character: characters[state.Id], IsFixture: false)));
        var catalogued = own.SelectMany(state => state.Factions.Select(faction => faction.FactionId)
            .Concat(state.Goals.Select(goal => goal.Faction.Value))
            .Distinct()
            .Select(FixtureCatalog.Faction)
            .Where(faction => faction is not null)
            .Select(faction => (faction!.Name, Character: characters[state.Id], IsFixture: true)));
        var unheld = FixtureCatalog.Factions.Select(faction => (faction.Name, Character: string.Empty, IsFixture: true));
        return observed.Concat(catalogued).Concat(unheld)
            .GroupBy(row => row.Name, StringComparer.OrdinalIgnoreCase)
            .Select(group => Hit(
                $"reputation:{group.Key.ToUpperInvariant()}", group.First().Name, null,
                group.Select(row => row.Character).Where(character => character.Length > 0),
                isDemo || group.All(row => row.IsFixture)));
    }

    // The content timeline is shared reference data and belongs to no workspace. Rejected facts are not searched.
    static IEnumerable<SearchHit> TimelineHits(IReadOnlyList<ContentTimelineEntry> entries) =>
        entries.Where(entry => entry.Status != ContentFactStatus.Rejected && !string.IsNullOrWhiteSpace(entry.Assertion))
            .Select(entry => new SearchHit($"timeline:{entry.Id.Value}", entry.Assertion, null, [], 0, entry.IsFixture));

    static IEnumerable<SearchHit> WatchlistHits(IReadOnlyList<WatchlistEntry> entries, Dictionary<int, string> itemNames, bool isDemo) =>
        entries.Select(entry =>
        {
            var (name, isPlaceholder) = ItemName(entry.ItemId, itemNames);
            return new SearchHit(
                $"watchlist:{entry.Id.Value}", name, entry.MarketKey.Value, [], 0, isDemo || isPlaceholder, ItemId: entry.ItemId);
        });

    static SearchHit Hit(string key, string name, string? context, IEnumerable<string> characterNames, bool isSample)
    {
        var names = characterNames.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        return new(key, name, context, [.. names.Take(MaximumCharactersPerHit)], names.Length, isSample);
    }
}

/// <summary>
/// The matches of one category. <c>Total</c> counts every match; <c>Hits</c> holds at most the cap.
/// </summary>
public record SearchGroup(string Category, IEnumerable<SearchHit> Hits, int Total);

/// <summary>
/// One match. <c>Context</c> is data as stored (profession, zone, market scope), never translated. <c>Characters</c> are
/// the workspace's characters that hold, know or track the entity, capped; <c>CharacterCount</c> counts all of them.
/// <c>Quantity</c> is the observed held quantity of an item across all locations, a lower bound while any section is unobserved.
/// </summary>
public record SearchHit(
    string Key,
    string Name,
    string? Context,
    IEnumerable<string> Characters,
    int CharacterCount,
    bool IsSample,
    int? ItemId = null,
    long? Quantity = null,
    string? NoteOwner = null,
    DateTimeOffset? NoteAt = null);
