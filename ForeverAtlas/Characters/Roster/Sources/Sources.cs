using System.Reactive.Linq;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;

namespace ForeverAtlas.Characters.Roster.Sources;

/// <summary>
/// Pins the source one section of a character follows, or clears the pin when no source is given (ADR 0151).
/// </summary>
[Command]
public record PinSectionSource(CharacterId CharacterId, SourcedSection Section, SourceName? Source)
{
    public Result<SectionSourcePreferenceSet, ValidationResult> Handle(CharacterDetail? character)
    {
        if (character is null) return ValidationResult.Error("Select a character.", [nameof(CharacterId)]);
        var source = Source?.Value;

        // Only a source that holds a value can be followed, so pinning never turns a known section into an unknown one.
        var isObserved = SectionSourceComparison.For(character)
            .Any(row => row.Section == Section && row.Candidates.Any(candidate => candidate.Source == source));
        if (source is not null && !isObserved)
            return ValidationResult.Error("Choose a source that has observed this section of the character.", [nameof(Source)]);
        return new SectionSourcePreferenceSet(Section, source) { Before = new(character.CandidateSources().Pinned(Section)) };
    }
}

public class PinSectionSourceValidator : CommandValidator<PinSectionSource>
{
    public const int MaximumSourceLength = 100;

    /// <summary>
    /// Whether a text can name a pinned source. One rule for the live command and for workspace import, so every pin
    /// the command records can be exported and imported again. A name is compared as recorded, never trimmed.
    /// </summary>
    /// <param name="source">The source name.</param>
    /// <returns>True when the name is not blank, not over-long and holds no control characters.</returns>
    public static bool IsSourceName(string? source) =>
        !string.IsNullOrWhiteSpace(source) && source.Length <= MaximumSourceLength && !source.Any(char.IsControl);

    public PinSectionSourceValidator()
    {
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.Section).IsInEnum();

        // No source clears the pin; that is valid for the live command only.
        RuleFor<SourceName?>(command => command.Source).Must(source => source is null || IsSourceName(source.Value))
            .WithMessage("Choose a source by its name.");
    }
}

/// <summary>
/// One section of a character as each source last observed it, for the sections where sources overlap. Computed on
/// read from the character; nothing is stored. A source that observed nothing usable is not listed: unknown is not a value.
/// </summary>
/// <param name="Section">The section.</param>
/// <param name="PinnedSource">The source the player pinned; null when the newest observation is followed.</param>
/// <param name="Disagrees">Whether the listed sources hold different values.</param>
/// <param name="Candidates">The sources, the one in use first.</param>
[ReadModel]
public record SectionSourceComparison(SourcedSection Section, string? PinnedSource, bool Disagrees, SectionSourceCandidate[] Candidates)
{
    /// <summary>
    /// The sections of a character that more than one named source has observed, or that have a pin to clear.
    /// </summary>
    /// <param name="characterId">The character.</param>
    /// <param name="rm">The read models.</param>
    /// <returns>The overlapping sections; empty when every section has one source.</returns>
    public static ISubject<IEnumerable<SectionSourceComparison>> SourcesForCharacter(CharacterId characterId, IReadModels rm) =>
        rm.Observe<CharacterDetail>(character => character.Id == characterId)
            .Select(characters => characters.FirstOrDefault() is { } character ? For(character) : [])
            .AsLiveQuery();

    internal static IEnumerable<SectionSourceComparison> For(CharacterDetail character)
    {
        var sources = character.CandidateSources();
        SectionSourceComparison?[] rows =
        [
            Compare(SourcedSection.Gold, sources, sources.EffectiveGold,
                sources.Gold.Where(CharacterSectionSources.IsUsable).Select(gold => (
                    (object)gold, new SectionSourceCandidate(gold.Source!, gold.ObservedAt, gold.Completeness, Copper: gold.Copper!.Value), $"{gold.Copper!.Value}"))),
            Compare(SourcedSection.Professions, sources, sources.EffectiveProfessions,
                sources.Professions.Where(CharacterSectionSources.IsUsable).Select(section => (
                    (object)section,
                    new SectionSourceCandidate(section.Source!, section.ObservedAt, section.Completeness,
                        Professions: [.. section.Skills.OrderBy(skill => skill.ProfessionKey, StringComparer.Ordinal)
                            .Select(skill => new SectionSourceProfession(skill.ProfessionKey, skill.Skill, skill.MaxSkill))]),
                    string.Join('|', section.Skills.OrderBy(skill => skill.ProfessionKey, StringComparer.Ordinal).Select(skill => $"{skill.ProfessionKey}:{skill.Skill}"))))),
            Compare(SourcedSection.Bags, sources, sources.EffectiveBags, sources.Bags.Where(CharacterSectionSources.IsUsable).Select(Inventory)),
            Compare(SourcedSection.Bank, sources, sources.EffectiveBank, sources.Bank.Where(CharacterSectionSources.IsUsable).Select(Inventory))
        ];
        return rows.OfType<SectionSourceComparison>();
    }

    static (object Section, SectionSourceCandidate Candidate, string Value) Inventory(InventorySection section)
    {
        var items = section.Items!.GroupBy(item => item.ItemId).OrderBy(item => item.Key)
            .Select(item => (ItemId: item.Key, Quantity: item.Sum(stack => (long)stack.Quantity))).ToArray();
        return (section,
            new SectionSourceCandidate(section.Source!, section.ObservedAt, section.Completeness, DistinctItems: items.Length, ItemQuantity: items.Sum(item => item.Quantity)),
            string.Join('|', items.Select(item => $"{item.ItemId}:{item.Quantity}")));
    }

    // Observations without a source name the command accepts cannot be pinned, so they are compared only when a named source is beside them.
    static SectionSourceComparison? Compare(SourcedSection section, CharacterSectionSources sources, object? inUse,
        IEnumerable<(object Section, SectionSourceCandidate Candidate, string Value)> usable)
    {
        var pinned = sources.Pinned(section);
        var named = usable.Where(row => PinSectionSourceValidator.IsSourceName(row.Candidate.Source)).ToArray();
        if (named.Length < 2 && pinned is null) return null;
        var candidates = named
            .Select(row => row.Candidate with { IsInUse = ReferenceEquals(row.Section, inUse), IsPinned = row.Candidate.Source == pinned })
            .OrderByDescending(candidate => candidate.IsInUse).ToArray();
        return new(section, pinned, named.Select(row => row.Value).Distinct(StringComparer.Ordinal).Count() > 1, candidates);
    }
}

/// <summary>What one source last observed for a section. Only the fields of that section are set.</summary>
/// <param name="Source">The source's name as the import recorded it.</param>
/// <param name="ObservedAt">When the source observed the section; null when the source gave no time.</param>
/// <param name="Completeness">Whether the source claims to have seen the whole section.</param>
/// <param name="IsInUse">Whether this is the observation the character shows.</param>
/// <param name="IsPinned">Whether the player pinned this source.</param>
/// <param name="Copper">Gold: the observed amount.</param>
/// <param name="Professions">Professions: the observed skills.</param>
/// <param name="DistinctItems">Bags and bank: the number of different items.</param>
/// <param name="ItemQuantity">Bags and bank: the total quantity over all items.</param>
public record SectionSourceCandidate(
    string Source,
    DateTimeOffset? ObservedAt,
    SectionCompleteness Completeness,
    bool IsInUse = false,
    bool IsPinned = false,
    long? Copper = null,
    SectionSourceProfession[]? Professions = null,
    int? DistinctItems = null,
    long? ItemQuantity = null);

public record SectionSourceProfession(string ProfessionKey, int Skill, int? MaxSkill);
