namespace ForeverAtlas.Advisor.Mcp.Proposals;

public record McpClientGrantId(Guid Value) : ConceptAs<Guid>(Value);
