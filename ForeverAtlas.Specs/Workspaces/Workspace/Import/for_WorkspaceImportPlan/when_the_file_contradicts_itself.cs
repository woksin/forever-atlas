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
        },
        {
            "a correction that removes more than its own character counted, hidden by another character's count",
            export => export with
            {
                DropTargets =
                [
                    export.DropTargets![0] with { ManualAttempts = [new(OldBankerId, ObservedAt.AddDays(-2), -3), new(null, ObservedAt.AddDays(-2), 10)] }
                ]
            }
        },
        {
            "a correction dated before the attempts it corrects",
            export => export with
            {
                DropTargets =
                [
                    export.DropTargets![0] with { ManualAttempts = [new(OldBankerId, ObservedAt.AddDays(-3), -3), new(OldBankerId, ObservedAt.AddDays(-2), 10)] }
                ]
            }
        },
        {
            "one day of attempts that adds up to more than a target can hold",
            export => export with
            {
                DropTargets =
                [
                    export.DropTargets![0] with
                    {
                        ManualAttempts = [.. Enumerable.Range(0, 3).Select(hour => new DropTargetManualAttemptsExport(OldBankerId, ObservedAt.AddHours(hour), int.MaxValue / 2))]
                    }
                ]
            }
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
