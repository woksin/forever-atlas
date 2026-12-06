using Cratis.Arc.Authorization;
using Cratis.Monads;
using ForeverAtlas.Security;

namespace ForeverAtlas.Settings.Updates.Checking;

/// <summary>Checks public metadata only when requested by an authorized browser session.</summary>
[Command]
public sealed record CheckForNewerRelease(ReleaseChannel Channel)
{
    public async Task<Result<ReleaseCheckResult, AuthorizationResult>> Handle(IHttpContextAccessor requests, IConfiguration configuration)
    {
        // Require a mutation that passed the local/paired browser session and origin checks.
        if (requests.HttpContext is not { } http || http.Features.Get<AuthorizedBrowserMutation>() is null)
            return AuthorizationResult.Failure("A valid browser session is required.");

        var enabled = configuration["ReleaseCheck:Enabled"];
        if (enabled is not null && !(bool.TryParse(enabled, out var value) && value))
            return new ReleaseCheckResult(ReleaseCheckStatus.Disabled);

        return Channel is ReleaseChannel.Stable or ReleaseChannel.Beta
            ? await PublicReleaseFeed.Check(Channel, configuration["ReleaseCheck:FeedUrl"], http.RequestAborted)
            : new ReleaseCheckResult(ReleaseCheckStatus.Unavailable);
    }
}

public enum ReleaseChannel
{
    Stable,
    Beta,
}

public enum ReleaseCheckStatus
{
    Disabled,
    Unavailable,
    NoNewerRelease,
    NewerRelease,
}

public sealed record ReleaseCheckResult(ReleaseCheckStatus Status, PublishedRelease? Release = null);

public sealed record PublishedRelease(string Tag, string? Name, bool Prerelease, DateTimeOffset PublishedAt, string Url);
