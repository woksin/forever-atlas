namespace ForeverAtlas.Inventory.Restock.Substitutions;

public record ConsumableGroupId(Guid Value) : ConceptAs<Guid>(Value);
