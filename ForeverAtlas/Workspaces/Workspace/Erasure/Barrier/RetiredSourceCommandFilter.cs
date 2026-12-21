using Cratis.Arc.Commands;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces.PlayersMet.Disabling;
using ForeverAtlas.Workspaces.PlayersMet.Forgetting;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Workspaces.Workspace.Erasure.Barrier;

internal sealed class RetiredSourceCommandFilter : ICommandFilter
{
    public async Task<CommandResult> OnExecution(CommandContext context)
    {
        // The protocol check reads the barrier and must not ask for it again.
        if (context.Command is CheckSourceRetirement) return new();
        return await (CommandOperationBoundary.IsActive ? CheckOperation(context) : CheckNonOperation(context));
    }

    static Task<CommandResult> CheckOperation(CommandContext context) => context.ServiceProvider is { } services
        ? CheckSources(context, services, source => CheckInCurrentUnit(context, services, source))
        : Task.FromResult(CommandResult.Error(context.CorrelationId, Unavailable));

    static Task<CommandResult> CheckNonOperation(CommandContext context)
    {
        if (context.ServiceProvider is not { } services) return Task.FromResult(new CommandResult());
        var pipeline = services.GetRequiredService<ICommandPipeline>();
        return CheckSources(context, services, source => CheckWithCommand(pipeline, source, context.CancellationToken));
    }

    static async Task<CommandResult> CheckSources(CommandContext context, IServiceProvider services, Func<EventSourceId, Task<Check>> read)
    {
        var index = services.GetService<SourceIndexStore>();
        foreach (var source in Sources(context.Command).Distinct())
        {
            var check = await IsRetired(source, read, index);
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

    static async Task<Check> IsRetired(EventSourceId source, Func<EventSourceId, Task<Check>> read, SourceIndexStore? index)
    {
        var own = await HasBarrier(source, read);
        if (own.Retired || own.Refusal is not null || index is null || !Guid.TryParse(source.Value, out var _)) return own;
        var owners = await index.WorkspacesFor(source.Value);
        return owners.Length == 1 ? await HasBarrier(new EventSourceId(owners[0]), read) : own;
    }

    static async Task<Check> HasBarrier(EventSourceId source, Func<EventSourceId, Task<Check>> read)
    {
        // Only durable positive results are cached. An absent barrier is read again, in the command's own unit.
        if (RetiredSources.IsKnown(source)) return new(true, null);
        var check = await read(source);
        if (check.Retired) RetiredSources.Remember(source);
        return check;
    }

    static async Task<Check> CheckWithCommand(ICommandPipeline pipeline, EventSourceId source, CancellationToken cancellationToken)
    {
        var check = await pipeline.Execute<bool?>(new CheckSourceRetirement(source), cancellationToken);
        return check.IsSuccess && check.Response is { } retired ? new(retired, null) : new(false, check);
    }

    static async Task<Check> CheckInCurrentUnit(CommandContext context, IServiceProvider services, EventSourceId source)
    {
        // Operation commands cannot nest commands. Arc's scoped reader enrolls the fold, including an absent fact,
        // in the current command's unit, so a retirement between this check and commit invalidates the append.
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
            return new(false, CommandResult.Error(context.CorrelationId, Unavailable));
        try
        {
            var read = await services.GetRequiredService<IDecisionReads>().Get<SourceRetirement>(source, context.CancellationToken);
            return read.IsProtected ? new(read.Instance is { IsRetired: true }, null) : new(false, CommandResult.Error(context.CorrelationId, Unavailable));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return new(false, CommandResult.Error(context.CorrelationId, Unavailable));
        }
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
