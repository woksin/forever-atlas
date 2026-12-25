extern alias connector;

using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using AddonExport = connector::ForeverAtlas.Connector.AddonExport;
using AddonExportKind = connector::ForeverAtlas.Connector.AddonExportKind;

namespace ForeverAtlas.Specs.Connector.for_AppClient;

public class when_downloading_an_addon_export : Specification
{
    const string Key = "Mirefall:Brannoc";
    static readonly Guid _characterId = Guid.Parse("7f1c2a52-6a0e-4c5e-9a55-0d9f0d6a1b11");

    [Theory]
    [InlineData(0, "/api/addon/goals/export")]
    [InlineData(1, "/api/addon/targets/export")]
    [InlineData(2, "/api/addon/tooltip-prices/export")]
    [InlineData(3, "/api/addon/farm-pace/export")]
    [InlineData(4, "/api/addon/level-splits/export")]
    public async Task should_post_the_character_to_the_path_of_its_kind(int kind, string path)
    {
        await using var app = await LocalApp.Answering(200, """{"schema":1}""");

        var export = await Export(app, (AddonExportKind)kind);

        Encoding.UTF8.GetString(((AddonExport.Document)export).Content).ShouldEqual("""{"schema":1}""");
        var request = app.Requests.Single();
        (request.Method, request.Path, request.HasLocalSession).ShouldEqual(("POST", path, true));
        JsonElement.DeepEquals(JsonElement.Parse(request.Body), JsonSerializer.SerializeToElement(new
        {
            workspaceId = app.WorkspaceId, characterId = _characterId, characterKey = Key
        })).ShouldBeTrue();
    }

    [Fact]
    public async Task should_refuse_a_kind_outside_the_closed_set()
    {
        await using var app = await LocalApp.Answering(200, "{}");

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Export(app, (AddonExportKind)5));

        app.Requests.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(true, 0, true)]
    [InlineData(true, 1, false)]
    [InlineData(false, 0, true)]
    [InlineData(false, 1, false)]
    public async Task should_accept_at_most_the_size_limit(bool declaresLength, int excess, bool accepted)
    {
        var body = new byte[AddonExport.MaxBytes + excess];
        await using var app = await LocalApp.Start(async http =>
        {
            http.Response.ContentType = "application/json";
            if (declaresLength) http.Response.ContentLength = body.Length;
            await http.Response.Body.WriteAsync(body);
        });

        if (accepted) ((AddonExport.Document)await Export(app)).Content.Length.ShouldEqual(body.Length);
        else await Assert.ThrowsAsync<InvalidDataException>(() => Export(app));
    }

    [Theory]
    [InlineData(307)]
    [InlineData(403)]
    [InlineData(500)]
    public async Task should_fail_without_following_or_repeating_the_answer(int status)
    {
        await using var app = await LocalApp.Start(http =>
        {
            http.Response.StatusCode = status;
            http.Response.Headers.Location = "/elsewhere";
            return http.Response.WriteAsync($"private body {Key}");
        });

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => Export(app));

        error.ToString().ShouldNotContain("private body");
        error.ToString().ShouldNotContain(Key);
        app.Requests.Count.ShouldEqual(1);
    }

    [Fact]
    public async Task should_refuse_an_answer_that_is_not_json()
    {
        await using var app = await LocalApp.Start(http =>
        {
            http.Response.ContentType = "text/html";
            return http.Response.WriteAsync("<html></html>");
        });

        await Assert.ThrowsAsync<InvalidDataException>(() => Export(app));
    }

    [Theory]
    [InlineData("""["First.","Second."]""", new[] { "First.", "Second." })]
    [InlineData("""["A\u001b[31m\nreason\u202e."]""", new[] { "A[31mreason." })]
    [InlineData("""["No match for Mirefall:Brannoc.","Other."]""", new[] { AddonExport.WithheldReason, "Other." })]
    [InlineData("""["No match for MIREFALL:brannoc."]""", new[] { AddonExport.WithheldReason })]
    [InlineData("""["No match for Mire\u0000fall:Brannoc."]""", new[] { AddonExport.WithheldReason })]
    [InlineData("""[1,null,"Kept."]""", new[] { "Kept." })]
    [InlineData("""{"title":"Unprocessable"}""", new string[0])]
    [InlineData("""["\ud800"]""", new string[0])]
    [InlineData("", new string[0])]
    public async Task should_return_only_safe_reasons(string body, string[] expected)
    {
        await using var app = await LocalApp.Answering(422, body);

        ((AddonExport.Refused)await Export(app)).Reasons.ShouldEqual(expected);
    }

    [Fact]
    public async Task should_bound_the_reasons()
    {
        var long_reason = new string('x', AddonExport.MaxReasonLength + 50);
        // The key straddles the length limit, so shortening first would let part of it through.
        var straddling = new string('x', AddonExport.MaxReasonLength - 5) + Key;
        await using var app = await LocalApp.Answering(422, new[] { long_reason, straddling }.Concat(Enumerable.Repeat("More.", 50)));

        var reasons = ((AddonExport.Refused)await Export(app)).Reasons;

        reasons.Length.ShouldEqual(AddonExport.MaxReasons);
        reasons[0].Length.ShouldEqual(AddonExport.MaxReasonLength);
        reasons[1].ShouldEqual(AddonExport.WithheldReason);
    }

    static Task<AddonExport> Export(LocalApp app, AddonExportKind kind = AddonExportKind.Goals) =>
        app.Client.Export(kind, _characterId, Key, TestContext.Current.CancellationToken);
}
