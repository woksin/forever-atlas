using System.Globalization;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.LootAddons;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Groups.LootRules.Decisions.Importing;

public enum LootAwardSource { Gargul, RCLootCouncil }

public sealed record ImportedLootAward(LootDecisionId Id, LootRulesVersionId? VersionId, LootRaidId RaidId, int ItemId,
    DateOnly Date, GroupMemberId Winner, LootAwardSource Source, string? Instance)
{
    internal LootDecision ToDecision() => new(Id, VersionId, RaidId, Guid.Empty,
        new(ItemId, AwardHistory.StartOfDay(Date), [], Winner, LootClause.Unspecified, false), Source, Instance);
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("loot-decisions-imported")]
public sealed record LootDecisionsImported(WorkspaceId WorkspaceId, ImportedLootAward[] Awards);

public sealed record AwardHistorySummary(int NewAwards, int AlreadyImported, int UnmatchedWinners, int FutureAwards);

internal sealed record AwardHistoryPlan(AwardHistorySummary Summary, ImportedLootAward[] Awards);

internal static class AwardHistory
{
    internal const int ReceiptLimit = 5000;

    internal static Result<AwardHistoryPlan, ValidationResult> Resolve(WorkspaceId workspace, string adapter, string content, LootRulesBook? book,
        GroupMembersStore members, DateTimeOffset now)
    {
        var parsed = LootAddonFile.Parse(adapter, content);
        if (!parsed.TryGetResult(out var values)) return parsed.GetError();
        var roster = ReadRoster(workspace, members);
        return Plan(workspace, book, LootAddonFile.Awards(adapter, values, ResolveWinner, includeUnmatched: true), now);

        GroupMemberId? ResolveWinner(string? name, string? realm) =>
            LootAddonRoster.QualifiedKey(name, realm) is { } key ? roster.GetValueOrDefault(key) : null;
    }

    static Result<AwardHistoryPlan, ValidationResult> Plan(WorkspaceId workspace, LootRulesBook? book,
        IEnumerable<(GroupMemberId? Winner, LootAddonEntry Entry)> entries, DateTimeOffset now)
    {
        var seen = (book?.ImportedIds ?? []).ToHashSet();
        var remaining = Math.Min(ReceiptLimit - seen.Count, LootRulesInput.MaxDecisions - (book?.Decisions.Length ?? 0));
        var awards = new List<ImportedLootAward>();
        var unmatched = 0;
        var duplicate = 0;
        var future = 0;
        foreach (var (winner, entry) in entries)
        {
            // The pinned award readers emit a civil date, not a wall-clock timestamp.
            var date = DateOnly.ParseExact(entry.Date!, "yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (StartOfDay(date) > now) { future++; continue; }
            if (winner is null) { unmatched++; continue; }
            var id = new LootDecisionId(ObservationIdentifier.For("loot-addon-award", workspace, winner.Value.ToString("D"), entry.RecordId));
            if (!seen.Add(id)) { duplicate++; continue; }
            if (awards.Count >= remaining)
                return ValidationResult.Error("This import would exceed the workspace's loot decision history limit.", ["Content"]);
            awards.Add(Decision(workspace, book, winner, entry, id, date));
        }
        return new AwardHistoryPlan(new(awards.Count, duplicate, unmatched, future), [.. awards]);
    }

    static Dictionary<string, GroupMemberId> ReadRoster(WorkspaceId workspace, GroupMembersStore members)
    {
        try
        {
            return members.Read(workspace.Value, includeRetired: false)
                .Select(row => (Key: LootAddonRoster.QualifiedKey(row.Label), row.Id))
                .Where(row => row.Key is not null).GroupBy(row => row.Key!, StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() == 1).ToDictionary(group => group.Key, group => group.Single().Id, StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception error) when (GroupMembersWorkspaces.StorageFailure(error))
        {
            throw new GroupMembersRequestFailure(GroupMembersRequestFailure.StorageUnavailable);
        }
    }

    static ImportedLootAward Decision(WorkspaceId workspace, LootRulesBook? book, GroupMemberId winner, LootAddonEntry entry, LootDecisionId id, DateOnly date)
    {
        var raid = entry.Instance is { } instance ? ObservationIdentifier.For("loot-addon-raid", workspace, entry.Date!, instance) : id.Value;
        return new(id, book?.InForce(StartOfDay(date))?.Id, new(raid), entry.ItemId, date, winner,
            entry.Source == LootAddonFile.Gargul ? LootAwardSource.Gargul : LootAwardSource.RCLootCouncil, entry.Instance);
    }

    internal static DateTimeOffset StartOfDay(DateOnly date) => new(date, TimeOnly.MinValue, TimeSpan.Zero);
}
