using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Arc.Commands;
using ForeverAtlas.Advisor.Chat.Conversations;
using ForeverAtlas.Advisor.Chat.Evidence;
using ForeverAtlas.Advisor.Chat.GroundedChat;
using ForeverAtlas.Advisor.Providers;
using ForeverAtlas.Advisor.Providers.Configuration;
using ForeverAtlas.Advisor.Providers.Privacy;
using ForeverAtlas.Advisor.Providers.Removal;
using ForeverAtlas.Advisor.Tools.WorkspaceReads;
using ForeverAtlas.Diagnostics.Logging;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Barrier;

namespace ForeverAtlas.Advisor;

internal sealed class AdvisorApi(IReadModels models, ICommandPipeline commands, ProviderCredentials credentials,
    AdvisorRuns runs, AdvisorEvidence evidence, AdvisorProvider provider, ConversationStore conversations, TimeProvider clock, ILogger<AdvisorApi> logger, RetiredSources? retired = null)
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { MaxDepth = 8, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };

    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/{workspaceId:guid}", (Guid workspaceId, HttpContext http, AdvisorApi advisor) => advisor.Run(workspaceId, http, advisor.Status));
        group.MapPost("/{workspaceId:guid}/provider", (Guid workspaceId, HttpContext http, AdvisorApi advisor) => advisor.Run(workspaceId, http, advisor.Configure));
        group.MapPost("/{workspaceId:guid}/disable", (Guid workspaceId, HttpContext http, AdvisorApi advisor) => advisor.Run(workspaceId, http, advisor.Disable));
        group.MapPost("/{workspaceId:guid}/privacy", (Guid workspaceId, HttpContext http, AdvisorApi advisor) => advisor.Run(workspaceId, http, advisor.Privacy));
        group.MapPost("/{workspaceId:guid}/preview", (Guid workspaceId, HttpContext http, AdvisorApi advisor) => advisor.Run(workspaceId, http, advisor.Preview));
        group.MapPost("/{workspaceId:guid}/ask", (Guid workspaceId, HttpContext http, AdvisorApi advisor) => advisor.Run(workspaceId, http, advisor.Ask))
            .WithMetadata(new PaidRequest());
    }

    async Task<IResult> Run(WorkspaceId id, HttpContext http, Func<WorkspaceToolScope, AiProviderSettings?, HttpContext, Task<IResult>> operation)
    {
        try
        {
            if (await WorkspaceToolAccess.AuthorizeLocalWorkspace(id, models) is not { } scope) return Results.NotFound();
            var settings = await models.GetInstanceById<AiProviderSettings>(id.Value);
            return runs.IsCurrent(id, settings) ? await operation(scope, settings, http) : Results.Conflict();
        }
        catch (JsonException) { return Results.BadRequest(); }
        catch (BadHttpRequestException exception) when (exception.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
        }
        catch (Exception) when (!http.RequestAborted.IsCancellationRequested)
        {
            // Do not include body text, destinations, credentials, request/response data or exception values.
            ReviewedDiagnostic.Log(logger, LogLevel.Warning, "A local advisor operation failed.");
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    }

    Task<IResult> Status(WorkspaceToolScope scope, AiProviderSettings? settings, HttpContext http)
    {
        var destination = Describe(settings);
        return Task.FromResult(Results.Ok(new { provider = destination, allowed = (int)(settings?.DataClasses ?? AdvisorDataClasses.None) }));
    }

    async Task<IResult> Configure(WorkspaceToolScope scope, AiProviderSettings? settings, HttpContext http)
    {
        var request = await http.Request.ReadFromJsonAsync<ConfigureRequest>(Json, http.RequestAborted);
        if (request is null || ProviderDestination.Parse(request.Kind, request.Origin) is not { } destination ||
            request.Model is not { Length: > 0 and <= 100 } model || model.Any(ch => !char.IsAsciiLetterOrDigit(ch) && ch is not ('.' or '_' or '-' or ':' or '/')) ||
            (destination.Local ? !string.IsNullOrEmpty(request.ApiKey) || !ProviderDestination.IsLocalModel(model) :
                !IsSafeCloudConfiguration(request.ApiKey, model, destination.Host.Value)))
            return Results.BadRequest();

        var revision = Guid.NewGuid();
        var credential = destination.Local ? null : credentials.Store(request.ApiKey!);
        var configuration = new AiProviderConfigured(request.Kind, destination.Host, destination.Port, new(model), credential, revision);
        var result = await commands.Execute(new ConfigureAiProvider(scope.WorkspaceId, configuration), http.RequestServices, http.RequestAborted);
        if (!result.IsSuccess)
        {
            RemoveCredential(credential);
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
        runs.SettingsChanged(scope.WorkspaceId, revision);
        RemoveCredential(settings?.CredentialId);
        return Results.Accepted();
    }

    async Task<IResult> Disable(WorkspaceToolScope scope, AiProviderSettings? settings, HttpContext http)
    {
        if (settings?.Kind is null) return Results.NoContent();
        var revision = Guid.NewGuid();
        var result = await commands.Execute(new RemoveAiProvider(scope.WorkspaceId, revision), http.RequestServices, http.RequestAborted);
        if (!result.IsSuccess) return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        runs.SettingsChanged(scope.WorkspaceId, revision);
        RemoveCredential(settings.CredentialId);
        return Results.Accepted();
    }

    async Task<IResult> Privacy(WorkspaceToolScope scope, AiProviderSettings? settings, HttpContext http)
    {
        var request = await http.Request.ReadFromJsonAsync<PrivacyRequest>(Json, http.RequestAborted);
        if (request is null || (request.Allowed & ~AdvisorDataClasses.All) != 0) return Results.BadRequest();
        var revision = Guid.NewGuid();
        var result = await commands.Execute(new SetAiPrivacySettings(scope.WorkspaceId, request.Allowed, revision), http.RequestServices, http.RequestAborted);
        if (!result.IsSuccess) return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        runs.SettingsChanged(scope.WorkspaceId, revision);
        return Results.Accepted();
    }

    async Task<IResult> Preview(WorkspaceToolScope scope, AiProviderSettings? settings, HttpContext http)
    {
        if (settings is null || Describe(settings) is not { } destination) return Results.Conflict();
        var request = await http.Request.ReadFromJsonAsync<PreviewRequest>(Json, http.RequestAborted);
        if (request is null || request.Question is not { Length: > 0 and <= 2000 } question || string.IsNullOrWhiteSpace(question) ||
            request.DataClasses == AdvisorDataClasses.None || (request.DataClasses & ~settings.DataClasses) != 0) return Results.BadRequest();

        var sources = await evidence.Collect(scope, request.DataClasses, http.RequestAborted);
        var input = JsonSerializer.Serialize(new { question, untrustedObservations = sources }, Json);
        if (Encoding.UTF8.GetByteCount(input) > 44_000) return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
        var preview = runs.Add(scope.WorkspaceId, settings.Revision, question, sources, input);
        return Results.Ok(new { preview.Id, preview.ExpiresAt, preview.Question, preview.Evidence, Provider = destination });
    }

    async Task<IResult> Ask(WorkspaceToolScope scope, AiProviderSettings? settings, HttpContext http)
    {
        if (settings?.Kind is null) return Results.Conflict();
        var request = await http.Request.ReadFromJsonAsync<AskRequest>(Json, http.RequestAborted);
        if (request is not { Consent: true }) return Results.BadRequest();
        if (runs.Consume(request.PreviewId, scope.WorkspaceId, settings.Revision) is not { } preview) return Results.Conflict();
        var consentedAt = clock.GetUtcNow();
        var answer = await provider.Ask(settings, preview, http.RequestAborted);
        if (answer is null) return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        ReviewedDiagnostic.Log(logger, LogLevel.Information,
            $"Local advisor completed a consented request with {preview.Evidence.Length} sources and {answer.DiscardedCitations} discarded citations.");
        if (request.SaveConversation && Describe(settings) is { } destination)
        {
            var saved = await SaveConversation(preview, answer, destination, consentedAt, http.RequestAborted);
            answer = answer with { ConversationSaved = saved };
        }
        return Results.Ok(answer);
    }

    async Task<bool> SaveConversation(AdvisorPreview preview, AdvisorAnswer answer, ProviderDescription destination, DateTimeOffset consentedAt, CancellationToken token)
    {
        var answeredAt = clock.GetUtcNow();
        var title = string.Concat(preview.Question.Trim().EnumerateRunes().Take(50)).ReplaceLineEndings(" ").Trim();
        var conversation = new SavedConversation(preview.Id, title, preview.Question, preview.Evidence, answer, destination, consentedAt, answeredAt, answeredAt);
        try { return await conversations.Save(preview.WorkspaceId, conversation, models, token, retired); }
        catch (Exception) when (!token.IsCancellationRequested)
        {
            ReviewedDiagnostic.Log(logger, LogLevel.Warning, "A completed advisor conversation could not be saved locally.");
            return false;
        }
    }

    void RemoveCredential(ProviderCredentialId? credential)
    {
        try { credentials.Remove(credential); }
        catch (Exception) { ReviewedDiagnostic.Log(logger, LogLevel.Warning, "A superseded advisor credential could not be deleted from the local store."); }
    }

    static bool IsSafeCloudConfiguration(string? key, string model, string host) =>
        key is { Length: >= 8 and <= 2048 } && key.All(ch => ch is >= '!' and <= '~') &&
        !model.Contains(key, StringComparison.Ordinal) && !host.Contains(key, StringComparison.OrdinalIgnoreCase);

    static ProviderDescription? Describe(AiProviderSettings? settings) =>
        settings is { Kind: { } kind, Host: { } host, Port: { } port, Model: { } model }
            ? new((int)kind, new ProviderDestination(host, port, kind == AiProviderKind.Ollama).Authority, model.Value, kind == AiProviderKind.Ollama) : null;

    sealed record ConfigureRequest(AiProviderKind Kind, string? Origin, string? Model, string? ApiKey);
    sealed record PrivacyRequest(AdvisorDataClasses Allowed);
    sealed record PreviewRequest(string? Question, AdvisorDataClasses DataClasses);
    sealed record AskRequest(Guid PreviewId, bool Consent, bool SaveConversation = false);
}
