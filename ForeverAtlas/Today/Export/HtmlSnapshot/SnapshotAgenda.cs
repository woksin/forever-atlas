using ForeverAtlas.Agenda.Mailbox.Expiring;
using ForeverAtlas.Agenda.Mailbox.Sent;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Today.LoginRoute;

namespace ForeverAtlas.Today.Export.HtmlSnapshot;

internal sealed partial class SnapshotProjection
{
    internal async Task<SnapshotSection> Agenda()
    {
        var timers = await WorkspaceTimers();
        var reminders = await _models.Current<Reminder>(row => row.WorkspaceId == _workspace && row.CompletedAt == null);
        var inbox = await _models.Current<CharacterObservedMail>(row => row.WorkspaceId == _workspace);
        var mail = MailExpiryRules.ToAgenda(inbox.Where(row => _active.ContainsKey(row.Id)), _now);
        var sent = await AgendaSentMail.SentMailInWorkspace(_workspace, _models, _clock).SnapshotValue(_cancellationToken);
        var groups = timers.Select(row => (row.EffectiveReadyAt, Group(CharacterLabel(row.CharacterId), [TimerFact(row)])))
            .Concat(reminders.Where(row => row.CharacterId is null || _active.ContainsKey(row.CharacterId)).Select(row =>
            {
                var due = row.SnoozedUntil is { } later && later > row.DueAt ? later : row.DueAt;
                // Reminders do not retain when the snooze was saved; the due instant is not its observation time.
                return ((DateTimeOffset?)due, Group(CharacterLabel(row.CharacterId), [new("reminder", SnapshotEvidence.At(row.SnoozedUntil is null && row.Recurrence is null ? row.CreatedAt : null),
                    ShareText(row.Text), When: due)]));
            }))
            .Concat(mail.Select(row => ((DateTimeOffset?)row.EarliestExpiresAt, Group(CharacterLabel(row.CharacterId),
                [new("mailExpiry", SnapshotEvidence.At(row.ObservedAt), Value: row.MailCount, When: row.EarliestExpiresAt,
                    Status: row.IsStale ? "verify-first" : row.Completeness.ToString())]))))
            .Concat(sent.Where(row => _active.ContainsKey(row.SenderId) && _active.ContainsKey(row.RecipientId))
                .Select(row => ((DateTimeOffset?)row.SentAt, Group(CharacterLabel(row.RecipientId), SentFacts(row)))));
        return new("agenda", groups.OrderBy(row => row.Item1 ?? DateTimeOffset.MaxValue).Select(row => row.Item2).ToArray());
    }

    IEnumerable<SnapshotFact> SentFacts(AgendaSentMail mail)
    {
        var at = SnapshotEvidence.At(mail.SentAt);
        yield return new("sentMail", at, CharacterLabel(mail.SenderId), mail.ItemCount, When: mail.SentAt, Status: "verify-first");
        if (_includeGoldAndLedger && mail.MoneyCopper > 0)
            yield return new("sentMoney", at, Value: mail.MoneyCopper, Unit: "copper");
    }

    internal SnapshotSection LoginRoute(LoginRoutePlan route) => new("loginRoute",
        route.Stops.Where(stop => _active.ContainsKey(new(stop.CharacterId))).Select(LoginStop)
            .OfType<SnapshotGroup>().ToArray(), route.UnavailableSources.Length > 0);

    SnapshotGroup? LoginStop(LoginRouteStop stop)
    {
        var reasons = stop.Reasons.Where(reason => _includeGoldAndLedger || reason.Kind != LoginReasonKind.MailGold).ToArray();
        if (reasons.Length == 0) return null;

        var facts = reasons.Select(LoginFact).ToList();
        // The estimate covers the first reason only. Do not reuse it if that reason was excluded.
        if (reasons[0] == stop.Reasons[0])
            facts.Insert(0, new("stopEstimate", ReasonEvidence(reasons[0]), Value: stop.LowMinutes, Upper: stop.HighMinutes,
                Unit: "minutes", Status: stop.VerifyOnly ? "verify-first" : null));
        return Group(ShareText(stop.Name), facts);
    }

    SnapshotFact LoginFact(LoginRouteReason row)
    {
        var at = ReasonEvidence(row);
        var status = row.Stale || row.Verify ? "verify-first" : null;
        return row.Kind switch
        {
            LoginReasonKind.MailGold when _includeGoldAndLedger && row.MailGold is { } gold =>
                new("MailGold", at, Value: gold.Copper, Unit: "copper", When: row.At, Status: gold.Partial ? "Partial" : status),
            LoginReasonKind.Bags or LoginReasonKind.CheckBags =>
                new(row.Kind.ToString(), at, Value: row.FreeSlots, Upper: row.TotalSlots, Unit: "skill", Status: status),
            LoginReasonKind.TodayPick when row.IsMailCollection => new("mail-collection", at, Status: status),
            // Advisor prose can mix units and money into the title. Leave its details to the Today section.
            LoginReasonKind.TodayPick => new("TodayPick", at, Status: status),
            _ => new(row.Kind.ToString(), at, ShareText(row.Label), When: row.At, Status: status),
        };
    }

    static SnapshotEvidence ReasonEvidence(LoginRouteReason row) => new(row.OldestObservedAt, row.NewestObservedAt, row.SomeUndated, row.UsesFixture);

    async Task<AgendaTimer[]> WorkspaceTimers() =>
        [.. (await AgendaTimer.TimersInWorkspace(_workspace, _models, _clock).SnapshotValue(_cancellationToken))
            .Where(row => _active.ContainsKey(row.CharacterId) && !row.SupersededByObserved)];

    SnapshotFact TimerFact(AgendaTimer row) => new(row.Kind == TimerKind.ProfessionCooldown ? "Cooldown" : "Timer",
        SnapshotEvidence.At(row.RecordedAt), ShareText(row.Label), When: row.EffectiveReadyAt,
        Status: row.HeldBySharedGroup ? "held" : row.Status.ToString());
}
