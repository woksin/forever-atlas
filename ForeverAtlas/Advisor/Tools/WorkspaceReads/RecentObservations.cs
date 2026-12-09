using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.WorldBuffs.Observing;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.MailRouting.Planning;
using ForeverAtlas.Inventory.OutgoingMail.Transit;
using ForeverAtlas.Notifications.Delivery.Preferences;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Workspaces.Search.Finding;
using RoutingPlan = ForeverAtlas.Inventory.MailRouting.Planning.MailPlan;

namespace ForeverAtlas.Advisor.Tools.WorkspaceReads;

internal sealed partial class WorkspaceReads
{
    public async Task<CurrencyObservation?> Currencies(WorkspaceToolScope scope, Guid characterId, int page, CancellationToken token)
    {
        var id = new CharacterId(characterId);
        var rows = await First(_models.Observe<CharacterDetail>(character => character.WorkspaceId == scope.WorkspaceId && character.Id == id), token);
        if (rows.SingleOrDefault() is not { } character) return null;

        var balances = character.ObservedBalances();
        var now = _clock.GetUtcNow();
        var entries = (balances?.Balances ?? []).OrderBy(balance => balance.CurrencyId)
            .Select(balance => new CurrencyBalanceObservation(balance.CurrencyId, ClipText(balance.Name), balance.Quantity, balance.MaxQuantity));
        return new(characterId, character.IsDemo, Section(balances?.Completeness ?? SectionCompleteness.Unknown, balances?.ObservedAt),
            Knowledge.Of(balances?.Completeness, balances?.ObservedAt, now),
            new CurrencyText(Clip(character.Name.Value), ClipText(balances?.Source)),
            Observations(entries, page, new("Forever Atlas character currency observations", now)));
    }

    public async Task<ObservationPage<TransitObservation>> MailInTransit(WorkspaceToolScope scope, int page, CancellationToken token)
    {
        var mail = await First(InTransitMail.MailInTransitForWorkspace(scope.WorkspaceId, _models, _clock), token);
        return Observations(mail.Select(row => new TransitObservation(row.SenderId.Value, Clip(row.SenderName), row.RecipientId?.Value,
            Clip(row.RecipientName), ClipText(row.RecipientRealm), row.SentAt, [.. row.Items.Take(ObservedOutgoingMail.MaximumItems)])),
            page, new("Forever Atlas retained outgoing mail observations", _clock.GetUtcNow()));
    }

    public async Task<ObservationPage<MailPlanObservation>> MailPlan(WorkspaceToolScope scope, int page, CancellationToken token)
    {
        var plans = await First(RoutingPlan.MailPlanForWorkspace(scope.WorkspaceId, _models, _clock), token);
        var plan = plans.Single();
        var sources = plan.Sources.OrderBy(source => source.CharacterId.Value).SelectMany(source => source.Lines
            .OrderBy(line => line.RuleId.Value).ThenBy(line => line.ItemId).ThenBy(line => line.Status)
            .Select(line => PlanRow(source, line)).DefaultIfEmpty(PlanRow(source, null)));
        var problems = plan.RuleProblems.OrderBy(problem => problem.RuleId.Value)
            .Select(problem => new MailPlanObservation(null, null, null, null, null, problem.RuleId.Value, Clip(problem.Problem)));
        return Observations(sources.Concat(problems), page, new("Forever Atlas manual mail routing plan", _clock.GetUtcNow(), plan.IsDemo));
    }

    public async Task<ObservationPage<GoldGoalObservation>> GoldGoals(WorkspaceToolScope scope, int page, CancellationToken token)
    {
        var overviews = await First(GoldGoalOverview.GoldGoalsInWorkspace(scope.WorkspaceId, _models, _clock), token);
        var overview = overviews.Single();
        return Observations(overview.Goals.OrderBy(goal => goal.GoalId.Value).Select(goal => new GoldGoalObservation(goal.GoalId.Value, Clip(goal.Name), goal.TargetCopper,
            goal.CharacterId?.Value, goal.Deadline, goal.Status.ToString(), goal.ObservedCopper, goal.UnobservedCharacters, goal.OldestGoldObservedAt,
            goal.CharacterMissing, goal.RemainingCopper, goal.PaceWindowDays, goal.PaceCashFlows, goal.PaceCopperPerDay, goal.ProjectedAt,
            goal.RequiredCopperPerDay, goal.RequiredCopperPerHour, goal.FarmEstimate)), page,
            new("Forever Atlas gold goals and realized ledger flows", overview.EvaluatedAt, overview.ContainsDemoData));
    }

