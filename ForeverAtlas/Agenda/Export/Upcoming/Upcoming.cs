using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Addon.Export;
using ForeverAtlas.Agenda.Lockouts.Observing;
using ForeverAtlas.Agenda.Mailbox.Expiring;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Content.Impact;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Exporting;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Professions.Matrix.Records;
using ForeverAtlas.Today.Advice.Current;
using ForeverAtlas.Today.Export.Recommendations;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Agenda.Export.Upcoming;

public record AgendaExportRequest(Guid WorkspaceId, Guid CharacterId, string CharacterKey, int RepairThreshold = 25, string? EncounterNoteId = null);

internal sealed record AgendaDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope,
    AgendaItem[] Items, AgendaCharacter[] Characters, string? EncounterPrep = null);

internal sealed record AgendaCharacter(string Digest, string Name, AgendaChecklistRow[] Checklist);

internal sealed record AgendaItem(string Kind, string Label, long At, string Status, string Source, string? CharacterDigest, long? EvidenceAt);

[ApiController]
[Route("api/agenda/export/upcoming")]
[Cratis.Arc.AspNetResult]
[ExportAudienceAttribute(ExportAudience.Private)]
public class AgendaExportController(IReadModels models, TimeProvider clock, IEnumerable<IItemPriceLookup> prices,
    IVendorPriceLookup vendorPrices, IContentImpactCatalog catalog) : ControllerBase
{
    const int MaxRows = 200;
    const int MaxCharacters = 200;
    const int MaxChecklistRows = 100;
    const int MaxRowsPerChecklist = 8;
    const int MaxDocumentBytes = 256 * 1024;
    const long LifetimeSeconds = 6 * 60 * 60;
    const long MaxUnixSecond = 253402300799;
    static readonly JsonSerializerOptions _wireOptions = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    [HttpPost]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Export([FromBody] AgendaExportRequest request)
    {
        if (request.WorkspaceId == Guid.Empty) return Refuse("Choose a workspace explicitly.");
        if (request.RepairThreshold is < 0 or > 100) return Refuse("The repair threshold must be between 0 and 100.");

        WorkspaceId workspace = request.WorkspaceId;
        CharacterId character = request.CharacterId;
        var (identity, build, refusal) = await AddonExportScope.Resolve(models, workspace, character, request.CharacterKey);
        if (refusal is not null) return Refuse(refusal);
        if (identity is not { IsDemo: false }) return Refuse("Choose a character imported from your Forever Atlas SavedVariables.");

        // Keep the existing Connector scope sentinel; checklist Today picks use the app default market.
        var scope = new RecommendationScope(request.WorkspaceId, identity.AccountToken.Value, request.CharacterKey, "agenda", build!.Value);
        var rejections = new List<string>();
        AddonExportScope.Require(rejections, "scope.accountAlias", scope.AccountAlias, 120);
        AddonExportScope.Require(rejections, "scope.characterKey", scope.CharacterKey, 120);
        AddonExportScope.Require(rejections, "scope.build", scope.Build, 40);
        if (rejections.Count > 0) return UnprocessableEntity(rejections);

        var roster = (await models.Current<CharacterDirectoryEntry>(entry => entry.WorkspaceId == workspace && !entry.IsDemo && entry.RetiredAt == null)).ToArray();
        var scoped = await ScopedCharacters(identity, build!, roster.Select(entry => entry.Id).ToHashSet());
        if (!scoped.Any(row => row.Id == character)) return Refuse("The character is no longer in this workspace roster.");

        var (encounterPrep, noteRefusal) = await EncounterPrepLine.Select(models, workspace, scope.Build, request.EncounterNoteId);
        if (noteRefusal is not null) return Refuse(noteRefusal);

        var now = clock.GetUtcNow();
        var generatedAt = now.ToUnixTimeSeconds();
        var expiresAt = generatedAt + LifetimeSeconds;
        if (generatedAt <= 0 || expiresAt > MaxUnixSecond) return Refuse("The export is not current. Check the system clock and try again.");

        var digests = scoped.ToDictionary(row => row.Id, row => row.CharacterKey.Value);
        var evidence = await AgendaExportEvidence.Load(models, workspace, roster.Where(entry => digests.ContainsKey(entry.Id)), now);
        var advice = await TodayAdvice.AdviceForWorkspace(workspace, string.Empty, models, clock, prices, vendorPrices, catalog);
        var checklist = new AgendaExportChecklist(evidence, digests.Keys.ToHashSet(), now);
        var checklists = await checklist.Load(models, workspace, advice, request.RepairThreshold);
        var characters = BuildCharacters(scoped, roster, checklists);
        var items = LimitDates(evidence.Upcoming(digests, now), generatedAt, MaxRows - characters.Sum(row => row.Checklist.Length));
        var checkedAt = clock.GetUtcNow().ToUnixTimeSeconds();
        if (checkedAt < generatedAt || checkedAt >= expiresAt) return Refuse("The export is not current. Check the system clock and try again.");

        var bytes = JsonSerializer.SerializeToUtf8Bytes(new AgendaDocument(2, generatedAt, expiresAt, scope, items, characters, encounterPrep), _wireOptions);
        if (bytes.Length > MaxDocumentBytes) return Refuse("The agenda exceeds the Connector's 256 KiB file limit.");
        return File(bytes, "application/json");
    }

    async Task<CharacterAddonIdentity[]> ScopedCharacters(CharacterAddonIdentity paired, GameBuild build, IReadOnlySet<CharacterId> active)
    {
        var workspace = paired.WorkspaceId;
        var account = paired.AccountToken;
        var identities = await models.Current<CharacterAddonIdentity>(row => row.WorkspaceId == workspace && row.AccountToken == account && !row.IsDemo);
        var buildBatches = (await models.Current<ImportedGameBuild>(row => row.WorkspaceId == workspace && row.GameBuild == build))
            .Where(row => row.Source.Value == "forever-atlas-addon").Select(row => row.Id).ToHashSet();
        return identities.Where(row => active.Contains(row.Id) && buildBatches.Contains(row.LatestBatchId) && IsDigest(row.CharacterKey.Value))
            .OrderByDescending(row => row.Id == paired.Id).ThenBy(row => row.CharacterKey.Value, StringComparer.Ordinal)
            .DistinctBy(row => row.CharacterKey.Value).Take(MaxCharacters).ToArray();
    }

    static AgendaItem[] LimitDates(IEnumerable<AgendaItem> items, long generatedAt, int capacity) =>
        items.Where(item => item.At > generatedAt && item.At <= MaxUnixSecond)
            .OrderBy(item => item.Status == "stale")
            .ThenBy(item => item.At)
            .ThenBy(item => item.Kind, StringComparer.Ordinal)
            .ThenBy(item => item.Label, StringComparer.Ordinal)
            .ThenBy(item => item.CharacterDigest, StringComparer.Ordinal)
            .ThenBy(item => item.Source, StringComparer.Ordinal)
            .ThenBy(item => item.Status, StringComparer.Ordinal)
            .Take(capacity)
            .OrderBy(item => item.At)
            .ToArray();

    static AgendaCharacter[] BuildCharacters(CharacterAddonIdentity[] scoped, CharacterDirectoryEntry[] roster,
        ILookup<CharacterId, AgendaChecklistRow> checklists)
    {
        var names = roster.ToDictionary(row => row.Id, row => row.Name.Value);
        // A round of one row per character before the next round prevents a large checklist consuming the budget alone.
        var rows = scoped.Select(row => new
        {
            Id = row.Id,
            Rows = checklists[row.Id].Take(MaxRowsPerChecklist).ToArray(),
        }).ToArray();
        var kept = Enumerable.Range(0, MaxRowsPerChecklist)
            .SelectMany(index => rows.Where(row => index < row.Rows.Length).Select(row => (row.Id, Row: row.Rows[index])))
            .Take(MaxChecklistRows).ToLookup(row => row.Id, row => row.Row);
        return scoped.Select(row => new AgendaCharacter(row.CharacterKey.Value,
            AgendaExportEvidence.Plain(names[row.Id], 120, "Unknown character"), kept[row.Id].ToArray())).ToArray();
    }

    static bool IsDigest(string value) => value is { Length: 32 } && value.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');

    IActionResult Refuse(string reason) => UnprocessableEntity(new[] { reason });
}

