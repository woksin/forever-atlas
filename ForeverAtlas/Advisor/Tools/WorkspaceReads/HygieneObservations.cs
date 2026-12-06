using System.Globalization;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import.ClientChanges;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Characters.Identity.Review;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Settings.DataQuality.Observing;
using ForeverAtlas.Today.SinceLastVisit;

namespace ForeverAtlas.Advisor.Tools.WorkspaceReads;

internal sealed partial class WorkspaceReads
{
    const string Inferred = "inferred";

    public async Task<ChangesSinceObservation> ChangesSince(WorkspaceToolScope scope, ChangeWindow window, int page, CancellationToken token)
    {
        var digest = await First(VisitDigest.Observe(scope.WorkspaceId, window.Since, window.Through, _models, _clock), token);
        var asOf = _clock.GetUtcNow();
        return new(VisitTime(window.Since), VisitTime(window.Through), Unavailable(("imports", digest.Imports), ("alerts", digest.Alerts), ("goals", digest.Goals),
            ("auctions", digest.Auctions), ("timers", digest.Agenda?.Timers), ("mail", digest.Agenda?.Mail)),
            Observations(DigestFindings(digest, asOf), page, new("Forever Atlas visit digest", asOf, digest.Auctions?.Period.IsDemo)));
    }

    public async Task<DataGapsObservation> DataGaps(WorkspaceToolScope scope, int page, IEventLog log, IEventTypes eventTypes, CancellationToken token)
    {
        var inbox = await First(DataQualityInbox.DataQualityForWorkspace(scope.WorkspaceId, _models, _clock, log, eventTypes), token);
        var asOf = _clock.GetUtcNow();
        return new(Unavailable(("mapping", inbox.Mapping), ("identity", inbox.Identity), ("coverage", inbox.Coverage),
            ("catalog", inbox.Catalog), ("adapterFiles", inbox.AdapterFiles), ("adapterDrift", inbox.AdapterDrift), ("clientChanges", inbox.ClientChanges)),
            new(Knowledge.Unknown, "Shared market skipped-row counts are not attributable to this workspace.",
                [SourceAge("Workspace attribution for shared market import health", asOf, (DateTimeOffset?)null)]),
            Observations(QualityFindings(inbox, asOf), page, new("Forever Atlas data-quality inbox", asOf)));
    }

    static string VisitTime(DateTimeOffset at) => at.ToString(AuctionOutcomePeriod.VisitTimeFormat, CultureInfo.InvariantCulture);

    static string[] Unavailable(params (string Group, object? Value)[] parts) =>
        [.. parts.Where(part => part.Value is null).Select(part => part.Group)];

    static IEnumerable<HygieneFinding> DigestFindings(VisitDigest digest, DateTimeOffset asOf) =>
        (digest.Imports ?? []).Select(row => ImportFinding(row, asOf))
            .Concat(TimerFindings(digest.Agenda?.Timers ?? [], asOf))
            .Concat((digest.Alerts ?? []).Where(row => row.Alert.CanDiscloseToAdvisor()).Select(row => AlertFinding(row, asOf)))
            .Concat((digest.Goals ?? []).Select(row => GoalFinding(row, asOf)))
            .Concat(AuctionFindings(digest.Auctions, asOf))
            .Concat(MailFindings(digest.Agenda?.Mail ?? [], asOf));

    static HygieneFinding ImportFinding(ImportBatch row, DateTimeOffset asOf) =>
        new($"import:{row.Id.Value}", "import", Knowledge.Known, row.ImportedAt,
            new { row.CharacterCount, Source = Clip(row.SourceName.Value), row.ExportedAt, row.IsDemo },
            [SourceAge("Workspace import history", asOf, row.ImportedAt)]);

    static IEnumerable<HygieneFinding> TimerFindings(DigestTimer[] timers, DateTimeOffset asOf) =>
        timers.OrderBy(row => row.At).ThenBy(row => row.Timer.Id.Value).Select(row => new HygieneFinding(
            $"timer:{row.Timer.Id.Value}", "timer", row.Change == "ready" ? Knowledge.Known : Inferred, row.At,
            new { CharacterId = row.Timer.CharacterId.Value, Character = Clip(row.CharacterName), Label = Clip(row.Timer.Label), row.Change },
            [SourceAge(row.Timer.Provenance ?? $"Agenda timer ({row.Timer.Source})", asOf, row.Timer.RecordedAt)]));

