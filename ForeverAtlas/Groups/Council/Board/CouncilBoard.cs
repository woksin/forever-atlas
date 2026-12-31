using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Exporting;
using ForeverAtlas.Groups.Council.Importing;
using ForeverAtlas.Groups.LootProfile;
using ForeverAtlas.Groups.LootRules;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Progression.Gear.Targets;
using ForeverAtlas.Progression.Gear.UpgradeAdvisor.Comparing;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Barrier;
using Profile = ForeverAtlas.Groups.LootProfile.LootProfile;

namespace ForeverAtlas.Groups.Council.Board;

public record CouncilProfileStatus(GroupMemberId MemberId, string Label, int ProfileAgeDays, string ValidUntil, bool AssumedValidity, bool Expired);
/// <summary>NotListed is true only when the member shared a target list without the item. Otherwise a missing rank is unknown.</summary>
public record CouncilItem(int ItemId, int? Rank, bool NotListed);
public record CouncilWin(int ItemId, string? ItemName, int? Rank, int DaysAgo, bool Reported, bool InDecisionLog);
public record CouncilYield(int ItemId, int DaysAgo);
public record CouncilAttendanceWeek(string StartsOn, string EndsOn, string? Evidence);
public record CouncilCandidate(CouncilProfileStatus Status, int? Rank, bool NotListed, GearTargetHorizon? Horizon, decimal? Delta, string? DeltaMethod,
    CouncilItem? Equipped, int? EquipmentAgeDays, CouncilItem[] ReplacedSoonBy, CouncilWin[] Wins, CouncilAttendanceWeek[]? Attendance, int PlusOne,
    CouncilYield[] SteppedAside);
public record CouncilRaid(Guid Id, DateTimeOffset LastAward);

[ReadModel]
[LocalOperation(LocalAccess.DirectLoopback | LocalAccess.PrivateRead)]
public record CouncilBoard(int ItemId, GroupMemberRow[] Members, CouncilProfileStatus[] Profiles, CouncilCandidate[] Candidates,
    LootRulesTerms? Rules, Guid RaidId, CouncilRaid[] Raids)
{
    [NotAnExport("Private local view of consented profiles.")]
    public static async Task<CouncilBoard> ForItem(WorkspaceId workspaceId, int itemId, Guid raidId, GroupMembersStore members, ProfileStore profiles,
        IReadModels models, IEventStore events, TimeProvider clock, CancellationToken cancellationToken)
    {
        try
        {
            return await members.Locked(async () =>
            {
                if (itemId < 0) throw new BadHttpRequestException("Choose a valid item ID.");
                if (workspaceId is null || workspaceId == WorkspaceId.NotSet)
                    throw new GroupMembersRequestFailure(GroupMembersRequestFailure.InactiveWorkspace);
                var contents = await GroupMembersWorkspaces.Active(workspaceId.Value, models, cancellationToken);
                if (!CouncilProfileInput.Active(contents, workspaceId) || await new RetiredSources(events).IsRetired(workspaceId))
                    throw new GroupMembersRequestFailure(GroupMembersRequestFailure.InactiveWorkspace);
                var book = await models.GetInstanceById<LootRulesBook>(workspaceId.Value).WaitAsync(cancellationToken);
                var slots = itemId == 0 ? [] : await CatalogSlots(workspaceId, itemId, models, cancellationToken);
                var stored = profiles.Read(workspaceId.Value, withContents: itemId != 0);
                return CouncilBoardView.For(itemId, raidId, members.Read(workspaceId.Value), stored, book?.Id == workspaceId ? book : null, slots, clock.GetUtcNow());
            }, cancellationToken);
        }
        catch (Exception error) when (GroupMembersWorkspaces.StorageFailure(error))
        {
            throw new GroupMembersRequestFailure(GroupMembersRequestFailure.StorageUnavailable);
        }
    }

    static async Task<int[]> CatalogSlots(WorkspaceId workspace, int itemId, IReadModels models, CancellationToken token)
    {
        var item = await models.GetInstanceById<ItemInfo>(ItemInfoId.For(workspace, itemId).Value).WaitAsync(token);
        return item?.WorkspaceId == workspace && item.Observation.ItemId == itemId && item.Observation.EquipSlot is { } slot ? GearSlots.For(slot) : [];
    }
}

internal static class CouncilBoardView
{
    internal static CouncilBoard For(int item, Guid raidId, GroupMemberRow[] members, StoredProfile[] stored,
        LootRulesBook? book, int[] catalogSlots, DateTimeOffset now)
    {
        var today = UtcDay(now);
        var byMember = stored.Where(row => !row.PastRetention(today)).ToDictionary(row => row.MemberId);
        var profiles = members.Where(member => byMember.ContainsKey(member.Id)).Select(member => Status(member, byMember[member.Id], today)).ToArray();
        var rules = book?.InForce(now)?.Terms;
        var awards = (book?.Decisions ?? []).Where(row => row.Award.Date <= now).ToArray();
        var raids = awards.GroupBy(row => row.RaidId.Value).Select(group => new CouncilRaid(group.Key, group.Max(row => row.Award.Date)))
            .OrderByDescending(raid => raid.LastAward).ThenBy(raid => raid.Id).ToArray();
        if (!raids.Any(raid => raid.Id == raidId)) raidId = raids.FirstOrDefault()?.Id ?? Guid.Empty;
        if (item == 0) return new(item, members, profiles, [], rules, raidId, raids);

        var reports = profiles.Select(status => (Status: status, Data: LootProfileReader.Read(byMember[status.MemberId].Contents)))
            .Where(report => report.Data is not null).Select(report => (report.Status, Data: report.Data!)).ToArray();
        var slots = catalogSlots.Length > 0 ? catalogSlots : reports.Where(report => !report.Status.Expired)
            .SelectMany(report => CouncilItemChoice.SlotsFor(item, report.Data)).Distinct().Order().ToArray();
        var counters = LootRulesPage.View(book, members, new Dictionary<Guid, PrivateLootNote>(), new(raidId), now).Wins.ToDictionary(row => row.MemberId);
        var rows = reports.Select(report => Candidate(item, slots, report.Status, report.Data,
                awards.Where(row => row.Award.Winner == report.Status.MemberId), counters.GetValueOrDefault(report.Status.MemberId)?.PlusOne ?? 0, Yields(report.Status.MemberId, book, awards, today), today))
            .OfType<CouncilCandidate>();
        return new(item, members, profiles, [.. rows], rules, raidId, raids);
    }

