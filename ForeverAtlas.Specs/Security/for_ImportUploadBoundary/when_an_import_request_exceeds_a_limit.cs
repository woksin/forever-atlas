using System.Text;
using ForeverAtlas.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace ForeverAtlas.Specs.Security.for_ImportUploadBoundary;

public class when_an_import_request_exceeds_a_limit : Specification
{
    [Theory]
    [InlineData("/api/accounts/import/portable", "str", 400)]
    [InlineData("/api/accounts/import/portable", "nodes", 400)]
    [InlineData("/api/accounts/import/importing", "depth", 400)]
    [InlineData("/api/accounts/import/loot-addons/importing", "entries", 400)]
    [InlineData("/api/groups/loot-rules/decisions/importing", "bytes", 413)]
    [InlineData("/api/groups/loot-rules/decisions/previewing-import", "bytes", 413)]
    [InlineData("/api/accounts/import/upload", "bytes", 413)]
    [InlineData("/api/market/sources/scan-importing", "bytes", 413)]
    [InlineData("/api/settings/addons/report", "bytes", 413)]
    public async Task should_refuse_the_request_before_dispatch(string path, string limit, int expectedStatus)
    {
        var document = limit switch
        {
            "str" => "{\"value\":\"" + new string('x', (64 * 1024) + 1) + "\"}",
            "depth" => new string('[', 65) + "null" + new string(']', 65),
            "nodes" => ManySmallLists(),
            "entries" => "[" + string.Concat(Enumerable.Repeat("0,", 100_000)) + "0]",
            _ => "{}"
        };
        using var body = new MemoryStream(Encoding.UTF8.GetBytes(document));
        using var reply = new MemoryStream();
        var http = new DefaultHttpContext();
        http.Features.Set(Substitute.For<IHttpMaxRequestBodySizeFeature>());
        http.Request.Method = HttpMethods.Post;
        http.Request.Path = path;
        http.Request.ContentType = "application/json";
        http.Request.ContentLength = limit == "bytes" ? 33 * 1024 * 1024 : body.Length;
        http.Request.Body = body;
        http.Response.Body = reply;
        var dispatched = false;

        await ImportUploadBoundary.Invoke(http, _ =>
        {
            dispatched = true;
            return Task.CompletedTask;
        });

        (dispatched, http.Response.StatusCode, reply.Length > 0).ShouldEqual((false, expectedStatus, true));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task should_stop_oversized_council_imports_before_dispatch(bool oversized, bool declaredLength)
    {
        var document = "{\"contents\":\"" + new string(' ', (oversized ? 517 : 65) * 1024) + "\"}";
        using var body = new MemoryStream(Encoding.UTF8.GetBytes(document));
        using var reply = new MemoryStream();
        var http = new DefaultHttpContext();
        http.Features.Set(Substitute.For<IHttpMaxRequestBodySizeFeature>());
        http.Request.Method = HttpMethods.Post;
        http.Request.Path = "/api/groups/council/importing";
        http.Request.ContentType = "application/json";
        if (declaredLength) http.Request.ContentLength = body.Length;
        http.Request.Body = body;
        http.Response.Body = reply;
        var dispatched = false;

        await ImportUploadBoundary.Invoke(http, _ =>
        {
            dispatched = true;
            return Task.CompletedTask;
        });

        (dispatched, http.Response.StatusCode).ShouldEqual(oversized ? (false, 413) : (true, 200));
        if (oversized && declaredLength) body.Position.ShouldEqual(0L);
    }

    [Fact]
    public async Task should_stop_reading_when_a_stream_without_a_declared_length_exceeds_the_limit()
    {
        using var body = new MemoryStream(Encoding.UTF8.GetBytes("{\"value\":\"" + new string('x', 128) + "\"}"));
        using var reply = new MemoryStream();
        var http = new DefaultHttpContext();
        http.Features.Set(Substitute.For<IHttpMaxRequestBodySizeFeature>());
        http.Request.ContentType = "application/json";
        http.Request.Body = body;
        http.Response.Body = reply;
        var dispatched = false;

        await ImportUploadBoundary.Read(http, _ =>
        {
            dispatched = true;
            return Task.CompletedTask;
        }, 64, wrapsFiles: false);

        (dispatched, http.Response.StatusCode, reply.Length > 0).ShouldEqual((false, 413, true));
    }

    static string ManySmallLists()
    {
        var list = "[" + string.Join(',', Enumerable.Repeat("0", 1000)) + "]";
        return "[" + string.Join(',', Enumerable.Repeat(list, 2000)) + "]";
    }
}
