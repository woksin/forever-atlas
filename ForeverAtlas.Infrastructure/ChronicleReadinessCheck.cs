using ForeverAtlas.Infrastructure.Http;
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
    const int MaxResponseBytes = 256;

    /// <inheritdoc/>
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        using var client = httpClientFactory.CreateClient(nameof(ChronicleReadinessCheck));
        using var response = await client.GetAsync(configuration[ConfigurationKey], HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (!response.IsSuccessStatusCode) return HealthCheckResult.Unhealthy();

        try
        {
            var status = await BoundedHttpResponse.ReadPlainText(response.Content, MaxResponseBytes, cancellationToken);
            return status.Trim() == "Healthy" ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
        }
        catch (InvalidDataException)
        {
            return HealthCheckResult.Unhealthy();
        }
    }
}
