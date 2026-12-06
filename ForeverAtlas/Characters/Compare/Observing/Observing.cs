using System.Globalization;
using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Lockouts.Observing;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Characters.Talents.Observing;
using ForeverAtlas.Exporting;
using ForeverAtlas.Ledger.GoldHistory;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Characters.Compare.Observing;

public record ComparisonCoin(string? Copper, DateTimeOffset? ObservedAt, SectionCompleteness Completeness, string? Source, bool FromHistory);

public record ComparisonSkill(string Key, string Name, string? Header, int Rank, int? Cap);

public record ComparisonSkills(ComparisonSkill[] Lines, DateTimeOffset? ObservedAt, SectionCompleteness Completeness);

public record ComparisonTalent(int Tab, int Index, string Name, int Rank, int MaxRank);

public record ComparisonTalents(ComparisonTalent[] Lines, DateTimeOffset? ObservedAt, SectionCompleteness Completeness);

public record ComparisonLockouts(ObservedLockout[] Instances, DateTimeOffset? ObservedAt, SectionCompleteness Completeness);

public record ComparisonCooldown(Guid Id, string Label, DateTimeOffset RecordedAt, DateTimeOffset? ReadyAt, TimerStatus Status, bool IsObserved);

/// <summary>Read-time comparison of selected active characters. Nothing in this view is persisted.</summary>
[ReadModel]
public record CharacterComparison(
    CharacterId Id,
    WorkspaceId WorkspaceId,
    string Name,
    string? Class,
    string Region,
    string Ruleset,
    bool IsDemo,
    int? Level,
    DateTimeOffset? LevelObservedAt,
    DateTimeOffset LastObservedAt,
    CharacterRole[] Roles,
    ComparisonCoin? Gold,
    EquipmentSection? Equipment,
    ComparisonSkills? Professions,
    ComparisonSkills? WeaponSkills,
    ComparisonTalents? Talents,
    ComparisonCooldown[] Cooldowns,
    ComparisonLockouts? Lockouts)
{
    [NotAnExport("Reads only the selected active characters for the workspace comparison screen.")]
    public static ISubject<IEnumerable<CharacterComparison>> ComparisonForCharacters(
        WorkspaceId workspaceId, string characterIds, IReadModels models, TimeProvider clock)
    {
        var ids = ComparisonSelection.Parse(characterIds);
        if (ids.Length == 0) return Observable.Return(Enumerable.Empty<CharacterComparison>()).AsLiveQuery();

        return Observable.CombineLatest(
                ComparisonSelection.Observe(workspaceId, ids, models),
                models.Observe<CharacterCoinLog>(row => row.WorkspaceId == workspaceId),
                models.Observe<CharacterObservedLockouts>(row => row.WorkspaceId == workspaceId),
                AgendaTimer.TimersInWorkspace(workspaceId, models, clock),
                Compose)
            .AsLiveQuery();
    }

    static IEnumerable<CharacterComparison> Compose(ComparisonSelection selection, IEnumerable<CharacterCoinLog> coins,
        IEnumerable<CharacterObservedLockouts> lockouts, IEnumerable<AgendaTimer> timers)
    {
        var coinsById = coins.ToLookup(row => row.Id);
        var lockoutsById = lockouts.ToLookup(row => row.Id);
        var cooldownsById = timers.Where(timer => timer.Kind == TimerKind.ProfessionCooldown).ToLookup(timer => timer.CharacterId);
        return selection.Characters.Select(group => ComparisonEvidence.ForCharacter(group,
            group.Members.SelectMany(member => coinsById[member.Id]),
            group.Members.SelectMany(member => lockoutsById[member.Id]),
            selection.Talents, cooldownsById[group.Character.Id])).ToArray();
    }
}

internal record ComparisonCharacter(CharacterDetail Character, CharacterDetail[] Aliases)
{
    internal IEnumerable<CharacterDetail> Members => Aliases.Prepend(Character);
}

internal record ComparisonSelection(ComparisonCharacter[] Characters, CharacterTalents[] Talents)
{
    internal static CharacterId[] Parse(string? value)
    {
        // Four hyphenated GUIDs at most. Reject duplicates and malformed input before opening any observations.
        if (value is null or { Length: > 147 }) return [];
        var parts = value.Split(',');
        if (parts.Length is < 2 or > 4) return [];
        var ids = parts.Select(part => Guid.TryParseExact(part, "D", out var id) ? id : Guid.Empty).ToArray();
        return ids.Contains(Guid.Empty) || ids.Distinct().Count() != ids.Length ? [] : ids.Select(id => new CharacterId(id)).ToArray();
    }

