using System.Text;
using static ForeverAtlas.Connector.GeneratedAddonFile;

namespace ForeverAtlas.Connector;

internal static class AlsoOn
{
    const int MaximumCharacters = 8;
    const int MaximumItems = 100;
    const int LifetimeSeconds = 86400;
    const long MaximumUnixSecond = 253402300799;
    static readonly GeneratedAddonFile _file = new("Generated/AlsoOn.lua", "ForeverAtlasAlsoOn",
        "That addon version does not declare Generated/AlsoOn.lua.", "The alt holdings export is invalid, expired or outside the selected scope.");

    internal static Task<bool> Write(ConnectorSettings settings, string input, CancellationToken cancellationToken) =>
        _file.Write<AlsoOnDocument>(settings, settings.AlsoOnInputRoot, input,
            (document, now) => IsValid(document, settings, now), Render, cancellationToken);

    static bool IsValid(AlsoOnDocument? document, ConnectorSettings settings, long now) =>
        document is { Characters.Length: <= MaximumCharacters, Items.Length: <= MaximumItems, ExpiresAt: <= MaximumUnixSecond } &&
        IsCurrent(document.Schema, document.GeneratedAt, document.ExpiresAt, now) &&
        document.ExpiresAt - document.GeneratedAt <= LifetimeSeconds &&
        IsValidScope(document.Scope, settings) && document.Characters.All(name => Plain(name, 64)) &&
        document.Items.All(item => IsValidItem(item, document.Characters.Length, document.GeneratedAt)) &&
        document.Items.DistinctBy(item => item.ItemId).Count() == document.Items.Length;

    static bool IsValidScope(RecommendationScope? scope, ConnectorSettings settings) =>
        scope is { Market: "also-on" } && MatchesScope(scope, settings.WorkspaceId, settings.AlsoOnScope) &&
        Plain(scope.AccountAlias, 120) && Plain(scope.CharacterKey, 120) && Plain(scope.Build, 40);

    static bool IsValidItem(AlsoOnItem? item, int characters, long generatedAt) =>
        item is { ItemId: > 0, Owners.Length: > 0 } && item.Owners.Length <= characters &&
        item.Owners.All(owner => IsValidOwner(owner, characters, generatedAt)) &&
        item.Owners.DistinctBy(owner => owner.CharacterIndex).Count() == item.Owners.Length;

    static bool IsValidOwner(AlsoOnOwner? owner, int characters, long generatedAt) =>
        owner is { CharacterIndex: > 0, ObservedAt: > 0, Bags: null or > 0, Bank: null or > 0, Mail: null or > 0, Auction: null or > 0 } &&
        owner.CharacterIndex <= characters && owner.ObservedAt <= generatedAt && owner.ObservedAt >= generatedAt - LifetimeSeconds &&
        (owner.Bags ?? owner.Bank ?? owner.Mail ?? owner.Auction) is not null;

    static string Render(AlsoOnDocument document)
    {
        var lua = AppendScope(_file.OpenTable(document.GeneratedAt, document.ExpiresAt), document.Scope);
        lua.Append("characters = { ").AppendJoin(", ", document.Characters.Select(Literal)).Append(" },\n  items = {\n");
        foreach (var item in document.Items)
        {
            lua.AppendLine(FormattableString.Invariant($"    {{ itemId = {item.ItemId}, owners = {{"));
            foreach (var owner in item.Owners) AppendOwner(lua, owner);
            lua.AppendLine("    } },");
        }
        return lua.Append("  }\n}\n").ToString();
    }

    static void AppendOwner(StringBuilder lua, AlsoOnOwner owner)
    {
        lua.Append(FormattableString.Invariant($"      {{ characterIndex = {owner.CharacterIndex}, observedAt = {owner.ObservedAt},"));
        AppendCount(lua, "bags", owner.Bags);
        AppendCount(lua, "bank", owner.Bank);
        AppendCount(lua, "mail", owner.Mail);
        AppendCount(lua, "auction", owner.Auction);
        lua.AppendLine(" },");
    }

    static void AppendCount(StringBuilder lua, string location, int? count)
    {
        if (count is { } quantity) lua.Append(FormattableString.Invariant($" {location} = {quantity},"));
    }

    sealed record AlsoOnDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, string[] Characters, AlsoOnItem[] Items);
    sealed record AlsoOnItem(int ItemId, AlsoOnOwner[] Owners);
    sealed record AlsoOnOwner(int CharacterIndex, long ObservedAt, int? Bags, int? Bank, int? Mail, int? Auction);
}