    static CouncilProfileStatus Status(GroupMemberRow member, StoredProfile profile, DateOnly today) => new(member.Id, member.Label,
        Math.Max(0, today.DayNumber - UtcDay(DateTimeOffset.FromUnixTimeSeconds(profile.ImportedAt)).DayNumber),
        DayText(profile.ValidUntil), profile.AssumedValidity, profile.Expired(today));

    static CouncilCandidate? Candidate(int item, int[] slots, CouncilProfileStatus status, Profile profile,
        IEnumerable<LootDecision> awards, int counter, CouncilYield[] yields, DateOnly today)
    {
        var targets = profile.Targets ?? [];
        var equipment = profile.Equipped?.Slots ?? [];
        var (target, slot) = CouncilItemChoice.For(item, profile);
        if (slot == 0) slot = equipment.Where(row => slots.Contains(row.Slot)).Select(row => row.Slot).DefaultIfEmpty().Min();
        if (slot == 0) return null;

        var slotTargets = targets.Where(row => row.Slot == slot).ToArray();
        var equipped = equipment.FirstOrDefault(row => row.Slot == slot);
        bool NotListed(int itemId) => profile.Targets?.All(row => row.ItemId != itemId) == true;
        var current = equipped is null ? null : new CouncilItem(equipped.ItemId, slotTargets.FirstOrDefault(row => row.ItemId == equipped.ItemId)?.Rank,
            NotListed(equipped.ItemId));
        var delta = profile.UpgradeDeltas?.Targets.FirstOrDefault(row => row.Slot == slot && row.ItemId == item)?.Delta;
        var replacement = slotTargets.Where(row => row.ItemId != item && row.Rank < (target is null ? int.MaxValue : target.Rank))
            .OrderBy(row => row.Rank).ThenBy(row => row.ItemId);
        return new(status, target?.Rank, NotListed(item), target?.Horizon, delta, delta is null ? null : profile.UpgradeDeltas?.Method, current,
            EquipmentAge(profile, today), [.. replacement.Select(row => new CouncilItem(row.ItemId, row.Rank, false))], Wins(profile, awards, today), Attendance(profile), counter, yields);
    }

    static int? EquipmentAge(Profile profile, DateOnly today) => profile.Equipped?.ObservedAt is { } at
        ? Math.Max(0, today.DayNumber - UtcDay(at).DayNumber) : profile.Equipped?.AgeDays;

    static CouncilAttendanceWeek[]? Attendance(Profile profile) => profile.Attendance?.Weeks is { } weeks
        ? [.. weeks.Select(row => new CouncilAttendanceWeek(DayText(row.StartsOn), DayText(row.EndsOn), row.Evidence))] : null;

    static CouncilWin[] Wins(Profile profile, IEnumerable<LootDecision> awards, DateOnly today)
    {
        var mine = (profile.Wins?.Entries ?? []).Select(row => new CouncilWin(row.ItemId, row.ItemName, row.CurrentRank, today.DayNumber - row.WonOn.DayNumber, true, false));
        var logged = awards.Select(row => new CouncilWin(row.Award.ItemId, null,
            (profile.Targets ?? []).Where(target => target.ItemId == row.Award.ItemId).Select(target => target.Rank).Distinct().Take(2).ToArray() is [var rank] ? rank : null,
            today.DayNumber - UtcDay(row.Award.Date).DayNumber, false, true));
        return [.. mine.Concat(logged).Where(row => row.DaysAgo is >= 0 and < 28).GroupBy(row => (row.ItemId, row.DaysAgo)).Select(group => group.First() with
        {
            InDecisionLog = group.Any(row => row.InDecisionLog),
        }).OrderBy(row => row.DaysAgo).ThenBy(row => row.ItemId)];
    }

    static CouncilYield[] Yields(GroupMemberId member, LootRulesBook? book, LootDecision[] awards, DateOnly today)
    {
        var ids = (book?.Yields ?? []).Where(row => row.MemberId == member).Select(row => row.DecisionId).ToHashSet();
        return [.. awards.Where(row => ids.Contains(row.Id)).Select(row => new CouncilYield(row.Award.ItemId, today.DayNumber - UtcDay(row.Award.Date).DayNumber))
            .Where(row => row.DaysAgo is >= 0 and < 84).OrderBy(row => row.DaysAgo).ThenBy(row => row.ItemId)];
    }

    static DateOnly UtcDay(DateTimeOffset at) => DateOnly.FromDateTime(at.UtcDateTime);
    static string DayText(DateOnly day) => day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
}
