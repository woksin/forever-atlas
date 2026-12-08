using System.Collections.Frozen;
using System.Text.Json.Serialization;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Accounts.Import;

/// <summary>
/// The world buffs one source saw on a character at <paramref name="ObservedAt"/>. It is a past snapshot, never a live state:
/// nothing here says whether the buff still exists, or how its duration behaves while the character is offline.
/// </summary>
/// <param name="Version">Section version.</param>
/// <param name="Completeness">Complete means every aura slot was readable; it covers only the documented spell list.</param>
/// <param name="ObservedAt">When the source read the buffs.</param>
/// <param name="Buffs">Recognised buffs with the remaining duration the source recorded.</param>
/// <param name="Source">Original source. Honoured only in a workspace snapshot; otherwise the export's own source applies.</param>
public record ExportedWorldBuffs(
    int Version,
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedWorldBuff> Buffs,
    SourceName? Source = null)
{
    public const int CurrentVersion = 1;
    public const int MaximumBuffs = 40;

    public bool IsValid() => Version == CurrentVersion && Completeness != SectionCompleteness.Unknown &&
        ObservedAt > DateTimeOffset.UnixEpoch && Buffs is not null && Source is null or { Value.Length: > 0 and <= 64 } &&
        Buffs.Take(MaximumBuffs + 1).Count() <= MaximumBuffs && Buffs.All(buff => buff is not null && buff.IsValid());
}

/// <summary>
/// One buff as recorded. <paramref name="SpellId"/> is null when the source stored only a name.
/// </summary>
/// <param name="SpellId">Spell id, when the source stored one.</param>
/// <param name="Kind">One of <see cref="KnownWorldBuffs.Kinds"/>.</param>
/// <param name="Name">English name from the documented list, else the name the source stored.</param>
/// <param name="RemainingSeconds">Remaining duration the source recorded at the observation.</param>
public record ObservedWorldBuff(int? SpellId, string Kind, string? Name, int RemainingSeconds)
{
    public const int MaximumRemainingSeconds = 7 * 24 * 60 * 60;

    internal bool IsValid() => SpellId is null or > 0 && KnownWorldBuffs.Kinds.Contains(Kind) &&
        Name is null or { Length: > 0 and <= 96 } && RemainingSeconds is > 0 and <= MaximumRemainingSeconds;
}

/// <summary>
/// World buff timer events an addon recorded for a realm and faction, such as a buff drop. Account-wide, not per character.
/// </summary>
/// <param name="Events">Recorded events.</param>
public record ExportedWorldBuffTimers(IEnumerable<ObservedWorldBuffTimer> Events)
{
    public const int MaximumEvents = 500;

    public bool IsValid() => Events is not null && Events.Take(MaximumEvents + 1).Count() <= MaximumEvents &&
        Events.All(timer => timer is not null && timer.IsValid());
}

/// <summary>
/// One recorded event. The source's clock set <paramref name="OccurredAt"/>; other players may have relayed it to the source.
/// </summary>
/// <param name="RecordId">Stable key within the source; a repeated import does not add the event again.</param>
/// <param name="Buff">One of <see cref="KnownWorldBuffs.Kinds"/>.</param>
/// <param name="Event">One of <see cref="KnownWorldBuffs.TimerEvents"/>.</param>
/// <param name="OccurredAt">Time the source stored for the event.</param>
/// <param name="Realm">The source's realm key. It may be a ruleset name rather than a realm.</param>
/// <param name="Faction">The source's faction key.</param>
/// <param name="LayerId">The source's layer key, when it stored the event per layer.</param>
/// <param name="Spot">The source's numbered spawn, for events tied to one.</param>
/// <param name="Source">Original source. Honoured only in a workspace snapshot; otherwise the export's own source applies.</param>
public record ObservedWorldBuffTimer(
    string RecordId,
    string Buff,
    string Event,
    DateTimeOffset OccurredAt,
    string? Realm = null,
    string? Faction = null,
    long? LayerId = null,
    int? Spot = null,
    SourceName? Source = null)
{
    internal bool IsValid() => !string.IsNullOrWhiteSpace(RecordId) && RecordId.Length <= 128 &&
        KnownWorldBuffs.Kinds.Contains(Buff) && KnownWorldBuffs.TimerEvents.Contains(Event) && OccurredAt > DateTimeOffset.UnixEpoch &&
        Realm is null or { Length: > 0 and <= 96 } && Faction is null or { Length: > 0 and <= 32 } &&
        LayerId is null or > 0 && Spot is null or > 0 && Source is null or { Value.Length: > 0 and <= 64 };
}

