using System.Net;
using Cratis.Arc.Queries;
using Cratis.Arc.Testing.Queries;
using Cratis.Execution;
using Cratis.Types;
using ForeverAtlas.Accounts.Import.Stress;
using ForeverAtlas.Agenda.LentAndOwed.Listing;
using ForeverAtlas.Recap.TimeCapsules.Listing;
using ForeverAtlas.Security;
using ForeverAtlas.Today.TimeCapsules;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting.Limits;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using RunRoster = ForeverAtlas.Agenda.RunRoster.Listing.RunRoster;

namespace ForeverAtlas.Specs.Security.for_local_operation_filter;

public class when_authorizing_a_query : Specification
{
    static readonly FullyQualifiedQueryName _query = new("Atlas.LocalRead");

    [Theory]
    [InlineData(typeof(DirectRead))]
    [InlineData(typeof(PrivateRead))]
    [InlineData(typeof(OwnerRead))]
    [InlineData(typeof(LentAndOwedLog))]
    [InlineData(typeof(TimeCapsuleList))]
    [InlineData(typeof(TimeCapsuleOpening))]
    [InlineData(typeof(RunRoster))]
    public async Task should_refuse_without_proof_of_admission_on_the_non_lan_listener(Type model)
    {
        // Give even the owner query its own proof, but not the proof absent on the LAN listener.
        var http = ReadRequest();
        http.Features.Set(new OwnerBrowserRequest());

        var result = await Authorize(model, http);

        result.IsAuthorized.ShouldBeFalse();
        http.Response.Headers.CacheControl.ToString().ShouldEqual("no-store");
    }

    [Theory]
    [InlineData(typeof(OwnerRead))]
    [InlineData(typeof(PrivateOwnerRead))]
    [InlineData(typeof(LentAndOwedLog))]
    [InlineData(typeof(TimeCapsuleList))]
    [InlineData(typeof(TimeCapsuleOpening))]
    [InlineData(typeof(RunRoster))]
    public async Task should_refuse_without_owner_session_proof_even_on_the_non_lan_listener(Type model)
    {
        var http = ReadRequest();
        http.Features.Set(new LoopbackListenerRequest());

        var result = await Authorize(model, http);

        result.IsAuthorized.ShouldBeFalse();
    }

    [Theory]
    [InlineData(true, false, "http://localhost:5000/")]
    [InlineData(true, true, null)]
    [InlineData(true, true, "https://other.example/")]
    [InlineData(false, true, "http://localhost:5000/")]
    public async Task should_refuse_a_private_query_without_direct_loopback_and_origin_proof(bool hasRequest, bool direct, string? referer)
    {
        var http = hasRequest ? ReadRequest() : null;
        if (http is not null)
        {
            http.Features.Set(new LoopbackListenerRequest());
            if (!direct) http.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.1");
            if (referer is null) http.Request.Headers.Remove("Referer");
            else http.Request.Headers.Referer = referer;
        }

        var result = await Authorize(typeof(PrivateRead), http);

        result.IsAuthorized.ShouldBeFalse();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_require_same_origin_proof_for_export_limits(bool hasOriginProof)
    {
        var http = ReadRequest();
        http.Features.Set(new LoopbackListenerRequest());
        if (!hasOriginProof) http.Request.Headers.Remove("Referer");

        await using var scenario = new QueryScenario<ExportLimits>();
        var requests = Substitute.For<IHttpContextAccessor>();
        requests.HttpContext.Returns(http);
        scenario.Services.AddSingleton(requests);
        scenario.Services.AddSingleton(TimeProvider.System);
        scenario.Services.AddSingleton<IInstancesOf<IWorkspaceBackupSection>>(new KnownInstancesOf<IWorkspaceBackupSection>());

        // The stress workspace exits before reading storage, so the two outcomes isolate authorization.
        var result = await scenario.Perform(nameof(ExportLimits.ForWorkspace),
            new QueryArguments { ["workspaceId"] = StressWorkspace.Id.Value }, cancellationToken: TestContext.Current.CancellationToken);

        result.IsAuthorized.ShouldEqual(hasOriginProof);
        result.IsSuccess.ShouldEqual(hasOriginProof);
    }

    [Fact]
    public async Task should_refuse_when_the_query_performer_is_unknown()
    {
        var http = ReadRequest();
        http.Features.Set(new LoopbackListenerRequest());
        http.Features.Set(new OwnerBrowserRequest());

        var result = await Authorize(null, http);

        result.IsAuthorized.ShouldBeFalse();
    }

    static Task<QueryResult> Authorize(Type? model, HttpContext? http)
    {
        var requests = Substitute.For<IHttpContextAccessor>();
        requests.HttpContext.Returns(http);
        var providers = Substitute.For<IQueryPerformerProviders>();
        if (model is not null)
        {
            var performer = Substitute.For<IQueryPerformer>();
            performer.ReadModelType.Returns(model);
            providers.TryGetPerformersFor(_query, out Arg.Any<IQueryPerformer?>()).Returns(call =>
            {
                call[1] = performer;
                return true;
            });
        }
        return new LocalOperationFilter(requests, providers).OnPerform(new QueryContext(_query, CorrelationId.New(), Paging.NotPaged, Sorting.None));
    }

    static HttpContext ReadRequest()
    {
        var http = new DefaultHttpContext();
        http.Connection.LocalIpAddress = http.Connection.RemoteIpAddress = IPAddress.Loopback;
        http.Request.Scheme = "http";
        http.Request.Method = HttpMethods.Get;
        http.Request.Host = new("localhost", 5000);
        http.Request.Headers.Referer = "http://localhost:5000/";
        return http;
    }

    [LocalOperation(LocalAccess.DirectLoopback)]
    sealed record DirectRead;

    [LocalOperation(LocalAccess.PrivateRead)]
    sealed record PrivateRead;

    [LocalOperation(LocalAccess.Owner)]
    sealed record OwnerRead;

    [LocalOperation(LocalAccess.PrivateRead | LocalAccess.Owner)]
    sealed record PrivateOwnerRead;
}
