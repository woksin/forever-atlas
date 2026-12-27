using ForeverAtlas.Today.Advice;

namespace ForeverAtlas.Today.Planning;

/// <summary>
/// Ranks candidates and builds the session plan. Pure: no clock, no I/O and no random source, so the same
/// context and candidates always give the same result.
/// </summary>
public static class PlanningEngine
{
    public const string HiddenDismissed = "dismissed";
    public const string HiddenSnoozed = "snoozed";
    public const string HiddenCompleted = "completed";
    public const string HiddenAvoidedKind = "avoided-kind";
    public const string HiddenTooRisky = "above-risk-limit";
    public const string HiddenOverBudget = "over-budget-after-reserve";

    public const string PlacedPinned = "pinned";
    public const string PlacedDeadline = "deadline";
    public const string PlacedScore = "score";

    public const string MethodExact = "exact";
    public const string MethodGreedy = "greedy";

    const int SlotMinutes = 5;
    const int ExactLimit = 24;
    const int MinimumSpread = 3;
    const double BehindGoldGoalWeightShare = 0.25;

    sealed record Scored(ActivityCandidate Candidate, string Eligibility, bool Stale, double? GoldRate, double ProgressRate)
    {
        public double Score { get; set; }

        public ScoreComponent[] Components { get; set; } = [];

        public string? SupersededBy { get; set; }

        public bool OnFrontier { get; set; }

        public long Spread => Candidate.Gold is { } gold ? gold.HighCopper - gold.LowCopper : 0;

        public int Slots => Math.Max(1, (int)Math.Ceiling(Candidate.Minutes / (double)SlotMinutes));

        public bool Plannable => Eligibility == Eligibilities.Eligible && SupersededBy is null;
    }

    public static PlanningResult Plan(IEnumerable<ActivityCandidate> candidates, PlanningContext context)
    {
        var rows = candidates.GroupBy(candidate => candidate.Key, StringComparer.Ordinal)
            .Select(group => group.First()).OrderBy(candidate => candidate.Key, StringComparer.Ordinal)
            .Select(candidate => (Candidate: candidate, Visibility: GetVisibility(candidate, context))).ToArray();
        var hidden = rows.Select(row => row.Visibility.Hidden).OfType<HiddenActivity>().ToArray();
        var hiddenKeys = hidden.Select(row => row.Key).ToHashSet(StringComparer.Ordinal);
        var scored = rows.Where(row => row.Visibility.IsRankable)
            .Select(row => Rate(WithBudgetPrerequisite(row.Candidate, context))).ToArray();
        Score(scored, context);
        var ordered = scored
            .OrderBy(entry => entry.Eligibility == Eligibilities.Eligible ? 0 : entry.Eligibility == Eligibilities.VerifyFirst ? 1 : 2)
            .ThenBy(entry => context.DemoteContentAffected && entry.Candidate.ContentAffects.Count > 0 ? 1 : 0) // Opt-in only: never changes a score, only the order inside a tier.
            .ThenByDescending(entry => entry.Score)
            .ThenBy(entry => entry.Spread)
            .ThenBy(entry => entry.Candidate.Minutes)
            .ThenBy(entry => entry.Candidate.Key, StringComparer.Ordinal)
            .ToArray();
        // Keep scores and rank positions stable; dismissed suggestions cannot make claims or enter the plan.
        var visible = ordered.Select((entry, index) => (Entry: entry, Rank: index + 1))
            .Where(row => !hiddenKeys.Contains(row.Entry.Candidate.Key)).ToArray();
        var visibleEntries = visible.Select(row => row.Entry).ToArray();
        ResolveClaims(visibleEntries);
        MarkFrontier(visibleEntries);
        var plan = Schedule(visibleEntries, context);
        var planned = plan.Steps.Select(step => step.Key).ToHashSet(StringComparer.Ordinal);
        var activities = visible.Select(row => ToRankedActivity(row.Entry, row.Rank, context, planned)).ToArray();
        return new(activities, plan, hidden);
    }

