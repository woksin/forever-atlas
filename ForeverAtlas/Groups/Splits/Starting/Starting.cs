using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Chronicle.Events.Constraints;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Ledger.Gdkp;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Groups.Splits.Starting;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record StartGroupSplit(WorkspaceId WorkspaceId, CharacterId CharacterId, string Instance, string Date, int SeatCount, FarmSessionId? FarmSessionId)
{
    [Unprotected("The optional farm link is advisory; the injected workspace guards active status and banker ownership.")]
    public async Task<Result<GroupSplitStarted, ValidationResult>> Provide([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace,
        IReadModels models, CancellationToken token)
    {
        if (workspace is not { IsDemo: false } || !WorkspaceContents.OwnsCharacter(workspace, CharacterId))
            return SplitChange.Error("Choose your banker character in the active workspace.");
        if ((workspace.GroupSplitIds?.Length ?? 0) >= SplitChange.MaxSplits) return SplitChange.Error("This workspace has reached its split limit.");
        if (!SplitChange.Plain(Instance, 120) || !GdkpRaidDate.IsValid(new(Date)) || SeatCount is < 2 or > 40)
            return SplitChange.Error("Enter an instance, a calendar date and 2 to 40 seats.");
        if (FarmSessionId is { } farmId)
        {
            var farm = await models.GetInstanceById<FarmSession>(farmId.Value).WaitAsync(token);
            if (farm is null || farm.WorkspaceId != WorkspaceId || farm.CharacterId != CharacterId || farm.IsSample)
                return SplitChange.Error("Choose a farm session belonging to the banker character.");
        }
        return new GroupSplitStarted(WorkspaceId, CharacterId, Instance.Trim(), Date, SeatCount);
    }

    public (GroupSplitId, IEnumerable<EventForEventSourceId>) Handle(GroupSplitStarted started, [GeneratedValue] GroupSplitId id) =>
        (id, [new(id, started), new(WorkspaceId, new WorkspaceGroupSplitIndexed(id.Value)),
            .. FarmSessionId is { } farm ? new EventForEventSourceId[] { new(id, new GroupSplitFarmSessionLinked(farm)) } : []]);
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("group-split-started")]
public record GroupSplitStarted(WorkspaceId WorkspaceId, CharacterId CharacterId, string Instance, string Date, int SeatCount);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("group-split-farm-session-linked")]
public record GroupSplitFarmSessionLinked(FarmSessionId FarmSessionId);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("workspace-group-split-indexed")]
public record WorkspaceGroupSplitIndexed(Guid SplitId);
