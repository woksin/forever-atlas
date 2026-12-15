using System.Text.Json;
using Cratis.Arc;
using Cratis.Chronicle.Testing;
using ForeverAtlas.Agenda.LentAndOwed.Recording;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Agenda.LentAndOwed.for_RecordLentAndOwed;

public class when_binding_item_loan_terms
{
    static readonly JsonSerializerOptions Json = new JsonSerializerOptions(JsonSerializerDefaults.Web).ConfigureArcDefaults();

    [Fact]
    public async Task should_keep_the_numeric_item_id_and_iso_calendar_date_through_event_replay()
    {
        var workspace = new WorkspaceContents(WorkspaceId.New(), false, [], []);
        var command = JsonSerializer.Deserialize<RecordLentAndOwed>(Request(workspace.Id, "2032-02-29"), Json)!;
        var result = command.Handle(workspace, null, TimeProvider.System);
        result.TryGetResult(out var recorded).ShouldBeTrue();

        var serializer = Defaults.Instance.EventSerializer;
        var payload = await serializer.Serialize(recorded!);
        payload["terms"]!["itemId"]!.GetValue<int>().ShouldEqual(123);
        payload["terms"]!["returnBy"]!.GetValue<string>().ShouldEqual("2032-02-29");
        var replayed = (LentAndOwedRecorded)await serializer.Deserialize(typeof(LentAndOwedRecorded), payload);
        replayed.Terms.ItemId.ShouldEqual(new ItemKey(123));
        replayed.Terms.ReturnBy!.Value.ShouldEqual(new DateOnly(2032, 2, 29));
    }

    [Fact]
    public void should_reject_an_invalid_calendar_date_at_the_wire_boundary() =>
        Assert.Throws<FormatException>(() => JsonSerializer.Deserialize<RecordLentAndOwed>(Request(WorkspaceId.New(), "2030-02-29"), Json));

    static string Request(WorkspaceId workspaceId, string returnBy) => $$"""
        {
            "workspaceId":"{{workspaceId.Value}}",
            "terms":{"direction":1,"counterparty":"Quill","kind":2,"itemId":123,"quantity":2,"returnBy":"{{returnBy}}"}
        }
        """;
}