    static RankedActivity ToRankedActivity(Scored entry, int rank, PlanningContext context, HashSet<string> planned) =>
        new(
            rank, entry.Candidate.Key, entry.Candidate.Kind, entry.Candidate.Module, entry.Candidate.Title, entry.Candidate.ReasonCode,
            entry.Candidate.Why, entry.Candidate.OccurrenceKey, entry.Candidate.CharacterId, entry.Candidate.CharacterName, entry.Eligibility,
            entry.Candidate.Prerequisites, entry.Candidate.Gold, entry.Candidate.Gold is null ? entry.Candidate.GoldUnknownReason ?? AdviceNotes.ReturnUnknown() : null,
            entry.Candidate.CostCopper, entry.Candidate.Minutes, entry.Candidate.Risk, entry.Candidate.RiskReason, entry.Candidate.Confidence, entry.Stale,
            entry.Candidate.Deadline, Math.Round(entry.Score, 4), entry.Components, entry.OnFrontier, entry.SupersededBy,
            context.Marks.TryGetValue(entry.Candidate.Key, out var mark) && mark.IsBookmarked, planned.Contains(entry.Candidate.Key),
            entry.Candidate.Evidence, entry.Candidate.Assumptions, entry.Candidate.Link, entry.Candidate.ItemId, entry.Candidate.Quantity,
            entry.Candidate.HasPlayerText, entry.Candidate.ContentAffects)
        {
            WhyParts = entry.Candidate.WhyParts,
            MailCollection = entry.Candidate.MailCollection,
            InstanceCap = entry.Candidate.InstanceCap
        };

    static (bool IsRankable, HiddenActivity? Hidden) GetVisibility(ActivityCandidate candidate, PlanningContext context)
    {
        context.Marks.TryGetValue(candidate.Key, out var mark);
        var (reason, until) = HiddenReason(candidate, context, mark);
        var rankable = reason is null;
        if (mark is { IsDismissed: true, HasDismissalReason: true })
        {
            reason = HiddenDismissed;
            until = null;
        }

        return (rankable, reason is null ? null : new HiddenActivity(candidate.Key, candidate.Title, reason, until)
        {
            MailRecipientName = candidate.MailCollection is null ? null : candidate.CharacterName,
            CharacterId = candidate.CharacterId,
            ItemId = candidate.ItemId
        });
    }

    static (string? Reason, DateTimeOffset? Until) HiddenReason(ActivityCandidate candidate, PlanningContext context, ActivityMark? mark)
    {
        if (mark is not null)
        {
            if (mark is { IsDismissed: true, HasDismissalReason: false })
            {
                return (HiddenDismissed, null);
            }

            if (mark.SnoozedUntil is { } until && until > context.Now)
            {
                return (HiddenSnoozed, until);
            }

            if (mark.CompletedOccurrence is not null && mark.CompletedOccurrence == candidate.OccurrenceKey)
            {
                return (HiddenCompleted, null);
            }
        }

        if (context.AvoidedKinds.Contains(candidate.Kind))
        {
            return (HiddenAvoidedKind, null);
        }

        if (candidate.Risk > context.MaxRisk)
        {
            return (HiddenTooRisky, null);
        }

        // A purchase that would breach the reserve is not offered. An unknown balance is handled as a prerequisite instead.
        return candidate.CostCopper > 0 && context.LiquidCopper is { } liquid && candidate.CostCopper > liquid - context.ReserveCopper
            ? (HiddenOverBudget, null)
            : (null, null);
    }

    static ActivityCandidate WithBudgetPrerequisite(ActivityCandidate candidate, PlanningContext context) =>
        candidate.CostCopper > 0 && context.LiquidCopper is null
            ? candidate with
            {
                Prerequisites =
                [
                    .. candidate.Prerequisites,
                    new("Enough liquid gold after the reserve", PrerequisiteStates.Unknown, "Log in on your characters and export again so the currency of each one is observed.")
                ]
            }
            : candidate;

