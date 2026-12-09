using Cratis.Arc.Commands;
using Cratis.Chronicle.Events;
using ForeverAtlas.Workspaces.PlayersMet.Disabling;
using ForeverAtlas.Workspaces.PlayersMet.Forgetting;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Workspaces.Workspace.Erasure.Barrier;

internal sealed class RetiredSourceCommandFilter : ICommandFilter
{
    public async Task<CommandResult> OnExecution(CommandContext context)
    {
        // The check below is itself a command; it reads the barrier and must not ask for it again.
        if (context.ServiceProvider is not { } services || context.Command is CheckSourceRetirement) return new();
        var pipeline = services.GetRequiredService<ICommandPipeline>();
        var index = services.GetService<SourceIndexStore>();
        foreach (var source in Sources(context.Command).Distinct())
        {
            var check = await IsRetired(source, pipeline, index, context.CancellationToken);
            if (check.Refusal is { } refusal) return Refused(context, refusal);
            if (check.Retired) return RefusedRetirement(context, source);
        }

        return new() { CorrelationId = context.CorrelationId };
    }

    static CommandResult RefusedRetirement(CommandContext context, EventSourceId source)
    {
        if (context.Command is ISourceRetirementRefusal refusal)
            return CommandResult.Error(context.CorrelationId, refusal.CreateRetirementException());

        // Disable and forget historically return a command-level refusal, not a workspace field error.
        var workspace = context.Command is DisablePlayersMet or ForgetPlayersMet
            ? null
            : context.Command.GetType().GetProperty(nameof(WorkspaceId))?.GetValue(context.Command) as WorkspaceId;
        return new()
        {
            CorrelationId = context.CorrelationId,
            ValidationResults = [ValidationResult.Error("The workspace or source has been retired.",
                workspace is not null && source.Value == workspace.Value.ToString("D") ? [nameof(WorkspaceId)] : [])]
        };
    }

    static async Task<Check> IsRetired(EventSourceId source, ICommandPipeline pipeline, SourceIndexStore? index, CancellationToken cancellationToken)
    {
        var own = await HasBarrier(source, pipeline, cancellationToken);
        if (own.Retired || own.Refusal is not null || index is null || !Guid.TryParse(source.Value, out var _)) return own;
        var owners = await index.WorkspacesFor(source.Value);
        return owners.Length == 1 ? await HasBarrier(new EventSourceId(owners[0]), pipeline, cancellationToken) : own;
    }

    static async Task<Check> HasBarrier(EventSourceId source, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        // Only durable positive results are cached. An absent barrier is read again, in the command's own unit.
        if (RetiredSources.IsKnown(source)) return new(true, null);
        var check = await pipeline.Execute<bool?>(new CheckSourceRetirement(source), cancellationToken);
        if (!check.IsSuccess || check.Response is not { } retired) return new(false, check);
        if (retired) RetiredSources.Remember(source);
        return new(retired, null);
    }

    // An unanswered check never lets the command through.
    static CommandResult Refused(CommandContext context, CommandResult check) => check switch
    {
        { IsRetryable: true } => CommandResult.Retryable(context.CorrelationId, Unavailable),
        { HasExceptions: false, IsSuccess: false } => check,
        _ => CommandResult.Error(context.CorrelationId, Unavailable)
    };

    const string Unavailable = "The workspace retirement check failed.";

    readonly record struct Check(bool Retired, CommandResult? Refusal);

    internal static IEnumerable<EventSourceId> Sources(object command)
    {
        if (command is ICanProvideEventSourceId provider && provider.GetEventSourceId() is { Value.Length: > 0 } primary)
            yield return primary;
        foreach (var property in command.GetType().GetProperties())
        {
            if (property.GetIndexParameters().Length != 0) continue;
            if (typeof(EventSourceId).IsAssignableFrom(property.PropertyType) && property.GetValue(command) is EventSourceId source && source.IsSpecified)
                yield return source;
            else if (IsTypedEventSource(property.PropertyType) && property.GetValue(command) is { } typed &&
                property.PropertyType.GetProperty("TypedValue")?.GetValue(typed) is { } value &&
                Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) is { Length: > 0 } id && id != Guid.Empty.ToString("D"))
                yield return new EventSourceId(id);
        }
    }

    static bool IsTypedEventSource(Type? type)
    {
        for (; type is not null; type = type.BaseType)
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(EventSourceId<>)) return true;
        return false;
    }
}

/// <summary>Preserves a command's existing refusal when the retirement barrier stops it before its handler.</summary>
internal interface ISourceRetirementRefusal
{
    Exception CreateRetirementException();
}
