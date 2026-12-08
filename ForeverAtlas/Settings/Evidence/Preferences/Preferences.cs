using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Staleness;
using ForeverAtlas.Today.WelcomeBack.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Settings.Evidence.Preferences;

/// <summary>Sets the display age limits in whole hours. Forecast and action eligibility rules are independent.</summary>
[Command]
public record SetEvidenceAgeLimits(WorkspaceId WorkspaceId, EvidenceAgeHours CharacterSection, EvidenceAgeHours RecordedTimer, EvidenceAgeHours Mailbox,
    EvidenceAgeHours MarketFresh, EvidenceAgeHours MarketStale, EvidenceAgeHours UnsavedLockout)
{
    public Result<IEnumerable<EvidenceAgeLimitsSet>, ValidationResult> Handle(WorkspaceContents? workspace, EvidenceAgeLimits? current)
    {
        if (workspace is not { IsDeleted: false })
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);

        var limits = new EvidenceAgeLimitsSet(CharacterSection?.Value ?? 0, RecordedTimer?.Value ?? 0, Mailbox?.Value ?? 0,
            MarketFresh?.Value ?? 0, MarketStale?.Value ?? 0, UnsavedLockout?.Value ?? 0, current?.Limits.WelcomeBackDays).Clamped();
        return Result<IEnumerable<EvidenceAgeLimitsSet>, ValidationResult>.Success(
            limits == (current?.Limits ?? EvidenceAgeLimitsSet.Defaults) ? [] : [limits]);
    }
}

public class SetEvidenceAgeLimitsValidator : CommandValidator<SetEvidenceAgeLimits>
{
    public SetEvidenceAgeLimitsValidator() => RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("evidence-age-limits-set")]
public record EvidenceAgeLimitsSet(int CharacterSection, int RecordedTimer, int Mailbox, int MarketFresh, int MarketStale, int UnsavedLockout, int? WelcomeBackDays = null)
{
    internal static EvidenceAgeLimitsSet Defaults { get; } = new(
        StalenessLimits.CharacterSectionDays * 24, (int)StalenessLimits.RecordedTimer.TotalHours, (int)StalenessLimits.Mailbox.TotalHours,
        (int)StalenessLimits.MarketFresh.TotalHours, (int)StalenessLimits.MarketStale.TotalHours, (int)StalenessLimits.UnsavedLockout.TotalHours, WelcomeBackThreshold.DefaultDays);

    internal EvidenceAgeLimitsSet Clamped() => new(
        Clamp(CharacterSection, Defaults.CharacterSection), Clamp(RecordedTimer, Defaults.RecordedTimer), Clamp(Mailbox, Defaults.Mailbox),
        Clamp(MarketFresh, Defaults.MarketFresh), Clamp(MarketStale, Defaults.MarketStale), Clamp(UnsavedLockout, Defaults.UnsavedLockout),
        Math.Clamp(WelcomeBackDays ?? WelcomeBackThreshold.DefaultDays, 1, WelcomeBackThreshold.MaximumDays));

    static int Clamp(int value, int defaultHours) => Math.Clamp(value, 0, 2 * defaultHours);
}

[ReadModel]
public record EvidenceAgeLimits(WorkspaceId Id, EvidenceAgeLimitsSet Limits)
{
    public static ISubject<IEnumerable<EvidenceAgeLimits>> EvidenceAgeLimitsInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<EvidenceAgeLimits>(setting => setting.Id == workspaceId);

    public static EvidenceAgeLimits Reduce(EvidenceAgeLimitsSet set, EvidenceAgeLimits? current, EventContext context) =>
        new(new(Guid.Parse(context.EventSourceId.Value)), set.Clamped());

    public static EvidenceAgeLimits? Reduce(WorkspaceDeleted deleted, EvidenceAgeLimits? current) => null;
}
