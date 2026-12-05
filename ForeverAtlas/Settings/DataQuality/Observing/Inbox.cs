using System.Reactive.Linq;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.AdapterDrift.Reporting;
using ForeverAtlas.Accounts.Import.ClientChanges;
using ForeverAtlas.Characters.Identity.Review;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Settings.Addons;
using ForeverAtlas.Settings.Addons.Report;
using ForeverAtlas.Settings.Evidence.Preferences;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Settings.DataQuality.Observing;

/// <summary>Workspace-owned evidence for the data-quality inbox. Null groups could not be checked.</summary>
[ReadModel]
public record DataQualityInbox(MappingGap[]? Mapping, CharacterLinkSuggestion[]? Identity, CoverageGap[]? Coverage,
    CatalogGap[]? Catalog, AdapterFileGap[]? AdapterFiles, AdapterDriftFinding[]? AdapterDrift = null, WorkspaceClientChanges? ClientChanges = null)
{
    public static ISubject<DataQualityInbox> DataQualityForWorkspace(
        WorkspaceId workspaceId, IReadModels models, TimeProvider clock, IEventLog log, IEventTypes eventTypes) =>
        Observable.CombineLatest(
            CharacterDirectoryEntry.CharactersInWorkspace(workspaceId, models).Select(MappingGaps).OrUnavailable(),
            CharacterIdentityReview.IdentityReviewForWorkspace(workspaceId, models).Select(review => review.Suggestions).OrUnavailable(),
            CharacterQualityEvidence.QualityEvidenceForWorkspace(workspaceId, models).OrUnavailable(),
            AddonCompatibility.AddonCompatibilityForWorkspace(workspaceId, models)
                .Select(reports => OlderFiles(reports.FirstOrDefault())).OrUnavailable(),
            AdapterDriftReport.AdapterDriftForWorkspace(workspaceId, models).Select(findings => findings.ToArray()).OrUnavailable(),
            // Client changes read every active character's stream; start empty so the rest of the inbox does not wait for it.
            WorkspaceClientChanges.ClientChangesForWorkspace(workspaceId, models, log, eventTypes, clock).OrUnavailable()
                .StartWith((WorkspaceClientChanges?)null),
            EvidenceAgeLimits.EvidenceAgeLimitsInWorkspace(workspaceId, models).OrUnavailable(),
            Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)),
            (mapping, identity, evidence, files, drift, clientChanges, ageLimits, _) => new DataQualityInbox(mapping, identity,
                evidence is null ? null : CoverageGaps(evidence, clock.GetUtcNow(), ageLimits?.FirstOrDefault()?.Limits ?? EvidenceAgeLimitsSet.Defaults),
                evidence is null ? null : CatalogGaps(evidence), files, drift, clientChanges)).AsLiveQuery();

    static bool MissingContext(string? value) => value is null or "" or "Unknown";

    static MappingGap[] MappingGaps(IEnumerable<CharacterDirectoryEntry> roster) =>
        [.. roster.Where(character => !character.IsDemo && (MissingContext(character.Region?.Value) ||
            MissingContext(character.Ruleset?.Value) || character.Faction is not ("Alliance" or "Horde")))
            .Select(character => new MappingGap(character.Id, character.Name.Value, character.LastObservedAt))];

    static CoverageGap[] CoverageGaps(IEnumerable<CharacterQualityEvidence> characters, DateTimeOffset now, EvidenceAgeLimitsSet limits) =>
        [.. characters.SelectMany(character => character.Readings.Select(reading =>
        {
            // Readings contains only sections with exposed coverage. Like Data coverage, partial alone is not stale.
            var missing = reading.ObservedAt is null || reading.Completeness == SectionCompleteness.Unknown;
            var hours = reading.Section == "mail" ? limits.Mailbox : limits.CharacterSection;
            var stale = reading.ObservedAt is { } at && now - at > TimeSpan.FromHours(hours);
            return missing || stale ? new CoverageGap(character.CharacterId, character.Name, reading.Section, missing, reading.ObservedAt,
                CaptureHints.StepFor(reading.Section), reading.AddonVersion) : null;
        }).OfType<CoverageGap>())];

    static CatalogGap[] CatalogGaps(IEnumerable<CharacterQualityEvidence> characters) =>
        [.. characters.SelectMany(character => new[]
        {
            new CatalogGap(character.CharacterId, character.Name, "itemIds", character.ItemIds),
            new CatalogGap(character.CharacterId, character.Name, "questIds", character.QuestIds),
            new CatalogGap(character.CharacterId, character.Name, "factionIds", character.FactionIds)
        }.Where(gap => gap.Ids.Count > 0))];

    static AdapterFileGap[] OlderFiles(AddonCompatibility? report)
    {
        if (report is null) return [];
        var files = report.Addons.Where(addon => addon.Known?.Adapter == AdapterStatus.Supported)
            .SelectMany(addon => addon.Files.Where(file => file.LastWrite > DateTimeOffset.UnixEpoch).Select(file => (Addon: addon, File: file)))
            .ToArray();
        // File timestamps can be compared within one reported account alias, not across accounts or against import times.
        var newest = files.GroupBy(entry => entry.File.Account).ToDictionary(group => group.Key, group => group.Max(entry => entry.File.LastWrite));
        return [.. files.Where(entry => !entry.Addon.Folder.Equals("foreveratlas", StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrEmpty(entry.Addon.Known?.ImportPath) && newest[entry.File.Account] > entry.File.LastWrite)
            .Select(entry => new AdapterFileGap(entry.Addon.Folder, entry.Addon.Known!.Name, entry.File.Name, entry.File.Scope,
                entry.File.Account, entry.File.LastWrite, newest[entry.File.Account], report.ScannedAt, entry.Addon.Known.ImportPath!))];
    }
}

public record MappingGap(CharacterId CharacterId, string Name, DateTimeOffset LastObservedAt);
public record CoverageGap(CharacterId CharacterId, string Name, string Section, bool Missing, DateTimeOffset? ObservedAt,
    string Step, string? AddonVersion);
public record CatalogGap(CharacterId CharacterId, string Name, string Kind, UncataloguedIds Ids);
public record AdapterFileGap(string Folder, string Addon, string File, string Scope, string Account,
    DateTimeOffset Written, DateTimeOffset Newest, DateTimeOffset ScannedAt, string ImportPath);
