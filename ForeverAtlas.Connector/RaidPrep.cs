using System.Globalization;
using System.Text;
using System.Text.Json.Serialization;
using static ForeverAtlas.Connector.GeneratedAddonFile;

namespace ForeverAtlas.Connector;

internal sealed record RaidPrepDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, RaidPrepAssignment[] Items);
internal sealed record RaidPrepAssignment(string TemplateName, string Source, RaidPrepRaid? Raid, RaidPrepItem[] Items, RaidPrepManualCheck[] ManualChecks);
internal sealed record RaidPrepRaid(string Name, long PlannedAt, [property: JsonRequired] bool Cancelled);
internal sealed record RaidPrepItem(int ItemId, string Name, long RequiredQuantity, long? ObservedQuantity, RaidPrepHolding[] Holdings);
internal sealed record RaidPrepHolding(string Location, long? Quantity, string Knowledge, string? Completeness, long? ObservedAt, string? Source);
internal sealed record RaidPrepManualCheck(string Text, [property: JsonRequired] bool IsChecked);

internal static class RaidPrep
{
    const long MaxUnixSecond = 253402300799;
    const long MaxSafeInteger = 9007199254740991;
    const int MaxRows = 300;
    const int MaxLuaBytes = 1024 * 1024;
    static readonly GeneratedAddonFile _file = new(
        "Generated/RaidPrep.lua", "ForeverAtlasRaidPrep",
        "The Forever Atlas manifest does not declare the generated raid prep file.",
        "Use a current schema-1 document matching the configured raid prep scope and limits.");

    internal static Task<bool> Write(ConnectorSettings settings, string input, CancellationToken cancellationToken) =>
        _file.Write<RaidPrepDocument>(settings, settings.RaidPrepInputRoot, input,
            (document, now) => IsValid(document, settings, now), Render, cancellationToken);

    static bool IsValid(RaidPrepDocument? document, ConnectorSettings settings, long now) =>
        document is { Items.Length: <= MaxRows, Scope: not null, ExpiresAt: <= MaxUnixSecond } &&
        IsCurrent(document.Schema, document.GeneratedAt, document.ExpiresAt, now) &&
        document.ExpiresAt - document.GeneratedAt <= 6 * 60 * 60 &&
        ValidScope(document.Scope, settings) &&
        document.Items.All(assignment => ValidAssignment(assignment, document.GeneratedAt)) &&
        document.Items.Sum(assignment => 1 + assignment.Items.Length + assignment.ManualChecks.Length) <= MaxRows;

    static bool ValidScope(RecommendationScope scope, ConnectorSettings settings) =>
        scope.Market == "raidprep" && MatchesScope(scope, settings.WorkspaceId, settings.RaidPrepScope) &&
        Plain(scope.AccountAlias, 120) && Plain(scope.CharacterKey, 120) && Plain(scope.Build, 40);

    static bool ValidAssignment(RaidPrepAssignment assignment, long generatedAt) =>
        assignment is { Items.Length: <= 50, ManualChecks.Length: <= 50, Source: "raid-prep-assignment" } &&
        Plain(assignment.TemplateName, 80) && assignment.Items.Length + assignment.ManualChecks.Length > 0 &&
        ValidRaid(assignment.Raid) && ValidItems(assignment.Items, generatedAt) &&
        assignment.ManualChecks.All(check => check is not null && Plain(check.Text, 160));

    static bool ValidRaid(RaidPrepRaid? raid) =>
        raid is null || (raid is { PlannedAt: >= 1 and <= MaxUnixSecond } && Plain(raid.Name, 180));

    static bool ValidItems(RaidPrepItem[] items, long generatedAt) =>
        items.All(item => ValidItem(item, generatedAt)) && items.Select(item => item.ItemId).Distinct().Count() == items.Length;

