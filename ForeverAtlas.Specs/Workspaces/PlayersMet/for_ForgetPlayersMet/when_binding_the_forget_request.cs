using System.Text.Json;
using Cratis.Arc;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.PlayersMet.Forgetting;

namespace ForeverAtlas.Specs.Workspaces.PlayersMet.for_ForgetPlayersMet;

public class when_binding_the_forget_request : Specification
{
    static readonly JsonSerializerOptions _json = new ArcOptions().JsonSerializerOptions;

    [Theory]
    [InlineData("true")]
    [InlineData("1.5")]
    [InlineData("\"1\"")]
    public void should_reject_a_non_integer_token_without_selecting_a_row(string token)
    {
        var workspace = WorkspaceId.New();
        var body = $$"""{"workspaceId":"{{workspace.Value:D}}","person":{{token}}}""";

        var failure = Catch.Exception(() => JsonSerializer.Deserialize<ForgetPlayersMet>(body, _json));

        ((failure as JsonException)?.Path).ShouldEqual("$.person");
    }

    [Theory]
    [InlineData("null")]
    [InlineData("\"123456781234123412341234567890ab\"")]
    public void should_refuse_a_workspace_token_the_original_guid_parser_would_reject(string token)
    {
        var body = $$"""{"workspaceId":{{token}}}""";
        var failure = Catch.Exception(() => JsonSerializer.Deserialize<ForgetPlayersMet>(body, _json));

        ((failure as JsonException)?.Path).ShouldEqual("$.workspaceId");
    }

    [Theory]
    [InlineData("")]
    [InlineData(",\"person\":null")]
    public void should_bind_no_row_selection(string personMember)
    {
        var workspace = WorkspaceId.New();
        var body = $$"""{"workspaceId":"{{workspace.Value:D}}"{{personMember}}}""";

        JsonSerializer.Deserialize<ForgetPlayersMet>(body, _json)!.Person.ShouldBeNull();
    }
}
