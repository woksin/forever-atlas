using System.Net;
using System.Text.Json.Nodes;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Diagnostics;
using ForeverAtlas.Diagnostics.Health;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using ControllerQueryPerformerProvider = Cratis.Arc.Queries.ControllerBased.QueryPerformerProvider;

namespace ForeverAtlas.Specs.Diagnostics.Health;

public class when_reading_diagnostics_health : Specification
{
    const string HealthPath = "/api/diagnostics/health";

    [Theory]
    [InlineData("127.0.0.1", false, StatusCodes.Status200OK)]
    [InlineData("192.0.2.1", false, StatusCodes.Status404NotFound)]
    [InlineData("127.0.0.1", true, StatusCodes.Status404NotFound)]
    public async Task should_return_uncached_checks_only_for_direct_loopback(string remoteAddress, bool forwarded, int status)
    {
        await using var app = BuildApp();
        app.MapControllers();
        var endpoint = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .Single(endpoint => endpoint.RoutePattern.RawText?.TrimStart('/') == HealthPath.TrimStart('/') &&
                endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.Contains(HttpMethods.Get) == true);
        await using var scope = app.Services.CreateAsyncScope();
        await using var body = new MemoryStream();
        var http = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        http.SetEndpoint(endpoint);
        http.Request.Path = HealthPath;
        http.Request.Method = HttpMethods.Get;
        http.Request.Scheme = "http";
        http.Request.Host = new HostString("localhost");
        http.Connection.LocalIpAddress = IPAddress.Loopback;
        http.Connection.RemoteIpAddress = IPAddress.Parse(remoteAddress);
        if (forwarded) http.Request.Headers["X-Forwarded-Proto"] = "http";
        http.Response.Body = body;

        await endpoint.RequestDelegate!(http);

        http.Response.StatusCode.ShouldEqual(status);
        (http.Response.GetTypedHeaders().CacheControl is { NoStore: true }).ShouldBeTrue();
        body.Position = 0;
        var json = body.Length == 0 ? null : await JsonNode.ParseAsync(body);
        var chronicleStatus = json?["chronicle"]?["status"]?.GetValue<string>();
        chronicleStatus.ShouldEqual(status == StatusCodes.Status200OK ? "Healthy" : null);
    }

    [Fact]
    public async Task should_not_expose_the_health_action_through_arc_query_dispatch()
    {
        await using var app = BuildApp();

        var performers = app.Services.GetRequiredService<ControllerQueryPerformerProvider>().Performers;

        performers.Where(performer => performer.Type == typeof(DiagnosticsHealthController)).ShouldBeEmpty();
    }

    static WebApplication BuildApp()
    {
        // Run the MVC endpoint with Arc's filters, without starting a listener or Chronicle.
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(DiagnosticsHealthController).Assembly.GetName().Name
        });
        builder.AddCratisArc();
        builder.Services.AddHealthChecks().AddCheck("chronicle", () => HealthCheckResult.Healthy());
        builder.Services.AddSingleton(Substitute.For<IReadModels>());
        builder.Services.AddScoped(_ => new ForeverAtlasDbContext(new DbContextOptions<ForeverAtlasDbContext>()));
        builder.Services.AddScoped<DiagnosticsSnapshot>();
        return builder.Build();
    }
}
