using System.Globalization;
using System.Text.Json;
using ForeverAtlas.Notifications.AlertHistory.Listing;

namespace ForeverAtlas.Specs.Advisor.Security.for_mcp_leakage;

public class when_reading_persisted_browser_alerts : given.two_workspaces_with_canaries
{
    [Theory]
    [InlineData("market-alerts")]
    [InlineData("undercuts")]
    [InlineData("opportunities")]
    [InlineData("weekly-review")]
    public async Task should_omit_alert_details_without_disclosable_workspace_lineage(string category)
    {
        var safeId = Guid.NewGuid();
        Rows(new FiredAlert(new(safeId), _granted, new("safe"), "agenda", "Local timer", "Local timer due", _ownCharacter, _observedAt),
            new FiredAlert(new(Guid.NewGuid()), _granted, new("shared"), category, Canary, Canary, null, _observedAt),
            new FiredAlert(new(Guid.NewGuid()), _foreign, new("other"), "agenda", Canary, Canary, _foreignCharacter, _observedAt));
        var since = _observedAt.AddMinutes(-1).ToString("yyyy-MM-ddTHH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
        var (status, digest) = await ThroughBoundary(tools => tools.WhatChangedSince(since, CancellationToken.None), db: Db, register: Register);

        Assert.Equal(200, status);
        var alert = Assert.Single(digest.Changes.UntrustedObservations.Where(change => change.Kind == "alert"));
        Assert.Equal($"alert:{safeId}:fired", alert.Id);
        AssertNoForeignData(JsonSerializer.Serialize(digest));
    }
}
