using System.Text.Json;
using System.Text.Json.Serialization;
using ForeverAtlas.Advisor.Tools.WorkspaceReads;
using ForeverAtlas.Diagnostics.Logging;
using ForeverAtlas.Exporting;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Advisor.Chat.Conversations;

internal sealed class ConversationHistoryApi(IReadModels models, ConversationStore store, ILogger<ConversationHistoryApi> logger)
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { MaxDepth = 4, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };

    public static void Map(RouteGroupBuilder advisor)
    {
        var history = advisor.MapGroup("/{workspaceId:guid}/conversations");
        history.MapGet("", (Guid workspaceId, HttpContext http, ConversationHistoryApi api) => api.List(workspaceId, http))
            .WithMetadata(new ExportAudienceAttribute(ExportAudience.Private));
        history.MapGet("/{id:guid}", (Guid workspaceId, Guid id, HttpContext http, ConversationHistoryApi api) => api.Open(workspaceId, id, http))
            .WithMetadata(new ExportAudienceAttribute(ExportAudience.Private));
        history.MapPost("/{id:guid}/rename", (Guid workspaceId, Guid id, HttpContext http, ConversationHistoryApi api) => api.Rename(workspaceId, id, http))
            .WithMetadata(new NotAnExportAttribute("Renames a stored local conversation."));
        history.MapPost("/{id:guid}/delete", (Guid workspaceId, Guid id, HttpContext http, ConversationHistoryApi api) => api.Delete(workspaceId, id, http))
            .WithMetadata(new NotAnExportAttribute("Deletes a stored local conversation."));
    }

    Task<IResult> List(WorkspaceId workspace, HttpContext http) => Run(workspace, http, async token =>
        Results.Ok(await store.List(workspace, token)));

    Task<IResult> Open(WorkspaceId workspace, Guid id, HttpContext http) => Run(workspace, http, async token =>
        await store.Get(workspace, id, token) is { } conversation ? Results.Ok(conversation) : Results.NotFound());

    Task<IResult> Rename(WorkspaceId workspace, Guid id, HttpContext http) => Run(workspace, http, async token =>
    {
        RenameRequest? request;
        try { request = await http.Request.ReadFromJsonAsync<RenameRequest>(Json, token); }
        catch (JsonException) { return Results.BadRequest(); }
        var title = request?.Title?.Trim();
        if (title is not { Length: > 0 and <= 100 } || title.Any(char.IsControl)) return Results.BadRequest();
        return await store.Rename(workspace, id, title, token) is { } updated ? Results.Ok(updated) : Results.NotFound();
    });

    Task<IResult> Delete(WorkspaceId workspace, Guid id, HttpContext http) => Run(workspace, http, token =>
    {
        token.ThrowIfCancellationRequested();
        store.Delete(workspace, id);
        return Task.FromResult(Results.NoContent());
    });

    async Task<IResult> Run(WorkspaceId workspace, HttpContext http, Func<CancellationToken, Task<IResult>> operation)
    {
        try
        {
            if (await WorkspaceToolAccess.AuthorizeLocalWorkspace(workspace, models) is null) return Results.NotFound();
            return await operation(http.RequestAborted);
        }
        catch (BadHttpRequestException error) when (error.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
        }
        catch (Exception) when (!http.RequestAborted.IsCancellationRequested)
        {
            ReviewedDiagnostic.Log(logger, LogLevel.Warning, "A local advisor history operation failed.");
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    }

    sealed record RenameRequest(string? Title);
}
