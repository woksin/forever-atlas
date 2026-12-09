using System.Collections.Immutable;
using System.Globalization;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.Keys;
using Cratis.Chronicle.Projections;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.Routes.LinkingSession;
using ForeverAtlas.Farming.Sessions.Ending;
using ForeverAtlas.Farming.Sessions.Logging;
using ForeverAtlas.Farming.Sessions.Noting;
using ForeverAtlas.Farming.Sessions.Pausing;
using ForeverAtlas.Farming.Sessions.RecordingCost;
using ForeverAtlas.Farming.Sessions.RecordingGold;
using ForeverAtlas.Farming.Sessions.RecordingLoot;
using ForeverAtlas.Farming.Sessions.RecordingSale;
using ForeverAtlas.Farming.Sessions.Repricing;
using ForeverAtlas.Farming.Sessions.Resuming;
using ForeverAtlas.Farming.Sessions.SettingReputationGoal;
using ForeverAtlas.Farming.Sessions.Starting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Farming.Sessions.Journal;

/// <summary>The farm session's original ownership and sample status for journal links.</summary>
[ReadModel]
public record FarmSessionJournalLinkEligibility(
    [Key] FarmSessionId Id,
    WorkspaceId? WorkspaceId,
    EventSequenceNumber? FirstStarted)
{
    public ImmutableDictionary<string, CharacterId?> CharacterByStart { get; init; } = ImmutableDictionary<string, CharacterId?>.Empty;

    public ImmutableDictionary<string, bool?> SampleByStart { get; init; } = ImmutableDictionary<string, bool?>.Empty;

    internal bool Allows(WorkspaceId workspace, CharacterId character)
    {
        if (WorkspaceId != workspace || FirstStarted is not { } started) return false;

        var first = started.Value.ToString(CultureInfo.InvariantCulture);
        return CharacterByStart.TryGetValue(first, out var owner) && owner == character &&
            (!SampleByStart.TryGetValue(first, out var sample) || sample != true);
    }
}

public class FarmSessionJournalLinkEligibilityProjection : IProjectionFor<FarmSessionJournalLinkEligibility>
{
    public void Define(IProjectionBuilderFor<FarmSessionJournalLinkEligibility> builder) => builder
        .Passive()
        .NoAutoMap()
        .From<FarmSessionStarted>(from => from
            .SetOnce(model => model.FirstStarted).ToEventContextProperty(context => context.SequenceNumber.Value)
            .SetOnce(model => model.WorkspaceId).To(started => started.WorkspaceId)
            // SetOnce would let a later start replace a null character or a missing legacy sample flag.
            .Set(model => model.CharacterByStart, context => context.SequenceNumber.Value).To(started => started.CharacterId)
            .Set(model => model.SampleByStart, context => context.SequenceNumber.Value).To(started => started.IsSample))
        // These facts don't change eligibility, but all belong to the original conflict boundary.
        .From<FarmSessionCoinMovementObserved>()
        .From<FarmSessionRouteVersionLinked>()
        .From<FarmSessionPaused>()
        .From<FarmSessionResumed>()
        .From<FarmSessionInactiveTimeReported>()
        .From<FarmSessionEnded>()
        .From<FarmSessionEndedWithoutValuation>()
        .From<FarmSessionLootRepriced>()
        .From<FarmLootRecorded>()
        .From<FarmLootSold>()
        .From<FarmRawGoldRecorded>()
        .From<FarmCostRecorded>()
        .From<FarmSessionNoteAdded>()
        .From<FarmSessionNoteRemoved>()
        .From<FarmSessionReputationGoalSet>()
        .RemovedWith<WorkspaceItemRemoved>()
        .RemovedWith<FarmSessionRemovedWithWorkspace>();
}
