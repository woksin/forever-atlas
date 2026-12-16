using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Settings.MacroLibrary;
using ForeverAtlas.Settings.MacroLibrary.Reporting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Settings.MacroLibrary.Reporting.for_ReportMacroLibrary;

public class when_reporting_macro_caches : Specification
{
    static readonly MacroLibraryVersion Version = new(DateTimeOffset.UnixEpoch, new string('a', 64), MacroCacheStatus.Readable, [new(1, "Travel", "icon", "/cast Hearthstone")]);

    [Theory]
    [InlineData("name")]
    [InlineData("icon")]
    [InlineData("body")]
    [InlineData("count")]
    [InlineData("total-length")]
    [InlineData("lines")]
    [InlineData("control")]
    public void should_reject_reports_outside_server_limits(string field)
    {
        var row = Version.Macros.Single();
        MacroEntry[] entries = field switch
        {
            "name" => [row with { Name = new('n', 65) }],
            "icon" => [row with { Icon = new('i', 129) }],
            "body" => [row with { Body = new('x', 1025) }],
            "count" => [.. Enumerable.Range(1, 129).Select(id => row with { Id = id })],
            "total-length" => [.. Enumerable.Range(1, 9).Select(id => row with { Id = id, Body = new('x', 1000) })],
            "lines" => [row with { Body = new('\n', 1024) }],
            _ => [row with { Body = "this\u0007text" }],
        };
        var command = new ReportMacroLibrary(WorkspaceId.New(), new([new(new(Guid.NewGuid(), true), Version with { Macros = entries })]));

        new ReportMacroLibraryValidator().Validate(command).IsValid.ShouldBeFalse();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_reject_a_foreign_workspace_or_character(bool knownWorkspace)
    {
        await using var scenario = new CommandScenario<ReportMacroLibrary>();
        var workspace = WorkspaceId.New();
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Local"), false));
        var requested = knownWorkspace ? workspace : WorkspaceId.New();
        var command = new ReportMacroLibrary(requested, new([new(new(Guid.NewGuid(), !knownWorkspace), Version)]));

        var result = await scenario.Execute(command);

        result.ShouldHaveValidationErrorBecauseOf(ValidationResultReason.Rule);
        await scenario.ShouldNotHaveAppendedEvents();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_append_only_if_the_file_hash_changed(bool changed)
    {
        await using var scenario = new CommandScenario<ReportMacroLibrary>();
        var workspace = WorkspaceId.New();
        var source = new MacroSourceKey(Guid.NewGuid(), true);
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Local"), false), new MacroLibraryObserved(source, Version));
        var reading = Version with { ModifiedAt = Version.ModifiedAt!.Value.AddHours(1), ContentHash = changed ? new('b', 64) : Version.ContentHash };

        var result = await scenario.Execute(new(workspace, new([new(source, reading)])));

        result.ShouldBeSuccessful();
        if (changed) await scenario.ShouldHaveAppendedEventsInOrder(new MacroLibraryObserved(source, reading));
        else await scenario.ShouldNotHaveAppendedEvents();
    }
}