    internal static IObservable<ComparisonSelection> Observe(WorkspaceId workspaceId, CharacterId[] selected, IReadModels models) =>
        models.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId &&
                (selected.Contains(row.Id) || (row.LinkedInto != null && selected.Contains(row.LinkedInto))))
            .Select(rows => Scope(rows, selected))
            .Select(characters => characters.Length != selected.Length
                ? Observable.Return(new ComparisonSelection([], []))
                : ReadTalents(characters, models))
            .Switch();

    static ComparisonCharacter[] Scope(IEnumerable<CharacterDetail> rows, CharacterId[] selected)
    {
        var members = rows.ToArray();
        var active = members.Where(row => row.RetiredAt is null && row.LinkedInto is null).ToDictionary(row => row.Id);
        var aliases = members.ToLookup(row => row.LinkedInto);
        return [.. selected.Where(active.ContainsKey).Select(id => new ComparisonCharacter(active[id],
            [.. aliases[id].Where(alias => alias.IsDemo == active[id].IsDemo).OrderBy(alias => alias.Id.Value)]))];
    }

    static IObservable<ComparisonSelection> ReadTalents(ComparisonCharacter[] characters, IReadModels models)
    {
        // Talent snapshots have no WorkspaceId. Only observe ids already resolved to this workspace's active rows and confirmed aliases.
        var ids = characters.SelectMany(group => group.Members).Select(member => member.Id).ToArray();
        return models.Observe<CharacterTalents>(row => ids.Contains(row.Id))
            .Select(talents => new ComparisonSelection(characters, talents.ToArray()));
    }
}

static class ComparisonEvidence
{
    internal static CharacterComparison ForCharacter(ComparisonCharacter group, IEnumerable<CharacterCoinLog> coins,
        IEnumerable<CharacterObservedLockouts> lockouts, IEnumerable<CharacterTalents> talents, IEnumerable<AgendaTimer> cooldowns)
    {
        var character = LinkedObservations.Combine(group.Character, group.Aliases);
        var level = group.Members.Where(member => member.Level.HasValue).OrderByDescending(member => member.LastObservedAt).FirstOrDefault();
        var weapons = LinkedObservations.Latest(group.Members.Select(member => member.WeaponSkillLines), row => row.ObservedAt);
        var talent = LinkedObservations.Latest(group.Members.Join(talents, member => member.Id, row => row.Id, (_, row) => row), row => row.ObservedAt);
        var locked = LinkedObservations.Latest(lockouts, row => row.ObservedAt);
        return new(character.Id, character.WorkspaceId, character.Name.Value, character.Class, character.Region.Value, character.Ruleset.Value,
            character.IsDemo, level?.Level, level?.LastObservedAt, character.LastObservedAt, character.Roles ?? [], Gold(character.Currency, coins),
            character.Equipment, Professions(character),
            weapons is null ? null : new([.. weapons.Lines.Select(line => new ComparisonSkill(line.Name, line.Name, line.Header, line.Rank, line.MaxRank))],
                weapons.ObservedAt, weapons.Completeness),
            talent is null ? null : new([.. talent.Tabs.SelectMany(tab => tab.Talents.Select(line => new ComparisonTalent(tab.Index, line.Index, line.Name, line.Rank, line.MaxRank)))],
                talent.ObservedAt, talent.Completeness),
            [.. cooldowns.OrderBy(row => row.Label, StringComparer.Ordinal).ThenBy(row => row.Id.Value)
                .Select(row => new ComparisonCooldown(row.Id.Value, row.Label, row.RecordedAt, row.EffectiveReadyAt, row.Status, row.Source == TimerSource.Observed))],
            locked is null ? null : new(locked.Instances.ToArray(), locked.ObservedAt, locked.Completeness));
    }

    static ComparisonCoin? Gold(CurrencySnapshot? current, IEnumerable<CharacterCoinLog> coins)
    {
        if (current is { Completeness: not SectionCompleteness.Unknown, Copper: { Value: >= 0 } balance })
            return new(balance.Value.ToString(CultureInfo.InvariantCulture), current.ObservedAt, current.Completeness, current.Source, false);
        var lastKnown = coins.SelectMany(row => row.Observations).Where(point => point.Copper.HasValue)
            .OrderByDescending(point => point.At).ThenByDescending(point => point.Completeness).FirstOrDefault();
        if (lastKnown?.Copper is { } copper)
            return new(copper.ToString(CultureInfo.InvariantCulture), lastKnown.At, lastKnown.Completeness, null, true);
        return current is null ? null : new(null, current.ObservedAt, current.Completeness, current.Source, false);
    }

    static ComparisonSkills? Professions(CharacterDetail character) => character.ProfessionSkillLines is { } lines
        ? new([.. lines.Lines.Select(line => new ComparisonSkill(line.Key, line.Name, line.Header, line.Skill, line.MaxSkill))],
            lines.ObservedAt, lines.Completeness)
        : character.Professions is { } skills
            ? new([.. skills.Skills.Select(line => new ComparisonSkill(ProfessionKeys.ForRecipeCatalog(line.ProfessionKey), line.ProfessionKey, null, line.Skill, line.MaxSkill))],
                skills.ObservedAt, skills.Completeness)
            : null;
}
