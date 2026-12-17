using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.Routes.ListingAuthored;
using ForeverAtlas.Farming.Routes.SavingAuthored;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Farming.Routes.Backup;

/// <summary>
/// The player-authored farm routes with their immutable versions. Shadowed until the central step is released (legacy
/// <c>WorkspaceImportFarmRoutes</c> and <c>WorkspaceMerge.CompareFarmRoutes</c>). Part of the release group farmRoutes,
/// farmSessions, journalNotes: sessions link to the versions this section publishes.
/// </summary>
[Scoped]
public sealed class FarmRoutesSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";
    const string Key = "farmRoutes";

    public string Name => "farmRoutes";

    // Legacy AuthoredFarmRouteBook.MaximumRoutes.
    public int MaximumEntries => AuthoredFarmRouteBook.MaximumRoutes;

    // Routes name no character and read no other section.
    public IReadOnlyList<string> DependsOn => [];

    // Restore step 470, compare step 480, no admission, no raw shape check, typed validity at 70 (legacy table and Refuse).
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    // The four legacy cap rows, each at its legacy place in the cap order.
    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        new(["farmRoutes"], AuthoredFarmRouteBook.MaximumRoutes, WorkspaceBackupLegacy.CapOrder("farmRoutes")),
        new(["farmRoutes", "*", "versions"], AuthoredFarmRoute.MaximumVersions, WorkspaceBackupLegacy.CapOrder("farmRoutes", "*", "versions")),
        new(["farmRoutes", "*", "versions", "*", "definition", "zones"], FarmRouteDefinition.MaximumZones,
            WorkspaceBackupLegacy.CapOrder("farmRoutes", "*", "versions", "*", "definition", "zones")),
        new(["farmRoutes", "*", "versions", "*", "definition", "waypoints"], FarmRouteDefinition.MaximumWaypoints,
            WorkspaceBackupLegacy.CapOrder("farmRoutes", "*", "versions", "*", "definition", "waypoints"))
    ];

    // The capacity of a workspace is its versions, not its routes.
    public IReadOnlyList<BackupMergeGroup> MergeGroups => [new(Name, BackupMergeGroupKind.Entries, AuthoredFarmRouteBook.MaximumTotalVersions)];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var routes = (await models.GetInstanceById<AuthoredFarmRouteBook>(context.Workspace.Value).WaitAsync(cancellationToken))?.Routes ?? [];
        return routes.Length == 0 ? null : JsonSerializer.SerializeToElement(routes.OrderBy(route => route.Id).ToArray(), context.Json);
    }

    // The legacy deserialization of the file: an unreadable section refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<AuthoredFarmRoute[]>(json);

    // Legacy WorkspaceImportFile typed check at 70 (the section is already bound). The path-case-insensitive web defaults read what Bind read.
    public string? Validate(JsonElement value, BackupValidationPhase phase) =>
        phase == BackupValidationPhase.Typed && value.Deserialize<AuthoredFarmRoute[]>(JsonSerializerOptions.Web) is { } routes && !FarmRouteBackup.Valid(routes)
            ? "The file contains invalid or duplicate farm routes or versions."
            : null;

    // The legacy demo block: CompareFarmRoutes passed the destination's IsDemo as blocked.
    public bool IsBlocked(string group, BackupPreviewSide side) => side.DestinationIsDemo;

    // One row per route, matched on its id; two routes are the same when their whole history is, as FarmRouteBackup.SameHistory has it.
    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [.. (value.Deserialize<AuthoredFarmRoute[]>(side.Json) ?? []).Where(route => route is not null).Select(route => new BackupEntry(
            null, route.Id.ToString("D"),
            JsonSerializer.Serialize(new object?[]
            {
                route.CurrentVersionId,
                route.Versions.Select(version => new object[] { version.Id, JsonSerializer.Serialize(version.Definition.Normalized(), side.Json) }).ToArray()
            }),
            JsonSerializer.SerializeToElement(route, side.Json), null, route.Versions.Length))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        const string code = "farmRouteMissingReference";
        BackupSectionPlan Refused(string text) => new([], 0, code) { Refusal = text };

        var routes = value.Deserialize<AuthoredFarmRoute[]>(context.Json) ?? [];
        var existing = context.IsMerge && context.Live is { ValueKind: JsonValueKind.Array } live ? live.Deserialize<AuthoredFarmRoute[]>(context.Json) ?? [] : [];

        // The whole file's routes, which legacy seed.IncomingFarmRoutes held; a new import has none beyond the section's own.
        var incoming = context.Merge?.File(Key) is { ValueKind: JsonValueKind.Array } file ? file.Deserialize<AuthoredFarmRoute[]>(context.Json) ?? [] : routes;

        // A merge records only the routes the destination holds neither by id nor by any version id (the legacy "added" set);
        // a route the player kept or that conflicts is not written, whatever the row choice was.
        if (context.IsMerge)
        {
            var heldVersions = existing.SelectMany(route => route.Versions).Select(version => version.Id).ToHashSet();
            routes = [.. routes.Where(route => route is not null && existing.All(held => held.Id != route.Id) &&
                !route.Versions.Any(version => heldVersions.Contains(version.Id)))];
        }

        if (!FarmRouteBackup.Valid(routes)) return Refused($"The farm routes section {Invalid}");
        if (existing.Length + routes.Length > AuthoredFarmRouteBook.MaximumRoutes ||
            existing.Concat(routes).Sum(route => route.Versions.Length) > AuthoredFarmRouteBook.MaximumTotalVersions)
            return Refused($"The farm routes section {Invalid}");

        // A skipped or conflicting route can still contain a version identical to one already held. Never link by ID alone.
        var held = existing.SelectMany(route => route.Versions.Select(version => (route.Id, version))).ToDictionary(row => row.version.Id);
        var published = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var route in incoming.Where(route => route is not null))
            foreach (var version in route.Versions)
                if (held.TryGetValue(version.Id, out var match) && match.Id == route.Id && version.Definition.Normalized().SameAs(match.version.Definition))
                    published[version.Id.ToString("D")] = route.Id.ToString("D");

        var routeIds = existing.Select(route => route.Id).ToHashSet();
        var versionIds = held.Keys.ToHashSet();
        var events = new List<EventForEventSourceId>();
        foreach (var route in routes)
        {
            if (!routeIds.Add(route.Id) || route.Versions.Any(version => !versionIds.Add(version.Id))) return Refused($"A farm route entry {Invalid}");
            events.Add(new(context.Workspace, FarmRouteHistoryRestored.From(route.Normalized())));
            foreach (var version in route.Versions) published[version.Id.ToString("D")] = route.Id.ToString("D");
        }

        // Published: "<version id, format D>" -> "<route id, format D>", the legacy _availableRouteLinks. One event per route, so the default row
        // (routes written, none skipped) is the legacy section row, and none is added for an empty array.
        return new(events, 0, code) { Published = published };
    }
}
