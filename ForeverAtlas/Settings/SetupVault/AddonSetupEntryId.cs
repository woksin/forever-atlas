namespace ForeverAtlas.Settings.SetupVault;

public record AddonSetupEntryId(Guid Value) : ConceptAs<Guid>(Value)
{
    public static implicit operator AddonSetupEntryId(Guid value) => new(value);
}
