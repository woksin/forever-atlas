using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Market.Watchlist.History;

/// <summary>Reads the watchlist groups as a protected baseline for undoing a watchlist change. The groups are a source-wide reducer, admitted for protected binding.</summary>
/// <param name="ChangeSource">The watchlist groups' stream.</param>
[Command, ProtocolOnly]
internal sealed record ReadUndoWatchlistGroups(Guid ChangeSource)
{
    public UndoSnapshot<WatchlistGroups> Handle([LookUpBy(nameof(ChangeSource))] WatchlistGroups? groups) => UndoReadProtection.Snapshot(groups);
}
