using ForeverAtlas.Today.Actions;
using ForeverAtlas.Today.Actions.Dismissing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Today.Actions.Dismissing.for_DismissActivity;

public class when_validating_a_dismissal_reason
{
    [Theory]
    [InlineData(null, true)]
    [InlineData(ActivityDismissalReason.PriceLooksWrong, true)]
    [InlineData(ActivityDismissalReason.NotPlanned, true)]
    [InlineData(ActivityDismissalReason.TooFar, true)]
    [InlineData(ActivityDismissalReason.NotWorthMyTime, true)]
    [InlineData((ActivityDismissalReason)99, false)]
    public void should_accept_only_known_reasons_or_no_reason(ActivityDismissalReason? reason, bool expected) =>
        new DismissActivityValidator().Validate(new DismissActivity(WorkspaceId.New(), new ActivityKey("fixture"), reason)).IsValid.ShouldEqual(expected);
}
