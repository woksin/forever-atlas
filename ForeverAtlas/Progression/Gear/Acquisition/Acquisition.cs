using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Localization;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Quests.Attunements;
using ForeverAtlas.Progression.Quests.Journal;
using ForeverAtlas.Progression.Reputation.Progress;

namespace ForeverAtlas.Progression.Gear.Acquisition;

/// <summary>
/// Every known way for one character to obtain one catalog item, with the prerequisite chain of each path resolved against
/// what was observed. Chance, cost and time are ranges or unknown; nothing is filled in with a guess.
/// </summary>
[ReadModel]
public record AcquisitionGraph(
    CharacterId CharacterId,
    ItemKey Item,
    string Name,
    bool InCatalog,
    BindRule Bind,
    bool HeldByCharacter,
    long? ObservedCopper,
    IEnumerable<AcquisitionPath> Paths,
    IEnumerable<AltOwnership> OwnedByAlts,
    IEnumerable<EvidenceNote> MissingEvidence,
    CatalogProvenance? Provenance,
    CatalogVersion Catalog)
{
    public static async Task<AcquisitionGraph?> AcquisitionForItem(CharacterId characterId, ItemKey item, IReadModels rm)
    {
        var facts = await CharacterFacts.Load(characterId, rm);
        if (facts is null)
        {
            return null;
        }

        var alts = await WorkspaceCharacters.AltsOf(facts.Character, rm);
        var entry = FixtureCatalog.Item(item.Value);
        IReadOnlyList<AcquisitionPath> paths = entry is null ? [] : AcquisitionPlanner.PathsFor(entry, facts, alts);
        return new(
            characterId,
            item,
            entry?.Name ?? $"Item {item.Value} (not in catalog)",
            entry is not null,
            entry?.Bind ?? BindRule.Unknown,
            facts.Holds(item.Value),
            facts.ObservedCopper,
            paths,
            AcquisitionPlanner.Ownership(item.Value, entry?.Bind ?? BindRule.Unknown, facts.Character, alts),
            AcquisitionPlanner.MissingFor(entry, paths),
            entry?.Provenance,
            FixtureCatalog.Version);
    }
}

/// <summary>
/// One acquisition path. A null number is unknown. <see cref="Blocked"/> is true only when an unmet prerequisite or an
/// observed shortfall of money proves the path is not open now.
/// </summary>
public record AcquisitionPath(
    string PathKey,
    AcquisitionKind Kind,
    string Description,
    EvidenceLabel Evidence,
    decimal? DropChance,
    int? SampleCount,
    Confidence ChanceConfidence,
    int? ExpectedAttempts,
    int? AttemptsPerWeek,
    int? MinutesLow,
    int? MinutesHigh,
    long? CostCopper,
    bool? Affordable,
    bool Blocked,
    IEnumerable<PathPrerequisite> Prerequisites,
    IEnumerable<EvidenceNote> MissingEvidence,
    IEnumerable<EvidenceNote> Notes,
    CatalogProvenance Provenance);

public record PathPrerequisite(string Key, EvidenceNote Label, PrerequisiteState State, EvidenceNote Detail);

public record AltOwnership(CharacterId CharacterId, CharacterName Name, string Where, TransferState Transfer, EvidenceNote Note);

public static class AcquisitionPlanner
{
    /// <summary>
    /// Samples below this count make a measured drop chance low confidence.
    /// </summary>
    public const int LowSampleCount = 50;

    public const int MediumSampleCount = 200;

    public static IReadOnlyList<AcquisitionPath> PathsFor(CatalogItem item, CharacterFacts facts, IReadOnlyList<CharacterDetail> alts) =>
        [.. FixtureCatalog.SourcesFor(item.Key.Value).Select(source => PathFor(item, source, facts, alts))];

    public static IReadOnlyList<EvidenceNote> MissingFor(CatalogItem? item, IReadOnlyList<AcquisitionPath> paths)
    {
        if (item is null)
        {
            return [AcquisitionNotes.ItemNotInCatalog()];
        }

        return paths.Count == 0
            ? [AcquisitionNotes.SourceUnknown()]
            : [.. paths.SelectMany(path => path.MissingEvidence).DistinctBy(note => note.Text)];
    }

