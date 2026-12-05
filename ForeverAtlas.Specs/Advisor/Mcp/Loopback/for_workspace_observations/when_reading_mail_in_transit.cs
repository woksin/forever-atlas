using ForeverAtlas.Advisor.Tools.WorkspaceReads;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations;

public class when_reading_mail_in_transit : given.two_workspaces
{
    ObservationPage<TransitObservation> _result = null!;

    async Task Because() => _result = await Call(tools => tools.MailInTransit(default));

    [Fact]
    public void should_return_only_mail_from_granted_senders() => _result.UntrustedObservations.Single().SenderId.ShouldEqual(_ownCharacter.Value);

    [Fact]
    public void should_not_resolve_the_recipient_identity_from_another_workspace() => _result.UntrustedObservations.Single().RecipientId.ShouldBeNull();
}
