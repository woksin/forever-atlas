using ForeverAtlas.Market.Providers.Auctionator;

namespace ForeverAtlas.Connector;

internal sealed record AuctionatorSource
{
    internal const string FileName = "Auctionator.lua";

    public string? Name { get; init; }
    public int? Root { get; init; }
    public string? Install { get; init; }
    public string? Account { get; init; }
    public string? RealmFactionKey { get; init; }
    public string? Region { get; init; }
    public string? Ruleset { get; init; }
    public string? House { get; init; }

    internal bool IsConfigured(int rootCount) => IsMappingName(Name) && Root is int root && root >= 0 && root < rootCount &&
        IsAccountFolder(Account) && HasMarketMapping();

    internal string PathUnder(string[] roots)
    {
        if (!IsConfigured(roots.Length)) throw new InvalidDataException("Configure a named Auctionator source and an explicit market mapping.");
        var install = string.IsNullOrEmpty(Install) ? string.Empty : Install.Replace('\\', '/') + "/";
        return LocalFiles.Confined(roots[Root!.Value], $"{install}WTF/Account/{Account}/SavedVariables/{FileName}");
    }

    internal async Task<string> ExportShoppingLists(string[] roots, CancellationToken cancellationToken)
    {
        var snapshot = await Synchronization.Snapshot(PathUnder(roots), cancellationToken);
        return AuctionatorShoppingLists.ToExport(AuctionatorShoppingLists.FromSavedVariables(snapshot.Text));
    }

    internal object Mapping() => new { ProviderMarketKey = RealmFactionKey, Region = Region!.Trim(), Ruleset = Ruleset!.Trim(), House = House!.Trim() };

    bool HasMarketMapping() => !string.IsNullOrWhiteSpace(RealmFactionKey) && !RealmFactionKey.Any(char.IsControl) &&
        IsScopePart(Region) && IsScopePart(Ruleset) && IsScopePart(House);

    static bool IsMappingName(string? name) => name is { Length: > 0 and <= 40 } &&
        name.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_');

    static bool IsAccountFolder(string? account) => !string.IsNullOrWhiteSpace(account) &&
        !account.Any(character => character is '/' or '\\' || char.IsControl(character));

    static bool IsScopePart(string? part) =>
        part?.Trim() is { Length: >= 1 and <= 40 } text && char.IsAsciiLetterOrDigit(text[0]) &&
        text.All(character => char.IsAsciiLetterOrDigit(character) || character is ' ' or '-');
}
