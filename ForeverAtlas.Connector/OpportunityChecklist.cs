using static ForeverAtlas.Connector.GeneratedAddonFile;

namespace ForeverAtlas.Connector;

internal static class OpportunityChecklist
{
    const int MaximumItems = 20;
    const int LifetimeSeconds = 6 * 3600;
    const long MaximumUnixSecond = 253402300799;
    static readonly GeneratedAddonFile _file = new("Generated/OpportunityChecklist.lua", "ns.opportunityChecklist",
        "That addon version does not declare Generated/OpportunityChecklist.lua.",
        "The opportunity checklist export is invalid, expired or outside the selected scope.");

    internal static Task<bool> Write(ConnectorSettings settings, string input, CancellationToken cancellationToken) =>
        _file.Write<ChecklistDocument>(settings, settings.OpportunityChecklistInputRoot, input,
            (document, now) => IsValid(document, settings, now), Render, cancellationToken);

    static bool IsValid(ChecklistDocument? document, ConnectorSettings settings, long now) =>
        document is { Items.Length: <= MaximumItems, ExpiresAt: <= MaximumUnixSecond } &&
        IsCurrent(document.Schema, document.GeneratedAt, document.ExpiresAt, now) &&
        document.ExpiresAt - document.GeneratedAt <= LifetimeSeconds &&
        IsValidScope(document.Scope, settings) && AreValidItems(document);

    static bool IsValidScope(RecommendationScope? scope, ConnectorSettings settings) =>
        scope is { Market: "opportunity-checklist" } && MatchesScope(scope, settings.WorkspaceId, settings.OpportunityChecklistScope) &&
        Plain(scope.AccountAlias, 120) && Plain(scope.CharacterKey, 120) && Plain(scope.Build, 40);

    static bool AreValidItems(ChecklistDocument document) =>
        document.Items.All(row => IsValidItem(row, document.GeneratedAt, document.ExpiresAt)) &&
        document.Items.DistinctBy(row => row.PlanId).Count() == document.Items.Length;

    static bool IsValidItem(ChecklistLine? row, long generatedAt, long expiresAt) =>
        row is { ItemId: > 0, Units: > 0 and <= 2000,
            EvidenceAgeBand: "under-hour" or "under-day" or "day-or-more" } &&
        row.PlanId != Guid.Empty && row.ExpiresAt > generatedAt && row.ExpiresAt <= expiresAt &&
        (row.MaxUnitPrice is null || (row.MaxUnitPrice is { TotalCopper: > 0 and <= 9007199254740991, Units: > 0 } price && price.Units <= row.Units));

    static string Render(ChecklistDocument document)
    {
        var lua = _file.OpenTable(document.GeneratedAt, document.ExpiresAt, document.Scope).Insert(0, "local _, ns = ...\n");
        foreach (var row in document.Items)
        {
            var planId = Literal(row.PlanId.ToString("D"));
            var age = Literal(row.EvidenceAgeBand);
            lua.Append(FormattableString.Invariant($"    {{ planId = {planId}, itemId = {row.ItemId}, units = {row.Units}, expiresAt = {row.ExpiresAt}, evidenceAgeBand = {age}"));
            if (row.MaxUnitPrice is { } price)
                lua.Append(FormattableString.Invariant($", maxUnitPrice = {{ totalCopper = {price.TotalCopper}, units = {price.Units} }}"));
            lua.Append(" },\n");
        }
        return lua.Append("  }\n}\n").ToString();
    }

    sealed record ChecklistDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, ChecklistLine[] Items);
    sealed record ChecklistLine(Guid PlanId, int ItemId, long Units, long ExpiresAt, string EvidenceAgeBand, ChecklistUnitPrice? MaxUnitPrice);
    sealed record ChecklistUnitPrice(long TotalCopper, long Units);
}
