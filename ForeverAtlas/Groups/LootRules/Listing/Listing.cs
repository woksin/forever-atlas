using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Exporting;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Security;

namespace ForeverAtlas.Groups.LootRules.Listing;

public record LootDecisionRow(LootDecision Decision, string? RaidLabel, string? Reason);
public record LootWinRow(GroupMemberId MemberId, string Label, int Wins, int PlusOne);

[ReadModel]
[LocalOperation(LocalAccess.DirectLoopback | LocalAccess.PrivateRead)]
public record LootRulesPage(LootRulesVersion? ActiveRules, LootRulesVersion[] Versions, LootDecisionRow[] Awards,
    GroupMemberRow[] Members, LootWinRow[] Wins)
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
        var wins = awards.Where(decision => decision.Award.Date <= now).GroupBy(decision => decision.Award.Winner).Select(group => new LootWinRow(group.Key,
            labels.GetValueOrDefault(group.Key, GroupMembersStore.ForgottenLabel), group.Count(decision => decision.Award.Date > recentStart), group.Count(decision =>
                active is not null && decision.VersionId == active.Id && (active.Terms.Reset switch
                {
                    LootReset.Weekly => decision.Award.Date >= weeklyStart,
                    LootReset.PerRaid => decision.RaidId == raid,
                    _ => false,
                })))).Where(row => row.Wins > 0 || row.PlusOne > 0).OrderByDescending(row => row.Wins).ThenBy(row => row.Label, StringComparer.OrdinalIgnoreCase);
        return new(active, book?.Versions ?? [],
            [.. awards.Select(decision => AwardRow(decision, notes.GetValueOrDefault(decision.EditId)))], members, [.. wins]);
    }

    static LootDecisionRow AwardRow(LootDecision decision, PrivateLootNote? note) =>
        new(decision, decision.Instance ?? note?.RaidLabel, note?.Reason);
}
