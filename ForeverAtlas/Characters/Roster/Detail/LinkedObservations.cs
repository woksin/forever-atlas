using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Characters.Roster.Detail;

/// <summary>Read-time views of confirmed aliases. Never used to seed a write or a workspace backup.</summary>
internal static class LinkedObservations
{
    internal static IObservable<IEnumerable<CharacterDetail>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<CharacterDetail>(row => row.WorkspaceId == workspace).Select(rows => (IEnumerable<CharacterDetail>)Active(rows));

    internal static async Task<CharacterDetail[]> Current(WorkspaceId workspace, IReadModels models) =>
        Active(await models.Current<CharacterDetail>(row => row.WorkspaceId == workspace));

    internal static CharacterDetail[] Active(IEnumerable<CharacterDetail> rows)
    {
        var characters = rows.ToArray();
        var aliases = characters.Where(row => row.LinkedInto is not null).ToLookup(row => row.LinkedInto);
        return [.. characters.Where(row => row.RetiredAt is null).Select(row => Combine(row, aliases[row.Id]))];
    }

    internal static CharacterId[] Members(CharacterId id, IEnumerable<CharacterDetail> rows) =>
        [id, .. rows.Where(row => row.LinkedInto == id).Select(row => row.Id).OrderBy(alias => alias.Value)];

    internal static async Task<CharacterId[]> Members(CharacterId id, IReadModels models)
    {
        var character = await models.GetInstanceById<CharacterDetail>(id.Value);
        if (character is null) return [id];
        var workspace = character.WorkspaceId;
        return Members(id, await models.Current<CharacterDetail>(row => row.WorkspaceId == workspace && row.LinkedInto == id));
    }

    internal static IObservable<IEnumerable<T>> ObserveFor<T>(CharacterId id, IReadModels models,
        Func<CharacterId[], IObservable<IEnumerable<T>>> observe, Func<T, CharacterId> owner,
        Func<T[], T?> combine) where T : class =>
        models.Observe<CharacterDetail>(row => row.LinkedInto == id)
            .Select(rows => Members(id, rows))
            .DistinctUntilChanged(ids => string.Join(",", ids.Select(member => member.Value)))
            .Select(ids => observe(ids).Select(rows => combine(rows.OrderBy(row => owner(row) == id ? 0 : 1)
                .ThenBy(row => owner(row).Value).ToArray()) is { } result ? (IEnumerable<T>)[result] : []))
            .Switch();

    internal static IObservable<IEnumerable<T>> ObserveInWorkspace<T>(WorkspaceId workspace, IReadModels models,
        IObservable<IEnumerable<T>> observations, Func<T, CharacterId> owner, Func<CharacterId, T[], T?> combine) where T : class =>
        models.Observe<CharacterDetail>(row => row.WorkspaceId == workspace)
            .CombineLatest(observations, (roster, rows) => ForActive(roster, rows, owner, combine));

    internal static IEnumerable<T> ForActive<T>(IEnumerable<CharacterDetail> roster, IEnumerable<T> rows,
        Func<T, CharacterId> owner, Func<CharacterId, T[], T?> combine) where T : class
    {
        var byOwner = rows.ToLookup(owner);
        var characters = roster.ToArray();
        var aliases = characters.Where(row => row.LinkedInto != null).ToLookup(row => row.LinkedInto!);
        foreach (var character in characters.Where(row => row.RetiredAt is null))
        {
            T[] members = [.. byOwner[character.Id], .. aliases[character.Id].OrderBy(row => row.Id.Value).SelectMany(row => byOwner[row.Id])];
            if (combine(character.Id, members) is { } view) yield return view;
        }
    }

    internal static CharacterDetail Combine(CharacterDetail kept, IEnumerable<CharacterDetail> aliases)
    {
        var members = new[] { kept }.Concat(aliases.OrderBy(row => row.Id.Value)).ToArray();
        if (members.Length == 1) return kept;

        var newest = members.OrderByDescending(row => row.LastObservedAt).ToArray();
        var sources = kept.CandidateSources();
        var candidates = members.Select(row => row.CandidateSources()).ToArray();
        sources = sources with
        {
            Gold = Candidates(candidates.SelectMany(row => row.Gold), row => row.Source, row => row.ObservedAt),
            Professions = Candidates(candidates.SelectMany(row => row.Professions), row => row.Source, row => row.ObservedAt),
            Bags = Candidates(candidates.SelectMany(row => row.Bags), row => row.Source, row => row.ObservedAt),
            Bank = Candidates(candidates.SelectMany(row => row.Bank), row => row.Source, row => row.ObservedAt)
        };
        return (kept with
        {
            FirstObservedAt = members.Min(row => row.FirstObservedAt),
            LastObservedAt = newest[0].LastObservedAt,
            Level = newest.FirstOrDefault(row => row.Level is not null)?.Level,
            Batches = members.SelectMany(row => row.Batches).Distinct().ToArray(),
            Equipment = Latest(members.Select(row => row.Equipment), row => row.ObservedAt),
            Mail = Latest(members.Select(row => row.Mail), row => row.ObservedAt),
            Auctions = Latest(members.Select(row => row.Auctions), row => row.ObservedAt),
            CurrencyBalances = Latest(members.Select(row => row.ObservedBalances()), row => row.ObservedAt),
            Mounts = Latest(members.Select(row => row.Mounts), row => row.ObservedAt),
            Companions = Latest(members.Select(row => row.Companions), row => row.ObservedAt),
            Titles = Latest(members.Select(row => row.Titles), row => row.ObservedAt),
            Toys = Latest(members.Select(row => row.Toys), row => row.ObservedAt),
            ClientBuild = Latest(members.Select(row => row.ClientBuild), row => row.ObservedAt),
            HunterPets = Merge(members.Select(row => row.HunterPets), (row, prior) => row.Merge(prior)),
            RepairQuote = Latest(members.Select(row => row.RepairQuote), row => row.ObservedAt),
            ProfessionSkillLines = Latest(members.Select(row => row.ProfessionSkillLines), row => row.ObservedAt),
            RepeatableQuests = Latest(members.Select(row => row.RepeatableQuests), row => row.ObservedAt),
            QuestItemNeeds = Latest(members.Select(row => row.QuestItemNeeds), row => row.ObservedAt),
            QuestRewardOffers = Merge(members.Select(row => row.QuestRewardOffers), (row, prior) => row.Merge(prior)),
            GatheringNodes = Merge(members.Select(row => row.GatheringNodes), (row, prior) => row.Merge(prior)),
            RareSightings = Merge(members.Select(row => row.RareSightings), (row, prior) => row.Merge(prior)),
            DisenchantYields = Merge(members.Select(row => row.DisenchantYields), (row, prior) => row.Merge(prior)),
            InstanceRecaps = Merge(members.Select(row => row.InstanceRecaps), (row, prior) => row.Merge(prior))
        }).WithSources(sources);
    }

    internal static T? Latest<T>(IEnumerable<T?> rows, Func<T, DateTimeOffset?> at) where T : class =>
        rows.OfType<T>().OrderByDescending(at).FirstOrDefault();

    static T[] Candidates<T>(IEnumerable<T> rows, Func<T, string?> source, Func<T, DateTimeOffset?> at) =>
        [.. rows.OrderByDescending(at).DistinctBy(source)];

    static T? Merge<T>(IEnumerable<T?> rows, Func<T, T, T> merge) where T : class =>
        rows.OfType<T>().Reverse().Aggregate((T?)null, (prior, row) => prior is null ? row : merge(row, prior));
}
