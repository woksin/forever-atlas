using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.GuildPoints;
using ForeverAtlas.Agenda.GuildPoints.Recording;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Agenda.GuildPoints.Recording.for_RecordGuildPoints;

public class when_validating_a_balance_for_a_different_owner : Specification
{
    [Fact]
    public async Task should_reject_the_balance_before_running_the_handler()
    {
        await using var scenario = new CommandScenario<RecordGuildPoints>();
        var command = new RecordGuildPoints(WorkspaceId.New(), CharacterId.New(), new(CharacterId.New(), new("Guild"), GuildPointKind.Dkp, new(10m)));

        var result = await scenario.Execute(command, TestContext.Current.CancellationToken);

        result.ShouldBeRejected();
        result.ShouldNotHaveExceptions();
        result.ValidationResults.ShouldContain(finding => finding.Reason == ValidationResultReason.Rule &&
            finding.Members.Contains(nameof(command.Balance), StringComparer.OrdinalIgnoreCase));
    }
}
