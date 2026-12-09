using ForeverAtlas.Professions.Cooldowns.Record;
using static ForeverAtlas.Accounts.Import.Diff.ImportDiffSection;

namespace ForeverAtlas.Accounts.Import.Diff;

internal sealed class BatchCharacter
{
    readonly Dictionary<ImportDiffSection, SectionSample> _sections = [];
    readonly List<AddonRecipeCooldownObserved> _cooldowns = [];

    public BatchCharacter(CharacterObserved observed)
    {
        Id = CharacterId.For(observed.WorkspaceId, observed.AccountAlias, observed.SourceCharacterKey);
        Name = observed.Name;
        if (observed.Level is { } level) _sections[Level] = SectionSample.Number(level, SectionCompleteness.Complete, observed.ObservedAt);
    }

    public CharacterId Id { get; }
    public CharacterName Name { get; }
    public IReadOnlyDictionary<ImportDiffSection, SectionSample> Sections => _sections;

    public void Add(object observation, ImportBatchId batchId)
    {
        switch (observation)
        {
            case CurrencyObserved gold when gold.ImportBatchId == batchId && gold.Copper is { } copper:
                _sections[Gold] = SectionSample.Number(copper.Value, gold.Completeness, gold.ObservedAt);
                break;
            case InventorySectionObserved inventory when inventory.ImportBatchId == batchId:
                AddInventory(inventory);
                break;
            case AuctionListingsObserved auctions when auctions.ImportBatchId == batchId:
                _sections[Auctions] = SectionSample.Rows(auctions.Listings, auctions.Completeness, auctions.ObservedAt);
                break;
            case MailExpiriesObserved mail when mail.ImportBatchId == batchId:
                _sections[MailExpiries] = SectionSample.Rows(mail.Mails, mail.Completeness, mail.ObservedAt);
                break;
            case LockoutsObserved lockouts when lockouts.ImportBatchId == batchId:
                _sections[Lockouts] = SectionSample.Rows(lockouts.Instances.Where(instance => instance.Locked), lockouts.Completeness, lockouts.ObservedAt);
                break;
            case EquipmentObserved gear when gear.ImportBatchId == batchId:
                _sections[Equipment] = SectionSample.Rows(gear.Slots, gear.Completeness, gear.ObservedAt);
                break;
            case ProfessionsObserved professions when professions.ImportBatchId == batchId:
                _sections[ImportDiffSection.Professions] = SectionSample.Rows(professions.Skills.Select(skill =>
                    (skill.ProfessionKey, skill.Skill, skill.MaxSkill, Recipes: string.Join(',', skill.KnownRecipeIds.Distinct().Order()))),
                    professions.Completeness, professions.ObservedAt);
                break;
            case QuestStateObserved quests when quests.ImportBatchId == batchId:
                AddQuests(quests);
                break;
            case WorldBuffsObserved buffs when buffs.ImportBatchId == batchId:
                _sections[WorldBuffs] = SectionSample.Rows(buffs.Buffs.Select(buff =>
                    (buff.Kind, Expires: buffs.ObservedAt.ToUnixTimeSeconds() + buff.RemainingSeconds)), buffs.Completeness, buffs.ObservedAt);
                break;
            case AddonRecipeCooldownObserved cooldown when cooldown.ImportBatchId == batchId:
                _cooldowns.Add(cooldown);
                break;
        }
    }

    public void Finish()
    {
        // These are individual cooldown facts, not a full list of a character's timers.
        if (_cooldowns.Count > 0)
            _sections[ProfessionCooldowns] = SectionSample.Rows(_cooldowns.Select(cooldown =>
                (cooldown.ProfessionKey, cooldown.CooldownGroup, cooldown.ReadyAt)).Distinct(), SectionCompleteness.Partial,
                _cooldowns.Max(cooldown => cooldown.ObservedAt));
    }

    void AddInventory(InventorySectionObserved inventory)
    {
        var section = inventory.Container switch
        {
            InventoryContainer.Bags => Bags,
            InventoryContainer.Bank => Bank,
            InventoryContainer.Mail => MailItems,
            _ => throw new ArgumentOutOfRangeException(nameof(inventory))
        };
        var items = inventory.Items.GroupBy(item => (item.ItemId, item.SuffixFree, item.Bound))
            .Select(group => (group.Key, Quantity: group.Sum(item => (long)item.Quantity))).ToArray();
        _sections[section] = SectionSample.Rows(items, inventory.Completeness, inventory.ObservedAt, items.Sum(item => item.Quantity));
    }

    void AddQuests(QuestStateObserved quests)
    {
        // In the split format, a missing timestamp means that side was not observed. Older combined
        // observations use the shared timestamp and completeness for both sides.
        var split = quests.ActiveObservedAt is not null || quests.CompletedObservedAt is not null;
        if (!split || quests.ActiveObservedAt is not null)
            _sections[ActiveQuests] = SectionSample.Rows(quests.ActiveQuestIds.Distinct(), quests.Completeness, quests.ActiveObservedAt ?? quests.ObservedAt);
        if (!split || quests.CompletedObservedAt is not null)
            _sections[CompletedQuests] = SectionSample.Rows(quests.CompletedQuestIds.Distinct(), quests.Completeness, quests.CompletedObservedAt ?? quests.ObservedAt);
    }
}
