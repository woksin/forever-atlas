using ForeverAtlas.Advisor.Tools.WorkspaceReads;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations;

public class when_reading_mail_routing_plan : given.two_workspaces
{
    ObservationPage<MailPlanObservation> _result = null!;

    async Task Because() => _result = await Call(tools => tools.MailPlan(default));

    [Fact]
    public void should_only_report_the_granted_rule() => _result.UntrustedObservations.Single().ProblemRuleId.ShouldEqual(_ownRule);
    [Fact]
    public void should_not_route_to_a_foreign_character_named_by_the_granted_rule() => _result.UntrustedObservations.Single().Line.ShouldBeNull();
}
