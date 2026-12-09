using System.Text;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Workspaces.Workspace.Erasure.Barrier;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Workspaces.PlayersMet;

[ApiController]
[Route("api/workspaces/{workspaceId:guid}/players-met")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PlayersMetController(PlayersMetStore store, IReadModels models, IEventLog log, TimeProvider clock) : ControllerBase
{
    const string ImportSizeMessage = "A Players Met upload may not exceed 16 MiB.";

    // Called only after regular account import succeeds; never sends names back in a preview or through a command audit.
    [HttpPost("import")]
    public async Task<IActionResult> Import(Guid workspaceId)
    {
        var token = HttpContext.RequestAborted;
        if (!LocalRequest.IsDirectLoopback(HttpContext) ||
            !LocalRequest.IsSameOrigin(Request, requireOrigin: false) || Request.Headers["X-Atlas-Players-Met"] != "import")
            return StatusCode(403);
        var limit = LuaParseLimits.Default.MaxInputBytes;
        if (Request.ContentType != "application/octet-stream" || Request.Headers.ContainsKey("Content-Encoding")) return StatusCode(415);
        if (Request.ContentLength > limit || HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>() is not { IsReadOnly: false } body)
            return StatusCode(413, new { reason = ImportSizeMessage });
        body.MaxRequestBodySize = limit;

        var retired = HttpContext.RequestServices?.GetService<RetiredSources>();
        if (retired is not null && await retired.IsRetired(new WorkspaceId(workspaceId))) return NoContent();

        // Reject privately before interpreting the section, then check again under the write lock after parsing.
        if (await PlayersMetWorkspaces.Active(workspaceId, models, token) is not { PlayersMet.Enabled: true }) return NoContent();
        (PlayersMetCapture? Capture, string? Refusal) read;
        try { read = await ReadCapture(token); }
        catch (Microsoft.AspNetCore.Http.BadHttpRequestException error) when (error.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return StatusCode(413, new { reason = ImportSizeMessage });
        }
        if (read.Refusal is { } refusal) return BadRequest(new { reason = refusal });
        if (read.Capture is not { } capture) return NoContent();
        return await Manage(async () =>
        {
            if (retired is not null && await retired.IsRetired(new WorkspaceId(workspaceId))) return NoContent();
            if (await PlayersMetWorkspaces.Active(workspaceId, models, token) is not { PlayersMet: { Enabled: true } consent }) return NoContent();
            var batchId = ImportBatchId.For(new WorkspaceId(workspaceId), capture.BatchId);
            var batch = await PlayersMetWorkspaces.Committed<ImportBatch>(batchId.Value, models, token);
            if (batch is not { IsDemo: false, SourceName.Value: "forever-atlas-addon" } || batch.WorkspaceId.Value != workspaceId) return Conflict();
            var now = clock.GetUtcNow();
            var removed = store.Import(workspaceId, capture.Encounters, consent.CaptureAfter.ToUnixTimeSeconds(), now);
            return removed == 0 ? NoContent() : await Append(workspaceId, new PlayersMetExpired(now, removed));
        }, token, requireOrigin: false);
    }

    async Task<(PlayersMetCapture? Capture, string? Refusal)> ReadCapture(CancellationToken token)
    {
        using var reader = new StreamReader(Request.Body, LuaDataParser.Utf8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
        try
        {
            var parsed = LuaDataParser.Parse(await reader.ReadToEndAsync(token), LuaParseLimits.Default);
            if (parsed.Error is { } error) return (null, $"The Players Met file could not be read ({error.Reason}).");
            return PlayersMetCapture.Read(parsed.Values!);
        }
        catch (DecoderFallbackException) { return (null, "The Players Met file must use UTF-8."); }
    }

    async Task<IActionResult> Append(Guid workspace, object fact) =>
        await PlayersMetWorkspaces.Record(log, workspace, fact) ? NoContent() : StatusCode(503);

    async Task<IActionResult> Manage(Func<Task<IActionResult>> action, CancellationToken token, bool requireOrigin = true)
    {
        if (!LocalRequest.IsDirectLoopback(HttpContext) || !LocalRequest.IsSameOrigin(Request, requireOrigin)) return NotFound();
        try { return await store.Locked(action, token); }
        catch (Exception error) when (PlayersMetWorkspaces.StorageFailure(error)) { return StatusCode(503); }
    }
}
