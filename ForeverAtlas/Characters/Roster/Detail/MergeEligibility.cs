using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.Keys;
using Cratis.Chronicle.Projections;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Repeatables.Observing;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Pets.Roster;
using ForeverAtlas.Characters.Roster.Currencies;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Characters.WeaponSkills.Observing;
using ForeverAtlas.Characters.WeaponSkills.Tracking;
using ForeverAtlas.Farming.Gathering.Observing;
using ForeverAtlas.Goals.Gold.Reserving;
using ForeverAtlas.Onboarding.Setup.Mapping;
using ForeverAtlas.Professions.Matrix.SkillLines;
using ForeverAtlas.Progression.Instances.Recaps;
using ForeverAtlas.Progression.Quests.ItemNeeds;
using ForeverAtlas.Progression.Quests.RewardChoices;
using ForeverAtlas.Progression.Sightings.Observing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workshop.Enchanting.Yields;

namespace ForeverAtlas.Characters.Roster.Detail;

[ReadModel]
public record CharacterDetailMergeEligibility([Key] CharacterId Id, WorkspaceId? WorkspaceId, EventSequenceNumber? FirstObservation,
    EventSequenceNumber? Archived, EventSequenceNumber? Restored, EventSequenceNumber? Absorbed, EventSequenceNumber? Released)
{
    internal bool IsActive => FirstObservation is { } first &&
        !IsBlocked(first, Archived, Restored) && !IsBlocked(first, Absorbed, Released);

    // Before an observation creates the detail, its reducer ignores archive and link changes.
    static bool IsBlocked(EventSequenceNumber first, EventSequenceNumber? blocked, EventSequenceNumber? unblocked) =>
        blocked is { } blocker && blocker.Value > first.Value && (unblocked is null || blocker.Value > unblocked.Value);
}

public class CharacterDetailMergeEligibilityProjection : IProjectionFor<CharacterDetailMergeEligibility>
{
    public void Define(IProjectionBuilderFor<CharacterDetailMergeEligibility> builder) => builder
        .Passive()
        .NoAutoMap()
        .From<CharacterObserved>(from => from
            .SetOnce(model => model.WorkspaceId).To(observed => observed.WorkspaceId)
            .SetOnce(model => model.FirstObservation).ToEventContextProperty(context => context.SequenceNumber.Value))
        .From<CharacterArchived>(from => from.Set(model => model.Archived).ToEventContextProperty(context => context.SequenceNumber.Value))
        .From<CharacterRestored>(from => from.Set(model => model.Restored).ToEventContextProperty(context => context.SequenceNumber.Value))
        .From<CharacterIdentityAbsorbed>(from => from.Set(model => model.Absorbed).ToEventContextProperty(context => context.SequenceNumber.Value))
        .From<CharacterIdentityReleased>(from => from.Set(model => model.Released).ToEventContextProperty(context => context.SequenceNumber.Value))
        // Other detail facts do not affect eligibility, but still belong to its original conflict set.
        .From<TrackedWeaponTypeSet>()
        .From<CharacterRolesSet>()
        .From<CharacterGoldReserveSet>()
        .From<CharacterContextSet>()
        .From<InventorySectionObserved>()
        .From<SectionSourcePreferenceSet>()
        .From<AuctionListingsObserved>()
        .From<EquipmentObserved>()
        .From<RepeatableQuestsObserved>()
        .From<QuestItemNeedsObserved>()
        .From<GatheringNodesObserved>()
        .From<QuestRewardOffersObserved>()
        .From<RareSightingsObserved>()
        .From<HunterPetsObserved>()
        .From<DisenchantYieldsObserved>()
        .From<InstanceRecapsObserved>()
        .From<RepairQuoteObserved>()
        .From<ProfessionSkillLinesObserved>()
        .From<WeaponSkillLinesObserved>()
        .From<ProfessionsObserved>()
        .From<CharacterCollectionsObserved>()
        .From<MountJournalObserved>()
        .From<ClientBuildObserved>()
        .From<CurrencyObserved>()
        .From<CurrencyBalancesObserved>()
        .RemovedWith<WorkspaceItemRemoved>()
        .RemovedWith<CharacterRemovedWithWorkspace>();
}

internal enum CharacterDetailMergeStatus
{
    Missing,
    Ineligible,
    ActiveInWorkspace
}

[Command, ProtocolOnly]
internal sealed record CheckCharacterDetailMergeEligibility(WorkspaceId WorkspaceId, CharacterId CharacterId)
{
    public CharacterDetailMergeStatus Handle([LookUpBy(nameof(CharacterId))] CharacterDetailMergeEligibility? eligibility)
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }

        if (eligibility?.FirstObservation is null) return CharacterDetailMergeStatus.Missing;
        if (eligibility.Id != CharacterId || eligibility.WorkspaceId != WorkspaceId || !eligibility.IsActive)
            return CharacterDetailMergeStatus.Ineligible;
        return CharacterDetailMergeStatus.ActiveInWorkspace;
    }
}