internal sealed record AgendaExportEvidence(AgendaTimer[] Timers, CharacterObservedMail[] Mail, Reminder[] Reminders, GoldGoal[] Goals)
{
    internal static async Task<AgendaExportEvidence> Load(
        IReadModels models, WorkspaceId workspace, IEnumerable<CharacterDirectoryEntry> roster, DateTimeOffset now)
    {
        var characters = roster.ToArray();
        var active = characters.Select(row => row.Id).ToHashSet();
        var timers = await models.Current<CharacterTimer>(timer => timer.WorkspaceId == workspace);
        var records = await models.Current<CharacterProfessionRecords>(record => record.WorkspaceId == workspace);
        var lockouts = await models.Current<CharacterObservedLockouts>(row => row.WorkspaceId == workspace);
        var mail = await models.Current<CharacterObservedMail>(row => row.WorkspaceId == workspace);
        var reminders = await models.Current<Reminder>(row => row.WorkspaceId == workspace);
        var books = await models.Current<GoldGoalBook>(book => book.Id == workspace && !book.IsDeleted);
        return new(
            AgendaTimer.ComposeTimeline(timers.Where(row => active.Contains(row.CharacterId)), records, characters, lockouts, now).ToArray(),
            mail.Where(row => active.Contains(row.Id)).ToArray(),
            reminders.Where(row => row.CompletedAt is null && (row.CharacterId is null || active.Contains(row.CharacterId))).ToArray(),
            books.SelectMany(book => book.Goals).Where(row => row.CharacterId is null || active.Contains(row.CharacterId)).ToArray());
    }

