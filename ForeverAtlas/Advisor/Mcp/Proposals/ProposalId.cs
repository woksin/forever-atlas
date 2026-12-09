namespace ForeverAtlas.Advisor.Mcp.Proposals;

public record ProposalId(Guid Value) : EventSourceId<Guid>(Value)
{
    public static readonly ProposalId NotSet = new(Guid.Empty);

    public static ProposalId New() => new(Guid.NewGuid());

    public static implicit operator ProposalId(Guid value) => new(value);
}
