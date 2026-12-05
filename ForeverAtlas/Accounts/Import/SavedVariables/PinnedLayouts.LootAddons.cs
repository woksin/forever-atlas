using ForeverAtlas.Accounts.Import.LootAddons;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

static partial class PinnedLayouts
{
    static Layout[] LootLayouts() =>
    [
        Single(LootAddonFile.Gargul, "Gargul", "GargulDB", root =>
        {
            root.EitherField(["AwardHistory", "SoftRes"], "loot or reserve table");
            root.Field("AwardHistory").Rows(row => row.Table(award =>
            {
                award.Field("awardedTo").Text();
                award.Field("itemID").Integer();
                award.Field("timestamp").Integer();
                DescribeLootMetadata(award);
            }), "string", optional: true);
            root.Field("SoftRes").Table(soft => soft.Field("Reserves").Rows(recipient => recipient.Rows(row => row.Table(reserve =>
            {
                reserve.Field("itemID").Integer();
                reserve.Field("timestamp").Integer(optional: true);
                reserve.Field("instance").Text(optional: true);
            }), "integer"), "string", optional: true), optional: true);
        }),
        Single(LootAddonFile.Council, "RCLootCouncil Classic", "RCLootCouncilLootDB", root => root.Field("factionrealm").Rows(bucket =>
            bucket.Rows(recipient => recipient.Rows(row => row.Table(award =>
            {
                award.Field("lootWon").Text();
                award.Field("date").Text();
                award.Field("time").Text(optional: true);
                DescribeLootMetadata(award);
            }), "integer"), "string"), "string"))
    ];

    static void DescribeLootMetadata(LayoutShape row)
    {
        row.Field("instance").Text(optional: true);
        row.Field("response").Text(optional: true);
        row.Field("note").Text(optional: true);
    }
}
