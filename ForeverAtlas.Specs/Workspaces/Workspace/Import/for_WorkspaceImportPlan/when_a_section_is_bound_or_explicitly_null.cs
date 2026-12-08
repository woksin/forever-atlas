using System.Text.Json;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan;

public class when_a_section_is_bound_or_explicitly_null : given.an_exported_workspace
{
    const string Unreadable = "The file could not be read as a Forever Atlas workspace export.";

    // The envelope's own properties first, the section properties of the case after them.
    static string Envelope(string sections) => """{"schemaVersion":2,"isDemo":false,"accountExports":[],""" + sections.TrimStart('{');

    [Fact]
    public void should_refuse_a_section_that_fails_to_bind_as_unreadable()
    {
        var section = new given.a_scripted_backup_section("scripted") { Unbindable = true };

        WorkspaceImportFile.Read(Envelope("""{"scripted":[1]}"""),
            Options, out var refusal, BackupOwnerCatalog.With([section])).ShouldBeNull();

        refusal.ShouldEqual(Unreadable);
    }

    [Fact]
    public void should_skip_bind_and_typed_checks_and_restore_for_a_null_section()
    {
        var section = new given.a_scripted_backup_section("scripted");

        var document = WorkspaceImportFile.Read(Envelope("""{"scripted":null}"""), Options, out _, BackupOwnerCatalog.With([section]))!;
        WorkspaceImportPlan.Build(document, "Restored", out _);

        (section.Bound, section.Typed, section.Restored).ShouldEqual((0, 0, 0));
    }

    [Fact]
    public void should_still_let_a_raw_shape_check_refuse_a_null()
    {
        var section = new given.a_scripted_backup_section("scripted") { ShapeChecked = true };

        WorkspaceImportFile.Read(Envelope("""{"scripted":null}"""), Options, out var refusal, BackupOwnerCatalog.With([section])).ShouldBeNull();

        refusal.ShouldEqual("The scripted section must be an array.");
    }
}
