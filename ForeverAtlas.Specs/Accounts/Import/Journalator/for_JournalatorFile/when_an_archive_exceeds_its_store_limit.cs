using ForeverAtlas.Accounts.Import.Journalator;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Accounts.Import.Journalator.for_JournalatorFile;

public class when_an_archive_exceeds_its_store_limit : Specification
{
    [Theory]
    [InlineData(128, true)]
    [InlineData(129, false)]
    public void should_refuse_the_file_instead_of_importing_the_legacy_prefix(int stores, bool accepted)
    {
        var archive = string.Concat(Enumerable.Range(1, stores).Select(index => $"[\"Logs-{index}\"] = {{ version = 1, data = \"!invalid!\" }},"));
        var content = $$"""
            JOURNALATOR_LOGS = { Version = 1, Vendoring = {
                { vendorType = "sell", time = 1, itemName = "Bucket", count = 4, unitPrice = 25, source = { character = "Juniper", realm = "Test Realm" }, extra = {} }
            } }
            JOURNALATOR_ARCHIVE = { internalVersion = 1, stores = { SometimesLocked = { {{archive}} } } }
            """;

        JournalatorFile.Parse(content, WorkspaceId.New(), DateTimeOffset.FromUnixTimeSeconds(10)).TryGetResult(out _).ShouldEqual(accepted);
    }
}
