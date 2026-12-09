using System.Diagnostics.CodeAnalysis;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Reminders;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;

namespace ForeverAtlas.Today.WelcomeBack.Reconciling;

/// <summary>Reads selected agenda dependencies on demand in the reconciliation's protected command unit.</summary>
internal sealed class ReconcileAgendaDependencies(ICommandPipeline pipeline, CancellationToken cancellationToken)
{
    internal Task<Reminder?> ReminderAt(ReminderId source) => Read<Reminder>(new ReadReconcileAgendaReminder(source));

    internal Task<CharacterDirectoryEntry?> ReminderOwnerAt(CharacterId source) => Read<CharacterDirectoryEntry>(new ReadReconcileAgendaReminderOwner(source));

    internal Task<CharacterTimer?> TimerAt(TimerId source) => Read<CharacterTimer>(new ReadReconcileAgendaTimer(source));

    internal Task<CharacterDetail?> TimerCharacterAt(CharacterId source) => Read<CharacterDetail>(new ReadReconcileAgendaTimerCharacter(source));

    async Task<T?> Read<T>(object command) where T : class
    {
        RequireReadProtection();
        var read = await pipeline.Execute<ReconcileAgendaSnapshot<T>>(command, cancellationToken);
        if (!read.IsSuccess)
            throw new ReconcileAgendaDependencyReadFailed(read);

        var snapshot = read.Response ?? throw new ReconcileAgendaDependencyReadFailed(
            CommandResult.Error(read.CorrelationId, "The agenda reconciliation dependency read did not return a snapshot."));
        return snapshot.Value;
    }

    // The parent and each child resolve their own effective read-protection mode.
    internal static void RequireReadProtection()
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }
    }
}

// A successful read can find no row; a missing response envelope is a pipeline failure.
internal sealed record ReconcileAgendaSnapshot<T>(T? Value) where T : class;

[Command, ProtocolOnly]
internal sealed record ReadReconcileAgendaReminder(ReminderId ReminderSource)
{
    public ReconcileAgendaSnapshot<Reminder> Handle([LookUpBy(nameof(ReminderSource))] Reminder? reminder)
    {
        ReconcileAgendaDependencies.RequireReadProtection();
        return new(reminder);
    }
}

[Command, ProtocolOnly]
internal sealed record ReadReconcileAgendaReminderOwner(CharacterId CharacterSource)
{
    public ReconcileAgendaSnapshot<CharacterDirectoryEntry> Handle([LookUpBy(nameof(CharacterSource))] CharacterDirectoryEntry? character)
    {
        ReconcileAgendaDependencies.RequireReadProtection();
        return new(character);
    }
}

[Command, ProtocolOnly]
internal sealed record ReadReconcileAgendaTimer(TimerId TimerSource)
{
    public ReconcileAgendaSnapshot<CharacterTimer> Handle([LookUpBy(nameof(TimerSource))] CharacterTimer? timer)
    {
        ReconcileAgendaDependencies.RequireReadProtection();
        return new(timer);
    }
}

[Command, ProtocolOnly]
internal sealed record ReadReconcileAgendaTimerCharacter(CharacterId CharacterSource)
{
    public ReconcileAgendaSnapshot<CharacterDetail> Handle([LookUpBy(nameof(CharacterSource))] CharacterDetail? character)
    {
        ReconcileAgendaDependencies.RequireReadProtection();
        return new(character);
    }
}

internal sealed class ReconcileAgendaDependencyReadFailed(CommandResult result) : Exception("The agenda reconciliation dependency read failed.")
{
    public CommandResult Result { get; } = result;
}

internal sealed class ReconcileAgendaDependencyReadFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        result = (exception as ReconcileAgendaDependencyReadFailed)?.Result;
        return result is not null;
    }
}