/// <summary>
/// The Classic Era world buffs Forever Atlas recognises. The spell ids are Classic Era ids; whether Forever has these buffs, or uses these ids, is unverified.
/// </summary>
public static class KnownWorldBuffs
{
    public const string Rend = "rend";
    public const string Dragonslayer = "dragonslayer";
    public const string Onyxia = "onyxia";
    public const string Nefarian = "nefarian";
    public const string Zandalar = "zandalar";
    public const string Songflower = "songflower";
    public const string Darkmoon = "darkmoon";
    public const string DireMaul = "dire-maul";

    /// <summary>Onyxia and Nefarian give the same aura, so a character buff is <see cref="Dragonslayer"/>; only timer events tell them apart.</summary>
    public static readonly FrozenSet<string> Kinds =
        new[] { Rend, Dragonslayer, Onyxia, Nefarian, Zandalar, Songflower, Darkmoon, DireMaul }.ToFrozenSet(StringComparer.Ordinal);

    public static readonly FrozenSet<string> TimerEvents =
        new[] { "drop", "npc-killed", "yell", "picked", "hand-in" }.ToFrozenSet(StringComparer.Ordinal);

    static readonly FrozenDictionary<int, (string Kind, string Name)> _spells = new Dictionary<int, (string, string)>
    {
        [16609] = (Rend, "Warchief's Blessing"),
        [355366] = (Rend, "Warchief's Blessing"),
        [22888] = (Dragonslayer, "Rallying Cry of the Dragonslayer"),
        [355363] = (Dragonslayer, "Rallying Cry of the Dragonslayer"),
        [24425] = (Zandalar, "Spirit of Zandalar"),
        [355365] = (Zandalar, "Spirit of Zandalar"),
        [15366] = (Songflower, "Songflower Serenade"),
        [22817] = (DireMaul, "Fengus' Ferocity"),
        [22818] = (DireMaul, "Mol'dar's Moxie"),
        [22820] = (DireMaul, "Slip'kik's Savvy"),
        [23735] = (Darkmoon, "Sayge's Dark Fortune of Strength"),
        [23736] = (Darkmoon, "Sayge's Dark Fortune of Agility"),
        [23737] = (Darkmoon, "Sayge's Dark Fortune of Stamina"),
        [23738] = (Darkmoon, "Sayge's Dark Fortune of Spirit"),
        [23766] = (Darkmoon, "Sayge's Dark Fortune of Intelligence"),
        [23767] = (Darkmoon, "Sayge's Dark Fortune of Armor"),
        [23768] = (Darkmoon, "Sayge's Dark Fortune of Damage"),
        [23769] = (Darkmoon, "Sayge's Dark Fortune of Resistance")
    }.ToFrozenDictionary();

    /// <summary>
    /// Describes a buff by its spell id.
    /// </summary>
    /// <param name="spellId">Spell id to look up.</param>
    /// <param name="remainingSeconds">Remaining duration the source recorded.</param>
    /// <returns>The buff, or null when the id is not in the documented list.</returns>
    public static ObservedWorldBuff? ForSpell(int spellId, int remainingSeconds) =>
        _spells.TryGetValue(spellId, out var spell) ? new(spellId, spell.Kind, spell.Name, remainingSeconds) : null;
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("world-buffs-observed")]
public record WorldBuffsObserved(
    WorkspaceId WorkspaceId,
    AccountAlias AccountAlias,
    ImportBatchId ImportBatchId,
    SourceName Source,
    SectionCompleteness Completeness,
    DateTimeOffset ObservedAt,
    IEnumerable<ObservedWorldBuff> Buffs);

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("world-buff-timers-observed")]
public record WorldBuffTimersObserved(
    WorkspaceId WorkspaceId,
    AccountAlias AccountAlias,
    ImportBatchId ImportBatchId,
    IEnumerable<ObservedWorldBuffTimer> Events);
