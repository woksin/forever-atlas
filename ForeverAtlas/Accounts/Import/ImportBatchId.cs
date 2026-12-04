using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import;

public record ImportBatchId(Guid Value) : EventSourceId<Guid>(Value)
{
    public static readonly ImportBatchId NotSet = new(Guid.Empty);

    public static ImportBatchId New() => new(Guid.NewGuid());

    public static ImportBatchId For(WorkspaceId workspaceId, BatchKey batchKey) =>
        new(ObservationIdentifier.For("batch", workspaceId, batchKey.Value));

    public static implicit operator ImportBatchId(Guid value) => new(value);
}