    public async Task<ObservationPage<PlayedTimeObservation>> PlayedTime(WorkspaceToolScope scope, int page, CancellationToken token)
    {
        var overview = await First(PlayedTimeOverview.PlayedTimeInWorkspace(scope.WorkspaceId, _models), token);
        return Observations(overview.Characters.OrderBy(row => row.Id.Value).Select(row => new PlayedTimeObservation(row.Id.Value, Clip(row.Name.Value), row.IsDemo,
            row.TotalPlayedSeconds, row.LevelPlayedSeconds, row.PlayedAtLevel, row.PlayedObservedAt, row.LastSnapshotAt,
            row.XpPerPlayedHour, row.PaceIsEstimate, row.PaceFrom, row.PaceTo)), page,
            new("Forever Atlas played time and progression snapshots", _clock.GetUtcNow()));
    }

    public async Task<ObservationPage<WorldBuffObservation>> WorldBuffs(WorkspaceToolScope scope, int page, CancellationToken token)
    {
        var snapshots = await First(CharacterWorldBuffs.WorldBuffsInWorkspace(scope.WorkspaceId, _models), token);
        return Observations(snapshots.OrderBy(row => row.Id.Value).Select(row => new WorldBuffObservation(row.Id.Value, Clip(row.Source.Value),
            Section(row.Completeness, row.ObservedAt), [.. row.Buffs.Take(ExportedWorldBuffs.MaximumBuffs)
                .Select(buff => new WorldBuffEntry(buff.SpellId, Clip(buff.Kind), ClipText(buff.Name), buff.RemainingSeconds))])),
            page, new("Forever Atlas character world buff snapshots", _clock.GetUtcNow()));
    }

    public async Task<QuietHoursObservation> QuietHours(WorkspaceToolScope scope, CancellationToken token)
    {
        var rows = await First(NotificationDeliveryPreferences.NotificationDeliveryForWorkspace(scope.WorkspaceId, _models), token);
        var policy = rows.SingleOrDefault();
        var enabled = policy?.QuietEnabled ?? false;
        // Delivery uses the browser's local clock, not the server or MCP client's clock.
        return new("Forever Atlas notification delivery preferences", _clock.GetUtcNow(), policy is not null, enabled,
            policy?.StartMinute, policy?.EndMinute, policy?.DaysMask, enabled ? null : false);
    }

    public async Task<SearchObservation> Search(WorkspaceToolScope scope, string term, CancellationToken token)
    {
        // This uses the shared search allowlist; the private setup vault is only searchable in its own panel.
        var search = await WorkspaceSearch.SearchWorkspace(scope.WorkspaceId, term, _models, _clock, _snapshots).WaitAsync(token);
        return new("Forever Atlas workspace search", _clock.GetUtcNow(), search.IsDemo, search.IsSearched,
            [.. search.Groups.Select(group => new SearchObservationGroup(group.Category, group.Total,
                [.. group.Hits.Select(hit => new SearchObservationHit(Clip(hit.Key), Clip(hit.Name), ClipText(hit.Context),
                    [.. hit.Characters.Select(Clip)], hit.CharacterCount, hit.IsSample, hit.ItemId, hit.Quantity))]))]);
    }

    static MailPlanObservation PlanRow(MailPlanSource source, MailPlanLine? line) => new(source.CharacterId.Value, Clip(source.CharacterName),
        source.Bags, source.Bank, line is null ? null : new MailLineObservation(line.ItemId, line.Quantity, line.InBags, line.KeptOnSource,
            line.DestinationId.Value, Clip(line.DestinationName), line.RuleId.Value, Clip(line.RuleName), line.Status.ToString(), Clip(line.Reason),
            Clip(line.ScopeBlockers), line.KeepReason.ToString(), Clip(line.KeepNote), Clip(line.PlanName), line.NeededByPlan), null, null);

