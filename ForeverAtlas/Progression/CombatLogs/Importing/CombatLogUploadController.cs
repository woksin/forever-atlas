using Cratis.Arc.Commands;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Progression.CombatLogs.Importing;

[ApiController]
[Route("api/progression/combat-logs/{workspaceId:guid}/upload")]
public class CombatLogUploadController(IReadModels models, ICommandPipeline commands) : ControllerBase
{
    [HttpPost]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Upload(Guid workspaceId)
    {
        var cancellationToken = HttpContext.RequestAborted;
        if (!LocalRequest.IsDirectLoopback(HttpContext) || !LocalRequest.IsSameOrigin(Request) || Request.Headers["X-Combat-Log-Consent"] != "yes")
            return StatusCode(StatusCodes.Status403Forbidden);
        if (!string.Equals(Request.ContentType, "application/octet-stream", StringComparison.OrdinalIgnoreCase) || Request.Headers.ContainsKey("Content-Encoding"))
            return StatusCode(StatusCodes.Status415UnsupportedMediaType);
        if (Request.ContentLength > CombatLogStream.MaximumBytes || HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>() is not { IsReadOnly: false } size)
            return StatusCode(StatusCodes.Status413PayloadTooLarge, new { reason = CombatLogStream.BodyLimitMessage });
        size.MaxRequestBodySize = CombatLogStream.MaximumBytes;

        if (CombatLogOptions.Read(Request.Headers) is not { } options) return BadRequest();
        var workspace = new WorkspaceId(workspaceId);
        if (await models.GetInstanceById<WorkspaceContents>(workspace.Value).WaitAsync(cancellationToken) is not { IsDeleted: false, IsDemo: false } contents)
            return NotFound();
        var characters = await models.Current<CharacterDetail>(character => character.WorkspaceId == workspace).WaitAsync(cancellationToken);
        var roster = CombatLogOptions.Roster(characters.Where(character => contents.CharacterIds.Contains(character.Id.Value)));
        if (roster.Count == 0) return UnprocessableEntity();

        (CombatLogCapture? Capture, string? Refusal) read;
        try
        {
            read = await CombatLogStream.Read(Request.Body, new(options.Year, options.Offset, roster, options.Rules), cancellationToken);
        }
        catch (Microsoft.AspNetCore.Http.BadHttpRequestException error) when (error.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return StatusCode(StatusCodes.Status413PayloadTooLarge, new { reason = CombatLogStream.BodyLimitMessage });
        }
        catch (IOException) when (!cancellationToken.IsCancellationRequested) { return BadRequest(); }
        if (read.Capture is not { } capture)
            return StatusCode(StatusCodes.Status413PayloadTooLarge, new { reason = read.Refusal, limit = read.Refusal == CombatLogStream.BodyLimitMessage ? "bytes" : "contents" });
        if (!capture.HasObservations) return UnprocessableEntity(new { reason = "nothingRecognised" });
        if ((contents.CombatLogIds ?? []).Contains(CombatLogId.For(workspace, capture.Hash))) return NoContent();
        if ((contents.CombatLogIds?.Length ?? 0) >= CombatLogCapture.MaximumFiles)
            return StatusCode(StatusCodes.Status507InsufficientStorage, new { reason = "This workspace cannot retain another combat log." });

        var result = await commands.Execute(new ImportCombatLog(workspace, capture), HttpContext.RequestServices, cancellationToken);
        return result.IsSuccess ? Accepted() : Conflict();
    }
}
