namespace ForeverAtlas.Security.Pairing;

/// <summary>Public identifier for managing a paired device; not its authentication credential.</summary>
public sealed record PairedDeviceId(Guid Value) : ConceptAs<Guid>(Value);
