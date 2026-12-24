using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Chronicle.Events.Constraints;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Groups.Splits.Pot;
using ForeverAtlas.Groups.Splits.Starting;
using ForeverAtlas.Ledger.Gdkp;
using ForeverAtlas.Progression.Instances.Recaps;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Groups.Splits.StartingFromRun;

public record StartedRunSplit(GroupSplitId SplitId, bool AlreadyStarted, int[] MissingItemIds);

public record RunSplitPreparation(StartedRunSplit Response, IEnumerable<EventForEventSourceId> Events);

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record StartGroupSplitFromRun(WorkspaceId WorkspaceId, CharacterId CharacterId, string RunId, string Instance, string Date, int SeatCount, int[] ItemIds)
{
    [Unprotected("The run recap is an advisory snapshot copied on confirmation; the injected workspace guards active status, banker ownership and the split index.")]
    public async Task<Result<RunSplitPreparation, ValidationResult>> Provide([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace,
        IReadModels models, CancellationToken token)
    {
        if (workspace is not { IsDemo: false } || !WorkspaceContents.OwnsCharacter(workspace, CharacterId))
            return SplitChange.Error("Choose your banker character in the active workspace.");
        if (!SplitChange.Plain(RunId, 128)) return SplitChange.Error("Choose a run you have left.");
        if (!SplitChange.Plain(Instance, 120) || !GdkpRaidDate.IsValid(new(Date)) || SeatCount is < 2 or > 40)
            return SplitChange.Error("Enter an instance, a calendar date and 2 to 40 seats.");
        if (ItemIds is not { Length: <= ExportedInstanceRecaps.MaximumLoot } || ItemIds.Any(item => item <= 0))
            return SplitChange.Error("Choose up to 32 items from the run.");

        var requested = ItemIds.Distinct().ToArray();
        var id = GroupSplitId.ForRun(WorkspaceId, RunId);
        // A repeat is answered before the limit and the recap: both may have moved on since the split was started.
        if (workspace.GroupSplitIds?.Contains(id) == true)
        {
            var existing = await models.GetInstanceById<GroupSplit>(id.Value).WaitAsync(token);
            return new RunSplitPreparation(new(id, true, [.. requested.Except(existing?.Items.Select(item => item.ItemId) ?? [])]), []);
        }
        if ((workspace.GroupSplitIds?.Length ?? 0) >= SplitChange.MaxSplits) return SplitChange.Error("This workspace has reached its split limit.");
        if (await LeftRun(models, token) is not { } run) return SplitChange.Error("Choose a run you have left.");

        var (added, missing) = Select(run.Loot, requested);
        return new RunSplitPreparation(new(id, false, missing), [
            new(id, new GroupSplitStarted(WorkspaceId, CharacterId, Instance.Trim(), Date, SeatCount)),
            new(WorkspaceId, new WorkspaceGroupSplitIndexed(id.Value)),
            .. added.Select(item => new EventForEventSourceId(id, new GroupSplitPotItemAdded(item)))]);
    }

    public (StartedRunSplit, IEnumerable<EventForEventSourceId>) Handle(RunSplitPreparation preparation) =>
        (preparation.Response, preparation.Events);

    internal static (SplitItem[] Added, int[] Missing) Select(RunLootReceipt[] loot, int[] itemIds)
    {
        var added = loot.Where(item => itemIds.Contains(item.ItemId) && item.Quantity <= SplitChange.MaxQuantity)
            .Select(item => new SplitItem(item.ItemId, item.Quantity, 0)).ToArray();
        return (added, [.. itemIds.Except(added.Select(item => item.ItemId))]);
    }

    async Task<InstanceRecap?> LeftRun(IReadModels models, CancellationToken token)
    {
        foreach (var member in await LinkedObservations.Members(CharacterId, models).WaitAsync(token))
        {
            var character = await models.GetInstanceById<CharacterDetail>(member.Value).WaitAsync(token);
            if (character?.WorkspaceId != WorkspaceId) continue;
            if (character.InstanceRecaps?.Rows.FirstOrDefault(row => row.Id == RunId && row.ExitedAt is not null) is { } run) return run;
        }
        return null;
    }
}

public record SplitRunItem(int ItemId, int Quantity, bool CanAdd);

public record SplitRun(string RunId, CharacterId CharacterId, CharacterName CharacterName, string? Instance, DateTimeOffset EnteredAt,
    SplitRunItem[] Items, GroupSplitId? SplitId);

[ReadModel]
[LocalOperation(LocalAccess.DirectLoopback | LocalAccess.PrivateRead)]
public record SplitRuns(SplitRun[] Runs, int LeftCount)
{
    internal const int Shown = 10;

    public static async Task<SplitRuns> RunsForSplits(WorkspaceId workspaceId, IReadModels models, CancellationToken token)
    {
        var workspace = await models.GetInstanceById<WorkspaceContents>(workspaceId.Value).WaitAsync(token);
        if (workspace is not { IsDeleted: false, IsDemo: false }) return new([], 0);
        var characters = await LinkedObservations.Current(workspaceId, models).WaitAsync(token);
        var left = characters.SelectMany(character => (character.InstanceRecaps?.Rows ?? []).Where(row => row.ExitedAt is not null)
                .Select(row => (Character: character, Run: row)))
            .OrderByDescending(entry => entry.Run.EnteredAt).ThenBy(entry => entry.Run.Id, StringComparer.Ordinal).ToArray();
        return new([.. left.Take(Shown).Select(entry => Of(workspace, entry.Character, entry.Run))], left.Length);
    }

    static SplitRun Of(WorkspaceContents workspace, CharacterDetail character, InstanceRecap run)
    {
        var split = GroupSplitId.ForRun(workspace.Id, run.Id);
        return new(run.Id, character.Id, character.Name, run.Name, run.EnteredAt,
            [.. run.Loot.Select(item => new SplitRunItem(item.ItemId, item.Quantity, item.Quantity <= SplitChange.MaxQuantity))],
            workspace.GroupSplitIds?.Contains(split) == true ? split : null);
    }
}
