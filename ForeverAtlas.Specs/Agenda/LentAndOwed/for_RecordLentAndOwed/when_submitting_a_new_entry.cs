using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Agenda.LentAndOwed;
using ForeverAtlas.Agenda.LentAndOwed.Listing;
using ForeverAtlas.Agenda.LentAndOwed.Recording;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Agenda.LentAndOwed.for_RecordLentAndOwed;

public class when_submitting_a_new_entry
{
    readonly WorkspaceId _workspace = WorkspaceId.New();
    static readonly LentAndOwedTerms Gold = new(LoanDirection.Lent, new("  Quill  "), LoanKind.Gold,
        new(300), null, null, null, null, new("2030-05-07"), new("  For repairs  "));

    [Theory]
    [InlineData(LoanKind.Gold, false)]
    [InlineData(LoanKind.Item, false)]
    [InlineData(LoanKind.Item, true)]
    [InlineData(LoanKind.Favour, false)]
    public async Task should_record_complete_normalized_terms(LoanKind kind, bool namedItem)
    {
        await using var scenario = Scenario();
        scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Home"), false));
        var terms = kind switch
        {
            LoanKind.Item => Gold with { Kind = kind, Copper = null, ItemId = namedItem ? null : new(123), ItemName = namedItem ? new("Thread") : null, Quantity = 2 },
            LoanKind.Favour => Gold with { Kind = kind, Copper = null, Favour = new("Craft a bag") },
            _ => Gold
        };

        var result = await scenario.Execute(new(_workspace, terms), TestContext.Current.CancellationToken);

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEvent<RecordLentAndOwed, LentAndOwedRecorded>(_workspace, recorded =>
            recorded.WorkspaceId == _workspace && recorded.EntryId.Value != Guid.Empty &&
            recorded.Terms == (terms with { Counterparty = new("Quill"), Note = new("For repairs") }));
    }

    [Theory]
    [InlineData("unknown direction")]
    [InlineData("long name")]
    [InlineData("wrong payload")]
    [InlineData("nonpositive copper")]
    [InlineData("bad date")]
    [InlineData("long note")]
    public async Task should_refuse_invalid_terms(string invalid)
    {
        await using var scenario = Scenario();
        scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Home"), false));
        var terms = invalid switch
        {
            "unknown direction" => Gold with { Direction = (LoanDirection)99 },
            "long name" => Gold with { Counterparty = new(new string('x', 97)) },
            "wrong payload" => Gold with { ItemId = new(123) },
            "nonpositive copper" => Gold with { Copper = new(0) },
            "bad date" => Gold with { ReturnBy = new("2030-02-29") },
            _ => Gold with { Note = new(new string('x', 1001)) }
        };

        var result = await scenario.Execute(new(_workspace, terms), TestContext.Current.CancellationToken);

        result.ValidationResults.ShouldContain(rule => rule.Reason == ValidationResultReason.Rule &&
            rule.Members.Contains(nameof(RecordLentAndOwed.Terms), StringComparer.OrdinalIgnoreCase));
        await scenario.ShouldNotHaveAppendedEvents();
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("deleted")]
    [InlineData("demo")]
    public async Task should_refuse_an_inactive_workspace(string state)
    {
        await using var scenario = Scenario();
        if (state == "deleted") scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Gone"), false), new WorkspaceDeleted());
        if (state == "demo") scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Demo"), true));

        var result = await scenario.Execute(new(_workspace, Gold), TestContext.Current.CancellationToken);

        result.ValidationResults.ShouldContain(rule => rule.Reason == ValidationResultReason.Rule &&
            rule.Members.Contains(nameof(RecordLentAndOwed.WorkspaceId), StringComparer.OrdinalIgnoreCase));
        await scenario.ShouldNotHaveAppendedEvents();
    }

    [Fact]
    public void should_refuse_an_entry_when_the_book_is_full()
    {
        var active = new WorkspaceContents(_workspace, false, [], []);
        var now = TimeProvider.System.GetUtcNow();
        var rows = Enumerable.Range(0, 300).Select(_ => new LentAndOwedEntry(new(Guid.NewGuid()), Gold, now)).ToArray();
        var command = new RecordLentAndOwed(_workspace, Gold);

        var result = command.Handle(active, new(_workspace, rows), TimeProvider.System);

        (result.TryGetError(out var error) && error.Members.Contains(nameof(command.WorkspaceId), StringComparer.OrdinalIgnoreCase)).ShouldBeTrue();
    }

    static CommandScenario<RecordLentAndOwed> Scenario()
    {
        var scenario = new CommandScenario<RecordLentAndOwed>();
        scenario.Services.AddSingleton(TimeProvider.System);
        return scenario;
    }
}
