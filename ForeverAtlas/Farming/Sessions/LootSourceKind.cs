namespace ForeverAtlas.Farming.Sessions;

/// <summary>Stable wire values for client-reported sources; absence is different from an unknown source.</summary>
internal static class LootSourceKind
{
    internal const int Count = 9;
    internal const int MaxTextLength = 32;

    internal static string Normalize(string? kind) => kind switch
    {
        "creature" or "chest" or "herb" or "ore" or "skinning" or "fishing" or "object" or "disenchant" => kind,
        _ => "unknown"
    };
}

public record FarmLootCapture(bool Partial, bool Unverified);
