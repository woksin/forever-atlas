using ForeverAtlas.Accounts.Import.AllTheThings.Previewing;
using ForeverAtlas.Specs.Infrastructure;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Accounts.Import.AllTheThings.Previewing.for_PreviewAllTheThings;

public class when_the_file_is_new : Specification
{
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly InMemoryReadModels _readModels = new();
    AttPreview _preview = null!;

    void Establish() => _readModels.SetInstance(_workspace.Value, new WorkspaceContents(_workspace, false, [], []));

    async Task Because() =>
        (await new PreviewAllTheThings(_workspace, "Fixture", "ATTAccountWideData = { Quests = { [101] = 1 } }")
            .Provide(_readModels, CancellationToken.None)).TryGetResult(out _preview!).ShouldBeTrue();

    [Fact]
    public void should_offer_the_import() => _preview.AlreadyImported.ShouldBeFalse();
}
