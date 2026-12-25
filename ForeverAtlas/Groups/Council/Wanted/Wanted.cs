using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Exporting;
using ForeverAtlas.Groups.Council.Importing;
using ForeverAtlas.Groups.LootRules;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Progression.Gear.Targets;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Barrier;
using Profile = ForeverAtlas.Groups.LootProfile.LootProfile;

namespace ForeverAtlas.Groups.Council.Wanted;

public record CouncilWant(GroupMemberId MemberId, string Label, int? Rank, GearTargetHorizon? Horizon,
    decimal? Delta, string? ScaleName, bool OtherSlotToo, bool WearsOne, int? WonDaysAgo);
public record CouncilWantedItem(int ItemId, CouncilWant[] Members);

[ReadModel]
[LocalOperation(LocalAccess.DirectLoopback | LocalAccess.PrivateRead)]
public record CouncilWantedItems(int ProfileCount, int WithoutList,
    CouncilWantedItem[] Shared, int SharedCount, CouncilWantedItem[] Single, int SingleCount)
{
    [NotAnExport("Private local view of consented profiles.")]
    public static async Task<CouncilWantedItems> WantedInCouncil(WorkspaceId workspaceId, GroupMembersStore members, ProfileStore profiles,
        IReadModels models, IEventStore events, TimeProvider clock, CancellationToken cancellationToken)
    {
        try
        {
            return await members.Locked(async () =>
            {
                if (workspaceId is null || workspaceId == WorkspaceId.NotSet)
                    throw new GroupMembersRequestFailure(GroupMembersRequestFailure.InactiveWorkspace);
                var contents = await GroupMembersWorkspaces.Active(workspaceId.Value, models, cancellationToken);
                if (!CouncilProfileInput.Active(contents, workspaceId) || await new RetiredSources(events).IsRetired(workspaceId))
                    throw new GroupMembersRequestFailure(GroupMembersRequestFailure.InactiveWorkspace);
                var book = await models.GetInstanceById<LootRulesBook>(workspaceId.Value).WaitAsync(cancellationToken);
                var stored = profiles.Read(workspaceId.Value, withContents: true);
                return CouncilWantedView.For(members.Read(workspaceId.Value, includeRetired: false), stored,
                    book?.Id == workspaceId ? book : null, clock.GetUtcNow());
            }, cancellationToken);
        }
        catch (Exception error) when (GroupMembersWorkspaces.StorageFailure(error))
        {
            throw new GroupMembersRequestFailure(GroupMembersRequestFailure.StorageUnavailable);
        }
    }
}

internal static class CouncilWantedView
{
    const int Limit = 500;

    internal static CouncilWantedItems For(GroupMemberRow[] members, StoredProfile[] stored, LootRulesBook? book, DateTimeOffset now)
    {
        var today = UtcDay(now);
        var byMember = stored.Where(row => !row.Expired(today)).ToDictionary(row => row.MemberId);
        var reports = members.Where(member => byMember.ContainsKey(member.Id))
            .Select(member => (Member: member, Profile: LootProfileReader.Read(byMember[member.Id].Contents)))
            .Where(report => report.Profile is not null).Select(report => (report.Member, Profile: report.Profile!)).ToArray();
        // Members stay in the given order within an item: nothing here orders them by what they reported.
        var decisions = (book?.Decisions ?? []).Where(row => row.Award.Date <= now).ToArray();
        var items = reports.SelectMany(report => Wants(report.Member, report.Profile, decisions, today))
            .GroupBy(row => row.ItemId, row => row.Want)
            .Select(group => new CouncilWantedItem(group.Key, [.. group]))
            .OrderByDescending(item => item.Members.Length).ThenBy(item => item.ItemId).ToArray();
        var shared = items.Where(item => item.Members.Length > 1).ToArray();
        var single = items.Where(item => item.Members.Length == 1).ToArray();
        return new(reports.Length, reports.Count(report => report.Profile.Targets is null && report.Profile.UpgradeDeltas is null),
            [.. shared.Take(Limit)], shared.Length, [.. single.Take(Limit)], single.Length);
    }

    static IEnumerable<(int ItemId, CouncilWant Want)> Wants(GroupMemberRow member, Profile profile, LootDecision[] decisions, DateOnly today)
    {
        var listed = (profile.Targets ?? []).Select(row => (row.ItemId, row.Slot))
            .Concat((profile.UpgradeDeltas?.Targets ?? []).Select(row => (row.ItemId, row.Slot)))
            .Distinct().GroupBy(row => row.ItemId);
        foreach (var slots in listed)
        {
            var item = slots.Key;
            var wanted = slots.Count();
            var worn = (profile.Equipped?.Slots ?? []).Count(row => row.ItemId == item);
            if (wanted <= worn) continue;

            var (target, slot) = CouncilItemChoice.For(item, profile);
            var delta = profile.UpgradeDeltas?.Targets.FirstOrDefault(row => row.Slot == slot && row.ItemId == item)?.Delta;
            yield return (item, new(member.Id, member.Label, target?.Rank, target?.Horizon, delta,
                delta is null ? null : profile.UpgradeDeltas?.ScaleName, wanted > 1, worn > 0, WonDaysAgo(item, member.Id, profile, decisions, today)));
        }
    }

    static int? WonDaysAgo(int item, GroupMemberId member, Profile profile, LootDecision[] decisions, DateOnly today) =>
        (profile.Wins?.Entries ?? []).Where(row => row.ItemId == item).Select(row => row.WonOn)
            .Concat(decisions.Where(row => row.Award.Winner == member && row.Award.ItemId == item).Select(row => UtcDay(row.Award.Date)))
            .Select(day => (int?)(today.DayNumber - day.DayNumber))
            .Where(days => days >= 0)
            .Min();

    static DateOnly UtcDay(DateTimeOffset at) => DateOnly.FromDateTime(at.UtcDateTime);
}