    internal IEnumerable<AgendaItem> Upcoming(IReadOnlyDictionary<CharacterId, string> digests, DateTimeOffset now) =>
        TimerItems(Timers, digests, now).Concat(MailItems(Mail, digests, now))
            .Concat(ReminderItems(Reminders, digests, now)).Concat(GoalItems(Goals, digests, now));

    internal static long? EvidenceTime(DateTimeOffset? date, DateTimeOffset now) =>
        date is { } at && at <= now && at.ToUnixTimeSeconds() is > 0 ? at.ToUnixTimeSeconds() : null;

    internal static DateTimeOffset ReminderDueAt(Reminder row) =>
        row.SnoozedUntil is { } until && until > row.DueAt ? until : row.DueAt;

    static IEnumerable<AgendaItem> TimerItems(IEnumerable<AgendaTimer> timers, IReadOnlyDictionary<CharacterId, string> digests, DateTimeOffset now)
    {
        foreach (var timer in timers)
        {
            if (timer.EffectiveReadyAt is not { } at || timer.Status != TimerStatus.NotReady || timer.SupersededByObserved) continue;
            var digest = digests[timer.CharacterId];
            var evidence = EvidenceTime(timer.RecordedAt, now);
            if (timer.Kind == TimerKind.ProfessionCooldown)
            {
                var source = timer.IsProfessionRecord ? "Manual profession record" :
                    timer.HeldBySharedGroup ? "Agenda timer (shared cooldown group)" : "Manual Agenda timer";
                yield return new("profession-cooldown", Plain(timer.Label, 180, "Profession cooldown"), at.ToUnixTimeSeconds(), "not-ready", source, digest, evidence);
            }
            else if (timer.Source == TimerSource.Observed && timer.Provenance is { } provenance)
            {
                var label = timer.Difficulty is { } difficulty ? $"{timer.Label} ({difficulty})" : timer.Label;
                yield return new("lockout-reset", Plain(label, 180, "Observed lockout"), at.ToUnixTimeSeconds(), "locked",
                    Plain(provenance, 120, "Imported lockout"), digest, evidence);
            }
            else if (timer.Source == TimerSource.Manual)
            {
                yield return new("timer-due", Plain(timer.Label, 180, "Timer"), at.ToUnixTimeSeconds(), "not-ready",
                    "Manual Agenda timer", digest, evidence);
            }
        }
    }

    static IEnumerable<AgendaItem> MailItems(IEnumerable<CharacterObservedMail> mail, IReadOnlyDictionary<CharacterId, string> digests, DateTimeOffset now)
    {
        var observed = mail.Where(row => row.ObservedAt <= now && row.Completeness != SectionCompleteness.Unknown);
        foreach (var snapshot in observed)
        {
            var observedAt = snapshot.ObservedAt!.Value;
            var source = snapshot.Completeness == SectionCompleteness.Partial ? "Imported mailbox snapshot (partial)" : "Imported mailbox snapshot";
            var dates = snapshot.Mails.Where(row => row.ExpiresAt is not null && (row.Attachments > 0 || row.MoneyCopper > 0))
                .Select(row => row.ExpiresAt!.Value);
            foreach (var at in dates)
            {
                var status = MailExpiryRules.IsStale(at, observedAt, now) ? "stale" : "upcoming";
                yield return new("mail-expiry", "Mail expires", at.ToUnixTimeSeconds(), status, source, digests[snapshot.Id], EvidenceTime(observedAt, now));
            }
        }
    }

    static IEnumerable<AgendaItem> ReminderItems(IEnumerable<Reminder> reminders, IReadOnlyDictionary<CharacterId, string> digests, DateTimeOffset now)
    {
        foreach (var reminder in reminders)
        {
            var at = ReminderDueAt(reminder);
            var status = at > reminder.DueAt ? "snoozed" : "upcoming";
            var source = reminder.CharacterId is null ? "Manual reminder (workspace)" : "Manual reminder";
            yield return new("reminder", Plain(reminder.Text, 180, "Reminder"), at.ToUnixTimeSeconds(), status, source,
                reminder.CharacterId is { } id ? digests[id] : null, EvidenceTime(reminder.CreatedAt, now));
        }
    }

    static IEnumerable<AgendaItem> GoalItems(IEnumerable<GoldGoal> goals, IReadOnlyDictionary<CharacterId, string> digests, DateTimeOffset now)
    {
        foreach (var goal in goals)
        {
            if (goal.Deadline is not { } at) continue;
            var source = goal.CharacterId is null ? "Manual gold goal (workspace)" : "Manual gold goal";
            yield return new("gold-goal", Plain(goal.Name, 180, "Gold goal"), at.ToUnixTimeSeconds(), "scheduled", source,
                goal.CharacterId is { } id ? digests[id] : null, EvidenceTime(goal.SetAt, now));
        }
    }

    internal static string Plain(string text, int maximum, string fallback)
    {
        var cleaned = AddonExportScope.Clean(text.Replace('\u2028', ' ').Replace('\u2029', ' '));
        return cleaned.Length switch
        {
            0 => fallback,
            var length when length > maximum => cleaned[..maximum].TrimEnd(),
            _ => cleaned
        };
    }
}
