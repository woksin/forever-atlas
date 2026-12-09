using ForeverAtlas.Goals.Gold.Distribution;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Overview;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.Restock;
using ForeverAtlas.Inventory.Restock.Shortfall;
using ForeverAtlas.Progression.Leveling.Eta;
using ForeverAtlas.Progression.Leveling.Queue;

namespace ForeverAtlas.Advisor.Tools.WorkspaceReads;

internal sealed partial class WorkspaceReads
{
    public async Task<GoldDistributionObservations> GoldDistribution(WorkspaceToolScope scope, int page, CancellationToken token)
    {
        var distribution = (await First(GoldDistributionOverview.GoldDistributionInWorkspace(scope.WorkspaceId, _models), token)).Single();
        var asOf = _clock.GetUtcNow();
        var provenance = new Provenance("Forever Atlas alt gold distribution", asOf);
        var byId = distribution.Characters.ToDictionary(row => row.Id);
        return new(Observations(distribution.Characters.Select(row => GoldBalance(row, asOf)), page, provenance),
            Observations(distribution.Characters.SelectMany(row => row.GoalNeeds.Select(goal => GoldNeed(row, goal, asOf))), page, provenance),
            Observations(distribution.Suggestions.Select(row => GoldTransfer(row, byId[row.From], byId[row.To], asOf)), page, provenance));
    }

    static ScreenObservation GoldBalance(CharacterGoldDistribution row, DateTimeOffset asOf) => new($"character:{row.Id.Value}", "balance",
        Knowledge.Of(row.Completeness, row.ObservedAt, asOf),
        new { CharacterId = row.Id.Value, Name = Clip(row.Name.Value), row.IsDemo, row.HasKnownRealm, Completeness = row.Completeness.ToString(),
            row.ObservedCopper, row.ReserveCopper, row.DifferenceCopper },
        [SourceAge("Observed character gold", asOf, row.ObservedAt), SourceAge("Stated character reserve (undated)", asOf, (DateTimeOffset?)null)]);

    static ScreenObservation GoldNeed(CharacterGoldDistribution row, DistributionGoalNeed goal, DateTimeOffset asOf) =>
        new($"gold-goal:{goal.Id.Value}", "goalNeed", goal.RemainingCopper.HasValue ? Knowledge.Of(row.Completeness, row.ObservedAt, asOf) : Knowledge.Unknown,
            new { CharacterId = row.Id.Value, GoalId = goal.Id.Value, Goal = Clip(goal.Name), row.IsDemo, goal.TargetCopper, goal.RemainingCopper },
            [SourceAge("Stated gold goal", asOf, goal.SetAt), SourceAge("Observed character gold", asOf, row.ObservedAt)]);

    static ScreenObservation GoldTransfer(SuggestedGoldTransfer transfer, CharacterGoldDistribution donor, CharacterGoldDistribution recipient, DateTimeOffset asOf) =>
        new($"transfer:{transfer.From.Value}:{transfer.To.Value}", "manualTransferSuggestion", Inferred,
            new { From = transfer.From.Value, To = transfer.To.Value, transfer.Copper, donor.IsDemo },
            [SourceAge("Donor observed gold", asOf, donor.ObservedAt), SourceAge("Recipient observed gold", asOf, recipient.ObservedAt),
                SourceAge("Stated donor and recipient reserves (undated)", asOf, (DateTimeOffset?)null)]);

    public async Task<ObservationPage<ScreenObservation>> GoalTreeGaps(WorkspaceToolScope scope, int page, CancellationToken token)
    {
        var tree = (await First(GoalTreeOverview.GoalTreeInWorkspace(scope.WorkspaceId, _models, _clock), token)).Single();
        var rows = tree.Goals.Where(goal => goal.State is GoalState.Unknown or GoalState.Open)
            .OrderBy(goal => goal.GoalId.Value).Select(goal => GoalGap(goal, tree.EvaluatedAt));
        return Observations(rows, page, new("Forever Atlas account goal gaps", tree.EvaluatedAt, tree.ContainsDemoData));
    }

    static ScreenObservation GoalGap(AccountGoalProgress goal, DateTimeOffset asOf) => new($"account-goal:{goal.GoalId.Value}", "goalGap",
        goal.State == GoalState.Unknown ? Knowledge.Unknown : Inferred,
        new { GoalId = goal.GoalId.Value, ParentId = goal.ParentId?.Value, Goal = Clip(goal.Name), State = goal.State.ToString(),
            Measure = goal.Target.Measure.ToString(), Subject = ClipText(goal.SubjectName), goal.Observed, goal.Required, goal.Shortfall, goal.IsLowerBound, goal.SubjectMissing,
            goal.UnknownOwners, goal.IsOpenLeaf, goal.OpenChildren, goal.Deadline, goal.IsOverdue,
            WaitingOn = goal.WaitingOn.Take(GoalTree.MaximumDependencies).Select(id => id.Value).ToArray(),
            NextSteps = goal.NextSteps.Take(MaximumGoalSteps).Select(step => new
            {
                Kind = step.Kind.ToString(), Name = ClipText(step.Name), CharacterId = step.CharacterId?.Value, step.ItemId, step.Amount
            }).ToArray() },
        [SourceAge("Goal definition", asOf, goal.LastEditedAt ?? goal.DefinedAt), SourceAge("Oldest goal progress observation", asOf, goal.OldestObservedAt)]);

