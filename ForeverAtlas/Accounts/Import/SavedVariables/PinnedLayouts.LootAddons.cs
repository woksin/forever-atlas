using ForeverAtlas.Accounts.Import.LootAddons;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

static partial class PinnedLayouts
{
    static Layout[] LootLayouts() =>
    [
        Single(LootAddonFile.Gargul, "Gargul", "GargulDB", root =>
        {
            root.EitherField(["AwardHistory", "SoftRes"], "loot or reserve table");
            root.Field("AwardHistory").Rows(row => row.Table(DescribeGargulAward), "string", optional: true);
            root.Field("SoftRes").Table(DescribeGargulSoftRes, optional: true);
        }),
        new(LootAddonFile.Council, "RCLootCouncil Classic", ["RCLootCouncilDB", "RCLootCouncilLootDB"], (values, differences) =>
        {
            LayoutShape.Root("RCLootCouncilDB", values, differences).Table(optional: true);
            LayoutShape.Root("RCLootCouncilLootDB", values, differences).Table(root => root.Field("factionrealm").Rows(bucket =>
                bucket.Rows(recipient => recipient.Rows(row => row.Table(DescribeCouncilAward), "integer"), "string"), "string"));
        })
    ];

    static void DescribeGargulAward(LayoutShape award)
    {
        award.Field("awardedTo").Text();
        award.Field("itemID").Integer();
        award.Field("itemLink").Text(optional: true);
        award.Field("timestamp").Integer();
        award.Field("received").Boolean();
        award.Field("OS").Boolean();
        award.Field("awardedBy").Text();
    }

    static void DescribeGargulSoftRes(LayoutShape soft)
    {
        soft.Field("SoftReserves").Rows(row => row.Table(reserve =>
        {
            reserve.Field("name").Text();
            reserve.Field("Items").Rows(item => item.Integer(), "integer");
        }), "integer", optional: true);
        soft.Field("MetaData").Table(metadata =>
        {
            metadata.Field("id").TextOrInteger(optional: true);
            foreach (var field in new[] { "raidStartsAt", "importedAt", "updatedAt" }) metadata.Field(field).Integer(optional: true);
        }, optional: true);
    }

    static void DescribeCouncilAward(LayoutShape award)
    {
        award.Field("id").Text();
        award.Field("lootWon").Text();
        award.Field("date").Text();
        award.Field("time").Text(optional: true);
        award.Field("instance").Text(optional: true);
        award.Field("response").Text(optional: true);
    }
}
