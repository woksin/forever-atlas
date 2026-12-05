using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Addon.Export;
using ForeverAtlas.Agenda.Lockouts.Observing;
using ForeverAtlas.Agenda.Mailbox.Expiring;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Professions.Matrix.Records;
using ForeverAtlas.Today.Export.Recommendations;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Agenda.Export.Upcoming;

public record AgendaExportRequest(Guid WorkspaceId, Guid CharacterId, string CharacterKey);

internal sealed record AgendaDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, AgendaItem[] Items);

internal sealed record AgendaItem(string Kind, string Label, long At, string Status, string Source);

[ApiController]
[Route("api/agenda/export/upcoming")]
public class AgendaExportController(IReadModels models, TimeProvider clock) : ControllerBase
{
    const int MaxItems = 200;
    const int MaxDocumentBytes = 256 * 1024;
    const long LifetimeSeconds = 6 * 60 * 60;
    const long MaxUnixSecond = 253402300799;
    static readonly JsonSerializerOptions _wireOptions = new(JsonSerializerDefaults.Web);

    [HttpPost]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Export([FromBody] AgendaExportRequest request)
    {
        if (request.WorkspaceId == Guid.Empty) return Refuse("Choose a workspace explicitly.");

        WorkspaceId workspace = request.WorkspaceId;
        CharacterId character = request.CharacterId;
        var (identity, build, refusal) = await AddonExportScope.Resolve(models, workspace, character, request.CharacterKey);
        if (refusal is not null) return Refuse(refusal);
        if (identity is not { IsDemo: false }) return Refuse("Choose a character imported from your Forever Atlas SavedVariables.");

        // Agenda is market-independent; the sentinel keeps the same five-field Connector scope.
        var scope = new RecommendationScope(request.WorkspaceId, identity.AccountToken.Value, request.CharacterKey, "agenda", build!.Value);
        var rejections = new List<string>();
        AddonExportScope.Require(rejections, "scope.accountAlias", scope.AccountAlias, 120);
        AddonExportScope.Require(rejections, "scope.characterKey", scope.CharacterKey, 120);
        AddonExportScope.Require(rejections, "scope.build", scope.Build, 40);
        if (rejections.Count > 0) return UnprocessableEntity(rejections);

        var now = clock.GetUtcNow();
        var generatedAt = now.ToUnixTimeSeconds();
        var expiresAt = generatedAt + LifetimeSeconds;
        if (generatedAt <= 0 || expiresAt > MaxUnixSecond) return Refuse("The export is not current. Check the system clock and try again.");

        var roster = await models.Current<CharacterDirectoryEntry>(entry => entry.WorkspaceId == workspace && entry.Id == character && !entry.IsDemo);
        if (!roster.Any()) return Refuse("The character is no longer in this workspace roster.");

        var items = await AgendaExportItems.Load(models, workspace, character, roster, now);
        var upcoming = items.Where(item => item.At > generatedAt)
            .OrderBy(item => item.At)
            .ThenBy(item => item.Kind, StringComparer.Ordinal)
            .ThenBy(item => item.Label, StringComparer.Ordinal)
            .ThenBy(item => item.Source, StringComparer.Ordinal)
            .ThenBy(item => item.Status, StringComparer.Ordinal)
            .Take(MaxItems)
            .ToArray();
        var checkedAt = clock.GetUtcNow().ToUnixTimeSeconds();
        if (checkedAt < generatedAt || checkedAt >= expiresAt) return Refuse("The export is not current. Check the system clock and try again.");

        var bytes = JsonSerializer.SerializeToUtf8Bytes(new AgendaDocument(1, generatedAt, expiresAt, scope, upcoming), _wireOptions);
        if (bytes.Length > MaxDocumentBytes) return Refuse("The agenda exceeds the Connector's 256 KiB file limit.");
        return File(bytes, "application/json");
    }

    IActionResult Refuse(string reason) => UnprocessableEntity(new[] { reason });
}

