using ForeverAtlas.Progression.Leveling.PlayedTime;

namespace ForeverAtlas.Accounts.Import;

public static class DemoAccountFixture
{
    public static AccountExport Build(DateTimeOffset now) => Build(now, includeUpgradeGear: false);

    internal static AccountExport Build(DateTimeOffset now, bool includeUpgradeGear)
    {
        var asterAt = now.AddHours(-2);
        var emberAt = now.AddHours(-5);
        var quillAt = now.AddDays(-20);
        const int demoVest = 9951001;
        const int demoRobe = 9951002;
        return new(
            1, "demo:1", "demo-device", "demo-account-01", new("forever-atlas-demo", "1", 1),
            new("Forever", GameRegion.Unknown, GameRuleset.Unknown, GameBuild.Unknown), now,
            [
                new("demo-aster", "Demo Aster", "Mage", null, 35, "Horde", asterAt, new(
                    Bags: new(SectionCompleteness.Complete, asterAt, [new(4306, "bag:0:1", 20)]),
                    Bank: new(SectionCompleteness.Complete, asterAt, []),
                    Equipment: new(SectionCompleteness.Partial, asterAt, includeUpgradeGear
                        ? [new(1, 1234), new(5, demoVest, SuffixFree: true)] : [new(1, 1234)]),
                    Professions: new(SectionCompleteness.Partial, asterAt, [new("tailoring", 225, 300, [])]),
                    Currency: new(SectionCompleteness.Complete, asterAt, 1234500L),
                    // Synthetic ids from the fixture progression catalog (Progression/Catalog); not game data.
                    Quests: new(SectionCompleteness.Complete, asterAt, [9910001, 9910002, 9910005], [9910003]),
                    Reputation: new(SectionCompleteness.Partial, asterAt, [new(9920001, ReputationStanding.Friendly, 1800, 6000)]),
                    Attunements: new(SectionCompleteness.Partial, asterAt, [new("fixture-vault-key", AttunementState.InProgress)])), "EU", "PvP"),
                new("demo-ember", "Demo Ember", "Rogue", null, 22, "Alliance", emberAt, new(
                    Bags: includeUpgradeGear ? new(SectionCompleteness.Complete, emberAt, [new(demoRobe, "bag:0:1", 1, SuffixFree: true)]) : null,
                    Bank: new(SectionCompleteness.Unknown, null, null),
                    Currency: new(SectionCompleteness.Complete, emberAt, 0L),
                    PlayedTime: DemoPlayedTime.Leveling("demo-ember-progress", 22, emberAt))),
                new("demo-quill", "Demo Quill", "Priest", null, 12, null, quillAt, new(
                    Currency: new(SectionCompleteness.Partial, quillAt, null),
                    PlayedTime: DemoPlayedTime.SingleObservation("demo-quill-progress", 12, quillAt)))
            ],
            // Synthetic gear facts for the observed upgrade advisor, not a game catalog.
            Items: includeUpgradeGear ?
            [
                new(demoVest, asterAt, "Demo cloth vest", RequiredLevel: 10, EquipSlot: "INVTYPE_CHEST", Stats: [new("ITEM_MOD_STAMINA_SHORT", 2)]),
                new(demoRobe, emberAt, "Demo quilted robe", RequiredLevel: 20, EquipSlot: "INVTYPE_ROBE", Stats: [new("ITEM_MOD_STAMINA_SHORT", 5)])
            ] : null);
    }
}
