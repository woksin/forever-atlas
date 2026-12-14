using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Farming.Places.Listing;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Watchlist.History;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Progression.EncounterPrep.History;
using ForeverAtlas.Progression.EncounterPrep.Listing;
using ForeverAtlas.Settings.SetupVault.Listing;
using ForeverAtlas.Workspaces.Workspace.Erasure.Barrier;
using WorkspaceEntry = ForeverAtlas.Workspaces.Workspace.Listing.Workspace;

namespace ForeverAtlas.Workspaces.Search.Finding;

/// <summary>Allowlist of authored text for the local owner search. Read from the same workspace as the owning screens.</summary>
internal sealed class TypedTextSearch(WorkspaceEntry workspace, IReadModels models)
{
    internal async Task<(string Kind, SearchHit Hit)[]> Find(string term, RetiredSources retired)
    {
        if (await retired.IsRetired(workspace.Id)) return [];

        var roster = await models.Current<CharacterDirectoryEntry>(row => row.WorkspaceId == workspace.Id);
        var names = roster.ToDictionary(row => row.Id, row => row.Name.Value);
        var active = roster.Where(row => row.RetiredAt is null).Select(row => row.Id).ToHashSet();
        var goals = (await models.Current<GoalTree>(tree => tree.Id == workspace.Id && !tree.IsDeleted)).SelectMany(tree => tree.Goals).ToArray();
        var candidates = (await JournalNotes()).Concat(await GoalTitles(goals, names))
            .Concat(await ReminderTitles(names, active)).Concat(await PlaceNotes(goals)).Concat(await WantedNotes(names));
        if (!workspace.IsDemo)
            candidates = candidates.Concat(await EncounterNotes()).Concat(await VaultTitles());

        if (await retired.IsRetired(workspace.Id)) return [];
        var hits = new List<(string Kind, SearchHit Hit)>();
        foreach (var candidate in candidates)
        {
            if (TypedTextMatch.Find(candidate, term, workspace.IsDemo) is { } hit)
                hits.Add((candidate.Kind, hit));
        }
        return [.. hits];
    }

    async Task<IEnumerable<TypedText>> JournalNotes() =>
        (await models.Current<JournalNoteBook>(book => book.Id == workspace.Id)).SelectMany(book => book.Notes)
            .Select(note => new TypedText("noteJournal", $"journal:{note.CharacterId.Value}:{note.Id.Value}",
                note.Details.Activity?.Value ?? "", note.Details.Text.Value, TitleOnly: true));

    async Task<IEnumerable<TypedText>> GoalTitles(AccountGoal[] goals, IReadOnlyDictionary<CharacterId, string> names)
    {
        var gold = await models.Current<GoldGoalBook>(book => book.Id == workspace.Id && !book.IsDeleted);
        return goals.Select(goal => new TypedText("noteGoal", $"goal:account:{goal.Id.Value}", goal.Name,
                Owner: string.Join(", ", goal.Owners.Where(names.ContainsKey).Take(WorkspaceSearch.MaximumCharactersPerHit).Select(owner => names[owner])),
                At: goal.LastEditedAt ?? goal.DefinedAt))
            .Concat(gold.SelectMany(book => book.Goals).Select(goal => new TypedText("noteGoal", $"goal:gold:{goal.Id.Value}", goal.Name,
                Owner: goal.CharacterId is { } character ? names.GetValueOrDefault(character) : null, At: goal.SetAt)));
    }

    async Task<IEnumerable<TypedText>> ReminderTitles(IReadOnlyDictionary<CharacterId, string> names, HashSet<CharacterId> active) =>
        (await models.Current<Reminder>(reminder => reminder.WorkspaceId == workspace.Id && reminder.CompletedAt == null))
            .Where(reminder => reminder.CharacterId is null || active.Contains(reminder.CharacterId))
            .Select(reminder => new TypedText("noteReminder", $"reminder:{reminder.Id.Value}", reminder.Text,
                Owner: reminder.CharacterId is { } character ? names.GetValueOrDefault(character) : null, At: reminder.CreatedAt));

    async Task<IEnumerable<TypedText>> PlaceNotes(AccountGoal[] goals)
    {
        var goalNames = goals.ToDictionary(goal => goal.Id.Value, goal => goal.Name);
        return (await models.Current<PlaceNoteBook>(book => book.Id == workspace.Id)).SelectMany(book => book.Notes)
            .Select(note => new TypedText("notePlace", $"place:{note.Id.Value}", note.Details.Zone.Value, note.Details.Note.Value,
                note.Details.Attachment?.GoalId is { } goal ? goalNames.GetValueOrDefault(goal) : null, note.SavedAt));
    }

    async Task<IEnumerable<TypedText>> WantedNotes(IReadOnlyDictionary<CharacterId, string> names)
    {
        var lists = await models.Current<WantedList>(list => list.Id == workspace.Id);
        var items = lists.SelectMany(list => list.Items).Where(item => !string.IsNullOrWhiteSpace(item.Note)).ToArray();
        if (items.Length == 0) return [];

        var itemNames = await WorkspaceSearch.ItemNames(workspace.Id, models);
        var history = await models.Current<WantedItemHistory>(log => log.Id == workspace.Id);
        var changes = history.SelectMany(log => log.Entries).Where(entry => !entry.Undone).ToLookup(entry => (entry.OwnerId, entry.ItemId));
        return items.Select(item =>
        {
            var title = WorkspaceSearch.ItemName(item.ItemId, itemNames).Name;
            var latest = changes[(item.OwnerId, item.ItemId)].LastOrDefault();
            return new TypedText("noteWanted", $"wanted:{item.OwnerId.Value}:{item.ItemId}", title, item.Note,
                names.GetValueOrDefault(item.OwnerId), latest is { Kind: not WantedItemChangeKind.Removed } ? latest.At : null);
        });
    }

    async Task<IEnumerable<TypedText>> EncounterNotes()
    {
        var books = await models.Current<EncounterPrepBook>(book => book.Id == workspace.Id);
        var history = await models.Current<EncounterPrepHistory>(log => log.Id == workspace.Id);
        var changes = history.SelectMany(log => log.Entries).Where(entry => !entry.Undone).ToLookup(entry => entry.Key.Identity());
        return books.SelectMany(book => book.Entries).Select(note =>
        {
            var latest = changes[note.Key.Identity()].LastOrDefault();
            return new TypedText("noteEncounter", $"encounter:{note.Key.Id()}", $"{note.Key.Boss} · {note.Key.Instance} · {note.Key.Build}", note.Text,
                At: latest is not null && latest.After == note ? latest.At : null);
        });
    }

    async Task<IEnumerable<TypedText>> VaultTitles() =>
        (await models.Current<AddonSetupVault>(book => book.Id == workspace.Id)).SelectMany(book => book.Entries)
            .Select(entry => new TypedText("noteVault", $"setup-vault:{entry.Id}", entry.Details.Name,
                string.Join(' ', entry.Details.Addon, entry.Details.ClassTag, entry.Details.RoleTag, entry.Details.Notes), TitleOnly: true));
}
