using System.Text;
using System.Text.Json;
using ForeverAtlas.Settings.SetupVault;
using System.Text.Json.Serialization;
using Cratis.Arc.Commands;
using ForeverAtlas.Advisor.Chat.Conversations;
using ForeverAtlas.Advisor.Chat.Evidence;
using ForeverAtlas.Advisor.Chat.GroundedChat;
using ForeverAtlas.Advisor.Providers;
using ForeverAtlas.Advisor.Providers.Configuration;
using ForeverAtlas.Advisor.Providers.Consent;
using ForeverAtlas.Advisor.Providers.Privacy;
using ForeverAtlas.Advisor.Providers.Removal;
using ForeverAtlas.Advisor.Tools.WorkspaceReads;
using ForeverAtlas.Diagnostics.Logging;
using ForeverAtlas.Exporting;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Barrier;

namespace ForeverAtlas.Advisor;

internal sealed class AdvisorApi(IReadModels models, ICommandPipeline commands, ProviderCredentials credentials,
    AdvisorRuns runs, AdvisorBudget budget, AdvisorEvidence evidence, AdvisorProvider provider, ConversationStore conversations, TimeProvider clock, ILogger<AdvisorApi> logger, RetiredSources? retired = null)
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { MaxDepth = 8, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };

    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/{workspaceId:guid}", (Guid workspaceId, HttpContext http, AdvisorApi advisor) => advisor.Run(workspaceId, http, advisor.Status))
            .WithMetadata(new NotAnExportAttribute("Reads local provider configuration and budget status."));
        group.MapPost("/{workspaceId:guid}/provider", (Guid workspaceId, HttpContext http, AdvisorApi advisor) => advisor.Run(workspaceId, http, advisor.Configure))
            .WithMetadata(new AdvisorSettingsWrite(), new NotAnExportAttribute("Configures a provider without sending data."));
        group.MapPost("/{workspaceId:guid}/disable", (Guid workspaceId, HttpContext http, AdvisorApi advisor) => advisor.Run(workspaceId, http, advisor.Disable))
            .WithMetadata(new AdvisorSettingsWrite(StopsSends: true), new NotAnExportAttribute("Disables the local provider configuration."));
        group.MapPost("/{workspaceId:guid}/privacy", (Guid workspaceId, HttpContext http, AdvisorApi advisor) => advisor.Run(workspaceId, http, advisor.Privacy))
            .WithMetadata(new AdvisorSettingsWrite(), new NotAnExportAttribute("Updates allowed data classes without sending data."));
        group.MapPost("/{workspaceId:guid}/consent", (Guid workspaceId, HttpContext http, AdvisorApi advisor) => advisor.Run(workspaceId, http, advisor.Consent))
            .WithMetadata(new AdvisorSettingsWrite(), new NotAnExportAttribute("Records local provider consent without sending data."));
        group.MapPost("/{workspaceId:guid}/revoke", (Guid workspaceId, HttpContext http, AdvisorApi advisor) => advisor.Run(workspaceId, http, advisor.Revoke))
            .WithMetadata(new AdvisorSettingsWrite(StopsSends: true), new NotAnExportAttribute("Revokes local provider consent."));
        group.MapPost("/{workspaceId:guid}/preview", (Guid workspaceId, HttpContext http, AdvisorApi advisor) => advisor.Run(workspaceId, http, advisor.Preview))
            .WithMetadata(new ExportAudienceAttribute(ExportAudience.Shareable));
        group.MapPost("/{workspaceId:guid}/ask", (Guid workspaceId, HttpContext http, AdvisorApi advisor) => advisor.Run(workspaceId, http, advisor.Ask))
            .WithMetadata(new ExportAudienceAttribute(ExportAudience.Shareable));
    }

    internal async Task<IResult> Run(WorkspaceId id, HttpContext http, Func<WorkspaceToolScope, AiProviderSettings?, HttpContext, Task<IResult>> operation)
    {
        try
        {
            if (await WorkspaceToolAccess.AuthorizeLocalWorkspace(id, models) is not { } scope) return Results.NotFound();
            var settings = await models.GetInstanceById<AiProviderSettings>(id.Value);
            if (settings is not null && settings.Id != id) return Results.NotFound();
            var stopsSends = http.GetEndpoint()?.Metadata.GetMetadata<AdvisorSettingsWrite>()?.StopsSends == true;
            return stopsSends || runs.IsCurrent(id, settings) ? await operation(scope, settings, http) : Results.Conflict();
        }
        catch (JsonException) { return Results.BadRequest(); }
        catch (BadHttpRequestException exception) when (exception.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
        }
        catch (Exception error) when (!http.RequestAborted.IsCancellationRequested)
        {
            // Do not include body text, destinations, credentials, request/response data or exception values.
            ReviewedDiagnostic.Log(logger, LogLevel.Warning, "A local advisor operation failed.");
            return Unavailable(http, error);
        }
    }

    static IResult Unavailable(HttpContext http, Exception error)
    {
        if (HttpMethods.IsGet(http.Request.Method) && WorkspaceStorageExceptionResponseMapper.MapChronicleFailure(error) is { } response)
        {
            foreach (var (header, value) in response.Headers) http.Response.Headers[header] = value;
            return Results.Json(new { errorCode = response.ErrorCode }, statusCode: (int)response.StatusCode);
        }

        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }

    internal Task<IResult> Status(WorkspaceToolScope scope, AiProviderSettings? settings, HttpContext http)
    {
        var destination = Describe(settings);
        var consent = MatchingConsent(settings);
        return Task.FromResult(Results.Ok(new
        {
            provider = destination,
            configurationRevision = settings?.Revision,
            allowed = (int)(settings?.DataClasses ?? AdvisorDataClasses.None),
            consent = consent is null ? null : new { host = consent.Host.Value, consent.ConsentedAt },
            consentRequired = ConsentRequired(settings),
            remainingToday = budget.RemainingToday(scope.WorkspaceId)
        }));
    }

    internal async Task<IResult> Configure(WorkspaceToolScope scope, AiProviderSettings? settings, HttpContext http)
    {
        var request = await http.Request.ReadFromJsonAsync<ConfigureRequest>(Json, http.RequestAborted);
        if (request is null || ProviderDestination.Parse(request.Kind, request.Origin) is not { } destination ||
            request.Model is not { Length: > 0 and <= 100 } model || model.Any(ch => !char.IsAsciiLetterOrDigit(ch) && ch is not ('.' or '_' or '-' or ':' or '/')) ||
            !IsSafeProviderConfiguration(request, destination, model))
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

    internal async Task<IResult> Disable(WorkspaceToolScope scope, AiProviderSettings? settings, HttpContext http)
    {
        if (settings?.Kind is null && !runs.IsAwaitingProjection(scope.WorkspaceId)) return Results.NoContent();
        var revision = Guid.NewGuid();
        runs.SettingsChanged(scope.WorkspaceId, revision);
        var result = await commands.Execute(new RemoveAiProvider(scope.WorkspaceId, revision), http.RequestServices, CancellationToken.None);
        if (!result.IsSuccess) return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        RemoveCredential(settings?.CredentialId);
        return Results.Accepted();
    }

    internal async Task<IResult> Privacy(WorkspaceToolScope scope, AiProviderSettings? settings, HttpContext http)
    {
        var request = await http.Request.ReadFromJsonAsync<PrivacyRequest>(Json, http.RequestAborted);
        if (request is null || (request.Allowed & ~AdvisorDataClasses.All) != 0) return Results.BadRequest();
        var revision = Guid.NewGuid();
        return await ChangeSettings(scope.WorkspaceId, revision, new SetAiPrivacySettings(scope.WorkspaceId, request.Allowed, revision), http);
    }

    internal async Task<IResult> Consent(WorkspaceToolScope scope, AiProviderSettings? settings, HttpContext http)
    {
        var request = await http.Request.ReadFromJsonAsync<ConsentRequest>(Json, http.RequestAborted);
        if (request is not { Acknowledged: true } || ExternalProvider(settings) is not { } destination) return Results.BadRequest();
        if (request.Kind != destination.Kind || request.Host != Describe(settings)?.Host || request.ConfigurationRevision != settings?.Revision)
            return Results.Conflict();
        var revision = Guid.NewGuid();
        var consent = new AiExternalSharingConsented(destination.Kind, destination.Host, revision);
        return await ChangeSettings(scope.WorkspaceId, revision, new ConsentToExternalSharing(scope.WorkspaceId, consent), http);
    }

    internal async Task<IResult> Revoke(WorkspaceToolScope scope, AiProviderSettings? settings, HttpContext http)
    {
        if (MatchingConsent(settings) is null && !runs.IsAwaitingProjection(scope.WorkspaceId)) return Results.NoContent();
        var revision = Guid.NewGuid();
        runs.SettingsChanged(scope.WorkspaceId, revision);
        var result = await commands.Execute(new RevokeExternalSharing(scope.WorkspaceId, revision), http.RequestServices, CancellationToken.None);
        return result.IsSuccess ? Results.Accepted() : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }

    async Task<IResult> ChangeSettings(WorkspaceId workspace, Guid revision, object command, HttpContext http)
    {
        var result = await commands.Execute(command, http.RequestServices, http.RequestAborted);
        if (!result.IsSuccess) return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        runs.SettingsChanged(workspace, revision);
        return Results.Accepted();
    }

    internal async Task<IResult> Preview(WorkspaceToolScope scope, AiProviderSettings? settings, HttpContext http)
    {
        if (settings is null || Describe(settings) is not { } destination) return Results.Conflict();
        if (ConsentRequired(settings)) return Results.StatusCode(StatusCodes.Status428PreconditionRequired);
        var request = await http.Request.ReadFromJsonAsync<PreviewRequest>(Json, http.RequestAborted);
        if (request is null || request.Question is not { Length: > 0 and <= 2000 } question || string.IsNullOrWhiteSpace(question) ||
            request.DataClasses == AdvisorDataClasses.None || (request.DataClasses & ~settings.DataClasses) != 0) return Results.BadRequest();

        if (!runs.TryAcquire(scope.WorkspaceId, paid: false)) return Results.StatusCode(StatusCodes.Status429TooManyRequests);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(http.RequestAborted);
        deadline.CancelAfter(TimeSpan.FromSeconds(5));
        var sources = await evidence.Collect(scope, request.DataClasses, deadline.Token);
        var observations = JsonSerializer.SerializeToElement(sources.Select(source => source.ForProvider()), Json);
        if (AddonSetupDetails.ContainsPrivateField(observations)) return Results.Conflict();
        var input = JsonSerializer.Serialize(new { question, untrustedObservations = observations }, Json);
        if (Encoding.UTF8.GetByteCount(input) > 44_000) return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
        var preview = runs.Add(scope.WorkspaceId, settings.Revision, question, sources, input);
        if (preview is null) return Results.Conflict();
        return Results.Ok(new { preview.Id, preview.ExpiresAt, preview.Question, preview.Evidence, preview.ProviderInput, Provider = destination });
    }

    internal async Task<IResult> Ask(WorkspaceToolScope scope, AiProviderSettings? settings, HttpContext http)
    {
        if (settings?.Kind is null) return Results.Conflict();
        if (ConsentRequired(settings)) return Results.StatusCode(StatusCodes.Status428PreconditionRequired);
        var request = await http.Request.ReadFromJsonAsync<AskRequest>(Json, http.RequestAborted);
        if (request is not { Consent: true }) return Results.BadRequest();
        if (!runs.TryAcquire(scope.WorkspaceId, paid: true)) return Results.StatusCode(StatusCodes.Status429TooManyRequests);
        await using var send = runs.Consume(request.PreviewId, scope.WorkspaceId, settings.Revision, http.RequestAborted);
        if (send is null) return Results.Conflict();
        if (send.Token.IsCancellationRequested) return Results.Conflict();
        // Reserve durably before touching the transport. Admitted calls count even if they fail or are cancelled.
        if (!budget.TryAcquire(scope.WorkspaceId)) return Results.StatusCode(StatusCodes.Status429TooManyRequests);
        try { return await CompleteAsk(settings, request, send.Preview, send.Token); }
        catch (OperationCanceledException) when (send.Token.IsCancellationRequested && !http.RequestAborted.IsCancellationRequested) { return Results.Conflict(); }
    }

    async Task<IResult> CompleteAsk(AiProviderSettings settings, AskRequest request, AdvisorPreview preview, CancellationToken token)
    {
        var consentedAt = clock.GetUtcNow();
        var answer = await provider.Ask(settings, preview, token);
        token.ThrowIfCancellationRequested();
        if (answer is null) return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        ReviewedDiagnostic.Log(logger, LogLevel.Information,
            $"Local advisor completed a consented request with {preview.Evidence.Length} sources, {answer.DiscardedCitations} discarded citations, {answer.InputTokens} input tokens and {answer.OutputTokens} output tokens.");
        if (request.SaveConversation && Describe(settings) is { } destination)
        {
            var saved = await SaveConversation(preview, answer, destination, consentedAt, token);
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

    static bool IsSafeProviderConfiguration(ConfigureRequest request, ProviderDestination destination, string model)
    {
        if (!destination.Local) return IsSafeCloudConfiguration(request.ApiKey, model, destination.Host.Value);
        var noKey = request.Kind == AiProviderKind.Ollama ? string.IsNullOrEmpty(request.ApiKey) : request.ApiKey is null;
        return noKey && ProviderDestination.IsLocalModel(model);
    }

    static bool IsSafeCloudConfiguration(string? key, string model, string host) =>
        key is { Length: >= 8 and <= 2048 } && key.All(ch => ch is >= '!' and <= '~') &&
        !model.Contains(key, StringComparison.Ordinal) && !host.Contains(key, StringComparison.OrdinalIgnoreCase);

    static bool ConsentRequired(AiProviderSettings? settings) =>
        settings?.Kind is { } kind && !ProviderDestination.IsLocal(kind) && MatchingConsent(settings) is null;

    static (AiProviderKind Kind, ProviderHost Host)? ExternalProvider(AiProviderSettings? settings) =>
        settings is { Kind: { } kind, Host: { } host } && !ProviderDestination.IsLocal(kind) ? (kind, host) : null;

    static ExternalSharingConsent? MatchingConsent(AiProviderSettings? settings) =>
        settings?.Consent is { } consent && ExternalProvider(settings) == (consent.Kind, consent.Host) ? consent : null;

    static ProviderDescription? Describe(AiProviderSettings? settings) =>
        settings is { Kind: { } kind, Host: { } host, Port: { } port, Model: { } model }
            ? new((int)kind, new ProviderDestination(host, port, ProviderDestination.IsLocal(kind)).Authority, model.Value, ProviderDestination.IsLocal(kind)) : null;

    sealed record ConfigureRequest(AiProviderKind Kind, string? Origin, string? Model, string? ApiKey);
    sealed record ConsentRequest(AiProviderKind? Kind, string? Host, Guid? ConfigurationRevision, bool Acknowledged);
    sealed record PrivacyRequest(AdvisorDataClasses Allowed);
    sealed record PreviewRequest(string? Question, AdvisorDataClasses DataClasses);
    sealed record AskRequest(Guid PreviewId, bool Consent, bool SaveConversation = false);
}
