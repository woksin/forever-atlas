using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Gear.Plan;
using ForeverAtlas.Progression.Leveling.Route;
using ForeverAtlas.Progression.Quests.Attunements;
using ForeverAtlas.Progression.Quests.Journal;
using ForeverAtlas.Progression.Reputation.Progress;

namespace ForeverAtlas.Progression;

/// <summary>
/// Everything observed and decided for one character that progression queries reason over. A null part was never observed or decided.
/// </summary>
public record CharacterFacts(
    CharacterDetail Character,
    CharacterGearPlan? GearPlan,
    QuestJournal? Journal,
    AttunementProgress? Attunement,
    ReputationState? Standing,
    LevelingState? Route)
{
    /// <summary>
    /// Observed money, or null when the currency section does not carry an amount.
    /// </summary>
    public long? ObservedCopper => Character.Currency is { Completeness: not SectionCompleteness.Unknown, Copper: { } copper } ? copper.Value : null;

    public SectionCompleteness EquipmentCompleteness => Character.Equipment?.Completeness ?? SectionCompleteness.Unknown;

    public static async Task<CharacterFacts?> Load(CharacterId id, IReadModels rm)
    {
        var character = await rm.GetInstanceById<CharacterDetail>(id.Value) is { } stored
            ? await CharacterDetail.CharacterById(stored.WorkspaceId, id, rm)
            : null;
        return character is null
            ? null
            : new(
                character,
                await rm.GetInstanceById<CharacterGearPlan>(id.Value),
                await rm.GetInstanceById<QuestJournal>(id.Value),
                await rm.GetInstanceById<AttunementProgress>(id.Value),
                await rm.GetInstanceById<ReputationState>(id.Value),
                await rm.GetInstanceById<LevelingState>(id.Value));
    }

    /// <summary>
    /// The item observed in a slot. Null means no item was observed there, which only proves an empty slot when the section is complete.
    /// </summary>
    public int? EquippedIn(int slot) => Character.Equipment?.Slots.FirstOrDefault(equipped => equipped.Slot == slot)?.ItemId;

    /// <summary>
    /// Whether this character holds the item anywhere that was observed.
    /// </summary>
    public bool Holds(int item) =>
        Character.Equipment?.Slots.Any(equipped => equipped.ItemId == item) == true ||
        Character.Bags?.Items?.Any(held => held.ItemId == item) == true ||
        Character.Bank?.Items?.Any(held => held.ItemId == item) == true;
}
