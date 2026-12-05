using ForeverAtlas.Accounts.Import.Journalator;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Accounts.Import.Journalator.for_JournalatorFile;

public class when_a_file_is_not_a_supported_legacy_log : Specification
{
    [Theory]
    [InlineData("JOURNALATOR_ARCHIVE = { internalVersion = 1 }")]
    [InlineData("JOURNALATOR_LOGS = { Version = 2 }")]
    [InlineData("JOURNALATOR_LOGS = readLogs()")]
    public void should_decline_without_importing_rows(string content) =>
        JournalatorFile.Parse(content, WorkspaceId.New(), DateTimeOffset.UnixEpoch).TryGetResult(out _).ShouldBeFalse();

    [Fact]
    public void should_decline_an_otherwise_valid_log_over_the_byte_limit()
    {
        const string log = """
            JOURNALATOR_LOGS = { Version = 1, Invoices = {
                { invoiceType = "buyer", itemName = "Bucket", value = 40, time = 1, source = { character = "Juniper", realm = "Test Realm" } }
            } }
            """;
        var id = WorkspaceId.New();
        var now = DateTimeOffset.FromUnixTimeSeconds(10);
        JournalatorFile.Parse(log, id, now).TryGetResult(out _).ShouldBeTrue();
        JournalatorFile.Parse(log + "\n-- " + new string('ä', 2 * 1024 * 1024), id, now).TryGetResult(out _).ShouldBeFalse();
    }
}
