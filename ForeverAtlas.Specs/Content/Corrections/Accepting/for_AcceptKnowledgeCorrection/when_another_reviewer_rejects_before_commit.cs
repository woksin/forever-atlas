using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Content.Corrections;
using ForeverAtlas.Content.Corrections.Accepting;
using ForeverAtlas.Content.Fixture;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Content.Corrections.Accepting.for_AcceptKnowledgeCorrection;

public class when_another_reviewer_rejects_before_commit : Specification
{
    readonly CommandScenario<AcceptKnowledgeCorrection> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CorrectionId _correction = CorrectionId.New();
    CommandResult _result = null!;

    void Establish()
    {
        _scenario.Given.ForEventSource(_correction).Events(new KnowledgeCorrectionProposed(
            _workspace, ContentFixture.HerbA, FixtureCatalogValues.NameField, "Updated fixture herb",
            [new(CorrectionEvidenceKind.PersonalObservation, "Observed a different catalog name.")], "proposer"));
        _scenario.AppendConcurrently(_correction, new KnowledgeCorrectionRejected("first reviewer", CorrectionRejectionReason.InsufficientEvidence));
    }

    async Task Because() => _result = await _scenario.Execute(new(
        _workspace, _correction, new("second reviewer"), CorrectionAcceptanceReason.ConfirmedInGame));

    [Fact]
    public void should_refuse_the_changed_correction() => _result.ValidationResults.ShouldContain(rule =>
        rule.Reason == ValidationResultReason.ConcurrencyViolation && rule.ReasonDetail == "ReadChanged");

    [Fact]
    public Task should_not_append_the_acceptance() => _scenario.ShouldNotHaveAppendedEvents();

    async Task Destroy() => await _scenario.DisposeAsync();
}
