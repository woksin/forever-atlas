using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Microsoft.Extensions.Hosting;

/// <summary>
/// Checks the private Chronicle readiness listener without returning its diagnostics to the browser.
/// </summary>
/// <param name="configuration">Deployment configuration.</param>
/// <param name="httpClientFactory">Factory for the readiness client.</param>
internal sealed class ChronicleReadinessCheck(IConfiguration configuration, IHttpClientFactory httpClientFactory) : IHealthCheck
{
    internal const string ConfigurationKey = "HealthChecks:ChronicleReadinessUrl";

    /// <inheritdoc/>
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        using var client = httpClientFactory.CreateClient(nameof(ChronicleReadinessCheck));
        using var response = await client.GetAsync(configuration[ConfigurationKey], cancellationToken);
        return response.IsSuccessStatusCode && (await response.Content.ReadAsStringAsync(cancellationToken)).Trim() == "Healthy"
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy();
    }
}
