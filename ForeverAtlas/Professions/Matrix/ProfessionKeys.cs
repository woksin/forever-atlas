namespace ForeverAtlas.Professions.Matrix;

public static class ProfessionKeys
{
    // Reuse the existing fixture/manual profession keys only when the Classic name identifies them.
    // Other Classic names and modern skill-line ids remain opaque; there is no localization table.
    internal static string ForRecipeCatalog(string professionKey) => Normalize(professionKey) switch
    {
        "legacy:alchemy" => "alchemy",
        "legacy:enchanting" => "enchanting",
        "legacy:leatherworking" => "leatherworking",
        "legacy:tailoring" => "tailoring",
        var key => key
    };

    public static string Normalize(string? professionKey) => professionKey?.Trim().ToLowerInvariant() ?? string.Empty;
}
