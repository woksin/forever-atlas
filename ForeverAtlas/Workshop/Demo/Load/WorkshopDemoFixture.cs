using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.MailRouting.Defining;
using ForeverAtlas.Inventory.Reservations;
using ForeverAtlas.Inventory.Reservations.Reserve;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Cooldowns.Record;
using ForeverAtlas.Professions.Matrix.ManualEntry;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Workshop.Demo.Load;

/// <summary>
/// Synthetic characters for the Inventory, Professions and Workshop screens. Every name, quantity and skill is
/// invented. The set is chosen to show each state once: complete, partial, stale and never observed sections,
/// a manual profession entry, a reserve, a waiting cooldown, a cross-faction holding and a mail routing rule.
/// </summary>
public static class WorkshopDemoFixture
{
    public const string WorkspaceName = "Workshop demo";

    const string Alias = "demo-workshop-01";
    const string Weaver = "demo-weaver";
    const string Tanner = "demo-tanner";
    const string Alembic = "demo-alembic";
    const string Mule = "demo-mule";

    public static IEnumerable<EventForEventSourceId> Events(WorkspaceId workspaceId, DateTimeOffset now)
    {
        foreach (var imported in ImportTranslation.Translate(workspaceId, Export(now), isDemo: true))
        {
            yield return imported;
        }

        // What a user would have recorded by hand after the import.
        yield return new(Character(workspaceId, Mule), new ProfessionManuallyRecorded(SyntheticCatalog.Enchanting, 60, 75));
        yield return new(Character(workspaceId, Alembic), new ProfessionCooldownRecorded(TransmuteCooldown, now.AddHours(20)));
        yield return new(
            ItemReserveId.For(workspaceId, MageweaveCloth),
            new ItemReserveSet(workspaceId, MageweaveCloth, 10, "Kept for a later tailoring goal"));

        // One mail routing rule, so Inventory → Mail routing has lines: cloth goes to the tailor, and the reserve
        // above is what the other holder of mageweave keeps. The demo records no binding, so no line is ready to mail.
        yield return new(
            MailRoutingRuleId.New(),
            new MailRoutingRuleDefined(workspaceId, "Cloth to the tailor", MailRoutingMatch.ItemList,
                [.. new[] { SilkCloth, MageweaveCloth }.Order()], null, Character(workspaceId, Weaver), 0, 0));
    }

    static CharacterId Character(WorkspaceId workspaceId, string key) => CharacterId.For(workspaceId, Alias, key);

    static AccountExport Export(DateTimeOffset now)
    {
        var weaverAt = now.AddHours(-2);
        var tannerAt = now.AddHours(-3);
        var alembicAt = now.AddDays(-12);
        var muleAt = now.AddHours(-6);
        return new(
            1, "demo-workshop:1", "demo-device", Alias, new("forever-atlas-demo", "1", 1),
            new("Forever", GameRegion.Unknown, GameRuleset.Unknown, GameBuild.Unknown), now,
            [
                new(Weaver, "Demo Weaver", "Mage", null, 40, "Horde", weaverAt, new(
                    Bags: new(SectionCompleteness.Complete, weaverAt,
                    [
                        new(SilkCloth, "bag:0:1", 20), new(SilkCloth, "bag:0:2", 20), new(MageweaveCloth, "bag:0:3", 20),
                        new(MageweaveCloth, "bag:0:4", 10), new(FineThread, "bag:1:1", 4), new(CrimsonSilkVest, "bag:1:2", 1),
                        new(CrimsonSilkVest, "bag:1:3", 1)
                    ]),
                    Bank: new(SectionCompleteness.Complete, weaverAt, [new(BoltOfMageweave, "bank:0:1", 3)]),
                    Equipment: new(SectionCompleteness.Complete, weaverAt, [new(5, CrimsonSilkVest)]),
                    Professions: new(SectionCompleteness.Complete, weaverAt,
                    [
                        new(Tailoring, 210, 225, [BoltOfSilkRecipe, BoltOfMageweaveRecipe, CrimsonSilkVestRecipe, BlackMageweaveVestRecipe]),
                        new(SyntheticCatalog.Enchanting, 150, 225, [])
                    ]),
                    Currency: new(SectionCompleteness.Complete, weaverAt, 850000L))),
                new(Tanner, "Demo Tanner", "Hunter", null, 38, "Horde", tannerAt, new(
                    Bags: new(SectionCompleteness.Complete, tannerAt,
                    [
                        new(HeavyLeather, "bag:0:1", 20), new(HeavyLeather, "bag:0:2", 20), new(HeavyLeather, "bag:0:3", 20),
                        new(ThickLeather, "bag:0:4", 8), new(SilkenThread, "bag:1:1", 2)
                    ]),
                    Bank: new(SectionCompleteness.Unknown, null, null),
                    Professions: new(SectionCompleteness.Complete, tannerAt,
                    [
                        new(Leatherworking, 215, 225, [ThickLeatherRecipe, ThickArmorKitRecipe, NightscapeHeadbandRecipe])
                    ]),
                    Currency: new(SectionCompleteness.Complete, tannerAt, 120000L))),
                new(Alembic, "Demo Alembic", "Warlock", null, 36, "Alliance", alembicAt, new(
                    Bags: new(SectionCompleteness.Complete, alembicAt,
                    [
                        new(IronBar, "bag:0:1", 6), new(MithrilBar, "bag:0:2", 4), new(MageweaveCloth, "bag:0:3", 20)
                    ]),
                    Bank: new(SectionCompleteness.Complete, alembicAt, []),
                    Professions: new(SectionCompleteness.Complete, alembicAt,
                    [
                        new(Alchemy, 240, 300, [TransmuteGoldRecipe, TransmuteTruesilverRecipe])
                    ]),
                    Currency: new(SectionCompleteness.Partial, alembicAt, null))),
                new(Mule, "Demo Mule", "Rogue", null, 5, "Horde", muleAt, new(
                    Bags: new(SectionCompleteness.Partial, muleAt,
                    [
                        new(SilkCloth, "bag:0:1", 20), new(SilkCloth, "bag:0:2", 5), new(NightscapeHeadband, "bag:0:3", 1)
                    ]),
                    Currency: new(SectionCompleteness.Complete, muleAt, 4200L)))
            ]);
    }
}
