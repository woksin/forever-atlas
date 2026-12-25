extern alias connector;

using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using AppClient = connector::ForeverAtlas.Connector.AppClient;

namespace ForeverAtlas.Specs.Connector.for_AppClient;

/// <summary>A loopback stand-in for the app: it hands out a session cookie and answers everything else with one handler.</summary>
sealed class LocalApp : IAsyncDisposable
{
    readonly WebApplication _app;

    LocalApp(RequestDelegate answer)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        _app = builder.Build();
        _app.Run(async http =>
        {
            if (http.Request.Path == "/api/local-session")
            {
                http.Response.Cookies.Append("session", "local");
                return;
            }

            using var reader = new StreamReader(http.Request.Body);
            Requests.Enqueue(new(http.Request.Method, http.Request.Path, http.Request.QueryString.Value!, await reader.ReadToEndAsync(),
                http.Request.Cookies["session"] == "local" && http.Request.Headers["X-Forever-Atlas-Request"] == "1" &&
                http.Request.Headers.Origin == $"http://{http.Request.Host}"));
            await answer(http);
        });
    }

    internal Guid WorkspaceId { get; } = Guid.NewGuid();
    internal ConcurrentQueue<Received> Requests { get; } = [];
    internal AppClient Client { get; private set; } = null!;

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _app.DisposeAsync();
    }

    internal static async Task<LocalApp> Start(RequestDelegate answer)
    {
        var app = new LocalApp(answer);
        await app._app.StartAsync(TestContext.Current.CancellationToken);
        app.Client = new(new() { AppUrl = new(app._app.Urls.Single()), WorkspaceId = app.WorkspaceId });
        return app;
    }

    internal static Task<LocalApp> Answering(int status, object body) => Start(http =>
    {
        http.Response.StatusCode = status;
        http.Response.ContentType = "application/json";
        return http.Response.WriteAsync(body as string ?? JsonSerializer.Serialize(body, JsonSerializerOptions.Web));
    });

    internal sealed record Received(string Method, string Path, string Query, string Body, bool HasLocalSession);
}
