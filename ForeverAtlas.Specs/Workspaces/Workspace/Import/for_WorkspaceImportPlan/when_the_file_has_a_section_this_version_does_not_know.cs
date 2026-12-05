using System.Text.Json.Nodes;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan;

public class when_the_file_has_a_section_this_version_does_not_know : given.an_exported_workspace
{
    void Because()
    {
        var file = JsonNode.Parse(Serialized())!.AsObject();
        file["futureSection"] = new JsonArray(1, 2, 3);
        Plan(file.ToJsonString());
    }

    [Fact]
    public void should_still_plan_the_known_sections() => _plan.ShouldNotBeNull();

    [Fact]
    public void should_report_the_unknown_section() => _plan!.UnknownSections.ShouldContainOnly("futureSection");
}