    static Task<T> First<T>(IObservable<T> observations, CancellationToken token) => observations.FirstAsync().ToTask(token);

    static string? ClipText(string? value) => value is null ? null : Clip(value);

    static ObservationPage<T> Observations<T>(IEnumerable<T> rows, int page, Provenance provenance)
    {
        var result = Page(rows.Skip(page * PageSize).Take(PageSize + 1).ToArray(), page, provenance.Source);
        return new(result.Source, provenance.AsOf, result.Items, result.NextPage, result.HasMore, provenance.IsDemo);
    }

    sealed record Provenance(string Source, DateTimeOffset AsOf, bool? IsDemo = null);
}

public sealed record ObservationPage<T>(string Source, DateTimeOffset AsOf, T[] UntrustedObservations, int? NextPage, bool HasMore, bool? IsDemo = null);
public sealed record CurrencyText(string CharacterName, string? ImportSource);
public sealed record CurrencyObservation(Guid CharacterId, bool IsDemo, SectionObservation Coverage, string Knowledge,
    CurrencyText UntrustedText, ObservationPage<CurrencyBalanceObservation> Balances);
public sealed record CurrencyBalanceObservation(int CurrencyId, string? Name, long Quantity, long? MaxQuantity);
public sealed record TransitObservation(Guid SenderId, string SenderName, Guid? RecipientId, string RecipientName, string? RecipientRealm,
    DateTimeOffset SentAt, InTransitItem[] Items);
public sealed record MailPlanObservation(Guid? CharacterId, string? CharacterName, ObservedSectionAge? Bags, ObservedSectionAge? Bank,
    MailLineObservation? Line, Guid? ProblemRuleId, string? Problem);
public sealed record MailLineObservation(int ItemId, long Quantity, long InBags, int KeptOnSource, Guid DestinationId, string DestinationName,
    Guid RuleId, string RuleName, string Status, string Reason, string ScopeBlockers, string KeepReason, string KeepNote, string PlanName, long? NeededByPlan);
public sealed record GoldGoalObservation(Guid GoalId, string Name, long TargetCopper, Guid? CharacterId, DateTimeOffset? Deadline, string Status,
    long? ObservedCopper, int UnobservedCharacters, DateTimeOffset? OldestGoldObservedAt, bool CharacterMissing, long? RemainingCopper,
    int PaceWindowDays, int PaceCashFlows, long? PaceCopperPerDay, DateTimeOffset? ProjectedAt, long? RequiredCopperPerDay,
    long? RequiredCopperPerHour, GoldGoalFarmEstimate? FarmEstimate);
public sealed record PlayedTimeObservation(Guid CharacterId, string Name, bool IsDemo, long? TotalPlayedSeconds, long? LevelPlayedSeconds,
    int? PlayedAtLevel, DateTimeOffset? PlayedObservedAt, DateTimeOffset? LastSnapshotAt, double? XpPerPlayedHour, bool PaceIsEstimate,
    DateTimeOffset? PaceFrom, DateTimeOffset? PaceTo);
public sealed record WorldBuffObservation(Guid CharacterId, string ImportSource, SectionObservation Coverage, WorldBuffEntry[] Buffs);
public sealed record WorldBuffEntry(int? SpellId, string Kind, string? Name, int RemainingSeconds);
public sealed record QuietHoursObservation(string Source, DateTimeOffset AsOf, bool IsConfigured, bool QuietEnabled, int? StartMinute,
    int? EndMinute, int? DaysMask, bool? IsQuietNow);
public sealed record SearchObservation(string Source, DateTimeOffset AsOf, bool IsDemo, bool IsSearched, SearchObservationGroup[] UntrustedObservations);
public sealed record SearchObservationGroup(string Category, int Total, SearchObservationHit[] Hits);
public sealed record SearchObservationHit(string Key, string Name, string? Context, string[] Characters, int CharacterCount, bool IsSample,
    int? ItemId, long? Quantity);
