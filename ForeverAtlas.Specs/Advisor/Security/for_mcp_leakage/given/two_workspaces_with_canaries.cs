using System.Collections.Immutable;
using System.Reflection;
using System.Reactive;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Cratis.Arc.Commands;
using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.ReadModels;
using Cratis.Chronicle.Testing;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Advisor.Mcp.Loopback;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Farming.Places.Listing;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Opportunities.Candidates;
using ForeverAtlas.Market.Opportunities.Fixture;
using ForeverAtlas.Market.Opportunities.History;
using ForeverAtlas.Specs.Advisor.Security.for_advisor_gateway.given;
using ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations.given;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute.Extensions;

namespace ForeverAtlas.Specs.Advisor.Security.for_mcp_leakage.given;

public abstract class two_workspaces_with_canaries : two_workspaces
{
    readonly Guid _foreignImport = Guid.NewGuid();
    readonly Guid _foreignGoal = Guid.NewGuid();
    readonly Guid _foreignNote = Guid.NewGuid();
    internal const string Canary = an_advisor.ForeignCanary;
    internal const string Injection = an_advisor.Injection;
    private protected ICommandPipeline Commands { get; } = Substitute.For<ICommandPipeline>();
    private protected AdvisorRoster Db { get; private set; } = null!;

    void Establish()
    {
        var fallback = typeof(two_workspaces_with_canaries).GetMethod(nameof(EmptyIfNotSeeded), BindingFlags.NonPublic | BindingFlags.Instance)!;
        foreach (var readModel in typeof(LocalMcpTools).Assembly.GetTypes().Where(type => type.IsClass && !type.ContainsGenericParameters &&
                     type.GetCustomAttribute<ReadModelAttribute>() is not null)) fallback.MakeGenericMethod(readModel).Invoke(this, null);
        Db = AdvisorRoster.With([
            new(_ownCharacter, _granted, Injection, null, null, 42, null, GameRegion.Unknown, GameRuleset.Unknown, _observedAt, false),
            new(_foreignCharacter, _foreign, Canary, Canary, Canary, 60, Canary, GameRegion.Unknown, GameRuleset.Unknown, _observedAt, false)
        ], [new(new(_foreignImport), _foreign, new(Canary), new(Canary), new(Canary), 1, _observedAt, _observedAt, 5, false)]);
        Rows(new GoldGoalBook(_granted, [new(new(_ownGoal), "Own race goal", 500, _ownCharacter, null, 7, null, _observedAt)], false),
            new GoldGoalBook(_foreign, [new(new(_foreignGoal), Canary, 900, _foreignCharacter, null, 7, null, _observedAt)], false));
        Rows(new PlaceNoteBook(_foreign, [new(new(_foreignNote), new(new(Canary), null, null, new(Canary), null), _observedAt)]));
    }

    void EmptyIfNotSeeded<T>() where T : class => Models.ReturnsForAll<ISubject<IEnumerable<T>>>(
        Subject.Create<IEnumerable<T>>(Observer.Create<IEnumerable<T>>(_ => { }), Observable.Return<IEnumerable<T>>([])));

    private protected void Register(IServiceCollection services)
    {
        var log = Substitute.For<IEventLog>();
        log.GetPage(Arg.Any<EventSequencePageRequest>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult(new EventSequencePage(ImmutableList<AppendedEvent>.Empty, null)));
        services.AddSingleton(log).AddSingleton(Defaults.Instance.EventTypes).AddSingleton(Commands)
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton<MarketAnalyticsStore>().AddSingleton<CandidateStore>().AddSingleton<OpportunityFixtureSource>()
            .AddSingleton(Substitute.For<IBookHistory>());
    }

    protected void AssertNoForeignData(string content)
    {
        Assert.DoesNotContain(Canary, content, StringComparison.OrdinalIgnoreCase);
        foreach (var id in new[] { _foreign.Value, _foreignCharacter.Value, _foreignGoal, _foreignImport, _foreignNote })
        {
            Assert.DoesNotContain(id.ToString("D"), content, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(id.ToString("N"), content, StringComparison.OrdinalIgnoreCase);
        }
    }

    void Destroy() => Db.Dispose();
}
