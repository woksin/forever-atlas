using Cratis.Arc.Validation;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Groups.LootRules;

public record LootRulesVersionId(Guid Value) : ConceptAs<Guid>(Value);
public record LootDecisionId(Guid Value) : ConceptAs<Guid>(Value);
public record LootRaidId(Guid Value) : ConceptAs<Guid>(Value);

public enum LootTemplate { Unspecified, Council, MainSpecPlusOne, SoftReserve, PriorityList }
public enum LootReset { None, Weekly, PerRaid }
public enum UnreservedLoot { None, MainSpecThenOffSpec, OpenRoll }
public enum LootRole { None, Tank, Healer, Damage }
public enum LootClause { Unspecified, RaidImpact, BestInSlot, UpgradeSize, Attendance, RecentWins, MainSpec, OffSpec, Reserve, TieRoll, OpenRoll, Priority }

public record LootPriority(int Seat, LootRole Role);
public record ItemLootPriority(int ItemId, LootPriority[] Order);

public record LootRulesTerms(LootTemplate Template, LootClause[] Criteria, LootReset Reset, int Reserves, bool TieRoll,
    UnreservedLoot Unreserved, ItemLootPriority[] Priorities)
{
    internal bool Valid() => Criteria is not null && Priorities is not null && Template switch
    {
        LootTemplate.Council => Criteria.Length is >= 1 and <= 5 && Criteria.Distinct().Count() == Criteria.Length &&
            Criteria.All(clause => clause is LootClause.RaidImpact or LootClause.BestInSlot or LootClause.UpgradeSize or LootClause.Attendance or LootClause.RecentWins) &&
            Reset == LootReset.None && NoReserves && Priorities.Length == 0,
        LootTemplate.MainSpecPlusOne => Criteria.Length == 0 && Reset is LootReset.Weekly or LootReset.PerRaid && NoReserves && Priorities.Length == 0,
        LootTemplate.SoftReserve => Criteria.Length == 0 && Reset == LootReset.None && Reserves is >= 1 and <= 10 && TieRoll &&
            Unreserved is UnreservedLoot.MainSpecThenOffSpec or UnreservedLoot.OpenRoll && Priorities.Length == 0,
        LootTemplate.PriorityList => Criteria.Length == 0 && Reset == LootReset.None && NoReserves && Priorities.Length is >= 1 and <= 50 &&
            Priorities.All(ValidPriority) && Priorities.Select(item => item.ItemId).Distinct().Count() == Priorities.Length,
        _ => false,
    };

    internal bool Applies(int item, LootClause clause) => Template switch
    {
        LootTemplate.Council => Criteria.Contains(clause),
        LootTemplate.MainSpecPlusOne => clause is LootClause.MainSpec or LootClause.OffSpec,
        LootTemplate.SoftReserve => clause is LootClause.Reserve or LootClause.TieRoll || (Unreserved == UnreservedLoot.OpenRoll
            ? clause == LootClause.OpenRoll : clause is LootClause.MainSpec or LootClause.OffSpec),
        LootTemplate.PriorityList => clause == LootClause.Priority && Priorities.Any(priority => priority.ItemId == item),
        _ => false,
    };

    bool NoReserves => Reserves == 0 && !TieRoll && Unreserved == UnreservedLoot.None;

    static bool ValidPriority(ItemLootPriority priority) => priority is { ItemId: > 0, Order.Length: >= 1 and <= 40 } &&
        priority.Order.All(choice => choice is not null && (choice.Seat is >= 1 and <= 40 && choice.Role == LootRole.None ||
            choice.Seat == 0 && choice.Role is LootRole.Tank or LootRole.Healer or LootRole.Damage)) &&
        priority.Order.Distinct().Count() == priority.Order.Length;
}

public record LootAward(int ItemId, DateTimeOffset Date, GroupMemberId[] Candidates, GroupMemberId Winner, LootClause Clause, bool Traded)
{
    internal bool Valid() => ItemId > 0 && Date > DateTimeOffset.UnixEpoch && LootRulesInput.ValidMembers(Candidates) &&
        Winner is not null && Candidates.Contains(Winner) && Enum.IsDefined(Clause) && Clause != LootClause.Unspecified;
}

internal static class LootRulesInput
{
    internal const int MaxVersions = 100;
    internal const int MaxDecisions = 1000;
    internal const int MaxYields = 40;
    internal const int MaxReason = 200;
    internal const int MaxRaidLabel = 80;

    internal static bool Active(WorkspaceContents? workspace, WorkspaceId id) => workspace is { IsDeleted: false, IsDemo: false } && workspace.Id == id;
    internal static bool ValidMembers(GroupMemberId[]? ids) => ids is { Length: >= 1 and <= 40 } &&
        ids.All(id => id is not null && id != GroupMemberId.NotSet) && ids.Distinct().Count() == ids.Length;

    internal static bool Plain(string? value, int max) => value is not null && value.Length <= max && !value.Any(char.IsControl);
    internal static ValidationResult Inactive() => ValidationResult.Error("Choose an active workspace.", ["WorkspaceId"]);
    internal static ValidationResult MissingDecision() => ValidationResult.Error("The decision is no longer in the log.", ["DecisionId"]);
}
