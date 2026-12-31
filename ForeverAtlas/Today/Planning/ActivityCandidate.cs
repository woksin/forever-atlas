using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Instances;
using ForeverAtlas.Content;
using ForeverAtlas.Localization;

namespace ForeverAtlas.Today.Planning;

/// <summary>
/// The kinds of activity the advisor can suggest. A kind is what the playstyle filters select on.
/// </summary>
public static class ActivityKinds
{
    public const string Craft = "craft";
    public const string Sell = "sell";
    public const string Cooldown = "cooldown";
    public const string Farm = "farm";
    public const string Timer = "timer";
    public const string Reminder = "reminder";
    public const string CollectData = "collect-data";
    public const string RefreshMarket = "refresh-market";
    public const string WatchAlert = "watch-alert";

    public const string GearUpgrade = "gear-upgrade";
    public const string InstanceCap = "instance-cap";
    public const string AlertHistory = "alert-history";
    public const string ProfessionTraining = "profession-training";
    public const string MarketOpportunity = "market-opportunity";
    public const string MarketDeal = "market-deal";
    public const string MailCollection = "mail-collection";

    public static readonly string[] All =
        [Craft, Sell, Cooldown, Farm, Timer, Reminder, CollectData, RefreshMarket, WatchAlert, GearUpgrade, InstanceCap, AlertHistory, ProfessionTraining, MarketDeal, MarketOpportunity, MailCollection];
}

/// <summary>
/// The three answers a prerequisite can have. Unknown is an answer of its own and never counts as satisfied.
/// </summary>
public static class PrerequisiteStates
{
    public const string Satisfied = "satisfied";
    public const string Unsatisfied = "unsatisfied";
    public const string Unknown = "unknown";
}

/// <summary>
/// Whether an activity can be done now, needs a fact verified first, or is blocked.
/// </summary>
public static class Eligibilities
{
    public const string Eligible = "eligible";
    public const string VerifyFirst = "verify-first";
    public const string Blocked = "blocked";

    public static string Of(IEnumerable<Prerequisite> prerequisites)
    {
        var states = prerequisites.Select(prerequisite => prerequisite.State).ToArray();
        return states.Contains(PrerequisiteStates.Unsatisfied) ? Blocked :
            states.Contains(PrerequisiteStates.Unknown) ? VerifyFirst : Eligible;
    }
}

/// <summary>
/// How the weakest load-bearing input of an activity is known. The factor is a documented risk adjustment
/// of the advisor model, not a probability.
/// </summary>
public static class AdvisorConfidence
{
    public const string Observed = "observed";
    public const string Inferred = "inferred";
    public const string Estimated = "estimated";
    public const string Manual = "manual";
    public const string Community = "community";

    public static double Factor(string confidence) => confidence switch
    {
        Observed => 1.0,
        Inferred => 0.75,
        Estimated or Manual => 0.5,
        _ => 0.25
    };

    /// <summary>
    /// The weakest of the given classes: an activity is only as well known as its least known input.
    /// </summary>
    /// <param name="classes">Classes of the inputs.</param>
    /// <returns>The class with the lowest factor.</returns>
    public static string Weakest(params string[] classes) => classes.OrderBy(Factor).ThenBy(name => name, StringComparer.Ordinal).First();
}

/// <summary>
/// One condition of an activity, with what to do when it is unknown or unmet.
/// </summary>
public record Prerequisite(EvidenceNote Label, string State, EvidenceNote? Resolution);

/// <summary>
/// The expected net copper of an activity as a low, middle and high value, with how the range was formed.
/// </summary>
public record GoldRange(long LowCopper, long MidCopper, long HighCopper, EvidenceNote Basis);

/// <summary>
/// One input an activity rests on: where it came from, what kind of fact it is and when it was observed.
/// </summary>
public record EvidenceRef(string Source, string FactType, EvidenceNote Detail, DateTimeOffset? ObservedAt, bool IsFixture, bool IsStale = false, string? Link = null);

/// <summary>Recorded contents of sends grouped by recipient, not a claim about delivery or income.</summary>
public record MailCollectionDetails(long ItemCount, long MoneyCopper, DateTimeOffset LatestSentAt, DateTimeOffset? LastInboxObservedAt);

