using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Market.Watchlist.History;

/// <summary>Reads a watchlist entry as a protected baseline for undoing a watchlist change. The entry is a source-wide reducer, admitted for protected binding.</summary>
/// <param name="ChangeSource">The watchlist entry's stream.</param>
[Command, ProtocolOnly]
internal sealed record ReadUndoWatchlistEntry(Guid ChangeSource)
{
    public UndoSnapshot<WatchlistEntry> Handle([LookUpBy(nameof(ChangeSource))] WatchlistEntry? entry) => UndoReadProtection.Snapshot(entry);
}
