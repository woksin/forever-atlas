namespace ForeverAtlas.Connector;

/// <summary>Which app character an addon character's exports belong to.</summary>
internal abstract record AddonExportTarget
{
    AddonExportTarget() { }

    /// <summary>No confirmed link moves this character: its derived id is the one to export.</summary>
    internal sealed record Own(Guid CharacterId) : AddonExportTarget;

    /// <summary>
    /// The player confirmed that this entry is another character. An export under the kept id is not safe to assume:
    /// the app accepts only the key of whichever entry it observed last on the kept character.
    /// </summary>
    internal sealed record Linked(Guid KeptCharacterId) : AddonExportTarget;
}
