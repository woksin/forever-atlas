using System.Collections.Immutable;
using System.Net;
using System.Text.Json;
using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Security;
using ForeverAtlas.Specs.Security.Pairing;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure;
using ForeverAtlas.Workspaces.Workspace.Erasure.Erasing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Configuration;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Erasure;

public class when_a_connector_requests_workspace_cleanup
{
    [Theory]
    [InlineData("missing", 401)]
    [InlineData("malformed", 403)]
    [InlineData("wrong workspace", 403)]
    [InlineData("rotated", 403)]
    [InlineData("revoked", 403)]
    [InlineData("browser", 403)]
    [InlineData("remote", 403)]
    [InlineData("forwarded", 403)]
    [InlineData("paired", 200)]
    public async Task should_only_reveal_pending_cleanup_to_the_paired_local_connector(string scenario, int expected)
    {
        using var fixture = new CleanupFixture();
        var secret = fixture.Credentials.Issue(scenario == "wrong workspace" ? Guid.NewGuid() : fixture.Workspace);
        if (scenario == "rotated") fixture.Credentials.Issue(fixture.Workspace);
        if (scenario == "revoked") fixture.Credentials.Revoke(fixture.Workspace);
        var http = Request(scenario == "missing" ? null : scenario == "malformed" ? "invalid" : secret);
        http.Request.QueryString = new($"?workspace={fixture.Workspace:D}");
        if (scenario == "browser") http.Request.Headers.Cookie = "browser-session=1";
        if (scenario == "remote") http.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.1");
        if (scenario == "forwarded") http.Request.Headers["X-Forwarded-For"] = "127.0.0.1";

        var result = await fixture.Api.Pending(http);

        Assert.Equal(expected, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
        if (expected != 200)
            await fixture.Log.DidNotReceive().GetFromSequenceNumber(EventSequenceNumber.First, ErasureJournal.Source(fixture.Workspace));
    }

    [Theory]
    [InlineData("wrong workspace")]
    [InlineData("wrong erasure")]
    [InlineData("paired")]
    public async Task should_only_acknowledge_the_matching_receipt_once_and_remove_its_credential(string scenario)
    {
        using var fixture = new CleanupFixture();
        var unrelated = Guid.NewGuid();
        var unrelatedSecret = fixture.Credentials.Issue(unrelated);
        var secret = fixture.Credentials.Issue(fixture.Workspace);
        DefaultHttpContext Receipt()
        {
            var http = Request(scenario == "wrong workspace" ? unrelatedSecret : secret);
            var receipt = new { workspaceId = fixture.Workspace, erasureId = scenario == "wrong erasure" ? Guid.NewGuid() : fixture.Erasure, removedFileCount = 2, skippedOutOfScopeCount = 1 };
            http.Request.ContentType = "application/json";
            http.Request.Body = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(receipt));
            http.Features.Set(Substitute.For<IHttpMaxRequestBodySizeFeature>());
            return http;
        }

        var result = await fixture.Api.Confirm(Receipt());

        Assert.Equal(scenario == "paired" ? 204 : 403, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
        if (scenario == "paired")
        {
            var replay = await fixture.Api.Confirm(Receipt());
            Assert.Equal(403, Assert.IsAssignableFrom<IStatusCodeHttpResult>(replay).StatusCode);
            await fixture.Log.Received(1).Append(ErasureJournal.Source(fixture.Workspace), new ConnectorWorkspaceCleanupConfirmed(fixture.Erasure, 2, 1));
        }
        else await fixture.Log.DidNotReceive().Append(Arg.Any<EventSourceId>(), Arg.Any<object>());
        Assert.Equal(scenario != "paired", fixture.Credentials.Matches(fixture.Workspace, secret));
        Assert.True(fixture.Credentials.Matches(unrelated, unrelatedSecret));
    }

    [Theory]
    [InlineData("missing cookie", 403)]
    [InlineData("missing header", 403)]
    [InlineData("cross-origin", 403)]
    [InlineData("published bridge", 403)]
    [InlineData("local browser", 200)]
    public async Task should_only_issue_a_key_through_a_direct_same_origin_browser_session(string scenario, int expected)
    {
        using var fixture = new CleanupFixture();
        using var devices = new PairingFixture();
        var session = new LocalSession();
        var http = Request(null);
        http.Connection.LocalPort = 5000;
        http.Request.Scheme = "http";
        http.Request.Method = HttpMethods.Post;
        http.Request.Headers.Origin = scenario == "cross-origin" ? "https://example.test" : "http://127.0.0.1:5000";
        if (scenario != "missing header") http.Request.Headers["X-Forever-Atlas-Request"] = "1";
        if (scenario != "missing cookie")
        {
            session.IssueCookie(http, 5000, lan: false);
            http.Request.Headers.Cookie = http.Response.Headers.SetCookie.ToString().Split(';')[0];
        }
        if (scenario == "published bridge") http.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.1");
        http.SetEndpoint(new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(new OwnerOnly()), null));
        object? response = null;
        var boundary = new LoopbackBoundary(async request =>
        {
            var result = await fixture.Api.Issue(fixture.Workspace, request);
            request.Response.StatusCode = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode!.Value;
            if (result is IValueHttpResult value) response = value.Value;
        }, Substitute.For<IWebHostEnvironment>(), new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["LocalWeb:PublishedPort"] = "5000" }).Build(), session, devices.Start(), devices.Clock);

        await boundary.InvokeAsync(http);

        Assert.Equal(expected, http.Response.StatusCode);
        if (expected == 200)
        {
            var secret = JsonSerializer.SerializeToElement(response).GetProperty("credential").GetString();
            Assert.NotNull(secret);
            Assert.True(fixture.Credentials.Matches(fixture.Workspace, secret));
        }
        else Assert.Null(response);
        await fixture.Log.DidNotReceive().Append(Arg.Any<EventSourceId>(), Arg.Any<object>());
    }

    static DefaultHttpContext Request(string? secret)
    {
        var http = new DefaultHttpContext();
        http.Connection.LocalIpAddress = IPAddress.Loopback;
        http.Connection.RemoteIpAddress = IPAddress.Loopback;
        http.Request.Host = new("127.0.0.1", 5000);
        if (secret is not null) http.Request.Headers.Authorization = $"Bearer {secret}";
        return http;
    }

    sealed class CleanupFixture : IDisposable
    {
        readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory();
        internal Guid Workspace { get; } = Guid.NewGuid();
        internal Guid Erasure { get; } = Guid.NewGuid();
        internal ConnectorErasureCredentials Credentials { get; }
        internal IEventLog Log { get; } = Substitute.For<IEventLog>();
        internal ConnectorErasureApi Api { get; }

        internal CleanupFixture()
        {
            Credentials = new(_directory.FullName);
            var store = Substitute.For<IEventStore>();
            store.EventLog.Returns(Log);
            var types = Substitute.For<IEventTypes>();
            store.EventTypes.Returns(types);
            types.GetEventTypeFor(typeof(WorkspaceCreated)).Returns(new EventType("workspace-created", EventTypeGeneration.First));
            types.GetEventTypeFor(typeof(WorkspaceDeleted)).Returns(new EventType("workspace-deleted", EventTypeGeneration.First));
            Log.GetForEventSourceIdAndEventTypes(Workspace, Arg.Any<IEnumerable<EventType>>())
                .Returns(ImmutableList.Create(AppendedEvent.EmptyWithContent(new WorkspaceDeleted())));
            Log.GetFromSequenceNumber(EventSequenceNumber.First, ErasureJournal.Source(Workspace)).Returns(ImmutableList.Create(
                AppendedEvent.EmptyWithContent(new WorkspaceErasureRequested(Erasure, DateTimeOffset.UnixEpoch, OwnerProof.DirectLoopback))));
            Log.Append(Arg.Any<EventSourceId>(), Arg.Any<object>()).Returns(new AppendResult());
            Api = new(new ErasureJournal(store), store, Credentials, new ErasureRequestGate());
        }

        public void Dispose() => _directory.Delete(recursive: true);
    }
}
