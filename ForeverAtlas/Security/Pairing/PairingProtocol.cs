using System.Globalization;
using System.Text.Json;

namespace ForeverAtlas.Security.Pairing;

internal sealed class PairingShell { }
internal sealed class PairingExchange { }

/// <summary>Keep both sides of the secret exchange out of Arc command causation and Chronicle.</summary>
internal static class PairingProtocol
{
    public const string ManagementPath = "/api/security/pairing";

    public static void MapPairing(this WebApplication app)
    {
        app.MapPost(ManagementPath + "/code", IssueCode);
        app.MapPost("/api/device-pairing", ExchangeCode).WithMetadata(new PairingExchange());
    }

    public static bool CanManage(HttpContext? http, bool write) => http is not null && LocalRequest.IsDirectLoopback(http) &&
        LocalRequest.IsSameOrigin(http.Request, requireOrigin: write);

    public static string? ReadCookie(HttpRequest request, int port) => request.Cookies[CookieName(port)];

    static IResult IssueCode(HttpContext http, DevicePairing pairing) =>
        CanManage(http, write: true) && pairing.CreateCode() is { } code ? Results.Ok(new { code }) : Results.Conflict();

    static async Task<IResult> ExchangeCode(HttpContext http, DevicePairing pairing)
    {
        var refusal = LocalRequest.LimitJsonBody(http, 1024);
        if (refusal != 0) return Results.StatusCode(refusal);

        ExchangeInput? input;
        try
        {
            input = await http.Request.ReadFromJsonAsync<ExchangeInput>(http.RequestAborted);
        }
        catch (JsonException) { return Results.BadRequest(); }
        catch (BadHttpRequestException error) { return Results.StatusCode(error.StatusCode); }

        switch (pairing.Pair(input?.Code, input?.Name, out var credential))
        {
            case PairingOutcome.Paired:
                var issued = credential!;
                http.Response.Cookies.Append(CookieName(pairing.Access!.Port), issued.Value, new()
                {
                    HttpOnly = true,
                    SameSite = SameSiteMode.Strict,
                    Secure = http.Request.IsHttps,
                    Path = "/",
                    Expires = issued.AbsoluteExpiresAt
                });
                return Results.NoContent();
            case PairingOutcome.Refused: return Results.StatusCode(StatusCodes.Status403Forbidden);
            case PairingOutcome.Locked: return Results.StatusCode(StatusCodes.Status429TooManyRequests);
            case PairingOutcome.StorageFailure: return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            default: throw new InvalidOperationException("Unknown device pairing outcome.");
        }
    }

    static string CookieName(int port) => "ForeverAtlas.Device." + port.ToString(CultureInfo.InvariantCulture);

    sealed record ExchangeInput(string? Code, string? Name);
}