    static Scored Rate(ActivityCandidate candidate)
    {
        var stale = candidate.Evidence.Any(evidence => evidence.IsStale);
        double? goldRate = null;
        if (candidate.Gold is { } gold && candidate.Minutes > 0)
        {
            // Stale inputs count at the low end only; otherwise the confidence factor decides how far towards the middle.
            var adjusted = stale ? gold.LowCopper : gold.LowCopper + (AdvisorConfidence.Factor(candidate.Confidence) * (gold.MidCopper - gold.LowCopper));
            goldRate = adjusted * 60d / candidate.Minutes;
        }

        var progressRate = candidate.Minutes > 0 ? candidate.ProgressPoints * 60d / candidate.Minutes : 0;
        return new(candidate, Eligibilities.Of(candidate.Prerequisites), stale, goldRate, progressRate);
    }

    static void Score(Scored[] scored, PlanningContext context)
    {
        var rankable = scored.Where(entry => entry.Eligibility == Eligibilities.Eligible).ToArray();
        var gold = PercentileRanks([.. rankable.Where(entry => entry.GoldRate is not null).Select(entry => entry.GoldRate!.Value)]);
        var progress = PercentileRanks([.. rankable.Where(entry => entry.ProgressRate > 0).Select(entry => entry.ProgressRate)]);
        foreach (var entry in scored)
        {
            var goldNorm = entry.GoldRate is { } rate ? gold.Of(rate) : 0;
            var progressNorm = entry.ProgressRate > 0 ? progress.Of(entry.ProgressRate) : 0;
            var preference = context.PreferredKinds.Contains(entry.Candidate.Kind) ? 1d : 0d;
            entry.Components =
            [
                new("gold-per-hour", entry.GoldRate, goldNorm, context.Weights.GoldRate, goldNorm * context.Weights.GoldRate,
                    entry.GoldRate is null ? "ReturnUnknown" : gold.Note),
                new("progress-per-hour", entry.ProgressRate > 0 ? entry.ProgressRate : null, progressNorm, context.Weights.Progress, progressNorm * context.Weights.Progress,
                    entry.ProgressRate > 0 ? progress.Note : null),
                new("preference", null, preference, context.Weights.Preference, preference * context.Weights.Preference, null),
                new("risk", null, entry.Candidate.Risk, context.Weights.Risk, -entry.Candidate.Risk * context.Weights.Risk, null)
            ];
            if (GoldGoalBoost(entry, context, goldNorm) is { } boost)
            {
                entry.Components = [.. entry.Components, boost];
            }
            entry.Score = entry.Components.Sum(component => component.Contribution);
        }
    }

    static ScoreComponent? GoldGoalBoost(Scored entry, PlanningContext context, double goldNorm)
    {
        if (entry.Eligibility != Eligibilities.Eligible || entry.GoldRate is not > 0) return null;
        var weight = context.Weights.GoldRate * BehindGoldGoalWeightShare;
        if (weight <= 0) return null;

        var scopes = context.BehindGoldGoalScopes;
        return scopes.Contains(null) || scopes.Contains(entry.Candidate.CharacterId)
            ? new("gold-goal-behind", null, goldNorm, weight, goldNorm * weight, "Ledger pace is behind a gold goal deadline")
            : null;
    }

    sealed record Ranks(double[] Ascending, string? Note)
    {
        // Average rank of equal values, scaled to 0..1. Fewer than three values carry no information about spread.
        public double Of(double value)
        {
            if (Ascending.Length < MinimumSpread)
            {
                return 0.5;
            }

            var below = Ascending.Count(other => other < value);
            var equal = Ascending.Count(other => other == value);
            return Math.Clamp((below + ((equal - 1) / 2d)) / (Ascending.Length - 1), 0, 1);
        }
    }

    static Ranks PercentileRanks(double[] values) =>
        new([.. values.Order()], values.Length < MinimumSpread ? "InsufficientSpread" : null);

