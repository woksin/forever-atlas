using ForeverAtlas.Collections.Goals.Progress;

namespace ForeverAtlas.Goals.Opportunities.Planning;

/// <summary>A source partitions pending claims into independent blocks. Each claim belongs to one block.</summary>
public interface ICollectionBlockSource
{
    IEnumerable<PlannedBlock> Blocks(IEnumerable<CollectionTarget> targets);
}

/// <summary>Only the player's grouping and time reservations; not a catalog of in-game sources.</summary>
public class ManualBlockSource : ICollectionBlockSource
{
    public IEnumerable<PlannedBlock> Blocks(IEnumerable<CollectionTarget> targets) =>
        targets.Where(target => target.ManuallyAcquiredAt is null)
            .GroupBy(target => (target.SharedRun, Solo: target.SharedRun.HasValue ? null : new CollectionClaim(target.Kind, target.CollectibleId)))
            .Select(group => new PlannedBlock(group.Key.SharedRun, group.Max(target => target.BlockMinutes),
                [.. group.Select(target => new CollectionClaim(target.Kind, target.CollectibleId)).Distinct()
                    .OrderBy(claim => claim.Kind).ThenBy(claim => claim.CollectibleId.Value)]));
}
