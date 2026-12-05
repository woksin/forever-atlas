using System.Net;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Opportunities.Ranking;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.AspNetCore.Http;

namespace ForeverAtlas.Specs.Market.Opportunities.Ranking.for_PersonalOpportunities;

public class when_request_scope_is_untrusted : Specification
{
    [Theory]
    [InlineData("remote")]
    [InlineData("forwarded")]
    [InlineData("cross-origin")]
    [InlineData("deleted")]
    public async Task should_return_no_personal_results_or_balance(string scope)
    {
        var http = new DefaultHttpContext();
        http.Connection.LocalIpAddress = IPAddress.Loopback;
        http.Connection.RemoteIpAddress = scope == "remote" ? IPAddress.Parse("192.0.2.1") : IPAddress.Loopback;
        http.Request.Scheme = "http";
        http.Request.Host = new HostString("localhost");
        if (scope == "forwarded") http.Request.Headers["Forwarded"] = "for=127.0.0.1";
        if (scope == "cross-origin") http.Request.Headers["Origin"] = "https://example.invalid";
        var workspace = new WorkspaceId(Guid.Parse("00000000-0000-0000-0000-000000000001"));
        var models = Substitute.For<IReadModels>();
        models.GetInstanceById<WorkspaceContents>(workspace.Value, Arg.Any<ReadModelSessionId>())
            .Returns(new WorkspaceContents(workspace, true, [], []));
        var reader = new PersonalOpportunityReader(null!, null!, models, Substitute.For<IItemPriceLookup>(), TimeProvider.System);

        var page = await PersonalOpportunityPage.PersonalOpportunities(workspace, MarketKey.For("eu", "pvp", "horde"), reader,
            new HttpContextAccessor { HttpContext = http }, CancellationToken.None);

        page.Reason.ShouldEqual(scope == "deleted" ? "WorkspaceUnavailable" : "LocalOnly");
        page.Rows.Length.ShouldEqual(0);
        page.SpendableCopper.ShouldBeNull();
    }
}
