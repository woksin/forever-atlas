using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.LootAddons;
using ForeverAtlas.Groups.LootRules.Agreeing;
using ForeverAtlas.Groups.LootRules.Decisions.Classifying;
using ForeverAtlas.Groups.LootRules.Decisions.Importing;
using ForeverAtlas.Groups.LootRules.Decisions.Recording;
using ForeverAtlas.Groups.LootRules.Decisions.Yielding;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Groups.LootRules.Retiring;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Groups.LootRules.Backup;

internal sealed class LootRulesSection(IReadModels models) : IWorkspaceBackupSection
{
    static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    public string Name => "lootRules";
    public int MaximumEntries => LootRulesInput.MaxVersions + LootRulesInput.MaxDecisions;
    public IReadOnlyList<string> DependsOn => [];
    public WorkspaceBackupPosition Position => new(Restore: 640, Compare: -1, NotMerged: 180);
    public IReadOnlyList<BackupMergeGroup> MergeGroups => [];
    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        new([Name, "versions"], LootRulesInput.MaxVersions, 2060), new([Name, "awards"], LootRulesInput.MaxDecisions, 2070),
        new([Name, "awards", "*", "award", "candidates"], 40, 2080), new([Name, "versions", "*", "agreedBy"], 40, 2090),
        new([Name, "versions", "*", "terms", "priorities"], 50, 2100), new([Name, "versions", "*", "terms", "priorities", "*", "order"], 40, 2110),
        new([Name, "versions", "*", "terms", "criteria"], 5, 2120),
        new([Name, "awards", "*", "steppedAside"], LootRulesInput.MaxYields, 2125),
    ];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        if (context.IsDemo || context.Audience is not (BackupAudience.StoredBackup or BackupAudience.PrivateExport)) return null;
        var book = await models.GetInstanceById<LootRulesBook>(context.Workspace.Value).WaitAsync(cancellationToken);
        return book is { Versions.Length: > 0 } or { Decisions.Length: > 0 } ? JsonSerializer.SerializeToElement(LootRulesBackup.From(book), _json) : null;
    }

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;
    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<LootRulesBackup>(_json);
    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [];
    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(Array.Empty<LootRulesBackup>());

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        if (context.IsMerge) return new([], 0, "");
        var data = value.Deserialize<LootRulesBackup>(_json);
        if (data is null || !data.Valid(context.Workspace))
            return new([], 0, "") { Refusal = "The loot rules section is not something Forever Atlas would have exported, so nothing was imported." };
        var events = data.Events(context.Workspace).ToArray();
        if (context.CheckEventBudget(events.Length) is { } refusal) return new([], 0, "") { Refusal = refusal };
        return new(events, 0, "") { Summaries = [new(Name, data.Versions.Length + data.Awards.Length, 0)] };
    }
}

// No member labels, free-text raid labels, reasons or private note keys. Restored member ids are detached from the local member store.
internal record LootRulesBackup(LootRulesVersion[] Versions, LootAwardBackup[] Awards)
{
    internal static LootRulesBackup From(LootRulesBook book) => new(book.Versions, [.. book.Decisions.Select(decision =>
        new LootAwardBackup(decision.Id, decision.VersionId, decision.RaidId, decision.Award, decision.Source, decision.Instance,
            book.YieldsFor(decision.Id) is { Length: > 0 } yields ? yields : null))]);

    internal bool Valid(WorkspaceId workspace)
    {
        if (Versions is not { Length: <= LootRulesInput.MaxVersions } || Awards is not { Length: <= LootRulesInput.MaxDecisions } ||
            Versions.Length + Awards.Length == 0 || !Versions.All(ValidVersion) || !Versions.SequenceEqual(Versions.OrderBy(version => version.AgreedAt)) ||
            Versions.Select(version => version.AgreedAt).Distinct().Count() != Versions.Length ||
            Versions.Select(version => version.Id).Distinct().Count() != Versions.Length) return false;
        var book = new LootRulesBook(workspace, Versions, []);
        return Awards.All(row => ValidAward(row, book)) && Awards.Select(row => row.Id).Distinct().Count() == Awards.Length;
    }

