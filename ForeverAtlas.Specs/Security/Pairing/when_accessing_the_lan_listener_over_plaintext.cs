using ForeverAtlas.Security;
using ForeverAtlas.Security.Pairing;
using Microsoft.AspNetCore.Connections.Features;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace ForeverAtlas.Specs.Security.Pairing;

public class when_accessing_the_lan_listener_over_plaintext : Specification
{
    [Theory]
    [InlineData(false, "http")]
    [InlineData(true, "http")]
    [InlineData(false, "https")]
    [InlineData(true, "https")]
    public async Task should_reject_plaintext_even_when_the_scheme_says_https(bool paired, string scheme)
    {
        var status = await StatusForRequest(paired, scheme, hasTls: false, allowInsecureLan: false);

        status.ShouldEqual(StatusCodes.Status403Forbidden);
    }

    [Theory]
    [InlineData(false, "http", false, true)]
    [InlineData(true, "http", false, true)]
    [InlineData(false, "https", true, false)]
    [InlineData(true, "https", true, false)]
    public async Task should_allow_requests_with_tls_or_the_unsafe_override(bool paired, string scheme, bool hasTls, bool allowInsecureLan)
    {
        var status = await StatusForRequest(paired, scheme, hasTls, allowInsecureLan);

        status.ShouldEqual(StatusCodes.Status204NoContent);
    }

    static async Task<int> StatusForRequest(bool paired, string scheme, bool hasTls, bool allowInsecureLan)
    {
        using var fixture = new PairingFixture();
        // Exercise the request guard even if listener provisioning would have rejected this HTTP configuration.
        var access = fixture.Access with { Scheme = scheme, AllowInsecureLan = allowInsecureLan };
        var pairing = fixture.Start(access);
        pairing.SetEnabled(true).ShouldBeTrue();
        var request = new DefaultHttpContext();
        if (hasTls) request.Features.Set(Substitute.For<ITlsHandshakeFeature>());
        request.Connection.LocalPort = access.Port;
        request.Request.Scheme = access.Scheme;
        request.Request.Host = new(access.Host, access.Port);
        request.Request.Method = paired ? HttpMethods.Get : HttpMethods.Post;
        request.Request.Path = paired ? "/api/workspaces" : "/api/device-pairing";
        if (paired)
        {
            var credential = PairingFixture.PairDevice(pairing);
            request.Request.Headers.Cookie = $"ForeverAtlas.Device.8443={credential.Value}";
        }
        else
        {
            request.Request.Headers.Origin = access.Authority;
            request.Request.Headers["X-Forever-Atlas-Request"] = "1";
            request.SetEndpoint(new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(new PairingExchange()), null));
        }
        var boundary = new LoopbackBoundary(http =>
        {
            http.Response.StatusCode = StatusCodes.Status204NoContent;
            return Task.CompletedTask;
        }, Substitute.For<IWebHostEnvironment>(), new ConfigurationBuilder().Build(), new LocalSession(), pairing, fixture.Clock);

        await boundary.InvokeAsync(request);

        return request.Response.StatusCode;
    }
}