    static HygieneFinding AlertFinding(DigestAlert row, DateTimeOffset asOf) =>
        new($"alert:{row.Alert.Id.Value}:{(row.Acknowledged ? "acknowledged" : "fired")}", "alert", Knowledge.Known, row.At,
            new { row.Acknowledged, Category = Clip(row.Alert.Kind), Title = Clip(row.Alert.Title), Detail = Clip(row.Alert.Detail) },
            [SourceAge("Workspace alert history", asOf, row.At)]);

    static HygieneFinding GoalFinding(DigestGoal row, DateTimeOffset asOf) =>
        new($"goal:{row.Kind}:{row.GoalId}:{row.Change}", "goal", Knowledge.Known, row.At,
            new { Kind = row.Kind.ToString(), Name = Clip(row.Name), row.Change }, [SourceAge("Workspace goal milestones", asOf, row.At)]);

    static IEnumerable<HygieneFinding> AuctionFindings(DigestAuctions? auctions, DateTimeOffset asOf) =>
        auctions is null ? [] : auctions.Period.Rows.Select(row => new HygieneFinding(
            Clip($"auction:{row.Key}"), "auctionOutcomes", Knowledge.Known, null,
            new { row.ItemId, ItemName = ClipText(row.ItemName), row.Sold, row.Expired, row.Cancelled, row.SampleSize,
                SellThrough = row.SampleSize >= auctions.Period.MinimumOutcomes ? (decimal?)row.SellThrough : null,
                auctions.Period.MinimumOutcomes },
            [.. auctions.Sources[row.Key].Select(source => SourceAge(source.IsJournalator ? "Journalator outcomes" : "Atlas auction mail",
                asOf, source.Oldest, source.Newest))]));

    static IEnumerable<HygieneFinding> MailFindings(DigestMail[] mail, DateTimeOffset asOf) =>
        mail.OrderBy(row => row.At).ThenBy(row => row.Mail.CharacterId.Value).Select(row => new HygieneFinding(
            $"mail:{row.Mail.CharacterId.Value}", "mail", Inferred, row.At,
            new { CharacterId = row.Mail.CharacterId.Value, Character = Clip(row.CharacterName), row.Mail.EarliestExpiresAt, row.ExpiryPassed },
            [SourceAge("Last observed inbox", asOf, row.Mail.ObservedAt)]));

    static IEnumerable<HygieneFinding> QualityFindings(DataQualityInbox inbox, DateTimeOffset asOf) =>
        (inbox.Mapping ?? []).OrderBy(row => row.CharacterId.Value).Select(row => MappingFinding(row, asOf))
            .Concat((inbox.Identity ?? []).Select(row => IdentityFinding(row, asOf)))
            .Concat((inbox.Coverage ?? []).OrderBy(row => row.CharacterId.Value).ThenBy(row => row.Section, StringComparer.Ordinal)
                .Select(row => CoverageFinding(row, asOf)))
            .Concat((inbox.Catalog ?? []).OrderBy(row => row.CharacterId.Value).ThenBy(row => row.Kind, StringComparer.Ordinal)
                .Select(row => CatalogFinding(row, asOf)))
            .Concat((inbox.AdapterFiles ?? []).OrderBy(row => row.Folder, StringComparer.Ordinal).ThenBy(row => row.Account, StringComparer.Ordinal)
                .ThenBy(row => row.Scope, StringComparer.Ordinal).ThenBy(row => row.File, StringComparer.Ordinal)
                .Select(row => AdapterFinding(row, asOf)))
            .Concat((inbox.AdapterDrift ?? []).OrderBy(row => row.AdapterId, StringComparer.Ordinal).Select(row => new HygieneFinding(
                $"adapterDrift:{row.AdapterId}", "adapterDrift", Knowledge.Known, null,
                new { row.Adapter, row.Differences }, [SourceAge("Last good import", asOf, row.LastGoodImport)],
                "Earlier data was kept. Review adapter compatibility before retrying the import.")))
            .Concat((inbox.ClientChanges?.Notices ?? []).Select(row => ClientChangeFinding(row, asOf)));

    static HygieneFinding ClientChangeFinding(ClientChangeNotice row, DateTimeOffset asOf) =>
        new($"clientChange:{row.CharacterId.Value}", "clientChange", row.FirstAffectedAt.HasValue ? Knowledge.Known : Knowledge.Unknown,
            row.FirstAffectedAt, new { CharacterId = row.CharacterId.Value, Observer = Clip(row.Name), Field = "realm", row.FirstAffectedAt },
            [SourceAge("Last client probe reporting a realm", asOf, row.LastGoodAt), SourceAge("Latest addon observation", asOf, row.LatestObservationAt)],
            row.FirstAffectedAt.HasValue
                ? "The realm name stopped being reported. This alone is not evidence of a duplicate or missing data and does not change totals. Review suspected duplicates before relying on combined totals."
                : "The comparison is withheld: the addon may be too old or capture metadata is missing or conflicting. Update the addon and import a fresh capture.");

