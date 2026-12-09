// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Settings.SetupVault.Listing;
using ForeverAtlas.Settings.SetupVault.Removing;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Settings.SetupVault.History;

/// <summary>
/// The undo of addon setup changes for one command. The history and the vault are read once, through protected reads,
/// and every undone member folds its compensation into both, so a later member is decided against what the earlier ones
/// leave. An earlier revision of a setup is read from the event log; its details never pass through the history.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class AddonSetupUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Ids the simulated entries take; real sequence numbers stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    AddonSetupHistory? _history;
    AddonSetupVault? _vault;
    bool _historyRead;
    bool _vaultRead;
    long _simulated = SimulatedBase;
    DateTimeOffset _now;

    bool IsWorkspace(ChangeStreamId stream) => stream.Value == context.WorkspaceId.Value;

    /// <inheritdoc/>
    public async Task<IEnumerable<ContributedChange>> Changes(IReadOnlyCollection<ChangeStreamId> streams) =>
        streams.Any(IsWorkspace) && await History() is { } history ? history.ToChanges() : [];

    /// <inheritdoc/>
    public async Task<(IEnumerable<EventForEventSourceId> Events, RecentChangeRefusal? Refusal)> Decide(ChangeStreamId stream, long changeId, DateTimeOffset now)
    {
        _now = now;
        if (await History() is not { } history || history.Find(changeId) is not { } entry)
            return ([], Refused(UndoProblem.StateChanged));

        var (compensation, problem) = await SetupVaultUndo.Decide(
            stream.Value, context.WorkspaceId, context.Workspace.IsDemo, entry, Vault, Revision);
        return compensation is null
            ? ([], Refused(problem!))
            : ([new EventForEventSourceId(context.WorkspaceId, compensation)], null);
    }

    /// <inheritdoc/>
    public void Applied(ChangeStreamId stream, long changeId, IEnumerable<EventForEventSourceId> events)
    {
        if (_history is null || !IsWorkspace(stream)) return;

        foreach (var appended in events)
        {
            _history = _history.After(appended.Event, ++_simulated, _now);
            _vault = appended.Event switch
            {
                AddonSetupRestored restored => AddonSetupVault.Reduce(restored, _vault, EventContext.EmptyWithEventSourceId(context.WorkspaceId)),
                AddonSetupRemoved removed => AddonSetupVault.Reduce(removed, _vault),
                _ => _vault
            };
        }

        // The marker of the undo follows its compensation.
        _history = _history.Undo(changeId, _simulated + 1);
        _simulated++;
    }

    static RecentChangeRefusal Refused(UndoProblem problem) => new(problem.Message, problem.Code);

    async Task<AddonSetupDetails?> Revision(Guid entry, ulong revision) =>
        (await context.ReadAdvisory<UndoAddonSetupRevision>(new ReadUndoAddonSetupRevision(context.WorkspaceId, entry, revision))).Details;

    async Task<AddonSetupHistory?> History()
    {
        if (!_historyRead)
        {
            _history = await context.ReadProtected<AddonSetupHistory>(
                context.WorkspaceId.Value, new ReadUndoAddonSetupHistory(context.WorkspaceId));
            _historyRead = true;
        }

        return _history;
    }

    async Task<AddonSetupVault?> Vault()
    {
        if (!_vaultRead)
        {
            _vault = await context.ReadProtected<AddonSetupVault>(
                context.WorkspaceId.Value, new ReadUndoAddonSetupVault(context.WorkspaceId));
            _vaultRead = true;
        }

        return _vault;
    }
}
