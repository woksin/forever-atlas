using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Journalator;
using ForeverAtlas.Accounts.Import.Journalator.Importing;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Accounts.Import.Journalator.Importing.for_ImportJournalatorLog;

public class when_importing_the_same_log_again : Specification
{
    const string Sale = """
        { invoiceType = "seller", itemName = "Cloth", playerName = "Synthetic Private Counterparty", value = 10000,
          deposit = 100, consignment = 500, count = 20, itemLink = "|Hitem:123:0|h[Cloth]|h", time = 1000,
          source = { character = "Juniper", realm = "Test Realm", faction = "Alliance" } }
        """;
    const string Purchase = """
        { invoiceType = "buyer", itemName = "Bucket", value = 1000, count = 1, time = 1000,
          source = { character = "Juniper", realm = "Test Realm" } }
        """;
    readonly WorkspaceId _id = WorkspaceId.New();
    readonly CharacterId _character = CharacterId.New();
    readonly FakeTimeProvider _clock = new(DateTimeOffset.FromUnixTimeSeconds(2000));
    JournalatorAuctionLogImported _imported = default!;
    JournalatorAuctionLogImported[] _repeat = default!;

    void Because()
    {
        var workspace = new WorkspaceContents(_id, false, [_character.Value], []);
        var content = Content(Sale, Sale, Purchase);
        JournalatorFile.Parse(content, _id, _clock.GetUtcNow()).TryGetResult(out var preview).ShouldBeTrue();
        var command = new ImportJournalatorLog(_id, content, [new(preview!.Characters.Single().Key, _character)]);
        command.Provide(workspace, null, _clock).TryGetResult(out var imports).ShouldBeTrue();
        _imported = imports!.Single();
        var book = new JournalatorLogBook(_id, [new(_imported.SourceCharacterKey, _character, _imported.Source, _imported.Rows)]);
        (command with { Content = Content(Purchase, Sale, Sale) }).Provide(workspace, book, _clock).TryGetResult(out _repeat!).ShouldBeTrue();
    }

    static string Content(params string[] rows) => $"JOURNALATOR_LOGS = {{ Version = 1, Invoices = {{ {string.Join(",", rows)} }} }}";

    [Fact] public void should_keep_both_identical_sales_in_the_same_file() => _imported.Rows.Select(row => row.Key).Distinct().Count().ShouldEqual(3);
    [Fact] public void should_not_add_cash_when_the_rows_are_reuploaded_in_another_order() => _repeat.Length.ShouldEqual(0);
    [Fact] public void should_retain_the_character_and_journalator_provenance() => (_imported.CharacterId, _imported.Source).ShouldEqual((_character, "journalator"));
    [Fact] public void should_not_persist_the_counterparty() => JsonSerializer.Serialize(_imported).Contains("Synthetic Private Counterparty", StringComparison.Ordinal).ShouldBeFalse();
}
