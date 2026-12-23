using System.Net;
using Cratis.Arc.Commands;
using Cratis.Arc.Queries;
using Cratis.Execution;
using ForeverAtlas.Agenda.LentAndOwed;
using ForeverAtlas.Agenda.LentAndOwed.Closing;
using ForeverAtlas.Agenda.LentAndOwed.Recording;
using ForeverAtlas.Agenda.LentAndOwed.Removing;
using ForeverAtlas.Agenda.LentAndOwed.Reopening;
using ForeverAtlas.Agenda.LentAndOwed.Revising;
using ForeverAtlas.Agenda.RunRoster;
using ForeverAtlas.Agenda.RunRoster.AddingSlot;
using ForeverAtlas.Agenda.RunRoster.Planning;
using ForeverAtlas.Agenda.RunRoster.Removing;
using ForeverAtlas.Agenda.RunRoster.RemovingSlot;
using ForeverAtlas.Agenda.RunRoster.Revising;
using ForeverAtlas.Agenda.RunRoster.RevisingSlot;
using ForeverAtlas.Recap.TimeCapsules.Discarding;
using ForeverAtlas.Recap.TimeCapsules.Sealing;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using Microsoft.AspNetCore.Http;

namespace ForeverAtlas.Specs.Security.for_local_operation_filter;

public class when_authorizing_a_command : Specification
{
    [Theory]
    [InlineData(false, true, "http://localhost:5000")]
    [InlineData(true, false, "http://localhost:5000")]
    [InlineData(true, true, null)]
    [InlineData(true, true, "https://other.example")]
    public async Task should_refuse_a_local_command_without_all_browser_proofs(bool hasRequest, bool hasMutationProof, string? origin)
    {
        var http = hasRequest ? MutationRequest(origin) : null;
        if (http is not null)
        {
            http.Features.Set(new LoopbackListenerRequest());
            if (hasMutationProof) http.Features.Set(new AuthorizedBrowserMutation());
        }

        var result = await Authorize(new LocalCommand(), http);

        result.IsAuthorized.ShouldBeFalse();
    }

    [Theory]
    [InlineData("record")]
    [InlineData("revise")]
    [InlineData("close")]
    [InlineData("reopen")]
    [InlineData("remove")]
    public async Task should_refuse_lent_and_owed_mutations_without_owner_session_proof(string action)
    {
        var workspace = WorkspaceId.New();
        var id = new LentAndOwedId(Guid.NewGuid());
        var terms = new LentAndOwedTerms(LoanDirection.Borrowed, new("Quill"), LoanKind.Gold,
            new(30), null, null, null, null, null, null);
        object command = action switch
        {
            "record" => new RecordLentAndOwed(workspace, terms),
            "revise" => new ReviseLentAndOwed(workspace, id, terms),
            "close" => new CloseLentAndOwed(workspace, id, LoanResolution.Returned),
            "reopen" => new ReopenLentAndOwed(workspace, id),
            _ => new RemoveLentAndOwed(workspace, id),
        };
        var http = MutationRequest("http://localhost:5000");
        http.Features.Set(new LoopbackListenerRequest());
        http.Features.Set(new AuthorizedBrowserMutation());

        var result = await Authorize(command, http);

        result.IsAuthorized.ShouldBeFalse();
    }

    [Theory]
    [InlineData("date")]
    [InlineData("level")]
    [InlineData("discard")]
    public async Task should_refuse_time_capsule_mutations_without_owner_session_proof(string action)
    {
        var workspace = WorkspaceId.New();
        object command = action switch
        {
            "date" => new SealTimeCapsuleForDate(workspace, new("Fixture"), new DateOnly(2031, 5, 16), "UTC"),
            "level" => new SealTimeCapsuleForLevel(workspace, new("Fixture"), new(Guid.NewGuid()), new(60)),
            _ => new DiscardTimeCapsule(workspace, new(Guid.NewGuid())),
        };
        var http = MutationRequest("http://localhost:5000");
        http.Features.Set(new LoopbackListenerRequest());
        http.Features.Set(new AuthorizedBrowserMutation());

        var result = await Authorize(command, http);

        result.IsAuthorized.ShouldBeFalse();
    }

    [Theory]
    [InlineData("plan")]
    [InlineData("revise run")]
    [InlineData("add slot")]
    [InlineData("revise slot")]
    [InlineData("remove slot")]
    [InlineData("remove run")]
    public async Task should_refuse_run_roster_mutations_without_owner_session_proof(string action)
    {
        var workspace = WorkspaceId.New();
        var sheet = new RunSheetId(Guid.NewGuid());
        var slot = new RunSlotId(Guid.NewGuid());
        var details = new RunDetails(new(2026, 2, 1), new("Deadmines"), null);
        var participant = new SlotDetails(RunRole.Tank, new("Quill"), RunSlotStatus.Asked, null);
        object command = action switch
        {
            "plan" => new PlanRun(workspace, details),
            "revise run" => new ReviseRun(workspace, sheet, details),
            "add slot" => new AddRunSlot(workspace, sheet, participant),
            "revise slot" => new ReviseRunSlot(workspace, sheet, slot, participant),
            "remove slot" => new RemoveRunSlot(workspace, sheet, slot),
            _ => new RemoveRun(workspace, sheet),
        };
        var http = MutationRequest("http://localhost:5000");
        http.Features.Set(new LoopbackListenerRequest());
        http.Features.Set(new AuthorizedBrowserMutation());

        var result = await Authorize(command, http);

        result.IsAuthorized.ShouldBeFalse();
    }

    [Fact]
    public async Task should_leave_an_unmarked_command_to_the_normal_arc_pipeline()
    {
        var result = await Authorize(new UnmarkedCommand(), null);

        result.IsSuccess.ShouldBeTrue();
    }

    static Task<CommandResult> Authorize(object command, HttpContext? http)
    {
        var requests = Substitute.For<IHttpContextAccessor>();
        requests.HttpContext.Returns(http);
        var filter = new LocalOperationFilter(requests, Substitute.For<IQueryPerformerProviders>());
        return filter.OnExecution(new CommandContext(CorrelationId.New(), command.GetType(), command, [], CommandContextValues.Empty));
    }

    static HttpContext MutationRequest(string? origin)
    {
        var http = new DefaultHttpContext();
        http.Connection.LocalIpAddress = http.Connection.RemoteIpAddress = IPAddress.Loopback;
        http.Request.Scheme = "http";
        http.Request.Method = HttpMethods.Post;
        http.Request.Host = new("localhost", 5000);
        if (origin is not null) http.Request.Headers.Origin = origin;
        return http;
    }

    [LocalOperation(LocalAccess.DirectLoopback)]
    sealed record LocalCommand;

    sealed record UnmarkedCommand;
}
