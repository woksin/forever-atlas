using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Progression.Leveling.PlayedTime;

namespace ForeverAtlas.Accounts.Import;

public static class DemoAccountFixture
{
    internal const string Alias = "demo-account-01";
    internal const string Batch = "demo:1";
    internal const string Aster = "demo-aster";
    internal const string Ember = "demo-ember";
    internal const int Vest = 9951001;
    internal const int Robe = 9951002;
    internal const int Wand = 9951003;

    public static AccountExport Build(DateTimeOffset now) => Build(now, includeWorkspaceSamples: false);

    internal static AccountExport Build(DateTimeOffset now, bool includeWorkspaceSamples)
    {
        var asterAt = now.AddHours(-2);
        var emberAt = now.AddHours(-5);
        var quillAt = now.AddDays(-20);
        AccountExport export = new(
            1, Batch, "demo-device", Alias, new("forever-atlas-demo", "1", 1),
            new("Forever", GameRegion.Unknown, GameRuleset.Unknown, GameBuild.Unknown), now,
            [
                new(Aster, "Demo Aster", "Mage", null, 35, "Horde", asterAt, new(
                    Bags: new(SectionCompleteness.Complete, asterAt, [new(4306, "bag:0:1", 20)]),
                    Bank: new(SectionCompleteness.Complete, asterAt, []),
                    Equipment: new(SectionCompleteness.Partial, asterAt, [new(1, 1234)]),
                    Professions: new(SectionCompleteness.Partial, asterAt, [new("tailoring", 225, 300, [])]),
                    Currency: new(SectionCompleteness.Complete, asterAt, 1234500L),
                    // Synthetic ids from the fixture progression catalog (Progression/Catalog); not game data.
                    Quests: new(SectionCompleteness.Complete, asterAt, [9910001, 9910002, 9910005], [9910003]),
                    Reputation: new(SectionCompleteness.Partial, asterAt, [new(9920001, ReputationStanding.Friendly, 1800, 6000)]),
                    Attunements: new(SectionCompleteness.Partial, asterAt, [new("fixture-vault-key", AttunementState.InProgress)])), "EU", "PvP"),
                new(Ember, "Demo Ember", "Rogue", null, 22, "Alliance", emberAt, new(
                    Bank: new(SectionCompleteness.Unknown, null, null),
                    Currency: new(SectionCompleteness.Complete, emberAt, 0L),
                    PlayedTime: DemoPlayedTime.Leveling("demo-ember-progress", 22, emberAt))),
                new("demo-quill", "Demo Quill", "Priest", null, 12, null, quillAt, new(
                    Currency: new(SectionCompleteness.Partial, quillAt, null),
                    PlayedTime: DemoPlayedTime.SingleObservation("demo-quill-progress", 12, quillAt)))
            ]);
        return includeWorkspaceSamples ? DemoObservations.AddTo(export) : export;
    }
}