/// <summary>
/// A verified content fact that touches an activity through the content impact graph. A flag only: it never changes a score.
/// </summary>
/// <param name="FactId">The content fact.</param>
/// <param name="Assertion">What the fact asserts.</param>
/// <param name="Status">Review state of the fact: confirmed or rescheduled, never tentative or cancelled.</param>
/// <param name="EffectiveAt">When the fact takes effect, in UTC; for a rescheduled fact the new instant.</param>
/// <param name="SourceUrl">The recorded source link of the fact, when the announcement is known.</param>
/// <param name="IsFixture">True when the fact or the impact relations are synthetic fixture data.</param>
/// <param name="CatalogLabel">Where the impact relations come from.</param>
public record ContentAffect(Guid FactId, string Assertion, ContentFactStatus Status, DateTimeOffset EffectiveAt, string? SourceUrl, bool IsFixture, string CatalogLabel);

/// <summary>
/// An activity a module proposes. It carries facts and stated assumptions only; ranking happens in the engine.
/// </summary>
public record ActivityCandidate(
    string Key,
    string Kind,
    string Module,
    EvidenceNote Title,
    string ReasonCode,
    EvidenceNote Why,
    string OccurrenceKey,
    int Minutes,
    string Confidence)
{
    public CharacterId? CharacterId { get; init; }

    public string? CharacterName { get; init; }

    public IReadOnlyList<EvidenceNote> WhyParts { get; init; } = [];

    public IReadOnlyList<Prerequisite> Prerequisites { get; init; } = [];

    /// <summary>Gets the expected net copper, or null when it is unknown. Unknown is never treated as zero gold.</summary>
    public GoldRange? Gold { get; init; }

    public EvidenceNote? GoldUnknownReason { get; init; }

    /// <summary>Gets the cash that has to be in hand before the activity can start.</summary>
    public long CostCopper { get; init; }

    /// <summary>Gets the progress points: one point per timer, cooldown, data gap or reminder the activity settles.</summary>
    public double ProgressPoints { get; init; }

    public double Risk { get; init; }

    public EvidenceNote RiskReason { get; init; } = new(string.Empty, string.Empty, []);

    public DateTimeOffset? Deadline { get; init; }

    /// <summary>Gets the outcomes this activity claims value for. One outcome counts once per ranking.</summary>
    public IReadOnlyList<string> ClaimKeys { get; init; } = [];

    public IReadOnlyList<EvidenceRef> Evidence { get; init; } = [];

    public IReadOnlyList<EvidenceNote> Assumptions { get; init; } = [];

    /// <summary>Gets the route in the app where the activity is worked on.</summary>
    public string? Link { get; init; }

    public int? ItemId { get; init; }

    public int? Quantity { get; init; }

    public MailCollectionDetails? MailCollection { get; init; }

    public InstanceCapEstimate? InstanceCap { get; init; }

    /// <summary>Gets the verified upcoming or recently effective content facts that touch the activity.</summary>
    public IReadOnlyList<ContentAffect> ContentAffects { get; init; } = [];

    /// <summary>Gets a value indicating whether the title holds text the player typed, which never leaves the app.</summary>
    public bool HasPlayerText { get; init; }
}

/// <summary>
/// The weights of one objective. They are visible to the player and editable through the custom objective.
/// </summary>
public record ObjectiveWeights(double GoldRate, double Progress, double Risk, double Preference);

/// <summary>
/// The objective presets of the advisor. Changing a preset changes <see cref="ModelVersion"/>.
/// </summary>
public static class Objectives
{
    public const string ModelVersion = "advisor-rank/3";

    public const string LiquidGold = "liquid-gold";
    public const string Balanced = "balanced";
    public const string Progress = "progress";
    public const string Custom = "custom";

    public static readonly string[] All = [LiquidGold, Balanced, Progress, Custom];

    public static ObjectiveWeights WeightsOf(string objective, ObjectiveWeights custom) => objective switch
    {
        LiquidGold => new(1.0, 0.2, 0.3, 0.2),
        Progress => new(0.3, 1.0, 0.2, 0.2),
        Custom => custom,
        _ => new(0.6, 0.6, 0.3, 0.2)
    };
}

