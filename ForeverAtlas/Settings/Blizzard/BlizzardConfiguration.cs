namespace ForeverAtlas.Settings.Blizzard;

/// <summary>Only operator configuration can enable transport or select the OAuth return address.</summary>
public sealed class BlizzardConfiguration
{
    public BlizzardConfiguration(IConfiguration configuration)
    {
        ClientId = configuration["Blizzard:ClientId"];
        ClientSecret = configuration["Blizzard:ClientSecret"];
        Region = (configuration["Blizzard:Region"] ?? "us").Trim().ToLowerInvariant() switch
        {
            "us" => "us", "eu" => "eu", "kr" => "kr", "tw" => "tw", _ => null
        };
        if (Uri.TryCreate(configuration["Blizzard:RedirectUri"], UriKind.Absolute, out var redirect) &&
            redirect.Scheme is "http" or "https" && redirect.Host is "localhost" or "127.0.0.1" or "[::1]" &&
            redirect.AbsolutePath == CallbackPath && redirect.UserInfo.Length == 0 && redirect.Query.Length == 0 &&
            redirect.Fragment.Length == 0 && redirect.Port > 0)
            Redirect = redirect;
    }

    internal const string CallbackPath = "/api/settings/blizzard/callback";
    internal const string ProfileScope = "wow.profile";
    internal static readonly Uri TokenEndpoint = new("https://oauth.battle.net/token");
    internal static readonly Uri AuthorizationEndpoint = new("https://oauth.battle.net/authorize");

    internal string? ClientId { get; }
    internal string? ClientSecret { get; }
    internal string? Region { get; }
    internal Uri? Redirect { get; }
    internal bool Enabled => Region is not null && ValidCredential(ClientId) && ValidCredential(ClientSecret);
    internal string ApiHost => $"{Region}.api.blizzard.com";
    internal string ProfileNamespace => $"profile-forever-{Region}";

    internal bool IsReturnOrigin(HttpRequest request) => Redirect is { } redirect &&
        redirect.Scheme == request.Scheme && redirect.Port == (request.Host.Port ?? (request.IsHttps ? 443 : 80)) &&
        string.Equals(redirect.Host, request.Host.Host, StringComparison.OrdinalIgnoreCase);

    static bool ValidCredential(string? value) => value is { Length: > 0 and <= 512 } &&
        value.All(c => c is >= '!' and <= '~' && c != ':');
}