    static bool ValidAward(LootAwardBackup? row, LootRulesBook book)
    {
        if (row is not { Id.Value: var id, RaidId.Value: var raid, Award: { } award } || id == Guid.Empty || raid == Guid.Empty) return false;
        if (row.SteppedAside is { } yields && (!LootRulesInput.ValidMembers(yields) || yields.Contains(award.Winner))) return false;
        var rules = book.InForce(award.Date);
        return row.Source is { } source
            ? ValidImportedAward(row, award, source, rules)
            : row.Instance is null && award.Valid() && rules is not null && row.VersionId == rules.Id && rules.Terms.Applies(award.ItemId, award.Clause);
    }

    static bool ValidImportedAward(LootAwardBackup row, LootAward award, LootAwardSource source, LootRulesVersion? rules) =>
        Enum.IsDefined(source) && LootAddonEntry.KnownInstance(row.Instance) == row.Instance &&
        (row.VersionId is null || row.VersionId == rules?.Id) && ValidImportedWinner(award) && ValidCivilDate(award.Date) &&
        award is { ItemId: > 0, Candidates.Length: 0, Traded: false } &&
        (award.Clause == LootClause.Unspecified || rules?.Terms.Applies(award.ItemId, award.Clause) is true);

    static bool ValidImportedWinner(LootAward award) => award.Winner is { Value: var id } && id != Guid.Empty;
    static bool ValidCivilDate(DateTimeOffset date) => date.Offset == TimeSpan.Zero && date.TimeOfDay == TimeSpan.Zero;

    static bool ValidVersion(LootRulesVersion? version) => version is { Id.Value: var id, Terms: not null } && id != Guid.Empty &&
        version.AgreedAt > DateTimeOffset.UnixEpoch && (version.RetiredAt is null || version.RetiredAt >= version.AgreedAt) &&
        LootRulesInput.ValidMembers(version.AgreedBy) && version.Terms.Valid();

    internal IEnumerable<EventForEventSourceId> Events(WorkspaceId workspace)
    {
        LootRulesVersionId Version(LootRulesVersionId id) => new(ObservationIdentifier.For("restored-loot-rules", workspace, id.Value.ToString("D")));
        GroupMemberId Member(GroupMemberId id) => new(ObservationIdentifier.For("restored-loot-member", workspace, id.Value.ToString("D")));
        foreach (var version in Versions)
        {
            yield return new(workspace, new LootRulesAgreed(workspace, Version(version.Id), version.AgreedAt, [.. version.AgreedBy.Select(Member)], version.Terms));
            if (version.RetiredAt is { } at) yield return new(workspace, new LootRulesRetired(workspace, Version(version.Id), at));
        }
        LootDecisionId Decision(LootAwardBackup row) => new(ObservationIdentifier.For("restored-loot-decision", workspace, row.Id.Value.ToString("D")));
        LootRaidId Raid(LootAwardBackup row) => new(ObservationIdentifier.For("restored-loot-raid", workspace, row.RaidId.Value.ToString("D")));
        foreach (var row in Awards.Where(award => award.Source is null))
        {
            var award = row.Award with { Winner = Member(row.Award.Winner), Candidates = [.. row.Award.Candidates.Select(Member)] };
            yield return new(workspace, new LootDecisionRecorded(workspace, new(Decision(row), Version(row.VersionId!), Raid(row), Guid.Empty, award)));
        }
        var imported = Awards.Where(row => row.Source is not null).Select(row => new ImportedLootAward(Decision(row),
            row.VersionId is { } version ? Version(version) : null, Raid(row), row.Award.ItemId,
            DateOnly.FromDateTime(row.Award.Date.UtcDateTime), Member(row.Award.Winner), row.Source!.Value, row.Instance)).ToArray();
        if (imported.Length > 0) yield return new(workspace, new LootDecisionsImported(workspace, imported));
        // The import carries no loot rule, so the rules set afterwards follow it.
        foreach (var classified in Awards.Where(row => row.Source is not null && row.Award.Clause != LootClause.Unspecified).GroupBy(row => row.Award.Clause))
            yield return new(workspace, new LootAwardsClassified(workspace, [.. classified.Select(Decision)], classified.Key));
        foreach (var row in Awards)
        {
            foreach (var member in row.SteppedAside ?? [])
                yield return new(workspace, new LootClaimYielded(workspace, Decision(row), Member(member)));
        }
    }
}

internal record LootAwardBackup(LootDecisionId Id, LootRulesVersionId? VersionId, LootRaidId RaidId, LootAward Award,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] LootAwardSource? Source = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Instance = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] GroupMemberId[]? SteppedAside = null);
