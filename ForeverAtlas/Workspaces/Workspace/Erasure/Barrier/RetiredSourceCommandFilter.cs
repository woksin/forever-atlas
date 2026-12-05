using System.ComponentModel.DataAnnotations;
using Cratis.Arc.Commands;
using Cratis.Chronicle.Events;

namespace ForeverAtlas.Workspaces.Workspace.Erasure.Barrier;

internal sealed class RetiredSourceCommandFilter : ICommandFilter
{
    public async Task<CommandResult> OnExecution(CommandContext context)
    {
        if (context.ServiceProvider is not { } services) return new();
        var retired = services.GetRequiredService<RetiredSources>();
        foreach (var source in Sources(context.Command).Distinct())
            if (await retired.IsRetired(source)) return new()
            {
                CorrelationId = context.CorrelationId,
                ValidationResults = [new ValidationResult("The workspace or source has been retired.")]
            };
        return new() { CorrelationId = context.CorrelationId };
    }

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
