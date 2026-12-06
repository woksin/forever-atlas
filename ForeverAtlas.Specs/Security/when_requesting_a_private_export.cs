using System.Net;
using ForeverAtlas.Advisor;
using ForeverAtlas.Exporting;
using ForeverAtlas.Security;
using ForeverAtlas.Security.Pairing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace ForeverAtlas.Specs.Security;

public class when_requesting_a_private_export : Specification
{
    [Theory]
    [InlineData("GET", "Referer", "http://127.0.0.1:5000/settings", false, false, false, StatusCodes.Status204NoContent)]
    [InlineData("GET", "Sec-Fetch-Site", "same-origin", false, false, false, StatusCodes.Status204NoContent)]
    [InlineData("POST", "Origin", "http://127.0.0.1:5000", false, false, false, StatusCodes.Status204NoContent)]
    [InlineData("GET", null, null, false, false, false, StatusCodes.Status403Forbidden)]
    [InlineData("GET", "Origin", "https://other.example", false, false, false, StatusCodes.Status403Forbidden)]
    [InlineData("POST", "Sec-Fetch-Site", "same-origin", false, false, false, StatusCodes.Status403Forbidden)]
    [InlineData("POST", "Origin", "http://127.0.0.1:5000", true, false, false, StatusCodes.Status403Forbidden)]
    [InlineData("POST", "Origin", "http://127.0.0.1:5000", false, true, false, StatusCodes.Status403Forbidden)]
    [InlineData("POST", null, null, false, false, true, StatusCodes.Status204NoContent)]
    [InlineData("POST", null, null, true, false, true, StatusCodes.Status403Forbidden)]
    [InlineData("POST", null, null, false, true, true, StatusCodes.Status403Forbidden)]
    public async Task should_require_direct_loopback_and_same_origin(string method, string? header, string? value, bool remote, bool forwarded, bool mcp, int statusCode)
    {
        var http = new DefaultHttpContext();
        http.Connection.LocalIpAddress = IPAddress.Loopback;
        http.Connection.RemoteIpAddress = remote ? IPAddress.Parse("192.0.2.10") : IPAddress.Loopback;
        http.Connection.LocalPort = 5000;
        http.Request.Host = new HostString("127.0.0.1", 5000);
        http.Request.Scheme = "http";
        http.Request.Method = method;
        http.Request.Path = "/api/sample/export";
        http.Request.Headers["X-Forever-Atlas-Request"] = "1";
        if (header is not null) http.Request.Headers[header] = value;
        if (forwarded) http.Request.Headers["X-Forwarded-For"] = "127.0.0.1";
        object[] metadata = mcp ? [new LocalBoundary(true), new ExportAudienceAttribute(ExportAudience.Private)] : [new ExportAudienceAttribute(ExportAudience.Private)];
        http.SetEndpoint(new Endpoint(null, new EndpointMetadataCollection(metadata), null));

        var session = new LocalSession();
        session.IssueCookie(http, 5000);
        http.Request.Headers.Cookie = http.Response.Headers.SetCookie.ToString().Split(';', 2)[0];
        var environment = Substitute.For<IWebHostEnvironment>();
        environment.EnvironmentName.Returns(Environments.Production);
        var pairing = new DevicePairing(null, TimeProvider.System, NullLogger<DevicePairing>.Instance);
        var boundary = new LoopbackBoundary(Complete, environment, new ConfigurationBuilder().Build(), session, pairing, TimeProvider.System);

        await boundary.InvokeAsync(http);

        http.Response.StatusCode.ShouldEqual(statusCode);
    }

    static Task Complete(HttpContext http)
    {
        http.Response.StatusCode = StatusCodes.Status204NoContent;
        return Task.CompletedTask;
    }
}
