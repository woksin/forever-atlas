using ForeverAtlas.Accounts.Import.Journalator;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Accounts.Import.Journalator.for_JournalatorFile;

public class when_importing_vendor_activity : Specification
{
    [Theory]
    [InlineData("sell", JournalatorRowKind.VendorSale, 100L)]
    [InlineData("purchase", JournalatorRowKind.VendorPurchase, -100L)]
    [InlineData("buyback", JournalatorRowKind.VendorPurchase, -100L)]
    public void should_normalize_the_trade_and_skip_a_bad_row(string vendorType, JournalatorRowKind kind, long amount)
    {
        var content = $$"""
            JOURNALATOR_LOGS = { Version = 1, Vendoring = {
                { vendorType = "{{vendorType}}", time = 1, itemName = "Bucket", count = 4, unitPrice = 25, source = { character = "Juniper", realm = "Test Realm" }, extra = {} },
                { vendorType = "sell", time = 1 }
            } }
            """;
        JournalatorFile.Parse(content, WorkspaceId.New(), DateTimeOffset.FromUnixTimeSeconds(10)).TryGetResult(out var file).ShouldBeTrue();
        file!.SkippedRows.ShouldEqual(1);
        var row = file.Characters.Single().Rows.Single();
        row.Kind.ShouldEqual(kind);
        row.SignedCopper.ShouldEqual((long?)amount);
    }
}