    public async Task<ObservationPage<ScreenObservation>> LevelingQueue(WorkspaceToolScope scope, int page, CancellationToken token)
    {
        var queue = await First(LevelingQueueEntry.LevelingQueueInWorkspace(scope.WorkspaceId, _models), token);
        var asOf = _clock.GetUtcNow();
        return Observations(queue.Select((row, index) => QueueEntry(row, index + 1, asOf)), page, new("Forever Atlas alt leveling queue", asOf));
    }

    static ScreenObservation QueueEntry(LevelingQueueEntry row, int position, DateTimeOffset asOf) => new($"leveling-eta:{row.CharacterId.Value}", "levelingQueue",
        row.LevelObservedAt is null || row.Eta.Level is null ? Knowledge.Unknown : Knowledge.Known,
        new { CharacterId = row.CharacterId.Value, Name = Clip(row.Name.Value), Position = position, row.Eta.IsDemo,
            row.Eta.Level, row.TargetLevel, row.TotalPlayedSeconds, PlayedEstimate = PaceRange(row.PlayedEstimate), CalendarEstimate = PaceRange(row.CalendarEstimate) },
        [SourceAge("Character level", asOf, row.LevelObservedAt), SourceAge("Last /played observation", asOf, row.PlayedObservedAt),
            SourceAge("Completed-level played time samples", asOf, row.Eta.PlayedTime.OldestSampleAt, row.Eta.PlayedTime.NewestSampleAt),
            SourceAge("Completed-level calendar time samples", asOf, row.Eta.CalendarTime.OldestSampleAt, row.Eta.CalendarTime.NewestSampleAt)]);

    static object? PaceRange(LevelPace? pace) => pace is null ? null : new { pace.MinimumSeconds, pace.MedianSeconds, pace.MaximumSeconds, pace.SampleCount };

    public async Task<ObservationPage<ScreenObservation>> RestockGaps(WorkspaceToolScope scope, int page, CancellationToken token)
    {
        var overview = (await First(RestockOverview.RestockInWorkspace(scope.WorkspaceId, _models, _clock), token)).Single();
        var asOf = _clock.GetUtcNow();
        var rows = overview.Characters.OrderBy(row => row.CharacterId.Value).SelectMany(row => row.Lines
            .Where(line => line.State != RestockState.Met).OrderBy(line => line.ItemId).Select(line => RestockGap(scope, row, line, asOf)));
        return Observations(rows, page, new("Forever Atlas effective restock targets", asOf));
    }

    static ScreenObservation RestockGap(WorkspaceToolScope scope, RestockCharacter row, RestockLine line, DateTimeOffset asOf)
    {
        var target = RestockProfileId.For(scope.WorkspaceId, row.CharacterId).Value;
        return new($"restock:{target}:{line.ItemId}", "restockGap",
            line.State == RestockState.Unknown ? Knowledge.Unknown : row.IsStale ? Knowledge.Stale : Knowledge.Known,
            new { CharacterId = row.CharacterId.Value, Name = Clip(row.CharacterName), row.IsDemo, line.ItemId, Item = Clip(line.ItemName),
                Note = ClipText(line.Note), line.TargetQuantity, line.BagQuantity, line.BankQuantity, line.ObservedQuantity, line.Shortfall, line.State,
                BagKnowledge = row.Bags.Knowledge, BankKnowledge = row.Bank.Knowledge, row.IsStale,
                TargetSourceId = line.TargetEvidence?.Id, TargetIsInherited = line.TargetEvidence?.IsTemplate,
                row.NextRaidId, row.NextRaidAt, NextRaid = ClipText(row.NextRaidName), line.Consumption },
            [SourceAge(line.TargetEvidence?.IsTemplate == true ? "Matching restock template" : "Personal restock profile",
                    asOf, line.TargetEvidence?.SavedAt),
                SourceAge("Upcoming raid schedule", asOf, row.NextRaidScheduledAt), SourceAge("Observed bags", asOf, row.Bags.ObservedAt), SourceAge("Observed bank", asOf, row.Bank.ObservedAt),
                SourceAge("Retained depletion sample window", asOf, line.Consumption?.OldestSampleAt, line.Consumption?.NewestSampleAt)]);
    }
}
