using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Content.Corrections;
using ForeverAtlas.Content.Corrections.Accepting;
using ForeverAtlas.Content.Fixture;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Content.Corrections.Accepting.for_AcceptKnowledgeCorrection;

public class when_replaying_a_rejection_before_the_current_proposal : Specification
{
    readonly CommandScenario<AcceptKnowledgeCorrection> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CorrectionId _correction = CorrectionId.New();

    void Establish()
    {
        var proposal = new KnowledgeCorrectionProposed(
            _workspace, ContentFixture.HerbA, FixtureCatalogValues.NameField, "Updated fixture herb",
            [new(CorrectionEvidenceKind.PersonalObservation, "Observed a different catalog name.")], "proposer");
        _scenario.Given.ForEventSource(_correction).Events(
            proposal with { WorkspaceId = WorkspaceId.New() },
            new KnowledgeCorrectionAccepted("previous reviewer", CorrectionAcceptanceReason.ConfirmedInGame),
            new WorkspaceItemRemoved(),
            new KnowledgeCorrectionRejected("earlier reviewer", CorrectionRejectionReason.InsufficientEvidence),
            proposal);
    }

    Task Because() => _scenario.Execute(new(_workspace, _correction, new("reviewer"), CorrectionAcceptanceReason.ConfirmedInGame));

    [Fact]
    public Task should_append_the_acceptance_to_the_correction() => _scenario.ShouldHaveAppendedEvent<AcceptKnowledgeCorrection, KnowledgeCorrectionAccepted>(
        _correction, fact => fact.Reviewer == "reviewer" && fact.Reason == CorrectionAcceptanceReason.ConfirmedInGame);

    async Task Destroy() => await _scenario.DisposeAsync();
}