    static bool ValidItem(RaidPrepItem item, long generatedAt) =>
        item is { ItemId: > 0, RequiredQuantity: > 0 and <= MaxSafeInteger, Holdings: [var bags, var bank, var mail] } &&
        Plain(item.Name, 120) && ValidHolding(bags, "bags", generatedAt) && ValidHolding(bank, "bank", generatedAt) &&
        ValidHolding(mail, "mail", generatedAt) && item.ObservedQuantity is null or >= 0 and <= MaxSafeInteger &&
        item.ObservedQuantity == (item.Holdings.Any(holding => holding.Quantity.HasValue) ? item.Holdings.Sum(holding => holding.Quantity) : null);

    static bool ValidHolding(RaidPrepHolding holding, string location, long generatedAt) =>
        holding is { Completeness: null or "unknown" or "partial" or "complete", Quantity: null or >= 0 and <= MaxSafeInteger } &&
        holding.Location == location && (holding.ObservedAt is null || holding.ObservedAt >= 1 && holding.ObservedAt <= generatedAt) &&
        (holding.Source is null || Plain(holding.Source, 120)) && ValidCoverage(holding);

    static bool ValidCoverage(RaidPrepHolding holding) => holding.Knowledge switch
    {
        "unknown" => holding.Quantity is null && (holding.Completeness is null or "unknown" || holding.ObservedAt is null),
        "known" or "stale" => holding.ObservedAt is not null && (holding.Completeness switch
        {
            "complete" => holding.Quantity is not null,
            "partial" => holding.Quantity is null or > 0,
            _ => false
        }),
        _ => false
    };

    static bool Plain(string value, int limit)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > limit) return false;
        foreach (var rune in value.EnumerateRunes())
        {
            if (rune.Value == '|' || Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format or
                UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator)
                return false;
        }
        return true;
    }

    static string Render(RaidPrepDocument document)
    {
        var lua = _file.OpenTable(document.GeneratedAt, document.ExpiresAt, document.Scope);
        foreach (var assignment in document.Items)
        {
            lua.Append("  { templateName = ").Append(Literal(assignment.TemplateName)).Append(", source = ").Append(Literal(assignment.Source));
            if (assignment.Raid is { } raid)
                lua.Append(FormattableString.Invariant($", raid = {{ name = {Literal(raid.Name)}, plannedAt = {raid.PlannedAt}, cancelled = {Boolean(raid.Cancelled)} }}"));
            lua.Append(",\n    items = {\n");
            foreach (var item in assignment.Items) RenderItem(lua, item);
            lua.Append("    }, manualChecks = {\n");
            foreach (var check in assignment.ManualChecks)
                lua.Append("      { text = ").Append(Literal(check.Text)).Append(", isChecked = ").Append(Boolean(check.IsChecked)).Append(" },\n");
            lua.Append("    } },\n");
        }
        // The shared literal encoder emits ASCII only.
        if (lua.Length + 4 > MaxLuaBytes) throw new InvalidDataException("The generated raid prep file exceeds the supported size.");
        return lua.Append("} }\n").ToString();
    }

    static void RenderItem(StringBuilder lua, RaidPrepItem item)
    {
        lua.Append(FormattableString.Invariant($"      {{ itemId = {item.ItemId}, name = {Literal(item.Name)}, requiredQuantity = {item.RequiredQuantity}"));
        if (item.ObservedQuantity is { } quantity) lua.Append(FormattableString.Invariant($", observedQuantity = {quantity}"));
        lua.Append(", holdings = {\n");
        foreach (var holding in item.Holdings)
        {
            lua.Append("        { location = ").Append(Literal(holding.Location)).Append(", knowledge = ").Append(Literal(holding.Knowledge));
            if (holding.Quantity is { } count) lua.Append(FormattableString.Invariant($", quantity = {count}"));
            if (holding.Completeness is { } completeness) lua.Append(", completeness = ").Append(Literal(completeness));
            if (holding.ObservedAt is { } at) lua.Append(FormattableString.Invariant($", observedAt = {at}"));
            if (holding.Source is { } source) lua.Append(", source = ").Append(Literal(source));
            lua.Append(" },\n");
        }
        lua.Append("      } },\n");
    }

    static string Boolean(bool value) => value ? "true" : "false";
}
