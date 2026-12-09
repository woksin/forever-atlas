using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Lockouts.Matrix;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Professions.Cooldowns.Idle;
using ForeverAtlas.Today.ActivityYield;

namespace ForeverAtlas.Advisor.Tools.WorkspaceReads;

internal sealed partial class WorkspaceReads
{
    public async Task<LockoutMatrixObservations> LockoutMatrix(WorkspaceToolScope scope, int page, CancellationToken token)
    {
        var matrix = await First(WeeklyLockoutMatrix.WeeklyLockoutsInWorkspace(scope.WorkspaceId, _models, _clock), token);
        var asOf = _clock.GetUtcNow();
        var provenance = new Provenance("Forever Atlas weekly lockout matrix", asOf);
        var rows = matrix.Instances.SelectMany(instance => LockoutCells(instance, asOf));
        return new(Observations(matrix.Characters.Select(row => LockoutCharacter(row, asOf)), page, provenance),
            Observations(rows, page, provenance),
            Observations(matrix.AccountEntries.Select(row => LockoutAccount(scope, row, asOf)), page, provenance));
    }

    static ScreenObservation LockoutCharacter(MatrixCharacter row, DateTimeOffset asOf) => new($"character:{row.Id.Value}", "character",
        Knowledge.Known, new { CharacterId = row.Id.Value, Name = Clip(row.Name.Value), Roles = row.Roles.Select(role => role.ToString()).ToArray(), row.IsDemo },
        [SourceAge(RosterSource, asOf, row.LastObservedAt)]);

    static IEnumerable<ScreenObservation> LockoutCells(MatrixInstance instance, DateTimeOffset asOf) =>
        instance.Cells.Select(cell => new ScreenObservation($"lockout:{instance.EvidenceId}:{cell.CharacterId.Value}", "lockout",
            cell.State == MatrixLockoutState.Unknown ? Knowledge.Unknown : cell.Evidence == MatrixLockoutEvidence.Observed ? Knowledge.Known : Inferred,
            new { InstanceId = instance.EvidenceId, Instance = Clip(instance.Name), Kind = instance.Kind.ToString(), instance.DifficultyId,
                Difficulty = ClipText(instance.Difficulty), CharacterId = cell.CharacterId.Value, State = cell.State.ToString(),
                Evidence = cell.Evidence.ToString(), cell.ResetsAt },
            [SourceAge(cell.Source?.Value ?? $"Lockout evidence ({cell.Evidence})", asOf, cell.EvidenceAt)]));

    static ScreenObservation LockoutAccount(WorkspaceToolScope scope, MatrixAccountEntries row, DateTimeOffset asOf)
    {
        var key = ObservationIdentifier.For("matrix-account", scope.WorkspaceId, row.AccountAlias.Value, row.Source.Value);
        return new($"instance-entries:{key}", "accountEntries", row.ObservedAt is null ? Knowledge.Unknown : Knowledge.Known,
            new { AccountSuffix = Clip(row.AccountAlias.Value[^Math.Min(row.AccountAlias.Value.Length, 8)..]), row.ObservedInLastHour, CapEstimate = row.Estimate },
            [SourceAge(row.Source.Value, asOf, row.ObservedAt)]);
    }

    public async Task<IdleCooldownObservations> IdleCooldowns(WorkspaceToolScope scope, int page, CancellationToken token)
    {
        var overview = await IdleCooldownOverview.WorkspaceEvidence(scope.WorkspaceId, _models, _clock, _vendorPrices).WaitAsync(token);
        var asOf = _clock.GetUtcNow();
        return new(overview.CharactersWithoutKnownTimers,
            Observations(overview.Rows.Select(row => Cooldown(row, asOf)), page, new("Forever Atlas idle profession cooldowns", asOf)));
    }

    static ScreenObservation Cooldown(IdleCooldownRow row, DateTimeOffset asOf)
    {
        var value = row.ValuePerCraft;
        return new($"timer:{row.TimerId.Value}", "idleCooldown", row.IsInferredReady ? Inferred : Knowledge.Known,
            new { CharacterId = row.CharacterId.Value, Character = Clip(row.CharacterName), Label = Clip(row.Label), row.ReadySince,
                row.IsInferredReady, OutputItemId = row.Output?.ItemId,
                MinimumOutput = row.Output?.Minimum, MaximumOutput = row.Output?.Maximum,
                VendorValuePerCraft = value is null ? null : new { value.MinimumCopper, value.MaximumCopper } },
            [SourceAge("Observed profession cooldown", asOf, row.RecordedAt), SourceAge("Matched observed recipe", asOf, row.Output?.ObservedAt),
                SourceAge(value?.Source ?? "Workspace vendor floor", asOf, value?.ObservedAt)]);
    }

    public async Task<ActivityYieldObservations> ActivityYield(WorkspaceToolScope scope, int days, int page, CancellationToken token)
    {
        var comparison = await First(ActivityYieldComparison.ActivityYieldForWorkspace(scope.WorkspaceId, days, _models, _clock), token);
        return new(comparison.PeriodDays, comparison.MinimumSamples,
            Observations(comparison.Activities.Select(row => Yield(row, comparison.AsOf)), page,
                new("Forever Atlas observed activity yield", comparison.AsOf, comparison.IsDemo)));
    }

    static ScreenObservation Yield(ActivityYieldRow row, DateTimeOffset asOf) => new($"activity-yield:{row.Activity}", "activityYield",
        row.LowCopperPerHour.HasValue ? Knowledge.Known : Knowledge.Unknown,
        new { Activity = row.Activity.ToString(), row.FinishedSessions, row.RatedSessions, row.LowCopperPerHour, row.HighCopperPerHour },
        row.Activity == YieldActivity.Farming
            ? [SourceAge("Finished farming sessions", asOf, row.OldestFinishedAt, row.NewestFinishedAt),
                SourceAge("Counted cash linked to rated sessions", asOf, row.OldestCashAt, row.NewestCashAt)]
            : [SourceAge("Linked measured session evidence (unavailable)", asOf, (DateTimeOffset?)null)]);
}

internal sealed record ScreenObservation(string Id, string Kind, string Knowledge, object UntrustedDetails, FigureSource[] UntrustedSources);
internal sealed record GoldDistributionObservations(ObservationPage<ScreenObservation> Balances, ObservationPage<ScreenObservation> GoalNeeds,
    ObservationPage<ScreenObservation> TransferSuggestions);
internal sealed record LockoutMatrixObservations(ObservationPage<ScreenObservation> Characters, ObservationPage<ScreenObservation> Lockouts,
    ObservationPage<ScreenObservation> AccountEntries);
internal sealed record IdleCooldownObservations(int CharactersWithoutKnownTimers, ObservationPage<ScreenObservation> Cooldowns);
internal sealed record ActivityYieldObservations(int PeriodDays, int MinimumSamples, ObservationPage<ScreenObservation> Activities);
