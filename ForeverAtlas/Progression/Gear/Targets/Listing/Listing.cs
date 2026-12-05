using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Gear.Targets.Clearing;
using ForeverAtlas.Progression.Gear.Targets.Setting;
using ForeverAtlas.Progression.Gear.UpgradeAdvisor.Comparing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Gear.Targets.Listing;

public record GearTarget(CharacterId CharacterId, int Slot, int ItemId)
{
    internal static bool IsEquipmentSlot(int slot) => slot >= 1 && slot <= GearSlots.Names.Length;
}

/// <summary>Player-entered targets; neither holdings nor market observations are stored here.</summary>
[ReadModel]
public record GearTargetList(WorkspaceId Id, GearTarget[] Targets)
{
    internal const int MaximumTargets = 500;

    internal bool IsFullFor(GearTarget target) => Targets.Length >= MaximumTargets && !Targets.Contains(target);

    public static GearTargetList Reduce(GearTargetSet set, GearTargetList? current, EventContext context)
    {
        var list = current ?? new GearTargetList(new(Guid.Parse(context.EventSourceId.Value)), []);
        var target = new GearTarget(set.CharacterId, set.Slot, set.ItemId);
        return list.Targets.Contains(target) ? list : list with { Targets = [.. list.Targets, target] };
    }

    public static GearTargetList? Reduce(GearTargetCleared cleared, GearTargetList? current)
    {
        var target = new GearTarget(cleared.CharacterId, cleared.Slot, cleared.ItemId);
        return current is null ? null : current with { Targets = [.. current.Targets.Where(existing => existing != target)] };
    }

    public static GearTargetList? Reduce(WorkspaceDeleted deleted, GearTargetList? current) => null;
}