    public static IReadOnlyList<AltOwnership> Ownership(int item, BindRule bind, CharacterDetail character, IReadOnlyList<CharacterDetail> alts) =>
        [.. alts.SelectMany(alt => Holdings(alt, item).Select(where => Owned(alt, where, bind, character)))];

    static AcquisitionPath PathFor(CatalogItem item, AcquisitionSource source, CharacterFacts facts, IReadOnlyList<CharacterDetail> alts)
    {
        var prerequisites = new List<PathPrerequisite>();
        var missing = new List<EvidenceNote>();
        var notes = new List<EvidenceNote>();
        int? attempts = null;
        int? perWeek = null;
        var minutesLow = source.MinutesLow;
        var minutesHigh = source.MinutesHigh;
        var cost = source.VendorCost?.Value;

        if (item.RequiredLevel is { } required)
        {
            prerequisites.Add(LevelPrerequisite("level:item", AcquisitionNotes.EquipLevel(required), required, facts.Character.Level));
        }

        switch (source.Kind)
        {
            case AcquisitionKind.Drop:
                AddContent(source, facts, prerequisites, ref perWeek, notes);
                if (source.DropChance is { } chance and > 0m)
                {
                    attempts = (int)Math.Ceiling(1m / chance);
                    minutesLow *= attempts;
                    minutesHigh *= attempts;
                    notes.Add(AcquisitionNotes.ExpectedAttempts(source.SampleCount));
                }
                else
                {
                    minutesLow = minutesHigh = null;
                    missing.Add(AcquisitionNotes.DropChanceUnknown());
                }

                if (minutesLow is null && source.DropChance is not null)
                {
                    missing.Add(AcquisitionNotes.AttemptTimeUnknown());
                }

                break;

            case AcquisitionKind.Quest:
                AddQuest(source, facts, prerequisites, notes);
                break;

            case AcquisitionKind.ReputationVendor:
                AddReputation(source, facts, prerequisites);
                break;

            case AcquisitionKind.Recipe:
                AddRecipe(source, facts, alts, prerequisites, notes);
                missing.Add(AcquisitionNotes.CraftCostUnknown());
                break;

            case AcquisitionKind.Auction:
                if (item.Bind == BindRule.BindOnPickup)
                {
                    prerequisites.Add(new("bind", AcquisitionNotes.TradeableItem(), PrerequisiteState.Unmet, AcquisitionNotes.CannotBuyBindOnPickup()));
                }

                missing.Add(AcquisitionNotes.AuctionPriceUnknown());
                break;

            case AcquisitionKind.Vendor:
                if (cost is null)
                {
                    missing.Add(AcquisitionNotes.VendorPriceUnknown());
                }

                break;
        }

        bool? affordable = cost is { } price && facts.ObservedCopper is { } copper ? copper >= price : null;
        if (cost is not null && facts.ObservedCopper is null)
        {
            missing.Add(AcquisitionNotes.AffordabilityUnknown());
        }

        if (affordable == false)
        {
            notes.Add(AcquisitionNotes.Unaffordable());
        }

        return new(
            source.PathKey,
            source.Kind,
            source.Description,
            source.Evidence,
            source.DropChance,
            source.SampleCount,
            ChanceConfidence(source),
            attempts,
            perWeek,
            minutesLow,
            minutesHigh,
            cost,
            affordable,
            affordable == false || prerequisites.Any(prerequisite => prerequisite.State == PrerequisiteState.Unmet),
            prerequisites,
            missing,
            notes,
            source.Provenance);
    }

    static Confidence ChanceConfidence(AcquisitionSource source) => source switch
    {
        { DropChance: null } => Confidence.Unknown,
        { SampleCount: null or < LowSampleCount } => Confidence.Low,
        { SampleCount: < MediumSampleCount } => Confidence.Medium,
        _ => Confidence.High
    };

