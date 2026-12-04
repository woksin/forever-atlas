namespace ForeverAtlas.Professions.Matrix;

public static class ProfessionKeys
{
    public static string Normalize(string? professionKey) => professionKey?.Trim().ToLowerInvariant() ?? string.Empty;
}
