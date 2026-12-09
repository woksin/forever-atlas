using System.Diagnostics.CodeAnalysis;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Characters.Roster.Detail;

namespace ForeverAtlas.Workspaces.Changes.Undoing;

/// <summary>Acquires protected baselines on demand, without folding any of the planned undo events.</summary>
internal sealed class UndoDependencies(ICommandPipeline pipeline, CancellationToken cancellationToken)
{
    // Retain the first enrolled snapshot per model and source across the parent's nested decisions, including absence.
    readonly Dictionary<(Type Model, Guid Source), object> _snapshots = [];

    internal Task<CharacterDetail?> CharacterAt(Guid source) => ReadProtected<CharacterDetail>(source, new ReadUndoCharacter(source));

    // Internal so a slice's undo plan can read its own protected baselines through the same single-snapshot cache.
    internal async Task<T?> ReadProtected<T>(Guid source, object command) where T : class
    {
        // Keep the former explicit read's refusal in the parent, only when this baseline is needed.
        UndoReadProtection.Require();
        var key = (typeof(T), source);
        if (_snapshots.TryGetValue(key, out var cached)) return ((UndoSnapshot<T>)cached).Value;

        var read = await pipeline.Execute<UndoSnapshot<T>>(command, cancellationToken);
        if (!read.IsSuccess)
            throw new UndoDependencyReadFailed(read);

        var snapshot = read.Response ?? throw new UndoDependencyReadFailed(
            CommandResult.Error(read.CorrelationId, "The undo dependency read did not return a snapshot."));
        _snapshots[key] = snapshot;
        return snapshot.Value;
    }

    // An advisory read stays in the slice's own read command, which names why it guards nothing; the undo itself stays protected.
    internal async Task<T> ReadAdvisory<T>(object command) where T : class
    {
        var read = await pipeline.Execute<T>(command, cancellationToken);
        if (!read.IsSuccess)
            throw new UndoDependencyReadFailed(read);

        return read.Response ?? throw new UndoDependencyReadFailed(
            CommandResult.Error(read.CorrelationId, "The undo dependency read did not return a value."));
    }
}

// A successful protected read can find no row; a missing envelope is a pipeline failure.
internal sealed record UndoSnapshot<T>(T? Value) where T : class;

[Command, ProtocolOnly]
internal sealed record ReadUndoCharacter(Guid CharacterSource)
{
    public UndoSnapshot<CharacterDetail> Handle([LookUpBy(nameof(CharacterSource))] CharacterDetail? character) => UndoReadProtection.Snapshot(character);
}

internal static class UndoReadProtection
{
    internal static void Require()
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
            throw new ProtectedDecisionReadRequiresProtectedCommand();
    }

    internal static UndoSnapshot<T> Snapshot<T>(T? value) where T : class
    {
        // The child resolves its own runtime cap; never return a stored baseline if protection was lowered.
        Require();
        return new(value);
    }
}

internal sealed class UndoDependencyReadFailed(CommandResult result) : Exception("The undo dependency read failed.")
{
    public CommandResult Result { get; } = result;
}

internal sealed class UndoDependencyReadFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        result = (exception as UndoDependencyReadFailed)?.Result;
        return result is not null;
    }
}