    static void ResolveClaims(Scored[] ordered)
    {
        var claimed = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in ordered.Where(entry => entry.Eligibility == Eligibilities.Eligible))
        {
            var taken = entry.Candidate.ClaimKeys.Where(claimed.ContainsKey).Order(StringComparer.Ordinal).FirstOrDefault();
            if (taken is not null)
            {
                entry.SupersededBy = claimed[taken];
                continue;
            }

            foreach (var claim in entry.Candidate.ClaimKeys)
            {
                claimed[claim] = entry.Candidate.Key;
            }
        }
    }

    static void MarkFrontier(Scored[] ordered)
    {
        var pool = ordered.Where(entry => entry.Plannable).ToArray();
        foreach (var entry in pool)
        {
            entry.OnFrontier = !pool.Any(other => !ReferenceEquals(other, entry) && Dominates(other, entry));
        }
    }

    static bool Dominates(Scored a, Scored b)
    {
        double[] left = [a.GoldRate ?? double.NegativeInfinity, a.ProgressRate, -a.Candidate.Risk, -a.Candidate.Minutes];
        double[] right = [b.GoldRate ?? double.NegativeInfinity, b.ProgressRate, -b.Candidate.Risk, -b.Candidate.Minutes];
        return left.Zip(right).All(pair => pair.First >= pair.Second) && left.Zip(right).Any(pair => pair.First > pair.Second);
    }

    static SessionPlan Schedule(Scored[] ordered, PlanningContext context)
    {
        var notes = new List<string>();
        var capacity = Math.Max(0, context.AvailableMinutes / SlotMinutes);
        var pool = ordered.Where(entry => entry.Plannable).ToArray();
        var chosen = new List<(Scored Entry, string Because)>();
        var used = 0;

        // The player's pins outrank the score, even past the time budget.
        foreach (var entry in pool.Where(entry => context.Marks.TryGetValue(entry.Candidate.Key, out var mark) && mark.IsBookmarked))
        {
            chosen.Add((entry, PlacedPinned));
            used += entry.Slots;
        }

        if (used > capacity)
        {
            notes.Add($"OverBudgetByPins: the bookmarked activities take {used * SlotMinutes} minutes, more than the {context.AvailableMinutes} minutes available.");
        }

        var horizon = context.Now.AddMinutes(context.AvailableMinutes);
        foreach (var entry in pool.Where(entry => entry.Candidate.Deadline is { } deadline && deadline <= horizon && chosen.All(pick => pick.Entry != entry)).OrderBy(entry => entry.Candidate.Deadline).ThenBy(entry => entry.Candidate.Key, StringComparer.Ordinal))
        {
            if (used + entry.Slots <= capacity)
            {
                chosen.Add((entry, PlacedDeadline));
                used += entry.Slots;
            }
            else
            {
                notes.Add($"MissedIfNotDone: {entry.Candidate.Title.Text} has a deadline inside this session but does not fit the time left.");
            }
        }

        var rest = pool.Where(entry => entry.Score > 0 && chosen.All(pick => pick.Entry != entry)).ToArray();
        var method = rest.Length <= ExactLimit ? MethodExact : MethodGreedy;
        var picked = method == MethodExact ? Knapsack(rest, capacity - used) : Greedy(rest, capacity - used);
        chosen.AddRange(picked.Select(entry => (entry, PlacedScore)));

        // Pins first, then deadlines, then by score; the budget is checked along that order. Proceeds of earlier
        // steps are not counted, because a listing or an estimate is not cash in hand.
        var sequence = chosen
            .OrderBy(pick => pick.Because == PlacedPinned ? 0 : pick.Because == PlacedDeadline ? 1 : 2)
            .ThenBy(pick => pick.Because == PlacedDeadline ? pick.Entry.Candidate.Deadline : null)
            .ThenByDescending(pick => pick.Entry.Score)
            .ThenBy(pick => pick.Entry.Candidate.Key, StringComparer.Ordinal)
            .ToArray();
        var kept = WithinReserve(sequence, context, notes);
        var inPlan = kept.Select(pick => pick.Entry).ToHashSet();
        var steps = new List<PlanStep>();
        var minute = 0;
        foreach (var (entry, because) in kept)
        {
            var fallback = pool.FirstOrDefault(other => !inPlan.Contains(other) && other.Slots <= entry.Slots && other.Score > 0 &&
                !other.Candidate.ClaimKeys.Intersect(entry.Candidate.ClaimKeys, StringComparer.Ordinal).Any());
            steps.Add(new(
                steps.Count + 1, minute, entry.Slots * SlotMinutes, entry.Candidate.Key, entry.Candidate.Title, entry.Candidate.Kind,
                entry.Candidate.CharacterName, entry.Candidate.Gold, because, fallback?.Candidate.Key, fallback?.Candidate.Title)
            {
                CharacterId = entry.Candidate.CharacterId,
                ItemId = entry.Candidate.ItemId
            });
            minute += entry.Slots * SlotMinutes;
        }

        var priced = kept.Select(pick => pick.Entry.Candidate.Gold).OfType<GoldRange>().ToArray();
        var verify = ordered
            .Where(entry => entry.Eligibility == Eligibilities.VerifyFirst)
            .SelectMany(entry => entry.Candidate.Prerequisites.Where(prerequisite => prerequisite.State == PrerequisiteStates.Unknown))
            .Select(prerequisite => prerequisite.Resolution ?? prerequisite.Label)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        return new(
            context.AvailableMinutes, minute, method, steps, verify,
            priced.Length == 0 ? null : priced.Sum(gold => gold.LowCopper),
            priced.Length == 0 ? null : priced.Sum(gold => gold.MidCopper),
            priced.Length == 0 ? null : priced.Sum(gold => gold.HighCopper),
            kept.Count - priced.Length, notes);
    }

    static List<(Scored Entry, string Because)> WithinReserve(IEnumerable<(Scored Entry, string Because)> sequence, PlanningContext context, List<string> notes)
    {
        var balance = context.LiquidCopper is { } liquid ? liquid - context.ReserveCopper : 0;
        var kept = new List<(Scored Entry, string Because)>();
        foreach (var pick in sequence)
        {
            if (pick.Entry.Candidate.CostCopper > 0 && pick.Entry.Candidate.CostCopper > balance)
            {
                notes.Add($"InsufficientBudget: {pick.Entry.Candidate.Title.Text} was left out because earlier steps use the gold above the reserve.");
                continue;
            }

            balance -= pick.Entry.Candidate.CostCopper;
            kept.Add(pick);
        }

        return kept;
    }

    // Exact 0/1 knapsack over five-minute slots. Items are taken in the given, already deterministic order and a
    // later item replaces an earlier choice only when it is strictly better, so ties resolve the same way every time.
    static List<Scored> Knapsack(Scored[] items, int capacity)
    {
        if (capacity <= 0 || items.Length == 0)
        {
            return [];
        }

        var best = new double[items.Length + 1, capacity + 1];
        for (var index = 1; index <= items.Length; index++)
        {
            var item = items[index - 1];
            for (var slots = 0; slots <= capacity; slots++)
            {
                best[index, slots] = best[index - 1, slots];
                if (item.Slots <= slots && best[index - 1, slots - item.Slots] + item.Score > best[index, slots])
                {
                    best[index, slots] = best[index - 1, slots - item.Slots] + item.Score;
                }
            }
        }

        var picked = new List<Scored>();
        var left = capacity;
        for (var index = items.Length; index >= 1; index--)
        {
            if (best[index, left] != best[index - 1, left])
            {
                picked.Add(items[index - 1]);
                left -= items[index - 1].Slots;
            }
        }

        return picked;
    }

    static List<Scored> Greedy(Scored[] items, int capacity)
    {
        var picked = new List<Scored>();
        foreach (var item in items.OrderByDescending(item => item.Score / item.Slots).ThenBy(item => item.Candidate.Key, StringComparer.Ordinal))
        {
            if (item.Slots <= capacity)
            {
                picked.Add(item);
                capacity -= item.Slots;
            }
        }

        return picked;
    }
}