/// <summary>
/// What the player did with an activity earlier: bookmarked, dismissed, snoozed or completed.
/// </summary>
public record ActivityMark(bool IsBookmarked, bool IsDismissed, DateTimeOffset? SnoozedUntil, string? CompletedOccurrence, bool HasDismissalReason = false);

/// <summary>
/// Everything a ranking depends on besides the candidates. The clock is part of it, so the same context and
/// candidates always give the same ranking and plan.
/// </summary>
public record PlanningContext(
    DateTimeOffset Now,
    int AvailableMinutes,
    long? LiquidCopper,
    long ReserveCopper,
    string Objective,
    ObjectiveWeights Weights,
    double MaxRisk,
    IReadOnlyCollection<string> AvoidedKinds,
    IReadOnlyCollection<string> PreferredKinds,
    IReadOnlyDictionary<string, ActivityMark> Marks,
    bool DemoteContentAffected = false)
{
    /// <summary>Gets scopes with a gold goal behind its deadline pace. A null character means workspace-wide.</summary>
    public IReadOnlyCollection<CharacterId?> BehindGoldGoalScopes { get; init; } = [];
}

/// <summary>
/// One term of a score: the raw rate, its rank among the candidates, the weight and what it adds.
/// </summary>
public record ScoreComponent(string Name, double? RawPerHour, double Normalized, double Weight, double Contribution, string? Note);

/// <summary>
/// A candidate after eligibility, scoring, claim check and Pareto marking.
/// </summary>
public record RankedActivity(
    int Rank,
    string Key,
    string Kind,
    string Module,
    EvidenceNote Title,
    string ReasonCode,
    EvidenceNote Why,
    string OccurrenceKey,
    CharacterId? CharacterId,
    string? CharacterName,
    string Eligibility,
    IEnumerable<Prerequisite> Prerequisites,
    GoldRange? Gold,
    EvidenceNote? GoldUnknownReason,
    long CostCopper,
    int Minutes,
    double Risk,
    EvidenceNote RiskReason,
    string Confidence,
    bool HasStaleInputs,
    DateTimeOffset? Deadline,
    double Score,
    IEnumerable<ScoreComponent> Components,
    bool OnFrontier,
    string? SupersededByKey,
    bool IsBookmarked,
    bool InPlan,
    IEnumerable<EvidenceRef> Evidence,
    IEnumerable<EvidenceNote> Assumptions,
    string? Link,
    int? ItemId,
    int? Quantity,
    bool HasPlayerText,
    IEnumerable<ContentAffect> ContentAffectedBy)
{
    public IReadOnlyList<EvidenceNote> WhyParts { get; init; } = [];

    public MailCollectionDetails? MailCollection { get; init; }

    public InstanceCapEstimate? InstanceCap { get; init; }
}

public record PlanStep(
    int Order,
    int StartMinute,
    int Minutes,
    string Key,
    EvidenceNote Title,
    string Kind,
    string? CharacterName,
    GoldRange? Gold,
    string PlacedBecause,
    string? FallbackKey,
    EvidenceNote? FallbackTitle)
{
    /// <summary>Gets the character the step is for, when the candidate names one. Lets the card attach to the name; never guessed.</summary>
    public CharacterId? CharacterId { get; init; }

    /// <summary>Gets the item the step is about, when the candidate names one.</summary>
    public int? ItemId { get; init; }
}

/// <summary>
/// The steps chosen for the time budget. The totals are sums of per-step ranges, not a probability interval,
/// and leave out steps without an estimate.
/// </summary>
public record SessionPlan(
    int AvailableMinutes,
    int PlannedMinutes,
    string Method,
    IEnumerable<PlanStep> Steps,
    IEnumerable<EvidenceNote> VerifyFirst,
    long? LowCopper,
    long? MidCopper,
    long? HighCopper,
    int StepsWithoutEstimate,
    IEnumerable<EvidenceNote> Notes);

public record HiddenActivity(string Key, EvidenceNote Title, string Reason, DateTimeOffset? Until)
{
    public CharacterId? CharacterId { get; init; }

    public int? ItemId { get; init; }

    public string? MailRecipientName { get; init; }
}

public record PlanningResult(IReadOnlyList<RankedActivity> Activities, SessionPlan Plan, IReadOnlyList<HiddenActivity> Hidden);