    static HygieneFinding MappingFinding(MappingGap row, DateTimeOffset asOf) =>
        new($"mapping:{row.CharacterId.Value}", "unmappedCharacter", Knowledge.Unknown, null,
            new { CharacterId = row.CharacterId.Value, Character = Clip(row.Name) }, [SourceAge(RosterSource, asOf, row.LastObservedAt)],
            "Review the missing region, ruleset or faction in Settings → Sources.");

    static HygieneFinding IdentityFinding(CharacterLinkSuggestion row, DateTimeOffset asOf) =>
        new($"identity:{row.Earlier.Id.Value}:{row.Later.Id.Value}", "possibleIdentityLink", Inferred, null,
            new { EarlierId = row.Earlier.Id.Value, Earlier = Clip(row.Earlier.Name.Value), LaterId = row.Later.Id.Value,
                Later = Clip(row.Later.Name.Value), row.OtherCandidates },
            [SourceAge("Earlier character observation", asOf, row.Earlier.LastObservedAt),
                SourceAge("Later character observation", asOf, row.Later.FirstObservedAt, row.Later.LastObservedAt)],
            "Review both entries under Characters → Identity; this is a suggestion, not a confirmed link.");

    static HygieneFinding CoverageFinding(CoverageGap row, DateTimeOffset asOf) =>
        new($"coverage:{row.CharacterId.Value}:{row.Section}", row.Missing ? "missingCoverage" : "staleCoverage",
            row.Missing ? Knowledge.Unknown : Knowledge.Known, row.ObservedAt,
            new { CharacterId = row.CharacterId.Value, Character = Clip(row.Name), row.Section, row.Step, AddonVersion = row.AddonVersion is null ? "unknown" : Clip(row.AddonVersion) },
            [SourceAge($"Character coverage: {row.Section}", asOf, row.ObservedAt)],
            $"In game: {StepText(row.Step)}, then log out or reload to write SavedVariables and import a new snapshot. Addon version is unknown when the addon is too old to say.");

    static string StepText(string step) => step switch
    {
        "openTradeSkill" => "open each Trade Skill window once",
        "openBank" => "open the bank",
        "openMailbox" => "open the mailbox",
        "openAuctions" => "open own auction listings",
        "openRaidInfo" => "open the raid information panel",
        "enableObserver" => "enable the observer in the addon settings",
        _ => "log in with the addon enabled"
    };

    static HygieneFinding CatalogFinding(CatalogGap row, DateTimeOffset asOf) =>
        new($"{row.Kind}:{row.CharacterId.Value}", "uncataloguedIds", Knowledge.Unknown, null,
            new { CharacterId = row.CharacterId.Value, Character = Clip(row.Name), row.Kind, row.Ids.Count, row.Ids.Sample },
            [SourceAge("Observed character IDs checked against the catalog", asOf, (DateTimeOffset?)null)],
            row.Kind == "itemIds" ? "Refresh the item catalog with a new Atlas import." : "Review the IDs on the character page; do not infer their names.");

    static HygieneFinding AdapterFinding(AdapterFileGap row, DateTimeOffset asOf) =>
        new(Clip($"adapter:{row.Folder}:{row.Account}:{row.Scope}:{row.File}"), "olderAdapterFile", Knowledge.Known,
            row.Written, new { Addon = Clip(row.Addon), File = Clip(row.File), Account = Clip(row.Account), row.Newest },
            [SourceAge("Connector addon inventory scan", asOf, row.ScannedAt), SourceAge("Comparable file-write times", asOf, row.Written, row.Newest)],
            "Review the newer SavedVariables file for the same reported account before opening the adapter import.");
}

internal readonly record struct ChangeWindow(DateTimeOffset Since, DateTimeOffset Through);
internal sealed record HygieneFinding(string Id, string Kind, string Knowledge, DateTimeOffset? At, object UntrustedDetails,
    FigureSource[] UntrustedSources, string? FixHint = null);
internal sealed record ChangesSinceObservation(string Since, string Through, string[] UnavailableSections,
    ObservationPage<HygieneFinding> Changes);
internal sealed record DataGapsObservation(string[] UnavailableSections, UnknownGapObservation SharedMarketSkippedRows,
    ObservationPage<HygieneFinding> Gaps);
internal sealed record UnknownGapObservation(string Knowledge, string Reason, FigureSource[] UntrustedSources);
