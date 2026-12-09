using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Opportunities.Candidates;
using ForeverAtlas.Market.Opportunities.Crafting;
using ForeverAtlas.Market.Opportunities.Fixture;
using ForeverAtlas.Market.Opportunities.History;
using ForeverAtlas.Market.Opportunities.Personal;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Opportunities.Ranking;

/// <summary>Server-owned inputs for the local, single-user workspace query.</summary>
public sealed class PersonalOpportunityReader
{
    const int MaxItems = 12;
    const int MaxCharacters = 3;
    readonly GenericOpportunities _generic;
    readonly PersonalEvaluation _evaluation;
    readonly IReadModels _models;
    readonly IItemPriceLookup _prices;
    readonly TimeProvider _clock;

    internal PersonalOpportunityReader(GenericOpportunities generic, PersonalEvaluation evaluation,
        IReadModels models, IItemPriceLookup prices, TimeProvider clock)
    {
        _generic = generic;
        _evaluation = evaluation;
        _models = models;
        _prices = prices;
        _clock = clock;
    }

    internal async Task<PersonalOpportunityPage> Find(WorkspaceId workspace, MarketKey market, HttpContext? http, CancellationToken cancellationToken)
    {
        if (http is null || !LocalRequest.IsDirectLoopback(http) || !LocalRequest.IsSameOrigin(http.Request, requireOrigin: false))
            return Empty("LocalOnly");
        if (workspace is null || workspace == WorkspaceId.NotSet || market?.Value is not { Length: > 0 and <= 120 })
            return Empty(nameof(OpportunityReason.InvalidInputs));
        if (await _models.GetInstanceById<WorkspaceContents>(workspace.Value) is not { IsDeleted: false } contents)
            return Empty("WorkspaceUnavailable");

        var generic = await _generic.Find(workspace, market, 0, null, null, null, null, http, cancellationToken);
        if (generic.Reason is { } reason) return Empty(reason);
        var items = generic.Rows.GroupBy(row => row.ItemId).Select(group => group
            .OrderByDescending(row => row.Acquisition?.PrefixTiers is not null).ThenBy(row => row.Id, StringComparer.Ordinal).First()).ToArray();
        if (items.Length == 0) return Empty(null);

        var player = contents.IsDemo ? null : await LoadPlayer(workspace, market);
        var policy = player is null ? null : await PersonalPolicy.Read(player, _models);
        var rows = await Evaluate(items.Where(item => item.IsFixture == contents.IsDemo).Take(MaxItems), player, policy, cancellationToken);

        // Keep account data out of results if the workspace was removed during evaluation.
        if (await _models.GetInstanceById<WorkspaceContents>(workspace.Value) is not { IsDeleted: false } latest || latest.IsDemo != contents.IsDemo)
            return Empty("WorkspaceUnavailable");
        var now = _clock.GetUtcNow();
        if (rows.Any(row => !row.Candidate.IsFixture && row.Candidate.Evidence.ValidUntil <= now))
            return Empty(nameof(OpportunityReason.ExpiredEvidence));

        var truncated = generic.HasMore || items.Length > MaxItems || (player?.Characters.Count ?? 0) > MaxCharacters;
        return Allocate(rows, player, policy, truncated);
    }

    async Task<PlayerContext?> LoadPlayer(WorkspaceId workspace, MarketKey market)
    {
        var context = await PlayerContext.Load(workspace, market, _models, _prices, _clock);
        return context.TryGetValue(out var loaded) && !loaded.IsDemo ? loaded : null;
    }

    async Task<List<EvaluatedOpportunity>> Evaluate(IEnumerable<OpportunityCandidate> items, PlayerContext? player, PersonalPolicy? policy,
        CancellationToken cancellationToken)
    {
        var rows = new List<EvaluatedOpportunity>();
        foreach (var item in items)
        {
            cancellationToken.ThrowIfCancellationRequested();
            rows.AddRange(await _evaluation.Compare(item, player, policy, MaxCharacters, cancellationToken));
        }
        return rows;
    }

    static PersonalOpportunityPage Allocate(List<EvaluatedOpportunity> rows, PlayerContext? player, PersonalPolicy? policy, bool truncated)
    {
        var byId = rows.ToDictionary(row => row.Offer.Id, StringComparer.Ordinal);
        // Every evaluated position sees the same workspace protection policy. Preserve unknown protection floors.
        var assessment = rows.Select(row => row.Assessment).FirstOrDefault(value => value is not null);
        var spendable = assessment?.AvailableMarketGoldCopper;
        var lossCap = assessment?.LossCapCopper;
        var selection = PortfolioSelection.Select([.. rows.Select(row => row.Offer)], spendable, lossCap,
            (character, itemId) => player?.StockFor(character, itemId).FreeUnits,
            (offer, pending) => player is not null && policy is not null && byId[offer.Id].Personal is { } candidate &&
                PersonalEvaluation.Assess(player, candidate, pending, policy).Ranking == OpportunityStatus.Available);
        return new(null, EvaluatedOpportunity.Copper(spendable), truncated,
            [.. selection.Select(decision => byId[decision.Offer.Id].ToRow(decision, player))]);
    }

    static PersonalOpportunityPage Empty(string? reason) => new(reason, null, false, []);
}

internal static class RankingServices
{
    internal static IServiceCollection AddPersonalOpportunityRanking(this IServiceCollection services) => services.AddTransient(provider =>
    {
        var history = provider.GetRequiredService<IBookHistory>();
        var models = provider.GetRequiredService<IReadModels>();
        var clock = provider.GetRequiredService<TimeProvider>();
        var prices = provider.GetRequiredService<IItemPriceLookup>();
        var craft = new CraftAlternative(history, models, clock, [prices], provider.GetRequiredService<MarketAnalyticsStore>());
        var evaluation = new PersonalEvaluation(history, provider.GetRequiredService<OpportunityFixtureSource>(), craft);
        return new PersonalOpportunityReader(provider.GetRequiredService<GenericOpportunities>(), evaluation, models, prices, clock);
    });
}
