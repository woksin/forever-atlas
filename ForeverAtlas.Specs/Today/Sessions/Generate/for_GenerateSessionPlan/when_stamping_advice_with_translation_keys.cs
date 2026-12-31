using System.Security.Cryptography;
using System.Text.Json;
using ForeverAtlas.Today.Advice.Current;
using ForeverAtlas.Today.Planning;

namespace ForeverAtlas.Specs.Today.Sessions.Generate.for_GenerateSessionPlan;

public class when_stamping_advice_with_translation_keys : Specification
{
    TodayAdvice _advice = null!;
    string _stamp = null!;

    void Establish()
    {
        var now = DateTimeOffset.UnixEpoch;
        var sale = new ActivityCandidate("sale", ActivityKinds.Sell, "Market", new("advice.sale", "Sell wool", ["wool"]),
            "SELL_STACKS_POST", new("", "Stock is available. Proceeds are estimated.", []), "observed-stock", 5, AdvisorConfidence.Estimated)
        {
            Gold = new(0, 15000, 20000, new("advice.basis", "After fees.", [])),
            WhyParts = [new("sell.stock", "Stock is available.", []), new("sell.proceeds", "Proceeds are estimated.", [])]
        };
        var alternate = sale with
        {
            Key = "alternate",
            Prerequisites =
            [
                new(new("advice.stock", "Current stock", []), PrerequisiteStates.Unknown, new("advice.verify-stock", "Check stock for silk.", ["silk"])),
                new(new("advice.price", "Current prices", []), PrerequisiteStates.Unknown, null),
                new(new("advice.duplicate", "Check stock for silk.", []), PrerequisiteStates.Unknown, null)
            ]
        };
        var preferences = new AppliedPreferences(Objectives.LiquidGold, 5, 0, 1, [], [], 1, 0, 0, 0, false, false);
        var result = PlanningEngine.Plan([sale, alternate], new(now, 5, null, 0, Objectives.LiquidGold, new(1, 0, 0, 0), 1, [], [], new Dictionary<string, ActivityMark>()));
        var step = result.Plan.Steps.Single() with
        {
            FallbackKey = "alternate",
            FallbackTitle = new("advice.fallback", "Sell silk", ["silk"])
        };
        _advice = new(true, false, now, Objectives.ModelVersion,
            new("market", true, false, now, false, now, null, null, false, "catalog"),
            new(1, 0, null, 1, 0, 0, 0, 0, null, 1, 0, 0), preferences, null, [], result.Activities,
            result.Plan with { Steps = [step], Notes = [new("advice.plan", "Over budget.", ["60", "30"])] }, [], [], [], [], []);
    }

    void Because() => _stamp = _advice.InputStamp;

    [Fact]
    public void should_match_the_stamp_for_the_original_plain_string_payload()
    {
        var plan = _advice.Plan;
        var step = plan.Steps.Single();
        var gold = new { LowCopper = 0L, MidCopper = 15000L, HighCopper = 20000L, Basis = "After fees." };
        var original = new
        {
            _advice.ModelVersion, _advice.Preferences, _advice.Strip,
            Plan = new
            {
                plan.AvailableMinutes, plan.PlannedMinutes, plan.Method,
                Steps = new[]
                {
                    new
                    {
                        step.Order, step.StartMinute, step.Minutes, step.Key, Title = "Sell wool", step.Kind, step.CharacterName,
                        Gold = gold, step.PlacedBecause, step.FallbackKey, FallbackTitle = "Sell silk", step.CharacterId, step.ItemId
                    }
                },
                VerifyFirst = new[] { "Check stock for silk.", "Current prices" },
                plan.LowCopper, plan.MidCopper, plan.HighCopper, plan.StepsWithoutEstimate, Notes = new[] { "Over budget." }
            },
            _advice.Metrics,
            Actions = _advice.Activities.Select(activity => new { activity.Key, activity.OccurrenceKey, activity.Eligibility, Gold = gold, activity.Score, activity.IsBookmarked, activity.HasStaleInputs })
        };
        _stamp.ShouldEqual(Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(original))));
    }
}
