using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Lockouts.Observing;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Characters.Talents.SpecSnapshot;
using ForeverAtlas.Inventory.Restock.History;
using ForeverAtlas.Inventory.Restock.Templates.Listing;
using ForeverAtlas.Inventory.Storage.Capacity;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Professions.Matrix.Records;
using ForeverAtlas.Progression.CombatLogs.Listing;
using ForeverAtlas.Progression.RaidPrep;
using ForeverAtlas.Progression.Raids.Plans;
using ForeverAtlas.Settings.EquipmentWarnings.Preferences;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations.given;

public abstract class group_runs : two_workspaces
{
    protected const string InstanceName = "Test raid";
    protected readonly Guid _plan = Guid.NewGuid();
    protected readonly Guid _foreignPlan = Guid.NewGuid();
    protected readonly Guid _cooldown = Guid.NewGuid();

    void Establish()
    {
        Instance(_plan, new RaidPlan(new(_plan), _granted, "test-raid", InstanceName, _observedAt.AddDays(1), null,
            [_ownCharacter], false, null, null, _observedAt, [], [], "test-build", "test-catalog"));
        // This plan would match any character if the workspace check were omitted.
        Instance(_foreignPlan, new RaidPlan(new(_foreignPlan), _foreign, "test-raid", InstanceName, _observedAt.AddDays(1), null,
            [], false, null, null, _observedAt, [], [], "test-build", "test-catalog"));
        Rows(new CharacterObservedLockouts(_ownCharacter, _granted, "addon", SectionCompleteness.Partial, _observedAt,
                [new(InstanceName, null, "Heroic\n", true, null, true, null), new("Another raid", null, null, true, null, true, null)]),
            new CharacterObservedLockouts(_foreignCharacter, _foreign, "addon", SectionCompleteness.Complete, _observedAt,
                [new(InstanceName, null, "Foreign difficulty", true, null, true, null)]));
        Rows(new EquipmentWarningSettings(_granted, 35, [7, 9]), new EquipmentWarningSettings(_foreign, 99, [1]));
        Rows(new CharacterTimer(new(_cooldown), _granted, _ownCharacter, TimerKind.ProfessionCooldown, "Test\n craft", null,
                _observedAt.AddHours(10), TimerSource.Manual, _observedAt),
            new CharacterTimer(new(Guid.NewGuid()), _foreign, _foreignCharacter, TimerKind.ProfessionCooldown, "Foreign craft", null,
                _observedAt.AddHours(10), TimerSource.Manual, _observedAt));
        Rows<CharacterProfessionRecords>();
        Rows<CharacterSpecSnapshot>();
        Rows<RaidPrepBook>();
        Rows<RestockTemplateBook>();
        Rows<RestockHistory>();
        Rows<RaidPlan>();
        Rows<JournalatorLogBook>();
        Rows<ReturnedAuctionMail>();
        Rows<CombatLogFile>();
        Rows<CharacterStorageCapacity>();
    }
}
