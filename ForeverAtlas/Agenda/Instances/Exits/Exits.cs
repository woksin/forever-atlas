using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Instances.Tracking;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Agenda.Instances.Exits;

/// <summary>A recorded run and its unverified hourly cap window, present only with a usable exit time.</summary>
[ReadModel]
public record InstanceExitEntry(CharacterId CharacterId, CharacterName CharacterName, string RecordId,
    string? Instance, DateTimeOffset EnteredAt, InstanceExitWindow? Window)
{
    public static ISubject<IEnumerable<InstanceExitEntry>> InstanceExitsInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        LinkedObservations.Observe(workspaceId, rm)
            .Select(characters => characters.SelectMany(character => (character.InstanceRecaps?.Rows ?? []).Select(run => new InstanceExitEntry(
                    character.Id, character.Name, run.Id, run.Name, run.EnteredAt, InstanceExitWindow.From(run.ExitedAt))))
                .OrderByDescending(entry => entry.EnteredAt))
            .Select(entries => (IEnumerable<InstanceExitEntry>)entries.ToArray()).AsLiveQuery();
}

public record InstanceExitWindow(DateTimeOffset ExitedAt, DateTimeOffset EndsAt, InstanceCapScenario Rule)
{
    internal static InstanceExitWindow? From(DateTimeOffset? exitedAt) =>
        exitedAt?.ToUniversalTime() is { } exit && exit <= DateTimeOffset.MaxValue - InstanceCapRules.Window
            ? new(exit, exit + InstanceCapRules.Window, InstanceCapComparison.ReportedHourlyDefault)
            : null;
}
