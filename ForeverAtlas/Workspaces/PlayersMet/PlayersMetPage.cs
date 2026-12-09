using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Security;

namespace ForeverAtlas.Workspaces.PlayersMet;

[ReadModel]
[LocalOperation(LocalAccess.DirectLoopback)]
public record PlayersMetPage(bool Enabled, IEnumerable<PlayersMetRow> Rows)
{
    public static async Task<PlayersMetPage> ForWorkspace(
        Guid workspaceId, PlayersMetStore store, IReadModels models, TimeProvider clock, CancellationToken cancellationToken, int pageIndex = 0)
    {
        if (pageIndex is < 0 or > int.MaxValue / PlayersMetStore.PageSize)
            throw new PlayersMetRequestFailure(PlayersMetRequestFailure.InvalidPage);

        try
        {
            return await store.Locked(async () =>
            {
                var workspace = await PlayersMetWorkspaces.Active(workspaceId, models, cancellationToken);
                if (workspace is null) throw new PlayersMetRequestFailure(PlayersMetRequestFailure.InactiveWorkspace);
                return workspace.PlayersMet is { Enabled: true }
                    ? new PlayersMetPage(true, store.Read(workspaceId, PlayersMetStore.Cutoff(clock.GetUtcNow()), pageIndex))
                    : new PlayersMetPage(false, []);
            }, cancellationToken);
        }
        catch (Exception error) when (PlayersMetWorkspaces.StorageFailure(error))
        {
            throw new PlayersMetRequestFailure(PlayersMetRequestFailure.StorageUnavailable);
        }
    }
}
