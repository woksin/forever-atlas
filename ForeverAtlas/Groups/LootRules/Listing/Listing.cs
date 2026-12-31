using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Exporting;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Security;

namespace ForeverAtlas.Groups.LootRules.Listing;

public record LootDecisionRow(LootDecision Decision, string? RaidLabel, string? Reason, GroupMemberId[] SteppedAside);
public record LootWinRow(GroupMemberId MemberId, string Label, int Wins, int PlusOne);
public record LootClauseWins(LootClause Clause, int Wins);
public record LootFairnessRow(GroupMemberId? MemberId, string Label, LootDecision? LastWin, int WinsIn4Weeks, int WinsIn12Weeks,
    LootClauseWins[] Clauses, int PlusOne, int SteppedAsideIn12Weeks);

// Forgotten is one summary of every winner who is no longer a member. An empty log has no fairness at all.
public record LootFairness(LootDecision First, LootDecision Last, int WithoutClause, LootFairnessRow[] Members, LootFairnessRow? Forgotten);

[ReadModel]
[LocalOperation(LocalAccess.DirectLoopback | LocalAccess.PrivateRead)]
public record LootRulesPage(LootRulesVersion? ActiveRules, LootRulesVersion[] Versions, LootDecisionRow[] Awards,
    GroupMemberRow[] Members, LootWinRow[] Wins, LootFairness? Fairness)
{
    [NotAnExport("Private local UI, including member labels and decision notes.")]
    public static async Task<LootRulesPage> ForLootRules(Guid workspaceId, Guid raidId, GroupMembersStore members,
        LootRulesPrivate notes, IReadModels models, TimeProvider clock, CancellationToken cancellationToken)
    {
        try
        {
            return await members.Locked(async () =>
            {
                if (await GroupMembersWorkspaces.Active(workspaceId, models, cancellationToken) is null)
                    throw new GroupMembersRequestFailure(GroupMembersRequestFailure.InactiveWorkspace);
                var book = await models.GetInstanceById<LootRulesBook>(workspaceId).WaitAsync(cancellationToken);
                return View(book, members.Read(workspaceId), notes.Read(workspaceId), new(raidId), clock.GetUtcNow());
            }, cancellationToken);
        }
        catch (Exception error) when (GroupMembersWorkspaces.StorageFailure(error))
        {
            throw new GroupMembersRequestFailure(GroupMembersRequestFailure.StorageUnavailable);
        }
    }

    internal static LootRulesPage View(LootRulesBook? book, GroupMemberRow[] members, IReadOnlyDictionary<Guid, PrivateLootNote> notes,
        LootRaidId raid, DateTimeOffset now)
    {
        var active = book?.InForce(now);
        var awards = (book?.Decisions ?? []).OrderByDescending(decision => decision.Award.Date).ThenBy(decision => decision.Id.Value).ToArray();
        if (raid.Value == Guid.Empty && awards.FirstOrDefault() is { } latest) raid = latest.RaidId;
        var recentStart = now.AddDays(-28);
        var labels = members.ToDictionary(member => member.Id, member => member.Label);
        var weeklyStart = new DateTimeOffset(now.UtcDateTime.Date.AddDays(-((int)now.UtcDateTime.DayOfWeek + 6) % 7), TimeSpan.Zero);
        LootWinRow[] wins = [.. awards.Where(decision => decision.Award.Date <= now).GroupBy(decision => decision.Award.Winner).Select(group => new LootWinRow(group.Key,
            labels.GetValueOrDefault(group.Key, GroupMembersStore.ForgottenLabel), group.Count(decision => decision.Award.Date > recentStart), group.Count(decision =>
                active is not null && decision.VersionId == active.Id && (active.Terms.Reset switch
                {
                    LootReset.Weekly => decision.Award.Date >= weeklyStart,
                    LootReset.PerRaid => decision.RaidId == raid,
                    _ => false,
                })))).Where(row => row.Wins > 0 || row.PlusOne > 0).OrderByDescending(row => row.Wins).ThenBy(row => row.Label, StringComparer.OrdinalIgnoreCase)];
        return new(active, book?.Versions ?? [],
            [.. awards.Select(decision => AwardRow(decision, notes.GetValueOrDefault(decision.EditId), book?.YieldsFor(decision.Id) ?? []))], members, wins,
            FairnessOf([.. awards.Where(decision => decision.Award.Date <= now)], book?.Yields ?? [], members, wins, now));
    }

    static LootFairness? FairnessOf(LootDecision[] newestFirst, LootYield[] yields, GroupMemberRow[] members, LootWinRow[] counters, DateTimeOffset now)
    {
        if (newestFirst.Length == 0) return null;
        var known = members.Select(member => member.Id).ToHashSet();
        var plusOne = counters.ToLookup(row => row.MemberId, row => row.PlusOne);
        var byWinner = newestFirst.ToLookup(decision => decision.Award.Winner);
        var forgotten = byWinner.Where(group => !known.Contains(group.Key)).ToArray();
        var recent = newestFirst.Where(decision => decision.Award.Date > now.AddDays(-84)).Select(decision => decision.Id).ToHashSet();
        var steppedAside = yields.Where(row => recent.Contains(row.DecisionId)).ToLookup(row => row.MemberId);
        var forgottenYields = steppedAside.Where(group => !known.Contains(group.Key)).Sum(group => group.Count());
        return new(newestFirst[^1], newestFirst[0], newestFirst.Count(decision => decision.Award.Clause == LootClause.Unspecified),
            [.. members.Select(member => FairnessRow(member.Id, member.Label, [.. byWinner[member.Id]], plusOne[member.Id].Sum(), steppedAside[member.Id].Count(), now))
                .OrderBy(row => row.LastWin?.Award.Date).ThenBy(row => row.Label, StringComparer.OrdinalIgnoreCase)],
            forgotten.Length == 0 && forgottenYields == 0 ? null : FairnessRow(null, GroupMembersStore.ForgottenLabel,
                [.. newestFirst.Where(decision => !known.Contains(decision.Award.Winner))], forgotten.Sum(group => plusOne[group.Key].Sum()), forgottenYields, now));
    }

    static LootFairnessRow FairnessRow(GroupMemberId? member, string label, LootDecision[] newestFirst, int plusOne, int steppedAside, DateTimeOffset now)
    {
        var within12Weeks = newestFirst.Where(decision => decision.Award.Date > now.AddDays(-84)).ToArray();
        return new(member, label, newestFirst.FirstOrDefault(), within12Weeks.Count(decision => decision.Award.Date > now.AddDays(-28)), within12Weeks.Length,
            [.. within12Weeks.GroupBy(decision => decision.Award.Clause).OrderBy(group => group.Key).Select(group => new LootClauseWins(group.Key, group.Count()))],
            plusOne, steppedAside);
    }

    static LootDecisionRow AwardRow(LootDecision decision, PrivateLootNote? note, GroupMemberId[] steppedAside) =>
        new(decision, decision.Instance ?? note?.RaidLabel, note?.Reason, steppedAside);
}
