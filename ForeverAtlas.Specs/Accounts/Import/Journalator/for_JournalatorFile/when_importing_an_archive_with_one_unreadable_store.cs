using System.IO.Compression;
using System.Text;
using ForeverAtlas.Accounts.Import.Journalator;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Accounts.Import.Journalator.for_JournalatorFile;

public class when_importing_an_archive_with_one_unreadable_store : Specification
{
    [Fact]
    public void should_import_the_purchase_and_report_the_unreadable_store()
    {
        // LibSerialize 1: map of one key, array of one row, map of five invoice fields.
        byte[] payload =
        [
            1, 0x16, .. Text("Invoices"), 0x1a, 0x56,
            .. Text("invoiceType"), .. Text("buyer"),
            .. Text("itemName"), .. Text("Bucket"),
            .. Text("value"), 81, // Inline integer 40.
            .. Text("source"), 0x26, .. Text("character"), .. Text("Juniper"),
            .. Text("realm"), .. Text("Test Realm"),
            .. Text("time"), 3
        ];
        var content = $$"""
            JOURNALATOR_ARCHIVE = { internalVersion = 1, stores = { SometimesLocked = {
                ["Logs-valid"] = { version = 1, data = "{{Pack(payload)}}" },
                ["Logs-invalid"] = { version = 1, data = "!invalid!" }
            } } }
            """;
        JournalatorFile.Parse(content, WorkspaceId.New(), DateTimeOffset.FromUnixTimeSeconds(10)).TryGetResult(out var file).ShouldBeTrue();
        file!.UnsupportedSections.ShouldEqual(1);
        var row = file.Characters.Single().Rows.Single();
        row.Kind.ShouldEqual(JournalatorRowKind.AuctionPurchase);
        row.SignedCopper.ShouldEqual((long?)(-40));
    }

    static byte[] Text(string text) => [(byte)(text.Length * 16 + 2), .. Encoding.ASCII.GetBytes(text)];

    static string Pack(byte[] payload)
    {
        using var output = new MemoryStream();
        using (var deflate = new DeflateStream(output, CompressionMode.Compress, leaveOpen: true)) deflate.Write(payload);
        const string alphabet = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789()";
        var bytes = output.ToArray();
        var result = new StringBuilder();
        for (var i = 0; i < bytes.Length; i += 3)
        {
            var packed = bytes[i] + (i + 1 < bytes.Length ? bytes[i + 1] << 8 : 0) + (i + 2 < bytes.Length ? bytes[i + 2] << 16 : 0);
            var digits = Math.Min(3, bytes.Length - i) + 1;
            for (var digit = 0; digit < digits; digit++) result.Append(alphabet[(packed >> (6 * digit)) & 63]);
        }
        return result.ToString();
    }
}
