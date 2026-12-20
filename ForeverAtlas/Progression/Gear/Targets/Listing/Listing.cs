using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Gear.Targets.Clearing;
using ForeverAtlas.Progression.Gear.Targets.Horizon;
using ForeverAtlas.Progression.Gear.Targets.Ranking;
using ForeverAtlas.Progression.Gear.Targets.Setting;
using ForeverAtlas.Progression.Gear.UpgradeAdvisor.Comparing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Gear.Targets.Listing;

public record GearTarget(CharacterId CharacterId, int Slot, int ItemId)
{
    public int? Rank { get; init; }
    public GearTargetHorizon? Horizon { get; init; }
    public GearTargetSourceNote? SourceNote { get; init; }
    public GearTargetGuideLink? GuideLink { get; init; }

    internal bool Is(CharacterId characterId, int slot, int itemId) => CharacterId == characterId && Slot == slot && ItemId == itemId;

    internal static bool IsEquipmentSlot(int slot) => slot >= 1 && slot <= GearSlots.Names.Length;
}

/// <summary>Player-entered targets; neither holdings nor market observations are stored here.</summary>
[ReadModel]
public record GearTargetList(WorkspaceId Id, GearTarget[] Targets)
{
    internal const int MaximumTargets = 500;

    internal GearTarget? Find(CharacterId characterId, int slot, int itemId) =>
        Targets.FirstOrDefault(target => target.Is(characterId, slot, itemId));

    internal bool IsFullFor(GearTarget target) => Targets.Length >= MaximumTargets && Find(target.CharacterId, target.Slot, target.ItemId) is null;

    public static GearTargetList Reduce(GearTargetSet set, GearTargetList? current, EventContext context)
    {
        var list = current ?? new GearTargetList(new(Guid.Parse(context.EventSourceId.Value)), []);
        return list.Find(set.CharacterId, set.Slot, set.ItemId) is not null ? list :
            list with { Targets = [.. list.Targets, new GearTarget(set.CharacterId, set.Slot, set.ItemId)] };
    }

    public static GearTargetList? Reduce(GearTargetCleared cleared, GearTargetList? current)
    {
        if (current?.Find(cleared.CharacterId, cleared.Slot, cleared.ItemId) is not { } target) return current;
        var remaining = current.WithRank(target, null);
        return remaining with { Targets = [.. remaining.Targets.Where(row => !row.Is(cleared.CharacterId, cleared.Slot, cleared.ItemId))] };
    }

    public static GearTargetList? Reduce(GearTargetRanked ranked, GearTargetList? current) =>
        current?.Find(ranked.CharacterId, ranked.Slot, ranked.ItemId) is { } target ? current.WithRank(target, ranked.Rank) : current;

    public static GearTargetList? Reduce(GearTargetUnranked unranked, GearTargetList? current) =>
        current?.Find(unranked.CharacterId, unranked.Slot, unranked.ItemId) is { } target ? current.WithRank(target, null) : current;

    public static GearTargetList? Reduce(GearTargetHorizonSet set, GearTargetList? current) =>
        current?.Update(set.CharacterId, set.Slot, set.ItemId, target => target with { Horizon = set.Horizon });

    public static GearTargetList? Reduce(GearTargetSourceNoted noted, GearTargetList? current) =>
        current?.Update(noted.CharacterId, noted.Slot, noted.ItemId, target => target with { SourceNote = noted.SourceNote, GuideLink = noted.GuideLink });

    public static GearTargetList? Reduce(WorkspaceDeleted deleted, GearTargetList? current) => null;

    GearTargetList Update(CharacterId characterId, int slot, int itemId, Func<GearTarget, GearTarget> change) =>
        this with { Targets = [.. Targets.Select(row => row.Is(characterId, slot, itemId) ? change(row) : row)] };

    GearTargetList WithRank(GearTarget target, int? rank)
    {
        if (target.Rank == rank) return this;

        // The fact is an insertion at a position, not a snapshot of the other ranks. Apply it to the ordered peers on replay.
        var ranked = Targets.Where(row => row.CharacterId == target.CharacterId && row.Slot == target.Slot &&
            row.ItemId != target.ItemId && row.Rank.HasValue).OrderBy(row => row.Rank).Select(row => row.ItemId).ToList();
        if (rank is { } position) ranked.Insert(Math.Clamp(position, 1, ranked.Count + 1) - 1, target.ItemId);
        var positions = ranked.Select((item, index) => (item, rank: (int?)(index + 1))).ToDictionary(row => row.item, row => row.rank);
        return this with { Targets = [.. Targets.Select(row => row.CharacterId == target.CharacterId && row.Slot == target.Slot
            ? row with { Rank = positions.GetValueOrDefault(row.ItemId) } : row)] };
    }
}