internal static class AgendaExportItems
{
    internal static async Task<IEnumerable<AgendaItem>> Load(
        IReadModels models, WorkspaceId workspace, CharacterId character, IEnumerable<CharacterDirectoryEntry> roster, DateTimeOffset now)
    {
        var timers = await models.Current<CharacterTimer>(timer => timer.WorkspaceId == workspace && timer.CharacterId == character);
        var records = await models.Current<CharacterProfessionRecords>(record => record.WorkspaceId == workspace && record.Id == character);
        var lockouts = await models.Current<CharacterObservedLockouts>(row => row.WorkspaceId == workspace && row.Id == character);
        var mail = await models.Current<CharacterObservedMail>(row => row.WorkspaceId == workspace && row.Id == character);
        var reminders = await models.Current<Reminder>(row => row.WorkspaceId == workspace);
        var books = await models.Current<GoldGoalBook>(book => book.Id == workspace && !book.IsDeleted);

        return TimerItems(AgendaTimer.ComposeTimeline(timers, records, roster, lockouts, now))
            .Concat(MailItems(mail, now))
            .Concat(ReminderItems(reminders, roster.Any(entry => entry.Id == character && entry.RetiredAt is null) ? character : null))
            .Concat(GoalItems(books.SelectMany(book => book.Goals), character));
    }

    static IEnumerable<AgendaItem> TimerItems(IEnumerable<AgendaTimer> timers)
    {
        foreach (var timer in timers)
        {
            if (timer.EffectiveReadyAt is not { } at || timer.Status != TimerStatus.NotReady) continue;
            if (timer.Kind == TimerKind.ProfessionCooldown)
            {
                var source = timer.IsProfessionRecord ? "Manual profession record" :
                    timer.HeldBySharedGroup ? "Agenda timer (shared cooldown group)" : "Manual Agenda timer";
                yield return new("profession-cooldown", Plain(timer.Label, 180, "Profession cooldown"), at.ToUnixTimeSeconds(), "not-ready", source);
            }
            else if (timer.Source == TimerSource.Observed && timer.Provenance is { } provenance)
            {
                var label = timer.Difficulty is { } difficulty ? $"{timer.Label} ({difficulty})" : timer.Label;
                yield return new("lockout-reset", Plain(label, 180, "Observed lockout"), at.ToUnixTimeSeconds(), "locked",
                    Plain(provenance, 120, "Imported lockout"));
            }
        }
    }

    static IEnumerable<AgendaItem> MailItems(IEnumerable<CharacterObservedMail> mail, DateTimeOffset now)
    {
        foreach (var snapshot in mail)
        {
            if (snapshot.ObservedAt is not { } observedAt || snapshot.Completeness == SectionCompleteness.Unknown) continue;
            var source = snapshot.Completeness == SectionCompleteness.Partial ? "Imported mailbox snapshot (partial)" : "Imported mailbox snapshot";
            foreach (var row in snapshot.Mails)
            {
                if (row.ExpiresAt is not { } at || (row.Attachments <= 0 && !(row.MoneyCopper > 0))) continue;
                var status = MailExpiryRules.IsStale(at, observedAt, now) ? "stale" : "upcoming";
                yield return new("mail-expiry", "Mail expires", at.ToUnixTimeSeconds(), status, source);
            }
        }
    }

    static IEnumerable<AgendaItem> ReminderItems(IEnumerable<Reminder> reminders, CharacterId? character)
    {
        foreach (var reminder in reminders.Where(row => row.CompletedAt is null && (row.CharacterId is null || row.CharacterId == character)))
        {
            var at = reminder.SnoozedUntil is { } until && until > reminder.DueAt ? until : reminder.DueAt;
            var status = at > reminder.DueAt ? "snoozed" : "upcoming";
            var source = reminder.CharacterId is null ? "Manual reminder (workspace)" : "Manual reminder";
            yield return new("reminder", Plain(reminder.Text, 180, "Reminder"), at.ToUnixTimeSeconds(), status, source);
        }
    }

    static IEnumerable<AgendaItem> GoalItems(IEnumerable<GoldGoal> goals, CharacterId character)
    {
        foreach (var goal in goals.Where(row => row.CharacterId is null || row.CharacterId == character))
        {
            if (goal.Deadline is not { } at) continue;
            var source = goal.CharacterId is null ? "Manual gold goal (workspace)" : "Manual gold goal";
            yield return new("gold-goal", Plain(goal.Name, 180, "Gold goal"), at.ToUnixTimeSeconds(), "scheduled", source);
        }
    }

    static string Plain(string text, int maximum, string fallback)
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