    static void AddContent(AcquisitionSource source, CharacterFacts facts, List<PathPrerequisite> prerequisites, ref int? perWeek, List<EvidenceNote> notes)
    {
        var content = FixtureCatalog.ContentFor(source.Content?.Value);
        if (content is null)
        {
            return;
        }

        if (content.MinLevel is { } level)
        {
            prerequisites.Add(LevelPrerequisite($"level:{content.Key.Value}", AcquisitionNotes.ContentLevel(level, content.Name), level, facts.Character.Level));
        }

        if (content.Attunement is { } attunement)
        {
            var state = AttunementRules.StateOf(facts.Attunement, attunement.Value);
            var name = FixtureCatalog.Attunement(attunement.Value)?.Name ?? attunement.Value;
            prerequisites.Add(new($"attunement:{attunement.Value}", AcquisitionNotes.Attunement(name), state switch
            {
                AttunementState.Complete => PrerequisiteState.Met,
                AttunementState.InProgress => PrerequisiteState.Unmet,
                _ => PrerequisiteState.Unknown
            }, state switch
            {
                AttunementState.Complete => AcquisitionNotes.ObservedComplete(),
                AttunementState.InProgress => AcquisitionNotes.ObservedInProgress(),
                _ => AcquisitionNotes.AttunementNotObserved()
            }));
        }

        switch (content.Reset)
        {
            case ResetRule.Weekly:
                perWeek = 1;
                notes.Add(AcquisitionNotes.WeeklyReset(content.Name));
                break;
            case ResetRule.Daily:
                perWeek = 7;
                notes.Add(AcquisitionNotes.DailyReset(content.Name));
                break;
            case ResetRule.Unknown:
                notes.Add(AcquisitionNotes.UnknownReset(content.Name));
                break;
        }
    }

    static void AddQuest(AcquisitionSource source, CharacterFacts facts, List<PathPrerequisite> prerequisites, List<EvidenceNote> notes)
    {
        if (source.Quest is not { } key)
        {
            return;
        }

        var quest = FixtureCatalog.Quest(key.Value);
        if (quest is null)
        {
            prerequisites.Add(new($"quest:{key.Value}", AcquisitionNotes.QuestId(key.Value), PrerequisiteState.Unknown, AcquisitionNotes.QuestNotInCatalog()));
            return;
        }

        prerequisites.Add(LevelPrerequisite($"level:quest:{key.Value}", AcquisitionNotes.QuestLevel(quest.MinLevel, quest.Name), quest.MinLevel, facts.Character.Level));
        foreach (var chained in Chain(quest, []))
        {
            var evidence = QuestStates.EvidenceFor(facts.Journal, chained.Key.Value);
            prerequisites.Add(new($"quest:{chained.Key.Value}", AcquisitionNotes.CompleteQuest(chained.Name), evidence switch
            {
                QuestEvidence.ObservedComplete or QuestEvidence.ManualComplete => PrerequisiteState.Met,
                QuestEvidence.Unknown => PrerequisiteState.Unknown,
                _ => PrerequisiteState.Unmet
            }, evidence switch
            {
                QuestEvidence.ObservedComplete => AcquisitionNotes.ObservedComplete(),
                QuestEvidence.ManualComplete => AcquisitionNotes.MarkedComplete(),
                QuestEvidence.ObservedActive => AcquisitionNotes.InQuestLog(),
                QuestEvidence.ObservedNotComplete => AcquisitionNotes.ObservedNotComplete(),
                _ => AcquisitionNotes.QuestNotObserved()
            }));
        }

        if (QuestStates.CountsAsComplete(QuestStates.EvidenceFor(facts.Journal, key.Value)))
        {
            notes.Add(AcquisitionNotes.QuestAlreadyComplete());
        }

        if (quest.Minutes is null)
        {
            notes.Add(AcquisitionNotes.QuestDurationUnknown());
        }
    }

    static IEnumerable<QuestEntry> Chain(QuestEntry quest, HashSet<int> seen)
    {
        foreach (var key in quest.Prerequisites ?? [])
        {
            if (!seen.Add(key.Value) || FixtureCatalog.Quest(key.Value) is not { } prerequisite)
            {
                continue;
            }

            foreach (var earlier in Chain(prerequisite, seen))
            {
                yield return earlier;
            }

            yield return prerequisite;
        }
    }

