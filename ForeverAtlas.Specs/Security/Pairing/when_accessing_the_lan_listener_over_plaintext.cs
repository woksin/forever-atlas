using ForeverAtlas.Security;
using ForeverAtlas.Security.Pairing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace ForeverAtlas.Specs.Security.Pairing;

public class when_accessing_the_lan_listener_over_plaintext : Specification
{
    [Theory]
    [InlineData(false, false, StatusCodes.Status403Forbidden)]
    [InlineData(true, false, StatusCodes.Status403Forbidden)]
    [InlineData(false, true, StatusCodes.Status204NoContent)]
    [InlineData(true, true, StatusCodes.Status204NoContent)]
    public async Task should_only_allow_pairing_and_device_requests_with_the_unsafe_override(bool paired, bool allowInsecureLan, int status)
    {
        using var fixture = new PairingFixture();
        // Exercise the request guard even if listener provisioning would have rejected this HTTP configuration.
        var access = fixture.Access with { Scheme = "http", AllowInsecureLan = allowInsecureLan };
        var pairing = fixture.Start(access);
        pairing.SetEnabled(true).ShouldBeTrue();
        var request = new DefaultHttpContext();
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
        }, Substitute.For<IWebHostEnvironment>(), new ConfigurationBuilder().Build(), new LocalSession(), pairing);

        await boundary.InvokeAsync(request);

        request.Response.StatusCode.ShouldEqual(status);
    }
}
