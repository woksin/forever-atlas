using ForeverAtlas.Farming.DropAttempts;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan;

public class when_the_file_contradicts_itself : given.an_exported_workspace
{
    public static TheoryData<string, Func<WorkspaceExport, WorkspaceExport>> Contradictions => new()
    {
        {
            "one old character id standing for two characters",
            export => export with { CharacterIdentities = [new(OldBankerId, Alias, BankerKey), new(OldBankerId, Alias, "farmer-key")] }
        },
        {
            "two old character ids standing for one character",
            export => export with { CharacterIdentities = [new(OldBankerId, Alias, BankerKey), new(OldStrangerId, Alias, BankerKey)] }
        }
    };

    [Theory]
    [MemberData(nameof(Contradictions))]
    public void should_refuse_the_whole_file(string _, Func<WorkspaceExport, WorkspaceExport> change)
    {
        _export = change(_export);

        Plan(Serialized());

        (_plan is null && !string.IsNullOrEmpty(_refusal)).ShouldBeTrue();
    }
}