    static void AddReputation(AcquisitionSource source, CharacterFacts facts, List<PathPrerequisite> prerequisites)
    {
        if (source.Faction is not { } faction || source.RequiredStanding is not { } required)
        {
            return;
        }

        var standing = ReputationEstimates.StandingOf(facts.Standing, faction.Value);
        var label = FixtureCatalog.Faction(faction.Value)?.Name is { } name
            ? AcquisitionNotes.RequiredStanding(required, name)
            : AcquisitionNotes.RequiredStandingByFactionId(required, faction.Value);
        prerequisites.Add(new($"reputation:{faction.Value}", label,
            standing == ReputationStanding.Unknown ? PrerequisiteState.Unknown : standing >= required ? PrerequisiteState.Met : PrerequisiteState.Unmet,
            standing == ReputationStanding.Unknown ? AcquisitionNotes.StandingNotObserved() : AcquisitionNotes.ObservedStanding(standing)));
    }

    static void AddRecipe(AcquisitionSource source, CharacterFacts facts, IReadOnlyList<CharacterDetail> alts, List<PathPrerequisite> prerequisites, List<EvidenceNote> notes)
    {
        if (source.Profession is not { } profession)
        {
            return;
        }

        var required = source.RequiredSkill ?? 0;
        var label = source.RequiredSkill is null ? AcquisitionNotes.Crafter(profession) : AcquisitionNotes.RequiredSkill(profession, required);
        if (facts.Character.Professions is not { Completeness: not SectionCompleteness.Unknown })
        {
            prerequisites.Add(new($"profession:{profession}", label, PrerequisiteState.Unknown, AcquisitionNotes.ProfessionsNotObserved()));
        }
        else
        {
            var skill = SkillIn(facts.Character, profession);
            prerequisites.Add(new($"profession:{profession}", label,
                skill >= required && skill is not null ? PrerequisiteState.Met : PrerequisiteState.Unmet,
                skill is { } observed ? AcquisitionNotes.ObservedSkill(observed) : AcquisitionNotes.ProfessionMissing()));
        }

        var crafters = alts.Where(alt => SkillIn(alt, profession) is { } skill && skill >= required).Select(alt => alt.Name.Value).ToArray();
        if (crafters.Length > 0)
        {
            notes.Add(AcquisitionNotes.EligibleCrafters(crafters));
        }

        notes.Add(AcquisitionNotes.RecipeNotVerified());
    }

    static int? SkillIn(CharacterDetail character, string profession) =>
        character.Professions?.Skills.FirstOrDefault(skill => string.Equals(skill.ProfessionKey, profession, StringComparison.OrdinalIgnoreCase))?.Skill;

    static PathPrerequisite LevelPrerequisite(string key, EvidenceNote label, int required, int? level) => new(
        key,
        label,
        level is null ? PrerequisiteState.Unknown : level >= required ? PrerequisiteState.Met : PrerequisiteState.Unmet,
        level is { } observed ? AcquisitionNotes.ObservedLevel(observed) : AcquisitionNotes.LevelNotObserved());

    static IEnumerable<string> Holdings(CharacterDetail alt, int item)
    {
        if (alt.Equipment?.Slots.Any(equipped => equipped.ItemId == item) == true)
        {
            yield return "Equipped";
        }

        if (alt.Bags?.Items?.Any(held => held.ItemId == item) == true)
        {
            yield return "Bags";
        }

        if (alt.Bank?.Items?.Any(held => held.ItemId == item) == true)
        {
            yield return "Bank";
        }
    }

    static AltOwnership Owned(CharacterDetail alt, string where, BindRule bind, CharacterDetail character)
    {
        var (transfer, note) = bind switch
        {
            BindRule.BindOnPickup => (TransferState.NotTransferable, AcquisitionNotes.BindsOnPickup()),
            BindRule.BindOnEquip when where == "Equipped" => (TransferState.NotTransferable, AcquisitionNotes.BoundOnEquip()),
            BindRule.Unknown => (TransferState.Unknown, AcquisitionNotes.BindUnknown()),
            _ when alt.Faction is null || character.Faction is null => (TransferState.Unknown, AcquisitionNotes.FactionsNotObserved()),
            _ when alt.Faction != character.Faction => (TransferState.NotTransferable, AcquisitionNotes.DifferentFactions()),
            _ when alt.Region != character.Region || alt.Ruleset != character.Ruleset => (TransferState.NotTransferable, AcquisitionNotes.DifferentRegionOrRuleset()),
            _ => (TransferState.PossiblyTransferable, AcquisitionNotes.PossiblyTransferable())
        };
        return new(alt.Id, alt.Name, where, transfer, note);
    }
}
