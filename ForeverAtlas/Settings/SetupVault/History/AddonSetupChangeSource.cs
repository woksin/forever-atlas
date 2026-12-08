// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Settings.SetupVault.History;

/// <summary>
/// The setup vault's contribution to Recent changes: the addon setup changes its own history keeps, and their undo.
/// The changes are on the workspace stream and follow the stream journal, as the legacy entries did.
/// </summary>
public sealed class AddonSetupChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey Saved = "addon-setup-saved";
    internal static readonly RecentChangeKey Removed = "addon-setup-removed";

    /// <inheritdoc/>
    public string Name => "addon-setup";

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } =
        new HashSet<RecentChangeKind> { RecentChangeKind.AddonSetupSaved, RecentChangeKind.AddonSetupRemoved };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<AddonSetupHistory>(history => history.Id == workspace)
            .Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new AddonSetupUndoPlan(context));
}
