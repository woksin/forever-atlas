using System.Net;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.AspNetCore.Mvc;
using WorkspaceEntry = ForeverAtlas.Workspaces.Workspace.Listing.Workspace;

namespace ForeverAtlas.Accounts.Import.Stress;

/// <summary>
/// The development-only way to create the synthetic stress workspace (B-390, ADR 0197). It answers 404 unless the
/// host runs in Development, the stress setting is on and the request is local. It refuses to write into a store that
/// holds a real workspace, so load data and a player's data never share a store.
/// </summary>
/// <param name="environment">The host environment.</param>
/// <param name="configuration">The configuration.</param>
/// <param name="readModels">The read models.</param>
/// <param name="eventLog">The event log the fixture is appended to.</param>
/// <param name="clock">The clock.</param>
[ApiController]
[Route("api/dev/stress-workspace")]
public class StressWorkspaceController(
    IHostEnvironment environment, IConfiguration configuration, IReadModels readModels, IEventLog eventLog, TimeProvider clock) : ControllerBase
{
    /// <summary>Generates the stress workspace.</summary>
    /// <param name="profile">"full" (default) or "smoke".</param>
    /// <param name="cancellationToken">Stops the generation between appends.</param>
    /// <returns>What was generated, or why nothing was.</returns>
    [HttpPost]
    public async Task<IActionResult> Generate([FromQuery] string? profile)
    {
        var cancellationToken = HttpContext.RequestAborted;
        if (!StressWorkspace.IsEnabled(environment, configuration) || !IsLoopbackRequest()) return NotFound();
        if (StressProfile.Named(profile) is not { IsValid: true } size) return BadRequest("Unknown profile. Use full or smoke.");

        var workspaces = await readModels.Current<WorkspaceEntry>();
        if (workspaces.Any(workspace => !workspace.IsDemo))
            return Conflict("This store holds a real workspace. Generate the stress workspace in a disposable development store only.");
        if (await readModels.GetInstanceById<WorkspaceContents>(StressWorkspace.Id.Value) is not null)
            return Conflict("The stress workspace was already generated in this store. Start from an empty development store to generate it again.");

        var events = 0L;
        foreach (var batch in StressFixture.Batches(size, clock.GetUtcNow()))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var appended = await eventLog.AppendMany(batch);
            if (!appended.IsSuccess)
                return StatusCode(StatusCodes.Status500InternalServerError, $"Appending failed after {events} events. Discard this store.");
            events += batch.Count;
        }

        return Ok(new
        {
            workspaceId = StressWorkspace.Id.Value,
            name = StressWorkspace.Name,
            synthetic = true,
            characters = size.Characters,
            stacks = size.Stacks,
            priceObservations = size.PriceObservations,
            historyWeeks = size.HistoryWeeks,
            events
        });
    }

    bool IsLoopbackRequest() => IsLocalHost(Request.Host.Host) && HttpContext.Connection.RemoteIpAddress is { } client &&
        (IPAddress.IsLoopback(client) || (client.IsIPv4MappedToIPv6 && IPAddress.IsLoopback(client.MapToIPv4())));

    static bool IsLocalHost(string host) => host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || host is "127.0.0.1" or "[::1]" or "::1";
}
