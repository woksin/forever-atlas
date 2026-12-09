using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Inventory.MailRouting.Defining.Demo;

/// <summary>The demo's sample mail routing rule: sample cloth goes to the tailor.</summary>
public sealed class MailRoutingRuleDemoSeed : IDemoSeed
{
    public int Position => 100;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        var tailor = context.Character(Aster);
        yield return new(new MailRoutingRuleId(context.IdFor("mail-routing-rule", "sample-cloth")), new MailRoutingRuleDefined(context.Workspace, "Sample cloth to the tailor",
            MailRoutingMatch.ItemList, [SilkCloth, MageweaveCloth], null, tailor, 0, 0));
    }
}
